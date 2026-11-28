using System;
using System.Drawing;
using Weather.Monitor.Core;

namespace Weather.Monitor.Games
{
    /// <summary>Sky Hopper: ketuk untuk menaikkan drone, lewati celah menara kristal. Latar parallax.</summary>
    internal class SkyHopperGame : GameScreen
    {
        const int N = 4, GateW = 34;
        readonly double[] gx = new double[N];
        readonly int[] gapY = new int[N], gapH = new int[N];
        readonly bool[] passed = new bool[N];
        readonly int[] starX = new int[40], starY = new int[40];
        double y, vy;
        double scroll;
        bool started;
        readonly Particles fx = new Particles(100);
        const int PX = 110;

        public SkyHopperGame() : base("Sky Hopper", Color.FromArgb(70, 170, 255))
        {
            for (int i = 0; i < starX.Length; i++) { starX[i] = Mathx.Rand(Gfx.W); starY[i] = Top + Mathx.Rand(AreaH - 60); }
        }

        protected override void Reset()
        {
            y = Top + AreaH / 2; vy = 0;
            Score = 0; started = false; scroll = 0;
            for (int i = 0; i < N; i++) { gx[i] = Gfx.W + 60 + i * 150; NewGate(i); }
            fx.Clear();
        }

        void NewGate(int i)
        {
            gapH[i] = Math.Max(78, 112 - Score * 2);
            gapY[i] = Top + 20 + Mathx.Rand(AreaH - 40 - gapH[i]);
            passed[i] = false;
        }

        void Flap()
        {
            started = true;
            vy = -5.2;
            Sound.Tone(1200, 15);
            fx.Burst(PX - 12, (int)y + 4, 4, Theme.Accent, 1.5);
        }

        protected override void Down(int x, int y) => Flap();

        protected override void Step(int dt)
        {
            double k = dt / 16.0;
            fx.Step(dt, 0.08);
            if (!started) { y = Top + AreaH / 2 + Math.Sin(Age / 300.0) * 8; return; }
            vy += 0.32 * k;
            if (vy > 7) vy = 7;
            y += vy * k;
            double speed = (2.4 + Math.Min(2.0, Score * 0.06)) * k;
            scroll += speed;
            for (int i = 0; i < N; i++)
            {
                gx[i] -= speed;
                if (gx[i] < -GateW)
                {
                    double far = gx[0];
                    for (int j = 0; j < N; j++) if (gx[j] > far) far = gx[j];
                    gx[i] = far + 150;
                    NewGate(i);
                }
                if (!passed[i] && gx[i] + GateW < PX)
                {
                    passed[i] = true;
                    Score++;
                    Sound.Score();
                }
                // tabrakan (kotak drone 24x12)
                if (PX + 10 > gx[i] && PX - 12 < gx[i] + GateW && (y - 6 < gapY[i] || y + 6 > gapY[i] + gapH[i]))
                {
                    Crash();
                    return;
                }
            }
            if (y > Gfx.H - 8 || y < Top + 4) Crash();
        }

        void Crash()
        {
            fx.Burst(PX, (int)y, 40, Theme.Warn, 4);
            GameOver("BRAKK!", "Melewati " + Score + " menara", false);
        }

        protected override void Render()
        {
            Gfx.VGradient(0, Top, Gfx.W, AreaH, Color.FromArgb(10, 16, 50), Color.FromArgb(60, 30, 90), 12);
            for (int i = 0; i < starX.Length; i++)
            {
                int x = (int)(starX[i] - scroll * 0.2) % Gfx.W; if (x < 0) x += Gfx.W;
                Gfx.Fill(x, starY[i], 1 + i % 2, 1 + i % 2, Color.FromArgb(160, 170, 220));
            }
            // pegunungan parallax
            for (int k = 0; k < 6; k++)
            {
                int bx = (int)(k * 110 - (scroll * 0.5) % 110) - 60;
                Gfx.FillTriangle(bx, Gfx.H, bx + 70, Gfx.H - 70 - (k % 3) * 15, bx + 140, Gfx.H, Color.FromArgb(30, 20, 60));
            }
            for (int i = 0; i < N; i++)
            {
                int x = (int)gx[i];
                if (x > Gfx.W || x < -GateW) continue;
                DrawTower(x, Top, gapY[i] - Top, true);
                DrawTower(x, gapY[i] + gapH[i], Gfx.H - gapY[i] - gapH[i], false);
            }
            fx.Draw();
            // drone
            int yy = (int)y;
            double tilt = Mathx.Clamp(vy * 2, -8, 10);
            Gfx.FillEllipse(PX - 14, yy - 7 + (int)(tilt / 3), 28, 14, Accent);
            Gfx.FillEllipse(PX - 6, yy - 5, 14, 8, Color.FromArgb(200, 240, 255));
            int prop = (int)(Age / 30) % 2 == 0 ? 14 : 6;
            Gfx.Fill(PX - prop, yy - 10, prop * 2, 2, Color.White);
            Gfx.Fill(PX - 1, yy - 10, 2, 4, Color.White);
            Gfx.FillCircle(PX + 13, yy + 1, 2, Theme.Bad);
            Gfx.TextBigCenter(Score.ToString(), Gfx.W / 2, Top + 8, 3, Mathx.Scale(Color.White, 200));
            if (!started) Gfx.TextCenter("Ketuk layar untuk terbang!", Gfx.W / 2, Top + AreaH - 30, Color.White);
        }

        void DrawTower(int x, int y, int h, bool top)
        {
            if (h <= 0) return;
            Color c = Theme.Accent2;
            Gfx.Fill(x, y, GateW, h, Mathx.Scale(c, 110));
            Gfx.Fill(x + 4, y, 6, h, Mathx.Mix(c, Color.White, 90));
            Gfx.Fill(x + GateW - 6, y, 4, h, Mathx.Scale(c, 70));
            int capY = top ? y + h - 10 : y;
            Gfx.Fill(x - 4, capY, GateW + 8, 10, c);
            Gfx.Fill(x - 4, capY, GateW + 8, 3, Mathx.Mix(c, Color.White, 140));
        }
    }
}
