using System;
using System.Drawing;
using Weather.Monitor.Core;

namespace Weather.Monitor.Games
{
    /// <summary>Memory Match: 6x3 kartu (9 pasang simbol). Kartu membalik dengan animasi.</summary>
    internal class MemoryMatchGame : GameScreen
    {
        const int Cols = 6, Rows = 3, CW = 64, CH = 68, GX = 10, BY = Top + 12;
        static readonly int BX = (Gfx.W - (Cols * CW + (Cols - 1) * GX)) / 2;
        readonly int[] sym = new int[Cols * Rows];
        readonly bool[] matched = new bool[Cols * Rows];
        readonly double[] open = new double[Cols * Rows];   // 0 tertutup .. 1 terbuka (animasi)
        readonly bool[] wantOpen = new bool[Cols * Rows];
        int first = -1, second = -1;
        long hideAt;
        int moves, pairs;
        long startMs;
        int elapsed;
        readonly Particles fx = new Particles(80);

        static readonly Color[] SymColor =
        {
            Color.FromArgb(255, 80, 80), Color.FromArgb(255, 190, 40), Color.FromArgb(60, 220, 120),
            Color.FromArgb(60, 170, 255), Color.FromArgb(190, 100, 255), Color.FromArgb(255, 120, 200),
            Color.FromArgb(0, 220, 220), Color.FromArgb(255, 140, 40), Color.FromArgb(230, 230, 230)
        };

        public MemoryMatchGame() : base("Memory Match", Color.FromArgb(160, 110, 255)) { }

        protected override string ScoreText => "Langkah " + moves + "  Waktu " + elapsed + "s";

        protected override void Reset()
        {
            for (int i = 0; i < sym.Length; i++) { sym[i] = i / 2; matched[i] = false; open[i] = 0; wantOpen[i] = false; }
            for (int i = sym.Length - 1; i > 0; i--) { int j = Mathx.Rand(i + 1); int t = sym[i]; sym[i] = sym[j]; sym[j] = t; }
            first = second = -1;
            moves = pairs = 0;
            Score = 0;
            startMs = Hardware.Millis;
            elapsed = 0;
            fx.Clear();
        }

        int CX(int i) => BX + (i % Cols) * (CW + GX);
        int CY(int i) => BY + (i / Cols) * (CH + 8);

        protected override void Step(int dt)
        {
            elapsed = (int)((Hardware.Millis - startMs) / 1000);
            for (int i = 0; i < open.Length; i++)
            {
                double target = wantOpen[i] || matched[i] ? 1 : 0;
                double sp = dt / 180.0;
                if (open[i] < target) open[i] = Math.Min(target, open[i] + sp);
                else if (open[i] > target) open[i] = Math.Max(target, open[i] - sp);
            }
            if (second >= 0 && Hardware.Millis >= hideAt)
            {
                if (sym[first] == sym[second])
                {
                    matched[first] = matched[second] = true;
                    pairs++;
                    Sound.Score();
                    fx.Burst(CX(first) + CW / 2, CY(first) + CH / 2, 16, SymColor[sym[first]], 3);
                    fx.Burst(CX(second) + CW / 2, CY(second) + CH / 2, 16, SymColor[sym[second]], 3);
                    if (pairs == sym.Length / 2)
                    {
                        Score = Math.Max(10, 300 - moves * 8 - elapsed * 2);
                        GameOver("SELESAI!", moves + " langkah, " + elapsed + " detik", true);
                    }
                }
                else
                {
                    wantOpen[first] = wantOpen[second] = false;
                    Sound.Hit();
                }
                first = second = -1;
            }
            fx.Step(dt, 0.05);
        }

        protected override void Up(int x, int y)
        {
            if (second >= 0) return;
            for (int i = 0; i < sym.Length; i++)
            {
                if (x < CX(i) || x >= CX(i) + CW || y < CY(i) || y >= CY(i) + CH) continue;
                if (matched[i] || wantOpen[i]) return;
                wantOpen[i] = true;
                Sound.Pop();
                if (first < 0) first = i;
                else { second = i; moves++; hideAt = Hardware.Millis + 700; }
                return;
            }
        }

