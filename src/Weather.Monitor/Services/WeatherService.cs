using System;
using System.Collections;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Weather.Monitor.Core;

namespace Weather.Monitor.Services
{
    /// <summary>Satu pembacaan sensor cuaca (struktur sama dengan SensorData di firmware BMC.WeatherStation).</summary>
    internal class WeatherReading
    {
        public double Temperature = double.NaN;
        public double Humidity = double.NaN;
        public double BarPressure = double.NaN;
        public double WindSpeedAverage = double.NaN;
        public double WindSpeedMax = double.NaN;
        public double WindDirection = double.NaN;
        public double RainfallOneHour = double.NaN;
        public double RainfallOneDay = double.NaN;
        public int Rssi = int.MinValue;
        public double Snr = double.NaN;
        public string MoteEui = "";
        public bool Demo;
    }

    /// <summary>Ring buffer riwayat satu metrik.</summary>
    internal class History
    {
        public readonly double[] Values;
        public int Count;
        int head;

        public History(int capacity) { Values = new double[capacity]; }

        public void Add(double v)
        {
            if (double.IsNaN(v)) return;
            Values[head] = v;
            head = (head + 1) % Values.Length;
            if (Count < Values.Length) Count++;
        }

        /// <summary>Nilai ke-i dari yang terlama (0) sampai terbaru (Count-1).</summary>
        public double Get(int i)
        {
            int start = (head - Count + Values.Length) % Values.Length;
            return Values[(start + i) % Values.Length];
        }

        public void MinMax(out double min, out double max)
        {
            min = double.MaxValue; max = double.MinValue;
            for (int i = 0; i < Count; i++)
            {
                double v = Get(i);
                if (v < min) min = v;
                if (v > max) max = v;
            }
            if (Count == 0) { min = 0; max = 1; }
        }

        public void Clear() { Count = 0; head = 0; }
    }

    /// <summary>
    /// Menerima uplink LoRa dari gateway via UDP (JSON {rx:{userdata:{payload:base64(hex(json))}}}),
    /// men-decode SensorData, menyimpan riwayat. Juga menerima JSON SensorData langsung (untuk tes).
    /// Semua error ditangkap dan dilaporkan lewat <see cref="Status"/>; listener otomatis restart.
    /// </summary>
    internal static class WeatherService
    {
        public const int HistorySize = 90;

        static readonly object sync = new object();
        static WeatherReading latest;
        static long lastUpdateMs = -1;
        static Thread listener;

        public static int PacketCount;
        public static int ErrorCount;
        public static bool Listening;
        public static string Status = "Menunggu jaringan";
        public static string LastError = "";
        public static bool DemoMode;
        static long demoNext;
        static double demoPhase;

        public static readonly History TempHist = new History(HistorySize);
        public static readonly History HumHist = new History(HistorySize);
        public static readonly History PressHist = new History(HistorySize);
        public static readonly History WindHist = new History(HistorySize);
        public static readonly History RainHist = new History(HistorySize);

        public static WeatherReading Latest { get { lock (sync) return latest; } }
        public static bool HasAnyData => latest != null;
        public static long MsSinceUpdate => lastUpdateMs < 0 ? long.MaxValue : Hardware.Millis - lastUpdateMs;
        public static bool HasFreshData => latest != null && MsSinceUpdate < Config.DataStaleSeconds * 1000L;

        public static void NetworkReady()
        {
            if (listener != null) return;
            listener = new Thread(ListenLoop) { Priority = ThreadPriority.BelowNormal };
            listener.Start();
        }

        static void ListenLoop()
        {
            var buffer = new byte[2048];
            while (true)
            {
                Socket socket = null;
                try
                {
                    socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                    socket.Bind(new IPEndPoint(IPAddress.Any, Config.UdpPort));
                    Listening = true;
                    Status = "Mendengarkan UDP :" + Config.UdpPort;
                    while (true)
                    {
                        if (!socket.Poll(1000000, SelectMode.SelectRead)) continue;
                        int avail = socket.Available;
                        if (avail <= 0) { Thread.Sleep(20); continue; }
                        if (avail > buffer.Length) buffer = new byte[avail];
                        EndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                        int n = socket.ReceiveFrom(buffer, 0, avail, SocketFlags.None, ref remote);
                        if (n > 0) HandlePacket(buffer, n);
                    }
                }
                catch (Exception ex)
                {
                    Listening = false;
                    LastError = ex.Message ?? ex.GetType().Name;
                    Status = "Listener UDP error, mencoba lagi";
                    ErrorCount++;
                    Debug.WriteLine("UDP error: " + LastError);
                }
                finally
                {
                    try { socket?.Close(); } catch { }
                }
                Thread.Sleep(3000);
            }
        }

        static void HandlePacket(byte[] data, int length)
        {
            try
            {
                string message = new string(Encoding.UTF8.GetChars(data, 0, length));
                var reading = Decode(message);
                if (reading == null)
                {
                    ErrorCount++;
                    LastError = "paket tidak dikenali";
                    return;
                }
                if (DemoMode) DemoMode = false; // data asli datang, matikan demo
                Store(reading);
            }
            catch (Exception ex)
            {
                ErrorCount++;
                LastError = "decode: " + ex.Message;
            }
        }

