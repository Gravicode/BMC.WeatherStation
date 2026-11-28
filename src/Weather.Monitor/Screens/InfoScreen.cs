using System;
using System.Drawing;
using GHIElectronics.TinyCLR.Native;
using Weather.Monitor.Core;
using Weather.Monitor.Services;

namespace Weather.Monitor.Screens
{
    /// <summary>Info lengkap board, memori (live), jaringan dan kredit.</summary>
    internal class InfoScreen : Screen
    {
        static readonly string[] Tabs = { "Board", "Memori", "Jaringan", "Tentang" };
        int tab;
        bool backPressed;
        int pressedTab = -1;
        readonly ButtonSet memButtons = new ButtonSet();
        readonly ButtonSet aboutButtons = new ButtonSet();
        UiButton soundBtn;
        bool confirmReset;
        long nextSample;
        readonly History managedHist = new History(120);
        readonly History cpuHist = new History(120);

        // cache info statis
        readonly string deviceName, manufacturer, family, firmware, uniqueId, resetSource;

        public InfoScreen()
        {
            deviceName = Try(() => DeviceInformation.DeviceName);
            manufacturer = Try(() => DeviceInformation.ManufacturerName);
            family = Try(() => DeviceInformation.DeviceFamily);
            firmware = Try(() => FormatVersion(DeviceInformation.Version));
            uniqueId = Try(() => Hex(DeviceInformation.GetUniqueId()));
            resetSource = Try(() => ResetText(Power.GetResetSource()));

            memButtons.Add(new UiButton(330, 214, 140, 30, "Jalankan GC", Theme.Info, RunGc));
            soundBtn = aboutButtons.Add(new UiButton(12, 226, 130, 30, "", Theme.Accent, ToggleSound));
            aboutButtons.Add(new UiButton(338, 226, 130, 30, "Reset Board", Theme.Bad, AskReset));
        }

        static string Try(Func<string> f)
        {
            try { var s = f(); return string.IsNullOrEmpty(s) ? "-" : s; }
            catch { return "tidak tersedia"; }
        }

        static string FormatVersion(ulong v)
        {
            return ((v >> 48) & 0xFFFF) + "." + ((v >> 32) & 0xFFFF) + "." + ((v >> 16) & 0xFFFF) + "." + (v & 0xFFFF);
        }

        static string Hex(byte[] b)
        {
            if (b == null) return "-";
            const string h = "0123456789ABCDEF";
            var sb = new System.Text.StringBuilder();
            int start = b.Length > 12 ? b.Length - 12 : 0;
            for (int i = start; i < b.Length; i++) { sb.Append(h[b[i] >> 4]); sb.Append(h[b[i] & 15]); }
            return sb.ToString();
        }

        static string ResetText(ResetSource r)
        {
            switch (r)
            {
                case ResetSource.PowerOn: return "Power on";
                case ResetSource.ResetPin: return "Tombol reset";
                case ResetSource.BrownoutReset: return "Brownout";
                case ResetSource.SystemReset: return "Software reset";
                case ResetSource.WatchdogReset: return "Watchdog";
                case ResetSource.LowPowerRtc: return "Bangun dari RTC";
                case ResetSource.LowPowerWakeupPin: return "Bangun dari pin";
                default: return "Lainnya";
            }
        }

        void RunGc()
        {
            long before = Memory.ManagedMemory.UsedBytes;
            GC.Collect();
            Gfx.ClearBigCache();
            long after = Memory.ManagedMemory.UsedBytes;
            App.Toast("GC selesai, dibebaskan " + Kb(before - after), Theme.Info);
        }

        void ToggleSound()
        {
            Sound.Enabled = !Sound.Enabled;
            if (Sound.Enabled) Sound.Score();
        }

        void AskReset()
        {
            if (!confirmReset)
            {
                confirmReset = true;
                App.Toast("Ketuk 'Reset Board' sekali lagi untuk konfirmasi", Theme.Warn, 3000);
                return;
            }
            Gfx.Clear(Color.Black);
            Gfx.TextCenter("Restarting...", Gfx.W / 2, Gfx.H / 2, Color.White);
            Gfx.Flush();
            Power.Reset();
        }

