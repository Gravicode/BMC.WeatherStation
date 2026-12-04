using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text;
using GHIElectronics.TinyCLR.Debugger;
using GHIElectronics.TinyCLR.Debugger.Management;

namespace TinyClrDeploy
{
    /// <summary>
    /// tinyclr-deploy: generate PE (MetadataProcessor) lalu deploy ke board TinyCLR OS 3 via USB,
    /// sama seperti "Deploy" di Visual Studio, tapi dari command line.
    /// </summary>
    internal static class Program
    {
        static string toolsDir;          // folder TinyCLR Config (Debugger.dll + MetadataProcessor.exe)
        static string extensionDir;      // folder ekstensi VS (opsional, untuk konversi resource)

        static int Main(string[] args)
        {
            var o = Options.Parse(args);
            if (o == null) { Usage(); return 2; }

            toolsDir = FindToolsDir(o.ToolsDir);
            if (toolsDir == null)
            {
                Err("TinyCLR Config tidak ditemukan. Install dari https://www.ghielectronics.com/docs/tinyclr/downloads atau pakai --tools <folder>.");
                return 3;
            }
            extensionDir = FindExtensionDir();
            AppDomain.CurrentDomain.AssemblyResolve += ResolveFromTools;

            try
            {
                return Run(o);
            }
            catch (Exception ex)
            {
                Err(ex.Message);
                if (o.Verbose) Console.Error.WriteLine(ex);
                return 1;
            }
        }

        static int Run(Options o)
        {
            if (o.ListOnly) return ListDevices();
            if (o.MonitorOnly) return Monitor(o.Port, o.MonitorSec > 0 ? o.MonitorSec : 30);

            string exe = ResolveApp(o.Target, o.Configuration);
            string binDir = Path.GetDirectoryName(exe);
            string peDir = Path.Combine(binDir, "pe");
            Directory.CreateDirectory(peDir);
            Info("Aplikasi : " + exe);
            Info("Tools    : " + toolsDir);

            // 1) kumpulkan semua assembly yang dibutuhkan
            var assemblies = CollectClosure(exe, binDir);
            Info("Assembly : " + assemblies.Count + " (" + string.Join(", ", assemblies.Select(a => a.Name)) + ")");

            // 2) generate PE
            Step("Generate PE");
            foreach (var a in assemblies) GeneratePe(a, assemblies, peDir, o.Force);
            if (o.PeOnly) { Ok("PE siap di " + peDir); return 0; }

            // 3) deploy
            Step("Deploy");
            int rc = Deploy(assemblies, peDir, o);
            if (rc == 0 && o.MonitorSec > 0)
            {
                System.Threading.Thread.Sleep(3000); // tunggu board selesai reboot
                rc = Monitor(o.Port, o.MonitorSec);
            }
            return rc;
        }

        // ------------------------------------------------------------ assembly

        class Asm
        {
            public string Name;
            public string Path;
            public Version Version;
            public List<string> References = new List<string>();
            public List<KeyValuePair<string, byte[]>> Resources = new List<KeyValuePair<string, byte[]>>();
            public bool Secure;
        }

        static string ResolveApp(string target, string config)
        {
            target = Path.GetFullPath(target ?? ".");
            if (File.Exists(target) && target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return target;
            string projDir = Directory.Exists(target) ? target : Path.GetDirectoryName(target);
            string projFile = File.Exists(target) && target.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)
                ? target
                : Directory.GetFiles(projDir, "*.csproj").FirstOrDefault();
            string name = null;
            if (projFile != null)
            {
                var text = File.ReadAllText(projFile);
                int i = text.IndexOf("<AssemblyName>", StringComparison.Ordinal);
                if (i >= 0) name = text.Substring(i + 14, text.IndexOf("</AssemblyName>", i, StringComparison.Ordinal) - i - 14).Trim();
            }
            string bin = Path.Combine(projDir, "bin", config);
            if (!Directory.Exists(bin)) throw new Exception("Folder output tidak ada: " + bin + ". Build dulu proyeknya.");
            string exe = name != null ? Path.Combine(bin, name + ".exe") : Directory.GetFiles(bin, "*.exe").FirstOrDefault();
            if (exe == null || !File.Exists(exe)) throw new Exception("File .exe aplikasi tidak ditemukan di " + bin);
            return exe;
        }

