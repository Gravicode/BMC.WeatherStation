using System;
using System.Drawing;
using Weather.Monitor.Core;
using Weather.Monitor.Services;

namespace Weather.Monitor.Screens
{
    /// <summary>Menu utama: 4 tile besar dengan ikon animasi dan latar partikel.</summary>
    internal class MainMenuScreen : Screen
    {
        const int TileW = 108, TileH = 150, TileY = 74, Gap = 10;
        static readonly string[] Titles = { "Weather", "Games", "Animasi", "Info" };
        static readonly string[] Subs = { "Station", "Collection", "Gallery", "Board" };
        static readonly Color[] Colors = { Theme.Weather, Theme.Games, Theme.Gallery, Theme.Info };

        readonly double[] px = new double[28], py = new double[28], pv = new double[28];
        readonly int[] pr = new int[28];
        int pressed = -1;
        int lastTap = -1;

        public MainMenuScreen()
        {
            for (int i = 0; i < px.Length; i++) SpawnParticle(i, true);
        }

        void SpawnParticle(int i, bool anywhere)
        {
            px[i] = Mathx.Rand(Gfx.W);
            py[i] = anywhere ? Mathx.Rand(Gfx.H) : Gfx.H + 10;
            pv[i] = Mathx.RandD(0.15, 0.6);
            pr[i] = Mathx.Rand(1, 4);
        }

        static int TileX(int i) => (Gfx.W - (4 * TileW + 3 * Gap)) / 2 + i * (TileW + Gap);

        int HitTile(int x, int y)
        {
            for (int i = 0; i < 4; i++)
                if (x >= TileX(i) && x < TileX(i) + TileW && y >= TileY && y < TileY + TileH) return i;
            return -1;
        }

        public override void Update(int dt)
        {
            for (int i = 0; i < px.Length; i++)
            {
                py[i] -= pv[i] * dt / 16.0;
                px[i] += Math.Sin((py[i] + i * 40) / 40.0) * 0.3;
                if (py[i] < -10) SpawnParticle(i, false);
            }
            WeatherService.UpdateDemo();
        }

        public override void TouchDown(int x, int y)
        {
            pressed = HitTile(x, y);
            if (pressed >= 0) Sound.Click();
        }

        public override void TouchMove(int x, int y)
        {
            if (pressed >= 0 && HitTile(x, y) != pressed) pressed = -1;
        }

        public override void TouchUp(int x, int y)
        {
            int t = pressed;
            pressed = -1;
            if (t < 0 || HitTile(x, y) != t) return;
            lastTap = t;
            switch (t)
            {
                case 0: App.Push(new WeatherScreen()); break;
                case 1: App.Push(new GamesMenuScreen()); break;
                case 2: App.Push(new GalleryScreen()); break;
                case 3: App.Push(new InfoScreen()); break;
            }
        }

        public override void Draw()
        {
            Gfx.Background();
            for (int i = 0; i < px.Length; i++)
                Gfx.FillCircle((int)px[i], (int)py[i], pr[i], Mathx.Scale(Theme.Accent, 60 + pr[i] * 30));

            // judul
            Gfx.TextBigShadow("BMC WEATHER STATION", 16, 10, 2, Color.White);
            Gfx.Text("FEZ Portal  -  pilih menu", 18, 44, Theme.TextDim);
            Ui.StatusIcons(Gfx.W - 12, 14);

            for (int i = 0; i < 4; i++)
            {
                // animasi masuk bertahap
                double k = Mathx.Clamp((Age - i * 90) / 450.0, 0, 1);
                if (k <= 0) continue;
                int dy = (int)((1 - Mathx.EaseOutBack(k)) * 120);
                DrawTile(i, TileX(i), TileY + dy, pressed == i);
            }

            // footer
            Gfx.Fill(0, Gfx.H - 26, Gfx.W, 26, Mathx.Scale(Theme.Header, 220));
            string net = NetworkService.IsOnline ? "WiFi " + NetworkService.Ip : "WiFi: " + NetworkService.StateText();
            Gfx.FillCircle(14, Gfx.H - 13, 4, NetworkService.StateColor());
            Gfx.Text(net, 24, Gfx.H - 13 - Gfx.FontHeight / 2, Theme.TextDim);
            Gfx.TextRight("(c) " + Config.Studio, Gfx.W - 10, Gfx.H - 13 - Gfx.FontHeight / 2, Theme.TextDim);
        }