        static string Kb(long bytes)
        {
            if (bytes < 0) bytes = 0;
            if (bytes >= 1024 * 1024) return (bytes / (1024.0 * 1024.0)).ToString("F2") + " MB";
            return (bytes / 1024) + " KB";
        }

        static string Uptime()
        {
            long s = Hardware.Millis / 1000;
            long d = s / 86400; s %= 86400;
            long h = s / 3600; s %= 3600;
            long m = s / 60; s %= 60;
            return (d > 0 ? d + "h " : "") + h.ToString("D2") + ":" + m.ToString("D2") + ":" + s.ToString("D2");
        }

        public override void Update(int dt)
        {
            if (Hardware.Millis >= nextSample)
            {
                nextSample = Hardware.Millis + 500;
                try
                {
                    var mm = Memory.ManagedMemory;
                    double total = mm.UsedBytes + mm.FreeBytes;
                    managedHist.Add(total > 0 ? mm.UsedBytes * 100.0 / total : 0);
                }
                catch { }
                try { cpuHist.Add(DeviceInformation.GetCpuUsageStatistic()); } catch { }
            }
            soundBtn.Label = Sound.Enabled ? "Suara: ON" : "Suara: OFF";
            soundBtn.Toggled = Sound.Enabled;
            if (!Sound.Available) soundBtn.Label = "Buzzer N/A";
            WeatherService.UpdateDemo();
        }

        static int TabX(int i) => 8 + i * 118;

        public override void TouchDown(int x, int y)
        {
            if (Ui.BackHit(x, y)) { backPressed = true; return; }
            if (y >= 36 && y < 64)
            {
                for (int i = 0; i < Tabs.Length; i++)
                    if (x >= TabX(i) && x < TabX(i) + 112) { pressedTab = i; Sound.Click(); return; }
            }
            if (tab == 1) memButtons.Down(x, y);
            if (tab == 3) aboutButtons.Down(x, y);
        }

        public override void TouchMove(int x, int y)
        {
            memButtons.Move(x, y);
            aboutButtons.Move(x, y);
        }

        public override void TouchUp(int x, int y)
        {
            if (backPressed) { backPressed = false; if (Ui.BackHit(x, y)) App.Back(); return; }
            if (pressedTab >= 0) { tab = pressedTab; pressedTab = -1; confirmReset = false; return; }
            if (tab == 1) memButtons.Up(x, y);
            if (tab == 3) aboutButtons.Up(x, y);
        }

        public override void Swipe(SwipeDir dir)
        {
            if (dir == SwipeDir.Left && tab < Tabs.Length - 1) tab++;
            else if (dir == SwipeDir.Right && tab > 0) tab--;
        }

        public override void Draw()
        {
            Gfx.Background();
            Ui.Header("Info Board", Theme.Info, backPressed);
            for (int i = 0; i < Tabs.Length; i++)
            {
                bool sel = i == tab;
                Color c = sel ? Theme.Info : (pressedTab == i ? Theme.PanelHi : Theme.Panel);
                Gfx.FillRound(TabX(i), 38, 112, 24, 8, c);
                Gfx.TextCenter(Tabs[i], TabX(i) + 56, 38 + (24 - Gfx.FontHeight) / 2, sel ? Color.White : Theme.TextDim);
            }
            switch (tab)
            {
                case 0: DrawBoard(); break;
                case 1: DrawMemory(); break;
                case 2: DrawNetwork(); break;
                default: DrawAbout(); break;
            }
        }

        static void Row(int x, int y, string key, string value, Color vc)
        {
            Gfx.Text(key, x, y, Theme.TextDim);
            Gfx.Text(value, x + 104, y, vc);
        }

