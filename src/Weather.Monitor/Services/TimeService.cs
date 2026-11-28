using System;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using GHIElectronics.TinyCLR.Native;
using Weather.Monitor.Core;

namespace Weather.Monitor.Services
{
    /// <summary>
    /// Sinkron jam via SNTP setelah WiFi tersambung. Jika gagal, jam ditampilkan "--:--"
    /// (tidak ada error). Diulang tiap 6 jam.
    /// </summary>
    internal static class TimeService
    {
        public static bool Synced;
        public static string Server = "-";
        static Thread worker;
        static readonly string[] Servers = { "pool.ntp.org", "time.google.com", "time.windows.com" };

        public static DateTime Now => DateTime.UtcNow.AddMinutes(Config.TimeZoneOffsetMinutes);

        public static string ClockText => Synced ? Now.ToString("HH:mm") : "--:--";

        public static void NetworkReady()
        {
            if (worker != null) return;
            worker = new Thread(Loop) { Priority = ThreadPriority.Lowest };
            worker.Start();
        }

        static void Loop()
        {
            while (true)
            {
                bool ok = false;
                for (int i = 0; i < Servers.Length && !ok; i++) ok = TrySync(Servers[i]);
                Thread.Sleep(ok ? 6 * 3600 * 1000 : 60 * 1000);
            }
        }

        static bool TrySync(string host)
        {
            Socket s = null;
            try
            {
                var addrs = Dns.GetHostEntry(host).AddressList;
                if (addrs == null || addrs.Length == 0) return false;
                var ep = new IPEndPoint(addrs[0], 123);
                s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                var req = new byte[48];
                req[0] = 0x1B; // LI=0, VN=3, Mode=3 (client)
                s.SendTo(req, ep);
                if (!s.Poll(3000000, SelectMode.SelectRead)) return false;
                var resp = new byte[48];
                EndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                if (s.ReceiveFrom(resp, ref remote) < 48) return false;

                // transmit timestamp (detik sejak 1900) di byte 40..43, fraksi 44..47
                ulong secs = ((ulong)resp[40] << 24) | ((ulong)resp[41] << 16) | ((ulong)resp[42] << 8) | resp[43];
                ulong frac = ((ulong)resp[44] << 24) | ((ulong)resp[45] << 16) | ((ulong)resp[46] << 8) | resp[47];
                if (secs == 0) return false;
                long ms = (long)(secs * 1000 + (frac * 1000 >> 32));
                var utc = new DateTime(1900, 1, 1).AddTicks(ms * 10000);

                long before = DateTime.UtcNow.Ticks;
                SystemTime.SetTime(utc);
                long after = DateTime.UtcNow.Ticks;
                Hardware.ShiftClock(after - before); // jaga Millis tetap monoton
                Synced = true;
                Server = host;
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("SNTP " + host + " gagal: " + ex.Message);
                return false;
            }
            finally
            {
                try { s?.Close(); } catch { }
            }
        }
    }
}