        void DrawTile(int i, int x, int y, bool down)
        {
            Color c = Colors[i];
            int o = down ? 3 : 0;
            int lift = down ? 0 : (int)(Mathx.ISin((int)Age / 2 + i * 200) * 3 >> 10);
            y += o - lift;
            x += o;
            int w = TileW - o * 2, h = TileH - o * 2;
            Gfx.FillRound(x + 3, y + 5, w, h, 14, Color.FromArgb(0, 0, 0));
            Gfx.FillRound(x, y, w, h, 14, Mathx.Mix(c, Color.White, 90));
            Gfx.FillRound(x + 2, y + 2, w - 4, h - 4, 12, Mathx.Scale(c, down ? 255 : 200));
            Gfx.FillRound(x + 2, y + 2, w - 4, h / 2, 12, Mathx.Mix(Mathx.Scale(c, 200), Color.White, 40));
            Gfx.Fill(x + 2, y + h / 2 - 10, w - 4, 12, Mathx.Scale(c, down ? 255 : 200));

            int cx = x + w / 2, cy = y + 56;
            Gfx.FillCircle(cx, cy, 36, Mathx.Scale(c, 110));
            switch (i)
            {
                case 0: Icons.Weather(cx, cy, Age); break;
                case 1: Icons.Gamepad(cx, cy, Age); break;
                case 2: Icons.Spectrum(cx, cy, Age); break;
                case 3: Icons.Info(cx, cy, Age); break;
            }
            Gfx.TextCenter(Titles[i], cx, y + h - 46, Color.White);
            Gfx.TextCenter(Subs[i], cx, y + h - 28, Mathx.Mix(c, Color.White, 180));
        }
    }

    /// <summary>Ikon yang digambar dengan primitif (tanpa aset bitmap).</summary>
    internal static class Icons
    {
        public static void Weather(int cx, int cy, long t)
        {
            int sx = cx - 8, sy = cy - 8;
            int a = (int)(t / 6);
            for (int k = 0; k < 8; k++)
            {
                int ang = a + k * 128;
                int x1 = sx + (Mathx.ICos(ang) * 16 >> 10), y1 = sy + (Mathx.ISin(ang) * 16 >> 10);
                int x2 = sx + (Mathx.ICos(ang) * 23 >> 10), y2 = sy + (Mathx.ISin(ang) * 23 >> 10);
                Gfx.Line(x1, y1, x2, y2, Color.FromArgb(255, 220, 60), 2);
            }
            Gfx.FillCircle(sx, sy, 12, Color.FromArgb(255, 210, 40));
            int dx = Mathx.ISin((int)(t / 4)) * 3 >> 10;
            Color cl = Color.FromArgb(240, 245, 255);
            Gfx.FillCircle(cx + 2 + dx, cy + 8, 11, cl);
            Gfx.FillCircle(cx + 14 + dx, cy + 12, 8, cl);
            Gfx.FillCircle(cx - 8 + dx, cy + 13, 7, cl);
            Gfx.Fill(cx - 8 + dx, cy + 13, 22, 8, cl);
        }

        public static void Gamepad(int cx, int cy, long t)
        {
            Color body = Color.FromArgb(230, 230, 245);
            Gfx.FillRound(cx - 26, cy - 12, 52, 26, 12, body);
            Gfx.FillCircle(cx - 18, cy + 10, 9, body);
            Gfx.FillCircle(cx + 18, cy + 10, 9, body);
            Color d = Color.FromArgb(60, 60, 80);
            Gfx.Fill(cx - 22, cy - 2, 14, 4, d);
            Gfx.Fill(cx - 17, cy - 7, 4, 14, d);
            bool blink = (t / 400) % 2 == 0;
            Gfx.FillCircle(cx + 13, cy - 3, 3, blink ? Theme.Bad : Mathx.Scale(Theme.Bad, 140));
            Gfx.FillCircle(cx + 20, cy + 3, 3, !blink ? Theme.Good : Mathx.Scale(Theme.Good, 140));
        }

        public static void Spectrum(int cx, int cy, long t)
        {
            for (int k = 0; k < 7; k++)
            {
                int h = 8 + Math.Abs(Mathx.ISin((int)(t / 3) + k * 150) * 22 >> 10);
                int x = cx - 24 + k * 7;
                Gfx.Fill(x, cy + 16 - h, 5, h, Mathx.Hsv(k * 30 + (int)(t / 20), 220, 255));
            }
        }

        public static void Info(int cx, int cy, long t)
        {
            int r = 22 + (Mathx.ISin((int)(t / 3)) * 2 >> 10);
            Gfx.FillCircle(cx, cy, r, Color.White);
            Gfx.FillCircle(cx, cy - 10, 4, Theme.Info);
            Gfx.Fill(cx - 3, cy - 3, 7, 17, Theme.Info);
        }
    }
}