        void DrawBoard()
        {
            Gfx.Card(8, 70, 230, 196, Theme.Panel, Theme.Border);
            Gfx.Card(244, 70, 228, 196, Theme.Panel, Theme.Border);
            int lh = Gfx.FontHeight + 4;
            int y = 78;
            Gfx.Text("PERANGKAT", 18, y, Theme.Info); y += lh + 2;
            Row(18, y, "Board", Config.BoardName, Theme.Text); y += lh;
            Row(18, y, "Device", deviceName, Theme.Text); y += lh;
            Row(18, y, "Pabrikan", manufacturer, Theme.Text); y += lh;
            Row(18, y, "Family", family, Theme.Text); y += lh;
            Row(18, y, "Firmware", firmware, Theme.Text); y += lh;
            Row(18, y, "Library", Config.TinyClrLibraryVersion, Theme.Text); y += lh;
            Row(18, y, "Aplikasi", "v" + Config.AppVersion, Theme.Text); y += lh;
            Row(18, y, "Unique ID", uniqueId, Theme.TextDim); y += lh;
            Row(18, y, "Reset", resetSource, Theme.Text);

            y = 78;
            int x = 254;
            Gfx.Text("HARDWARE", x, y, Theme.Info); y += lh + 2;
            Gfx.Text("SoM SCM20260N, Cortex-M7 480MHz", x, y, Theme.Text); y += lh;
            Gfx.Text("RAM 1MB + SDRAM 32MB", x, y, Theme.Text); y += lh;
            Gfx.Text("Flash 2MB + QSPI 16MB", x, y, Theme.Text); y += lh;
            Gfx.Text("LCD 4.3\" 480x272, touch kapasitif", x, y, Theme.Text); y += lh;
            Gfx.Text("WiFi ATWINC1500, microSD, USB", x, y, Theme.Text); y += lh + 4;
            Row(x, y, "Uptime", Uptime(), Theme.Good); y += lh;
            Row(x, y, "FPS UI", App.Fps.ToString(), Theme.Text); y += lh;
            string periph = (Hardware.TouchOk ? "Touch " : "Touch(X) ") + (Sound.Available ? "Buzzer " : "Buzzer(X) ") + (Hardware.WatchdogOk ? "WDT" : "WDT(off)");
            Gfx.Text(periph, x, y, Theme.TextDim);
        }

        void DrawMemory()
        {
            long mu = 0, mf = 0, uu = 0, uf = 0;
            try { mu = Memory.ManagedMemory.UsedBytes; mf = Memory.ManagedMemory.FreeBytes; } catch { }
            try { uu = Memory.UnmanagedMemory.UsedBytes; uf = Memory.UnmanagedMemory.FreeBytes; } catch { }
            double cpu = 0;
            try { cpu = DeviceInformation.GetCpuUsageStatistic(); } catch { }

            Gfx.Card(8, 70, 464, 136, Theme.Panel, Theme.Border);
            int y = 78;
            MemRow(y, "Managed heap", mu, mf, Theme.Info); y += 40;
            MemRow(y, "Unmanaged heap", uu, uf, Theme.Accent2); y += 40;
            Gfx.Text("CPU", 18, y, Theme.TextDim);
            Gfx.Text(cpu.ToString("F1") + " %", 130, y, Theme.Text);
            Ui.Bar(200, y + 2, 262, 10, cpu / 100.0, Theme.Warn);

            // grafik live
            Gfx.Card(8, 212, 312, 56, Theme.Panel, Theme.Border);
            Gfx.Text("heap %", 14, 214, Theme.Info);
            Gfx.Text("cpu %", 70, 214, Theme.Warn);
            Plot(managedHist, 14, 228, 300, 36, Theme.Info);
            Plot(cpuHist, 14, 228, 300, 36, Theme.Warn);
            memButtons.Draw();
            Gfx.Text("Heap diperluas: " + (Try(() => Memory.IsExtendedHeap() ? "ya" : "tidak")), 330, 250, Theme.TextDim);
        }

        static void MemRow(int y, string name, long used, long free, Color c)
        {
            long total = used + free;
            Gfx.Text(name, 18, y, Theme.TextDim);
            Gfx.TextRight("pakai " + Kb(used) + " / total " + Kb(total) + "  (sisa " + Kb(free) + ")", 462, y, Theme.Text);
            Ui.Bar(18, y + 18, 444, 12, total > 0 ? used / (double)total : 0, c);
        }

        static void Plot(History h, int x, int y, int w, int hgt, Color c)
        {
            if (h.Count < 2) return;
            int n = h.Count;
            int px = x, py = y + hgt - (int)(Mathx.Clamp(h.Get(0), 0, 100) * hgt / 100);
            for (int i = 1; i < n; i++)
            {
                int nx = x + i * (w - 1) / (h.Values.Length - 1);
                int ny = y + hgt - (int)(Mathx.Clamp(h.Get(i), 0, 100) * hgt / 100);
                Gfx.Line(px, py, nx, ny, c);
                px = nx; py = ny;
            }
        }