        protected override void Render()
        {
            Gfx.Background();
            for (int i = 0; i < sym.Length; i++)
            {
                int x = CX(i), y = CY(i);
                double k = open[i];
                int w = (int)(CW * Math.Abs(Math.Cos(k * Math.PI)));
                if (w < 2) w = 2;
                int xx = x + (CW - w) / 2;
                bool face = k > 0.5;
                if (face)
                {
                    Color bg = matched[i] ? Mathx.Scale(SymColor[sym[i]], 90) : Color.FromArgb(245, 245, 255);
                    Gfx.FillRound(xx, y, w, CH, 8, bg);
                    if (w > 30) DrawSymbol(sym[i], x + CW / 2, y + CH / 2, w * 22 / CW);
                }
                else
                {
                    Gfx.FillRound(xx, y, w, CH, 8, Mathx.Scale(Accent, 200));
                    Gfx.FillRound(xx + 4, y + 4, Math.Max(1, w - 8), CH - 8, 6, Mathx.Scale(Accent, 120));
                    if (w > 30) Gfx.TextCenter("?", x + CW / 2, y + CH / 2 - 7, Color.White);
                }
            }
            fx.Draw();
            Gfx.TextCenter("Pasangan " + pairs + " / " + (sym.Length / 2), Gfx.W / 2, Gfx.H - 18, Theme.TextDim);
        }

        static void DrawSymbol(int s, int cx, int cy, int r)
        {
            Color c = SymColor[s];
            switch (s)
            {
                case 0: Gfx.FillCircle(cx, cy, r, c); break;
                case 1: Gfx.Fill(cx - r, cy - r, r * 2, r * 2, c); break;
                case 2: Gfx.FillTriangle(cx, cy - r, cx - r, cy + r, cx + r, cy + r, c); break;
                case 3: Gfx.FillTriangle(cx, cy - r, cx - r, cy, cx + r, cy, c); Gfx.FillTriangle(cx, cy + r, cx - r, cy, cx + r, cy, c); break;
                case 4: Gfx.FillCircle(cx, cy, r, c); Gfx.FillCircle(cx, cy, r / 2, Color.White); break;
                case 5: Gfx.FillCircle(cx - r / 2, cy - r / 3, r / 2 + 1, c); Gfx.FillCircle(cx + r / 2, cy - r / 3, r / 2 + 1, c); Gfx.FillTriangle(cx - r, cy - r / 4, cx + r, cy - r / 4, cx, cy + r, c); break;
                case 6: Gfx.Fill(cx - r, cy - r / 3, r * 2, r * 2 / 3, c); Gfx.Fill(cx - r / 3, cy - r, r * 2 / 3, r * 2, c); break;
                case 7:
                    for (int k = 0; k < 5; k++)
                    {
                        int a = k * 205 - 256;
                        Gfx.FillTriangle(cx, cy, cx + (Mathx.ICos(a) * r >> 10), cy + (Mathx.ISin(a) * r >> 10),
                            cx + (Mathx.ICos(a + 102) * r / 2 >> 10), cy + (Mathx.ISin(a + 102) * r / 2 >> 10), c);
                        Gfx.FillTriangle(cx, cy, cx + (Mathx.ICos(a) * r >> 10), cy + (Mathx.ISin(a) * r >> 10),
                            cx + (Mathx.ICos(a - 102) * r / 2 >> 10), cy + (Mathx.ISin(a - 102) * r / 2 >> 10), c);
                    }
                    break;
                default:
                    Gfx.FillCircle(cx, cy, r, Color.FromArgb(80, 80, 90));
                    Gfx.FillCircle(cx - r / 3, cy - r / 3, r / 3, c);
                    break;
            }
        }
    }
}
