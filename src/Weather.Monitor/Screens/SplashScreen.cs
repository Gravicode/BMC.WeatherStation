using System;
using System.Drawing;
using Weather.Monitor.Core;

namespace Weather.Monitor.Screens
{
    /// <summary>Layar pembuka animasi: matahari terbit, logo, kredit studio.</summary>
    internal class SplashScreen : Screen
    {
        readonly int[] starX = new int[60], starY = new int[60], starB = new int[60];

        public SplashScreen()
        {
            for (int i = 0; i < starX.Length; i++)
            {
                starX[i] = Mathx.Rand(Gfx.W);
                starY[i] = Mathx.Rand(170);
                starB[i] = Mathx.Rand(1024);
            }
        }

        public override void Enter() => Sound.Play(523, 80, 659, 80, 784, 80, 1046, 160);

        public override void Update(int dt)
        {
            if (Age > 3200) Go();
        }

        void Go() => App.GoHome(); // menu jadi root, splash tidak masuk riwayat

        public override void TouchUp(int x, int y)
        {
            if (Age > 300) Go();
        }

        public override void Draw()
        {
            double t = Math.Min(1.0, Age / 1800.0);
            // langit dari malam ke fajar
            Color top = Mathx.Mix(Color.FromArgb(4, 6, 20), Color.FromArgb(20, 40, 110), (int)(t * 256));
            Color bottom = Mathx.Mix(Color.FromArgb(10, 10, 30), Color.FromArgb(255, 120, 60), (int)(t * 256));
            Gfx.VGradient(0, 0, Gfx.W, Gfx.H, top, bottom, 24);

            for (int i = 0; i < starX.Length; i++)
            {
                int b = 128 + (Mathx.ISin(starB[i] + (int)Age / 3) >> 3);
                int fade = (int)((1 - t) * 255);
                Color c = Mathx.Scale(Color.White, Math.Min(b, fade));
                Gfx.Fill(starX[i], starY[i], 2, 2, c);
            }

            // matahari terbit
            int sunY = 300 - (int)(Mathx.EaseOutCubic(t) * 150);
            for (int r = 70; r > 30; r -= 10)
                Gfx.FillCircle(Gfx.W / 2, sunY, r, Mathx.Mix(bottom, Color.FromArgb(255, 210, 80), (80 - r) * 4));
            Gfx.FillCircle(Gfx.W / 2, sunY, 30, Color.FromArgb(255, 240, 160));

            // gunung siluet
            Gfx.FillTriangle(-40, 272, 120, 170, 280, 272, Color.FromArgb(20, 16, 40));
            Gfx.FillTriangle(160, 272, 340, 180, 520, 272, Color.FromArgb(14, 10, 30));

            if (Age > 600)
            {
                double k = Math.Min(1.0, (Age - 600) / 600.0);
                int y = 40 - (int)((1 - Mathx.EaseOutBack(k)) * 40);
                Gfx.TextBigShadow("BMC", Gfx.W / 2 - Gfx.BigWidth("BMC", 4) / 2, y, 4, Color.White);
                Gfx.TextBigCenter("WEATHER STATION", Gfx.W / 2, y + 62, 2, Color.FromArgb(255, 230, 150));
            }
            if (Age > 1400)
            {
                Gfx.TextCenter("FEZ Portal  |  TinyCLR OS " + Config.TinyClrLibraryVersion, Gfx.W / 2, 140, Theme.Text);
            }
            if (Age > 1900)
            {
                Gfx.TextCenter("by " + Config.Studio, Gfx.W / 2, 238, Color.White);
                Gfx.TextCenter("ketuk untuk lanjut", Gfx.W / 2, 254, Mathx.Scale(Color.White, 120 + (Mathx.ISin((int)Age / 2) >> 4)));
            }
        }
    }
}
