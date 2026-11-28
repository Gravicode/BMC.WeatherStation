using System;
using System.Drawing;
using Weather.Monitor.Core;
using Weather.Monitor.Services;

namespace Weather.Monitor.Screens
{
    /// <summary>
    /// Dashboard cuaca interaktif. Nilai dianimasikan (ease), kartu bisa diketuk untuk melihat grafik
    /// riwayat layar penuh. Bila WiFi/LoRa belum ada data, tampil banner peringatan (bukan error).
    /// </summary>
    internal class WeatherScreen : Screen
    {
        // tampilan nilai yang dianimasikan
        double temp, hum, press, windAvg, windMax, windDir, rain1, rain24;
        bool initialized;
        bool backPressed;
        int pressedCard = -1;
        int detail = -1;          // -1 = dashboard, 0..4 = grafik detail
        double detailAnim;
        readonly ButtonSet buttons = new ButtonSet();
        UiButton demoBtn;

        // posisi kartu: 0 suhu, 1 kelembapan, 2 angin, 3 tekanan, 4 hujan, 5 status
        static readonly int[] CX = { 6, 164, 322, 6, 164, 322 };
        static readonly int[] CY = { 56, 56, 56, 166, 166, 166 };
        const int CW = 152, CH1 = 104, CH2 = 100;

        static readonly string[] MetricName = { "Suhu", "Kelembapan", "Kecepatan Angin", "Tekanan Udara", "Curah Hujan (1 jam)" };
        static readonly string[] MetricUnit = { "C", "%", "m/s", "hPa", "mm" };
        static readonly Color[] MetricColor =
        {
            Color.FromArgb(255, 120, 60), Color.FromArgb(60, 170, 255), Color.FromArgb(120, 230, 200),
            Color.FromArgb(200, 140, 255), Color.FromArgb(80, 200, 255)
        };

        public WeatherScreen()
        {
            demoBtn = buttons.Add(new UiButton(Gfx.W - 70, 35, 64, 18, "DEMO", Theme.Accent2, ToggleDemo));
        }

        void ToggleDemo()
        {
            WeatherService.DemoMode = !WeatherService.DemoMode;
            if (WeatherService.DemoMode) App.Toast("Mode demo aktif: data simulasi", Theme.Accent2);
            else App.Toast("Mode demo dimatikan", Theme.TextDim);
        }

        static History HistoryOf(int m)
        {
            switch (m)
            {
                case 0: return WeatherService.TempHist;
                case 1: return WeatherService.HumHist;
                case 2: return WeatherService.WindHist;
                case 3: return WeatherService.PressHist;
                default: return WeatherService.RainHist;
            }
        }

        public override void Update(int dt)
        {
            WeatherService.UpdateDemo();
            demoBtn.Toggled = WeatherService.DemoMode;
            var r = WeatherService.Latest;
            if (r != null)
            {
                if (!initialized)
                {
                    temp = Safe(r.Temperature); hum = Safe(r.Humidity); press = Safe(r.BarPressure);
                    windAvg = Safe(r.WindSpeedAverage); windMax = Safe(r.WindSpeedMax); windDir = Safe(r.WindDirection);
                    rain1 = Safe(r.RainfallOneHour); rain24 = Safe(r.RainfallOneDay);
                    initialized = true;
                }
                temp = Mathx.Approach(temp, Safe(r.Temperature), 0.08, dt);
                hum = Mathx.Approach(hum, Safe(r.Humidity), 0.08, dt);
                press = Mathx.Approach(press, Safe(r.BarPressure), 0.08, dt);
                windAvg = Mathx.Approach(windAvg, Safe(r.WindSpeedAverage), 0.08, dt);
                windMax = Mathx.Approach(windMax, Safe(r.WindSpeedMax), 0.08, dt);
                rain1 = Mathx.Approach(rain1, Safe(r.RainfallOneHour), 0.08, dt);
                rain24 = Mathx.Approach(rain24, Safe(r.RainfallOneDay), 0.08, dt);
                // arah angin: lewat jalur terpendek
                double target = Safe(r.WindDirection);
                double diff = ((target - windDir + 540) % 360) - 180;
                windDir = (windDir + diff * Math.Min(1, 0.06 * dt / 16.0) + 360) % 360;
            }
            double goal = detail >= 0 ? 1 : 0;
            detailAnim = Mathx.Approach(detailAnim, goal, 0.2, dt);
        }