        static Asm ReadAsm(string path)
        {
            using (var fs = File.OpenRead(path))
            using (var pe = new PEReader(fs))
            {
                var md = pe.GetMetadataReader();
                var def = md.GetAssemblyDefinition();
                var a = new Asm { Name = md.GetString(def.Name), Path = path, Version = def.Version };
                foreach (var h in md.AssemblyReferences) a.References.Add(md.GetString(md.GetAssemblyReference(h).Name));

                // atribut [AssemblyConfiguration("secure")]
                foreach (var ch in def.GetCustomAttributes())
                {
                    var ca = md.GetCustomAttribute(ch);
                    if (ca.Constructor.Kind != HandleKind.MemberReference) continue;
                    var mr = md.GetMemberReference((MemberReferenceHandle)ca.Constructor);
                    if (mr.Parent.Kind != HandleKind.TypeReference) continue;
                    if (md.GetString(md.GetTypeReference((TypeReferenceHandle)mr.Parent).Name) != "AssemblyConfigurationAttribute") continue;
                    var blob = md.GetBlobReader(ca.Value);
                    blob.ReadUInt16();
                    var s = blob.ReadSerializedString();
                    if (string.Equals(s, "secure", StringComparison.OrdinalIgnoreCase)) a.Secure = true;
                }

                // resource yang ter-embed (.resources)
                var dir = pe.PEHeaders.CorHeader.ResourcesDirectory;
                foreach (var rh in md.ManifestResources)
                {
                    var r = md.GetManifestResource(rh);
                    if (!r.Implementation.IsNil) continue;
                    var block = pe.GetSectionData(dir.RelativeVirtualAddress + (int)r.Offset);
                    var br = block.GetReader();
                    int len = br.ReadInt32();
                    a.Resources.Add(new KeyValuePair<string, byte[]>(md.GetString(r.Name), br.ReadBytes(len)));
                }
                return a;
            }
        }

        static List<Asm> CollectClosure(string exe, string binDir)
        {
            var result = new List<Asm>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var queue = new Queue<string>();
            queue.Enqueue(exe);
            while (queue.Count > 0)
            {
                var a = ReadAsm(queue.Dequeue());
                if (!seen.Add(a.Name)) continue;
                result.Add(a);
                foreach (var r in a.References)
                {
                    if (seen.Contains(r)) continue;
                    string p = Path.Combine(binDir, r + ".dll");
                    if (!File.Exists(p)) throw new Exception("Referensi '" + r + "' (dari " + a.Name + ") tidak ada di " + binDir);
                    queue.Enqueue(p);
                }
            }
            return result;
        }

        // ------------------------------------------------------------ PE

        static void GeneratePe(Asm a, List<Asm> all, string peDir, bool force)
        {
            string pe = Path.Combine(peDir, a.Name + ".pe");
            var refs = all.Where(x => a.References.Contains(x.Name)).ToList();
            var inputs = new[] { a.Path }.Concat(refs.Select(r => r.Path));
            bool upToDate = File.Exists(pe) && inputs.All(i => File.GetLastWriteTimeUtc(i) <= File.GetLastWriteTimeUtc(pe));
            if (upToDate && !force) { Console.WriteLine("  = " + a.Name + " (sudah terbaru)"); return; }

            var args = new StringBuilder();
            foreach (var r in refs) args.Append(" -loadHints ").Append(r.Name).Append(' ').Append(Q(r.Path));
            args.Append(" -endian le");
            args.Append(" -parse ").Append(Q(a.Path));
            args.Append(" -minimize");
            foreach (var res in a.Resources)
            {
                string tr = Path.Combine(peDir, Path.ChangeExtension(res.Key, ".tinyresources"));
                if (!ConvertResource(res.Value, tr) && !File.Exists(tr))
                    throw new Exception("Tidak bisa mengonversi resource " + res.Key + " (butuh ekstensi TinyCLR untuk Visual Studio).");
                args.Append(" -importResource ").Append(Q(tr));
            }
            args.Append(" -compile ").Append(Q(pe));

            var psi = new ProcessStartInfo(Path.Combine(toolsDir, "GHIElectronics.TinyCLR.MetadataProcessor.exe"), args.ToString())
            {
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };
            using (var p = Process.Start(psi))
            {
                string output = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
                p.WaitForExit();
                var lines = output.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                if (lines.Any(l => l.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0) || !File.Exists(pe))
                    throw new Exception("MetadataProcessor gagal untuk " + a.Name + ":\n" + output);
                foreach (var l in lines) Console.WriteLine("    " + l);
            }
            Console.WriteLine("  + " + a.Name + ".pe (" + new FileInfo(pe).Length.ToString("N0") + " byte)");
        }