        /// <summary>Decode paket gateway (atau JSON SensorData langsung).</summary>
        public static WeatherReading Decode(string message)
        {
            var root = Json.TinyCLR.JsonSerializer.DeserializeString(message) as Hashtable;
            if (root == null) return null;

            Hashtable sensor = null;
            var r = new WeatherReading();

            var rx = root["rx"] as Hashtable;
            if (rx != null)
            {
                r.MoteEui = rx["moteeui"] as string ?? "";
                var gw = rx["gwrx"] as ArrayList;
                if (gw != null && gw.Count > 0 && gw[0] is Hashtable g0)
                {
                    double rssi = ToDouble(g0["rssi"]);
                    if (!double.IsNaN(rssi)) r.Rssi = (int)rssi;
                    r.Snr = ToDouble(g0["lsnr"]);
                }
                var userdata = rx["userdata"] as Hashtable;
                var payload = userdata?["payload"] as string;
                if (payload == null) return null;
                byte[] raw = Convert.FromBase64String(payload);
                string hex = Encoding.UTF8.GetString(raw);
                string json = Unhex(hex);
                sensor = Json.TinyCLR.JsonSerializer.DeserializeString(json) as Hashtable;
            }
            else if (root.Contains("Temperature"))
            {
                sensor = root;
            }

            if (sensor == null) return null;
            r.Temperature = ToDouble(sensor["Temperature"]);
            r.Humidity = ToDouble(sensor["Humidity"]);
            r.BarPressure = ToDouble(sensor["BarPressure"]);
            r.WindSpeedAverage = ToDouble(sensor["WindSpeedAverage"]);
            r.WindSpeedMax = ToDouble(sensor["WindSpeedMax"]);
            r.WindDirection = ToDouble(sensor["WindDirection"]);
            r.RainfallOneHour = ToDouble(sensor["RainfallOneHour"]);
            r.RainfallOneDay = ToDouble(sensor["RainfallOneDay"]);
            return r;
        }

        static void Store(WeatherReading r)
        {
            lock (sync)
            {
                latest = r;
                lastUpdateMs = Hardware.Millis;
                PacketCount++;
                TempHist.Add(r.Temperature);
                HumHist.Add(r.Humidity);
                PressHist.Add(r.BarPressure);
                WindHist.Add(r.WindSpeedAverage);
                RainHist.Add(r.RainfallOneHour);
            }
            if (!r.Demo) Status = "Data diterima";
        }

        /// <summary>Dipanggil dari UI: menghasilkan data simulasi saat mode demo aktif.</summary>
        public static void UpdateDemo()
        {
            if (!DemoMode) return;
            long now = Hardware.Millis;
            if (now < demoNext) return;
            demoNext = now + 2500;
            demoPhase += 0.15;
            var r = new WeatherReading
            {
                Demo = true,
                Temperature = 27 + 4 * Math.Sin(demoPhase) + Mathx.RandD(-0.3, 0.3),
                Humidity = 70 + 15 * Math.Sin(demoPhase * 0.7 + 1),
                BarPressure = 1009 + 3 * Math.Sin(demoPhase * 0.3),
                WindSpeedAverage = Math.Abs(3 + 2.5 * Math.Sin(demoPhase * 1.3)),
                WindDirection = (180 + 120 * Math.Sin(demoPhase * 0.4) + 360) % 360,
                RainfallOneHour = Math.Max(0, 2 * Math.Sin(demoPhase * 0.5)),
                Rssi = -60 - Mathx.Rand(30),
                Snr = 7.5,
                MoteEui = "DEMO-00000000"
            };
            r.WindSpeedMax = r.WindSpeedAverage + Mathx.RandD(0.5, 2.5);
            r.RainfallOneDay = 12 + demoPhase;
            Store(r);
        }

        public static void ClearHistory()
        {
            lock (sync)
            {
                TempHist.Clear(); HumHist.Clear(); PressHist.Clear(); WindHist.Clear(); RainHist.Clear();
            }
        }

        static double ToDouble(object o)
        {
            if (o == null) return double.NaN;
            if (o is double d) return d;
            if (o is long l) return l;
            if (o is int i) return i;
            if (o is float f) return f;
            double v;
            return double.TryParse(o.ToString(), out v) ? v : double.NaN;
        }

        static int HexVal(char c)
        {
            if (c >= '0' && c <= '9') return c - '0';
            if (c >= 'a' && c <= 'f') return c - 'a' + 10;
            if (c >= 'A' && c <= 'F') return c - 'A' + 10;
            throw new ArgumentException("hex");
        }

        /// <summary>Hex string ("7B22...") → teks UTF8.</summary>
        static string Unhex(string hex)
        {
            hex = hex.Trim();
            var b = new byte[hex.Length / 2];
            for (int i = 0; i + 1 < hex.Length; i += 2)
                b[i / 2] = (byte)((HexVal(hex[i]) << 4) | HexVal(hex[i + 1]));
            return new string(Encoding.UTF8.GetChars(b));
        }
    }
}