        static double Safe(double v) => double.IsNaN(v) ? 0 : v;

        static string F(double v, string fmt) => double.IsNaN(v) ? "--" : v.ToString(fmt);

        int HitCard(int x, int y)
        {
            for (int i = 0; i < 6; i++)
            {
                int h = i < 3 ? CH1 : CH2;
                if (x >= CX[i] && x < CX[i] + CW && y >= CY[i] && y < CY[i] + h) return i;
            }
            return -1;
        }

        public override void TouchDown(int x, int y)
        {
            if (detail >= 0) return;
            if (Ui.BackHit(x, y)) { backPressed = true; return; }
            if (buttons.Down(x, y)) return;
            pressedCard = HitCard(x, y);
        }

        public override void TouchMove(int x, int y) => buttons.Move(x, y);

        public override void TouchUp(int x, int y)
        {
            if (detail >= 0)
            {
                detail = -1;
                Sound.Pop();
                return;
            }
            if (backPressed) { backPressed = false; if (Ui.BackHit(x, y)) App.Back(); return; }
            if (buttons.Up(x, y)) return;
            int c = pressedCard;
            pressedCard = -1;
            if (c >= 0 && c < 5 && HitCard(x, y) == c)
            {
                detail = c;
                detailAnim = 0;
                Sound.Pop();
            }
        }

        public override void Swipe(SwipeDir dir)
        {
            if (detail < 0) return;
            if (dir == SwipeDir.Left) detail = (detail + 1) % 5;
            else if (dir == SwipeDir.Right) detail = (detail + 4) % 5;
        }

        public override void Draw()
        {
            Gfx.Background();
            Ui.Header("Weather Station", Theme.Weather, backPressed);
            DrawBanner();

            var r = WeatherService.Latest;
            bool has = r != null;
            DrawTemp(0, has);
            DrawHumidity(1, has);
            DrawWind(2, has);
            DrawPressure(3, has);
            DrawRain(4, has);
            DrawStatus(5, r);
            buttons.Draw();

            if (detail >= 0) DrawDetail();
        }

        void DrawBanner()
        {
            int y = 34;
            if (!NetworkService.IsOnline && !WeatherService.DemoMode)
                Ui.Banner(y, "WiFi: " + NetworkService.StateText(), Theme.Warn, true, Age);
            else if (!WeatherService.HasAnyData)
                Ui.Banner(y, "Menunggu data LoRa di UDP :" + Config.UdpPort + " ...", Theme.Warn, true, Age);
            else if (!WeatherService.HasFreshData)
                Ui.Banner(y, "Data kadaluarsa: " + AgeText(WeatherService.MsSinceUpdate) + " lalu", Theme.Warn, true, Age);
            else
            {
                Color c = WeatherService.DemoMode ? Theme.Accent2 : Theme.Good;
                Gfx.Fill(0, y, Gfx.W, 20, Mathx.Scale(c, 50));
                Gfx.Fill(0, y, 4, 20, c);
                Gfx.FillCircle(16, y + 10, WeatherService.MsSinceUpdate < 600 ? 6 : 4, c);
                string s = (WeatherService.DemoMode ? "DEMO  " : "Online  ") + WeatherService.PacketCount + " paket  -  update " + AgeText(WeatherService.MsSinceUpdate) + " lalu";
                Gfx.Text(s, 30, y + (20 - Gfx.FontHeight) / 2, Theme.Text);
            }
        }

        static string AgeText(long ms)
        {
            if (ms == long.MaxValue) return "-";
            long s = ms / 1000;
            if (s < 60) return s + " dtk";
            if (s < 3600) return (s / 60) + " mnt";
            return (s / 3600) + " jam";
        }

        void CardBase(int i, string title, Color accent)
        {
            int h = i < 3 ? CH1 : CH2;
            bool down = pressedCard == i;
            Gfx.Card(CX[i], CY[i], CW, h, down ? Theme.PanelHi : Theme.Panel, down ? accent : Theme.Border);
            Gfx.Fill(CX[i] + 8, CY[i] + 8, 3, 12, accent);
            Gfx.Text(title, CX[i] + 15, CY[i] + 6, Theme.TextDim);
        }