        void DrawNetwork()
        {
            Gfx.Card(8, 70, 464, 196, Theme.Panel, Theme.Border);
            int lh = Gfx.FontHeight + 5;
            int y = 80, x = 20;
            Ui.WifiIcon(x, y + 14, NetworkService.StateColor());
            Gfx.Text("WiFi  " + NetworkService.StateText(), x + 26, y, NetworkService.StateColor()); y += lh + 4;
            Row(x, y, "SSID", Config.WifiSsid, Theme.Text); y += lh;
            Row(x, y, "IP", NetworkService.Ip, Theme.Text); y += lh;
            Row(x, y, "Subnet", NetworkService.Subnet, Theme.Text); y += lh;
            Row(x, y, "Gateway", NetworkService.Gateway, Theme.Text); y += lh;
            Row(x, y, "DNS", NetworkService.Dns, Theme.Text); y += lh;
            Row(x, y, "MAC", NetworkService.Mac, Theme.Text); y += lh;
            Row(x, y, "Link", NetworkService.LinkUp ? "UP" : "DOWN", NetworkService.LinkUp ? Theme.Good : Theme.Warn);

            y = 104; x = 260;
            Gfx.Text("LoRa / UDP", x, y - 20, Theme.Info);
            Row(x, y, "Port", Config.UdpPort.ToString(), Theme.Text); y += lh;
            Row(x, y, "Listener", WeatherService.Listening ? "aktif" : "tidak aktif", WeatherService.Listening ? Theme.Good : Theme.Warn); y += lh;
            Row(x, y, "Paket", WeatherService.PacketCount.ToString(), Theme.Text); y += lh;
            Row(x, y, "Error", WeatherService.ErrorCount.ToString(), WeatherService.ErrorCount > 0 ? Theme.Warn : Theme.Text); y += lh;
            Row(x, y, "Jam (SNTP)", TimeService.Synced ? TimeService.ClockText + " " + TimeService.Server : "belum sinkron", TimeService.Synced ? Theme.Good : Theme.Warn); y += lh;
            Gfx.Text(WeatherService.Status, x, y, Theme.TextDim); y += lh;
            string err = WeatherService.LastError.Length > 0 ? WeatherService.LastError : NetworkService.LastError;
            if (err.Length > 30) err = err.Substring(0, 30);
            Gfx.Text(err, x, y, Theme.Bad);
        }

        void DrawAbout()
        {
            Gfx.Card(8, 70, 464, 150, Theme.Panel, Theme.Border);
            // logo berputar sederhana
            int cx = 70, cy = 140;
            for (int k = 0; k < 6; k++)
            {
                int a = (int)(Age / 4) + k * 170;
                Gfx.FillCircle(cx + (Mathx.ICos(a) * 32 >> 10), cy + (Mathx.ISin(a) * 32 >> 10), 7, Mathx.Hsv(k * 60 + (int)(Age / 15), 200, 255));
            }
            Gfx.FillCircle(cx, cy, 18, Color.White);
            Gfx.TextBigCenter("G", cx, cy - 14, 2, Theme.Games);

            int x = 130, y = 80;
            Gfx.TextBig(Config.AppName, x, y, 2, Color.White); y += 34;
            Gfx.Text("Versi " + Config.AppVersion + " untuk " + Config.BoardName + " / TinyCLR OS 3", x, y, Theme.TextDim); y += 24;
            Gfx.Text("Dibuat oleh", x, y, Theme.TextDim);
            Gfx.Text(Config.Studio, x + 90, y, Theme.Warn); y += 20;
            Gfx.Text("Dipimpin oleh", x, y, Theme.TextDim);
            Gfx.Text(Config.Lead, x + 90, y, Theme.Warn); y += 24;
            Gfx.Text("Weather Station  -  Games  -  Animation Gallery", x, y, Theme.Text);
            aboutButtons.Draw();
            Gfx.TextCenter("Terima kasih telah menggunakan!", 240, 234, Mathx.Hsv((int)(Age / 10), 120, 255));
        }
    }
}
