using System;
using System.Drawing;
using Weather.Monitor.Core;

namespace Weather.Monitor.Games
{
    /// <summary>Ular Neon: geser (swipe) atau ketuk sisi layar untuk berbelok. Makin panjang makin cepat.</summary>
    internal class SnakeGame : GameScreen
    {
        const int Cell = 16, GW = 30, GH = 14;
        const int OX = (Gfx.W - GW * Cell) / 2, OY = Top + 4;
        readonly int[] sx = new int[GW * GH], sy = new int[GW * GH];
        int len, dir, nextDir;        // 0 kanan,1 bawah,2 kiri,3 atas
        int foodX, foodY;
        int bonusX = -1, bonusY, bonusTtl;
        int tickMs, acc;
        readonly Particles fx = new Particles(80);

        public SnakeGame() : base("Ular Neon", Color.FromArgb(60, 230, 160)) { }

        protected override void Reset()
        {
            len = 4;
            for (int i = 0; i < len; i++) { sx[i] = 8 - i; sy[i] = GH / 2; }
            dir = nextDir = 0;
            Score = 0;
            tickMs = 140;
            acc = 0;
            bonusX = -1;
            PlaceFood();
            fx.Clear();
        }

        bool OnSnake(int x, int y)
        {
            for (int i = 0; i < len; i++) if (sx[i] == x && sy[i] == y) return true;
            return false;
        }

        void PlaceFood()
        {
            do { foodX = Mathx.Rand(GW); foodY = Mathx.Rand(GH); } while (OnSnake(foodX, foodY));
        }

        void Turn(int d)
        {
            if ((d + 2) % 4 == dir) return; // tidak bisa putar balik
            nextDir = d;
        }

        protected override void Swiped(SwipeDir d)
        {
            switch (d)
            {
                case SwipeDir.Right: Turn(0); break;
                case SwipeDir.Down: Turn(1); break;
                case SwipeDir.Left: Turn(2); break;
                default: Turn(3); break;
            }
        }

        protected override void Up(int x, int y)
        {
            // ketuk: relatif terhadap kepala ular
            int hx = OX + sx[0] * Cell + Cell / 2, hy = OY + sy[0] * Cell + Cell / 2;
            int dx = x - hx, dy = y - hy;
            if (Math.Abs(dx) < 10 && Math.Abs(dy) < 10) return;
            if (dir == 0 || dir == 2) Turn(dy > 0 ? 1 : 3);
            else Turn(dx > 0 ? 0 : 2);
        }

        protected override void Step(int dt)
        {
            fx.Step(dt, 0);
            acc += dt;
            if (acc < tickMs) return;
            acc -= tickMs;
            dir = nextDir;
            int nx = sx[0] + (dir == 0 ? 1 : dir == 2 ? -1 : 0);
            int ny = sy[0] + (dir == 1 ? 1 : dir == 3 ? -1 : 0);
            // tembus dinding (wrap) supaya ramah anak
            if (nx < 0) nx = GW - 1; if (nx >= GW) nx = 0;
            if (ny < 0) ny = GH - 1; if (ny >= GH) ny = 0;
            for (int i = 0; i < len - 1; i++)
                if (sx[i] == nx && sy[i] == ny) { fx.Burst(OX + nx * Cell, OY + ny * Cell, 30, Accent, 3); GameOver("GAME OVER", "Panjang " + len, false); return; }

            bool grow = nx == foodX && ny == foodY;
            bool bonus = nx == bonusX && ny == bonusY;
            if (grow || bonus) { if (len < sx.Length) len++; }
            for (int i = len - 1; i > 0; i--) { sx[i] = sx[i - 1]; sy[i] = sy[i - 1]; }
            sx[0] = nx; sy[0] = ny;

            if (grow)
            {
                Score += 10;
                Sound.Score();
                fx.Burst(OX + nx * Cell + 8, OY + ny * Cell + 8, 12, Theme.Bad, 2);
                PlaceFood();
                if (tickMs > 70) tickMs -= 3;
                if (bonusX < 0 && Mathx.Rand(4) == 0)
                {
                    do { bonusX = Mathx.Rand(GW); bonusY = Mathx.Rand(GH); } while (OnSnake(bonusX, bonusY));
                    bonusTtl = 40;
                }
            }
            if (bonus) { Score += 50; Sound.Win(); fx.Burst(OX + nx * Cell + 8, OY + ny * Cell + 8, 20, Theme.Warn, 3); bonusX = -1; }
            if (bonusX >= 0 && --bonusTtl <= 0) bonusX = -1;
        }

        protected override void Render()
        {
            Gfx.Fill(0, Top, Gfx.W, AreaH, Color.FromArgb(6, 10, 16));
            Gfx.Rect(OX - 1, OY - 1, GW * Cell + 1, GH * Cell + 1, Mathx.Scale(Accent, 90));
            for (int x = 0; x < GW; x += 2)
                for (int y = 0; y < GH; y += 2)
                    Gfx.Fill(OX + x * Cell + Cell / 2, OY + y * Cell + Cell / 2, 1, 1, Color.FromArgb(30, 40, 50));

            // makanan berdenyut
            int pulse = 5 + (Mathx.ISin((int)Age * 3) * 2 >> 10);
            Gfx.FillCircle(OX + foodX * Cell + 8, OY + foodY * Cell + 8, pulse + 3, Mathx.Scale(Theme.Bad, 70));
            Gfx.FillCircle(OX + foodX * Cell + 8, OY + foodY * Cell + 8, pulse, Theme.Bad);
            if (bonusX >= 0)
            {
                Color bc = Mathx.Hsv((int)Age / 3, 200, 255);
                Gfx.FillTriangle(OX + bonusX * Cell + 8, OY + bonusY * Cell, OX + bonusX * Cell, OY + bonusY * Cell + 15, OX + bonusX * Cell + 16, OY + bonusY * Cell + 15, bc);
            }

            for (int i = len - 1; i >= 0; i--)
            {
                int x = OX + sx[i] * Cell, y = OY + sy[i] * Cell;
                Color c = Mathx.Hsv(150 + i * 4 + (int)(Age / 30), 220, 255 - Math.Min(150, i * 4));
                if (i == 0)
                {
                    Gfx.FillRound(x, y, Cell, Cell, 5, Color.White);
                    Gfx.FillRound(x + 1, y + 1, Cell - 2, Cell - 2, 5, Accent);
                    int ex = dir == 0 ? 10 : dir == 2 ? 4 : 5, ey = dir == 1 ? 10 : dir == 3 ? 4 : 5;
                    int ex2 = dir == 1 || dir == 3 ? 10 : ex, ey2 = dir == 0 || dir == 2 ? 10 : ey;
                    Gfx.Fill(x + ex, y + ey, 2, 2, Color.Black);
                    Gfx.Fill(x + ex2, y + ey2, 2, 2, Color.Black);
                }
                else Gfx.FillRound(x + 1, y + 1, Cell - 2, Cell - 2, 4, c);
            }
            fx.Draw();
            if (Age < 2500) Gfx.TextCenter("Geser layar atau ketuk sisi kepala untuk belok", Gfx.W / 2, Gfx.H - 16, Theme.Text);
        }
    }
}