        void DrawTemp(int i, bool has)
        {
            Color c = TempColor(temp);
            CardBase(i, "SUHU", c);
            int x = CX[i], y = CY[i];
            string v = has ? temp.ToString("F1") : "--";
            int w = Gfx.TextBig(v, x + 12, y + 28, 3, Color.White);
            Gfx.Degree(x + 14 + w, y + 32, 3, Color.White);
            Gfx.Text("C", x + 23 + w, y + 30, Color.White);
            // termometer bar
            double frac = has ? (temp + 10) / 55.0 : 0;
            Ui.Bar(x + 12, y + 80, CW - 24, 8, frac, c);
            DrawSpark(WeatherService.TempHist, x + 100, y + 6, 44, 16, c);
        }

        static Color TempColor(double t)
        {
            if (t < 15) return Color.FromArgb(80, 160, 255);
            if (t < 24) return Color.FromArgb(80, 220, 160);
            if (t < 30) return Color.FromArgb(255, 190, 60);
            return Color.FromArgb(255, 90, 60);
        }

        void DrawHumidity(int i, bool has)
        {
            Color c = MetricColor[1];
            CardBase(i, "KELEMBAPAN", c);
            int cx = CX[i] + CW / 2, cy = CY[i] + 66;
            Gfx.Arc(cx, cy, 30, 135, 270, Theme.Bg, 6);
            double frac = has ? Mathx.Clamp(hum / 100.0, 0, 1) : 0;
            if (frac > 0.01) Gfx.Arc(cx, cy, 30, 135, 270 * frac, c, 6);
            string v = has ? ((int)(hum + 0.5)).ToString() : "--";
            Gfx.TextBigCenter(v, cx - 4, cy - 14, 2, Color.White);
            Gfx.Text("%", cx + Gfx.BigWidth(v, 2) / 2 - 2, cy - 2, Theme.TextDim);
            // tetes air
            int dy = Mathx.ISin((int)Age) * 2 >> 10;
            Gfx.FillCircle(CX[i] + CW - 20, CY[i] + 18 + dy, 5, c);
            Gfx.FillTriangle(CX[i] + CW - 25, CY[i] + 16 + dy, CX[i] + CW - 15, CY[i] + 16 + dy, CX[i] + CW - 20, CY[i] + 6 + dy, c);
        }

        void DrawWind(int i, bool has)
        {
            Color c = MetricColor[2];
            CardBase(i, "ANGIN", c);
            int cx = CX[i] + 44, cy = CY[i] + 62;
            Gfx.FillCircle(cx, cy, 32, Theme.Bg);
            Gfx.Circle(cx, cy, 32, Theme.Border);
            for (int k = 0; k < 16; k++)
            {
                int a = k * 64;
                int r1 = k % 4 == 0 ? 24 : 28;
                Gfx.Line(cx + (Mathx.ISin(a) * r1 >> 10), cy - (Mathx.ICos(a) * r1 >> 10),
                         cx + (Mathx.ISin(a) * 31 >> 10), cy - (Mathx.ICos(a) * 31 >> 10), Theme.TextDim);
            }
            Gfx.Text("U", cx - 3, cy - 30, Theme.Bad);
            if (has)
            {
                int a = (int)(windDir * 1024 / 360);
                int tx = cx + (Mathx.ISin(a) * 22 >> 10), ty = cy - (Mathx.ICos(a) * 22 >> 10);
                int lx = cx + (Mathx.ISin(a - 256) * 6 >> 10), ly = cy - (Mathx.ICos(a - 256) * 6 >> 10);
                int rx = cx + (Mathx.ISin(a + 256) * 6 >> 10), ry = cy - (Mathx.ICos(a + 256) * 6 >> 10);
                int bx = cx - (Mathx.ISin(a) * 14 >> 10), by = cy + (Mathx.ICos(a) * 14 >> 10);
                Gfx.FillTriangle(tx, ty, lx, ly, rx, ry, Theme.Bad);
                Gfx.FillTriangle(bx, by, lx, ly, rx, ry, Theme.Text);
            }
            Gfx.FillCircle(cx, cy, 3, Color.White);
            int x = CX[i] + 84, y = CY[i] + 28;
            Gfx.TextBig(has ? windAvg.ToString("F1") : "--", x, y, 2, Color.White);
            Gfx.Text("m/s rata2", x, y + 30, Theme.TextDim);
            Gfx.Text("max " + (has ? windMax.ToString("F1") : "--"), x, y + 46, c);
            Gfx.Text(has ? Compass(windDir) + " " + ((int)windDir) : "", x, y + 62, Theme.TextDim);
        }