        static Type resourceConverter;
        static bool converterTried;

        /// <summary>.resources → .tinyresources memakai ProcessResourceFiles dari ekstensi VS (bila ada).</summary>
        static bool ConvertResource(byte[] data, string output)
        {
            if (!converterTried)
            {
                converterTried = true;
                try
                {
                    string dll = extensionDir == null ? null : Path.Combine(extensionDir, "GHIElectronics.TinyCLR.VisualStudio.ProjectSystem.dll");
                    if (dll != null && File.Exists(dll))
                        resourceConverter = Assembly.LoadFrom(dll).GetTypes().FirstOrDefault(t => t.Name == "ProcessResourceFiles");
                }
                catch (ReflectionTypeLoadException ex)
                {
                    resourceConverter = ex.Types.FirstOrDefault(t => t != null && t.Name == "ProcessResourceFiles");
                }
                catch { }
            }
            if (resourceConverter == null) return false;
            try
            {
                var inst = Activator.CreateInstance(resourceConverter);
                var m = resourceConverter.GetMethod("Run", new[] { typeof(byte[]), typeof(string) });
                var ok = m.Invoke(inst, new object[] { data, output });
                return !(ok is bool b) || b;
            }
            catch (Exception ex)
            {
                Console.WriteLine("    (konversi resource gagal: " + (ex.InnerException ?? ex).Message + ")");
                return false;
            }
        }

        // ------------------------------------------------------------ deploy

        static int ListDevices()
        {
            using (var tool = new MFDeploy())
            {
                var ports = tool.EnumPorts(TransportType.USB, TransportType.Serial);
                if (ports.Count == 0) { Warn("Tidak ada board TinyCLR terdeteksi."); return 4; }
                foreach (var p in ports) Console.WriteLine("  " + p.Transport + "  " + p.Name + "  " + p.Port);
                return 0;
            }
        }

        static int Deploy(List<Asm> assemblies, string peDir, Options o)
        {
            using (var tool = new MFDeploy())
            {
                var ports = tool.EnumPorts(TransportType.USB, TransportType.Serial);
                var port = ports.FirstOrDefault(p => o.Port == null
                    || p.Name.IndexOf(o.Port, StringComparison.OrdinalIgnoreCase) >= 0
                    || (p.Port ?? "").IndexOf(o.Port, StringComparison.OrdinalIgnoreCase) >= 0);
                if (port == null)
                {
                    Err("Board tidak ditemukan" + (o.Port != null ? " (filter: " + o.Port + ")" : "") + ". Cek kabel USB dan pastikan Visual Studio tidak sedang terhubung ke board.");
                    return 4;
                }
                Info("Board    : " + port.Name + " (" + port.Transport + ")");

                MFDevice device = null;
                try
                {
                    device = tool.Connect(port);
                    if (device == null || !device.Connect(5000, true)) { Err("Tidak bisa terhubung ke board."); return 5; }
                    var engine = device.DbgEngine;
                    try
                    {
                        var info = device.MFDeviceInfo;
                        if (info != null && info.Valid) Info("Firmware : " + info.SolutionBuildVersion);
                    }
                    catch { }

                    // cek versi mscorlib board vs aplikasi
                    try
                    {
                        var dev = engine.ResolveAllAssemblies().FirstOrDefault(r => r.m_reply.Name == "mscorlib");
                        var local = assemblies.FirstOrDefault(x => x.Name == "mscorlib");
                        if (dev != null && local != null)
                        {
                            var v = dev.m_reply.m_version;
                            var dv = new Version(v.iMajorVersion, v.iMinorVersion, v.iBuildNumber, v.iRevisionNumber);
                            if (dv != local.Version)
                                Warn("Versi mscorlib board " + dv + " berbeda dengan aplikasi " + local.Version + ". Samakan versi NuGet dengan firmware!");
                        }
                    }
                    catch { }

                    var list = new List<KeyValuePair<string, byte[]>>();
                    foreach (var a in assemblies)
                    {
                        string pe = Path.Combine(peDir, a.Name + ".pe");
                        var raw = File.ReadAllBytes(pe);
                        var buf = new byte[(raw.Length + 3) / 4 * 4];
                        Buffer.BlockCopy(raw, 0, buf, 0, raw.Length);
                        list.Add(new KeyValuePair<string, byte[]>((a.Secure ? "s" : "o") + a.Name, buf));
                    }
                    Info("Ukuran   : " + list.Sum(k => k.Value.Length).ToString("N0") + " byte");

                    bool ok = engine.Deployment_Execute(list, !o.NoReboot, msg => Console.WriteLine("    " + msg));
                    if (!ok) { Err("Deploy gagal."); return 6; }
                    Ok(o.NoReboot ? "Deploy selesai (board tidak di-reboot)." : "Deploy selesai, board di-reboot dan aplikasi berjalan.");
                    return 0;
                }
                finally
                {
                    try { device?.Dispose(); } catch { }
                }
            }
        }

