using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using GHIElectronics.TinyCLR.Devices.Storage;
using GHIElectronics.TinyCLR.IO;
using GHIElectronics.TinyCLR.Pins;

namespace Weather.Monitor.Pets
{
    /// <summary>
    /// Simpan/muat pet ke kartu microSD (file \pet\pet.txt). Tanpa kartu: tetap jalan di memori,
    /// status dilaporkan lewat <see cref="Status"/> (bukan error).
    /// </summary>
    public static class PetStorage
    {
        public static bool Available;
        public static string Status = "Belum dicek";
        static StorageController sd;
        static IDriveProvider drive;
        static string dir, file, backup;
        static long nextRetry;
        static bool mounted;

        static bool EnsureMounted()
        {
            if (Available) return true;
            if (Core.Hardware.Millis < nextRetry) return false;
            nextRetry = Core.Hardware.Millis + 30000; // coba lagi tiap 30 dtk (kartu bisa dimasukkan belakangan)
            try
            {
                if (sd == null) sd = StorageController.FromName(FEZPortal.StorageController.SdCard);
                drive = FileSystem.Mount(sd.Hdc);
                if (drive == null) return NoCard();
                mounted = true;
                dir = drive.Name + "pet";
                file = dir + "\\pet.txt";
                backup = dir + "\\pet.bak";
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                Available = true;
                Status = "microSD OK";
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("SD mount gagal: " + ex.Message);
                return NoCard();
            }
        }

        static bool NoCard()
        {
            Available = false;
            Status = "Tidak ada microSD (progres tidak tersimpan)";
            Unmount();
            return false;
        }

        static void Unmount()
        {
            if (!mounted) return;
            mounted = false;
            try { FileSystem.Unmount(sd.Hdc); } catch { }
        }

        public static string Load()
        {
            if (!EnsureMounted()) return null;
            try
            {
                string path = File.Exists(file) ? file : (File.Exists(backup) ? backup : null);
                if (path == null) return null;
                var bytes = File.ReadAllBytes(path);
                return new string(Encoding.UTF8.GetChars(bytes));
            }
            catch (Exception ex)
            {
                Status = "Gagal membaca: " + ex.Message;
                return null;
            }
        }

        public static bool Save(string content)
        {
            if (!EnsureMounted()) return false;
            try
            {
                // tulis ke backup dulu agar file utama tidak rusak bila listrik mati saat menulis
                var bytes = Encoding.UTF8.GetBytes(content);
                if (File.Exists(backup)) File.Delete(backup);
                File.WriteAllBytes(backup, bytes);
                if (File.Exists(file)) File.Delete(file);
                File.WriteAllBytes(file, bytes);
                FileSystem.Flush(sd.Hdc);
                Status = "Tersimpan di microSD";
                return true;
            }
            catch (Exception ex)
            {
                Status = "Gagal menyimpan: " + ex.Message;
                Available = false; // mungkin kartu dicabut: mount ulang nanti
                Unmount();
                return false;
            }
        }

        public static void Delete()
        {
            if (!EnsureMounted()) return;
            try
            {
                if (File.Exists(file)) File.Delete(file);
                if (File.Exists(backup)) File.Delete(backup);
                FileSystem.Flush(sd.Hdc);
            }
            catch { }
        }
    }
}