        static string Compass(double deg)
        {
            string[] n = { "U", "TL", "T", "TG", "S", "BD", "B", "BL" }; // Utara, Timur Laut, ...
            int idx = (int)((deg + 22.5) / 45) & 7;
            return n[idx];
        }

        void DrawPressure(int i, bool has)
        {
            Color c = MetricColor[3];
            CardBase(i, "TEKANAN", c);
            int x = CX[i], y = CY[i];
            Gfx.TextBig(has ? press.ToString("F1") : "--", x + 12, y + 26, 2, Color.White);
            Gfx.Text("hPa", x + 12, y + 56, Theme.TextDim);
            string trend = "";
            var h = WeatherService.PressHist;
            if (h.Count >= 2)
            {
                double d = h.Get(h.Count - 1) - h.Get(0);
                trend = d > 0.5 ? "naik" : (d < -0.5 ? "turun" : "stabil");
            }
            Gfx.Text(trend, x + 60, y + 56, c);
            DrawSpark(h, x + 12, y + 74, CW - 24, 18, c);
        }

        void DrawRain(int i, bool has)
        {
            Color c = MetricColor[4];
            CardBase(i, "HUJAN", c);
            int x = CX[i], y = CY[i];
            // dua bar vertikal 1 jam / 24 jam
            double max = Math.Max(10, Math.Max(rain1, rain24));
            int bh = 54;
            int h1 = has ? (int)(bh * Mathx.Clamp(rain1 / max, 0, 1)) : 0;
            int h24 = has ? (int)(bh * Mathx.Clamp(rain24 / max, 0, 1)) : 0;
            Gfx.Fill(x + 14, y + 30, 20, bh, Theme.Bg);
            Gfx.Fill(x + 14, y + 30 + bh - h1, 20, h1, c);
            Gfx.Fill(x + 44, y + 30, 20, bh, Theme.Bg);
            Gfx.Fill(x + 44, y + 30 + bh - h24, 20, h24, Mathx.Scale(c, 170));
            Gfx.Text("1j", x + 17, y + 85, Theme.TextDim);
            Gfx.Text("24j", x + 45, y + 85, Theme.TextDim);
            Gfx.Text((has ? rain1.ToString("F1") : "--") + " mm", x + 76, y + 34, Color.White);
            Gfx.Text((has ? rain24.ToString("F1") : "--") + " mm", x + 76, y + 56, Theme.TextDim);
            // animasi tetes jika hujan
            if (has && rain1 > 0.05)
            {
                for (int k = 0; k < 4; k++)
                {
                    int dy = (int)((Age / 6 + k * 23) % 40);
                    Gfx.Line(x + 90 + k * 12, y + 4 + dy / 2, x + 88 + k * 12, y + 10 + dy / 2, c);
                }
            }
        }

        void DrawStatus(int i, WeatherReading r)
        {
            CardBase(i, "STATUS LORA", Theme.Accent);
            int x = CX[i] + 12, y = CY[i] + 26;
            int lh = Gfx.FontHeight + 3;
            Gfx.Text("RSSI " + (r != null && r.Rssi != int.MinValue ? r.Rssi + " dBm" : "--"), x, y, Theme.Text);
            Gfx.Text("SNR  " + (r != null ? F(r.Snr, "F1") + " dB" : "--"), x, y + lh, Theme.Text);
            Gfx.Text("Paket " + WeatherService.PacketCount + "  Err " + WeatherService.ErrorCount, x, y + lh * 2, Theme.TextDim);
            string eui = r != null && r.MoteEui.Length > 0 ? r.MoteEui : "-";
            if (eui.Length > 16) eui = eui.Substring(eui.Length - 16);
            Gfx.Text(eui, x, y + lh * 3, Theme.TextDim);
            // bar sinyal
            int bars = 0;
            if (r != null && r.Rssi != int.MinValue) bars = r.Rssi > -70 ? 4 : r.Rssi > -85 ? 3 : r.Rssi > -100 ? 2 : 1;
            for (int k = 0; k < 4; k++)
            {
                int bh = 4 + k * 4;
                Gfx.Fill(CX[i] + CW - 44 + k * 8, CY[i] + 22 - bh, 6, bh, k < bars ? Theme.Good : Theme.Bg);
            }
        }