        /// <summary>
        /// Sambung ke board, tampilkan status assembly (terdeteksi versi tidak cocok) lalu
        /// cetak output Debug.WriteLine dari aplikasi selama beberapa detik.
        /// </summary>
        static int Monitor(string portFilter, int seconds)
        {
            Step("Monitor " + seconds + " dtk (output Debug.WriteLine)");
            using (var tool = new MFDeploy())
            {
                MFPortDefinition port = null;
                for (int i = 0; i < 20 && port == null; i++)
                {
                    port = tool.EnumPorts(TransportType.USB).FirstOrDefault(p => portFilter == null || p.Name.IndexOf(portFilter, StringComparison.OrdinalIgnoreCase) >= 0);
                    if (port == null) System.Threading.Thread.Sleep(500);
                }
                if (port == null) { Err("Board tidak ditemukan."); return 4; }
                MFDevice device = null;
                try
                {
                    // board mungkin masih booting: coba beberapa kali
                    bool connected = false;
                    for (int i = 0; i < 8 && !connected; i++)
                    {
                        try
                        {
                            device?.Dispose();
                            device = tool.Connect(port);
                            connected = device != null && device.Connect(3000, true);
                        }
                        catch { connected = false; }
                        if (!connected) System.Threading.Thread.Sleep(1000);
                    }
                    if (!connected) { Err("Tidak bisa terhubung ke board."); return 5; }
                    var engine = device.DbgEngine;
                    engine.OnMessage += (m, text) => Console.Write(text);
                    int bad = 0;
                    foreach (var r in engine.ResolveAllAssemblies())
                    {
                        bool resolved = (r.m_reply.m_flags & 1u) != 0;
                        if (!resolved) bad++;
                        Console.WriteLine("  " + (resolved ? "ok   " : "GAGAL") + " " + r.m_reply.Name + " v" + r.m_reply.m_version);
                    }
                    if (bad > 0) Warn(bad + " assembly tidak ter-resolve: biasanya versi library (NuGet) tidak sama dengan firmware.");
                    else Ok("Semua assembly ter-resolve.");
                    System.Threading.Thread.Sleep(seconds * 1000);
                    return bad > 0 ? 7 : 0;
                }
                finally
                {
                    try { device?.Dispose(); } catch { }
                }
            }
        }

        // ------------------------------------------------------------ lokasi tools

        static string FindToolsDir(string overrideDir)
        {
            var candidates = new List<string>();
            if (overrideDir != null) candidates.Add(overrideDir);
            candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GHI Electronics", "TinyCLR Config"));
            var ext = FindExtensionDir();
            if (ext != null) candidates.Add(ext);
            return candidates.FirstOrDefault(d => File.Exists(Path.Combine(d, "GHIElectronics.TinyCLR.Debugger.dll"))
                                               && File.Exists(Path.Combine(d, "GHIElectronics.TinyCLR.MetadataProcessor.exe")));
        }

        /// <summary>Folder ekstensi TinyCLR di Visual Studio (versi terbaru).</summary>
        static string FindExtensionDir()
        {
            try
            {
                string vs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "VisualStudio");
                if (!Directory.Exists(vs)) return null;
                return Directory.GetDirectories(vs)
                    .Select(d => Path.Combine(d, "Extensions"))
                    .Where(Directory.Exists)
                    .SelectMany(Directory.GetDirectories)
                    .Where(d => File.Exists(Path.Combine(d, "GHIElectronics.TinyCLR.VisualStudio.ProjectSystem.dll")))
                    .OrderByDescending(d => File.GetLastWriteTimeUtc(Path.Combine(d, "GHIElectronics.TinyCLR.VisualStudio.ProjectSystem.dll")))
                    .FirstOrDefault();
            }
            catch { return null; }
        }

        static Assembly ResolveFromTools(object sender, ResolveEventArgs e)
        {
            string name = new AssemblyName(e.Name).Name + ".dll";
            foreach (var d in new[] { toolsDir, extensionDir })
            {
                if (d == null) continue;
                string p = Path.Combine(d, name);
                if (File.Exists(p)) return Assembly.LoadFrom(p);
            }
            return null;
        }

        // ------------------------------------------------------------ util

        static string Q(string s) => "\"" + s + "\"";
        static void Step(string s) { Console.ForegroundColor = ConsoleColor.Cyan; Console.WriteLine("==> " + s); Console.ResetColor(); }
        static void Info(string s) => Console.WriteLine(s);
        static void Ok(string s) { Console.ForegroundColor = ConsoleColor.Green; Console.WriteLine(s); Console.ResetColor(); }
        static void Warn(string s) { Console.ForegroundColor = ConsoleColor.Yellow; Console.WriteLine("PERINGATAN: " + s); Console.ResetColor(); }
        static void Err(string s) { Console.ForegroundColor = ConsoleColor.Red; Console.Error.WriteLine("ERROR: " + s); Console.ResetColor(); }

        static void Usage()
        {
            Console.WriteLine(@"tinyclr-deploy - generate PE & deploy aplikasi TinyCLR OS 3 via USB (tanpa Visual Studio)

Pemakaian:
  tinyclr-deploy [proyek.csproj | folder proyek | app.exe] [opsi]

Opsi:
  -c, --config <nama>  Konfigurasi build (default: Debug)
  -p, --port <teks>    Pilih board yang namanya/port-nya mengandung teks ini
      --list           Tampilkan board yang terhubung
      --pe-only        Hanya generate PE, tidak deploy
      --force          Generate ulang semua PE
      --no-reboot      Jangan reboot board setelah deploy
      --monitor <dtk>  Setelah deploy, tampilkan status assembly + output Debug.WriteLine
      --monitor-only   Hanya monitor board (tanpa build PE/deploy)
      --tools <folder> Folder TinyCLR Config (default: %LOCALAPPDATA%\GHI Electronics\TinyCLR Config)
  -v, --verbose        Tampilkan detail error

Build proyek dulu (msbuild), lalu jalankan tool ini. Tutup sesi debug Visual Studio agar port USB bebas.");
        }

        class Options
        {
            public string Target, Configuration = "Debug", Port, ToolsDir;
            public bool ListOnly, PeOnly, Force, NoReboot, Verbose, MonitorOnly;
            public int MonitorSec;

            public static Options Parse(string[] a)
            {
                var o = new Options();
                for (int i = 0; i < a.Length; i++)
                {
                    switch (a[i])
                    {
                        case "-c": case "--config": o.Configuration = a[++i]; break;
                        case "-p": case "--port": o.Port = a[++i]; break;
                        case "--tools": o.ToolsDir = a[++i]; break;
                        case "--list": o.ListOnly = true; break;
                        case "--pe-only": o.PeOnly = true; break;
                        case "--force": o.Force = true; break;
                        case "--no-reboot": o.NoReboot = true; break;
                        case "--monitor": o.MonitorSec = int.Parse(a[++i]); break;
                        case "--monitor-only": o.MonitorOnly = true; break;
                        case "-v": case "--verbose": o.Verbose = true; break;
                        case "-h": case "--help": case "/?": return null;
                        default:
                            if (a[i].StartsWith("-")) return null;
                            o.Target = a[i];
                            break;
                    }
                }
                return o;
            }
        }
    }
}