        static void DrawSpark(History h, int x, int y, int w, int hgt, Color c)
        {
            if (h.Count < 2) return;
            double min, max;
            h.MinMax(out min, out max);
            if (max - min < 0.001) { max += 0.5; min -= 0.5; }
            int n = h.Count;
            int px = x, py = y + hgt - (int)((h.Get(0) - min) / (max - min) * hgt);
            for (int k = 1; k < n; k++)
            {
                int nx = x + k * (w - 1) / (n - 1);
                int ny = y + hgt - (int)((h.Get(k) - min) / (max - min) * hgt);
                Gfx.Line(px, py, nx, ny, c);
                px = nx; py = ny;
            }
            Gfx.FillCircle(px, py, 2, Color.White);
        }

        void DrawDetail()
        {
            int m = detail;
            Color c = MetricColor[m];
            double k = Mathx.EaseOutCubic(Mathx.Clamp(detailAnim, 0, 1));
            int w = (int)(460 * (0.6 + 0.4 * k)), h = (int)(220 * (0.6 + 0.4 * k));
            int x = (Gfx.W - w) / 2, y = 40 + (230 - h) / 2;
            Gfx.Card(x, y, w, h, Theme.Header, c);
            Gfx.Text(MetricName[m] + " (" + MetricUnit[m] + ")", x + 12, y + 8, Color.White);
            Gfx.TextRight("geser < >  |  ketuk untuk tutup", x + w - 10, y + 8, Theme.TextDim);
            var hist = HistoryOf(m);
            int gx = x + 46, gy = y + 32, gw = w - 60, gh = h - 62;
            Gfx.Fill(gx, gy, gw, gh, Theme.Bg);
            for (int g = 0; g <= 4; g++) Gfx.Line(gx, gy + gh * g / 4, gx + gw, gy + gh * g / 4, Theme.Panel);
            if (hist.Count < 2)
            {
                Gfx.TextCenter("Belum cukup data untuk grafik", gx + gw / 2, gy + gh / 2 - 6, Theme.TextDim);
                return;
            }
            double min, max;
            hist.MinMax(out min, out max);
            if (max - min < 0.001) { max += 0.5; min -= 0.5; }
            double pad = (max - min) * 0.1;
            min -= pad; max += pad;
            Gfx.TextRight(max.ToString("F1"), gx - 4, gy - 4, Theme.TextDim);
            Gfx.TextRight(min.ToString("F1"), gx - 4, gy + gh - 10, Theme.TextDim);
            int n = hist.Count;
            int shown = (int)(n * k);
            if (shown < 2) shown = 2;
            int px = gx, py = gy + gh - (int)((hist.Get(0) - min) / (max - min) * gh);
            double sum = 0;
            for (int i = 0; i < n; i++) sum += hist.Get(i);
            for (int i = 1; i < shown; i++)
            {
                int nx = gx + i * (gw - 1) / (n - 1);
                int ny = gy + gh - (int)((hist.Get(i) - min) / (max - min) * gh);
                // area di bawah kurva
                Gfx.Fill(px, Math.Min(py, ny) + 2, Math.Max(1, nx - px), gy + gh - Math.Min(py, ny) - 2, Mathx.Scale(c, 50));
                Gfx.Line(px, py, nx, ny, c, 2);
                px = nx; py = ny;
            }
            Gfx.FillCircle(px, py, 4, Color.White);
            Gfx.FillCircle(px, py, 2, c);
            string stats = "min " + (min + pad).ToString("F1") + "   max " + (max - pad).ToString("F1") + "   rata2 " + (sum / n).ToString("F1") + "   (" + n + " sampel)";
            Gfx.Text(stats, x + 12, y + h - 22, Theme.Text);
        }
    }
}
