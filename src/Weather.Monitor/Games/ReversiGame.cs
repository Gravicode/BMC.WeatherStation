using System;
using System.Drawing;
using Weather.Monitor.Core;

namespace Weather.Monitor.Games
{
    /// <summary>Reversi 8x8 vs CPU (bobot posisi + mobilitas). Animasi keping membalik.</summary>
    internal class ReversiGame : GameScreen
    {
        const int N = 8, Cell = 29, BX = 14, BY = Top + 4;
        readonly int[] b = new int[N * N];      // 0 kosong, 1 hitam (pemain), 2 putih (CPU)
        readonly long[] flipAt = new long[N * N];
        int turn = 1;
        long cpuAt;
        int lastMove = -1;
        string info = "";

        static readonly int[] Weights =
        {
            100, -20, 10,  5,  5, 10, -20, 100,
            -20, -50, -2, -2, -2, -2, -50, -20,
             10,  -2,  1,  1,  1,  1,  -2,  10,
              5,  -2,  1,  0,  0,  1,  -2,   5,
              5,  -2,  1,  0,  0,  1,  -2,   5,
             10,  -2,  1,  1,  1,  1,  -2,  10,
            -20, -50, -2, -2, -2, -2, -50, -20,
            100, -20, 10,  5,  5, 10, -20, 100
        };
        static readonly int[] DX = { -1, 0, 1, -1, 1, -1, 0, 1 };
        static readonly int[] DY = { -1, -1, -1, 0, 0, 1, 1, 1 };

        public ReversiGame() : base("Reversi", Color.FromArgb(40, 200, 110)) { }

        protected override string ScoreText => "Hitam " + Count(1) + "  Putih " + Count(2);

        protected override void Reset()
        {
            for (int i = 0; i < b.Length; i++) { b[i] = 0; flipAt[i] = 0; }
            b[3 * N + 3] = 2; b[4 * N + 4] = 2; b[3 * N + 4] = 1; b[4 * N + 3] = 1;
            turn = 1;
            lastMove = -1;
            info = "Giliran Anda (hitam)";
        }

        int Count(int p)
        {
            int c = 0;
            for (int i = 0; i < b.Length; i++) if (b[i] == p) c++;
            return c;
        }

        int Flips(int[] board, int pos, int p, bool apply)
        {
            if (board[pos] != 0) return 0;
            int x0 = pos % N, y0 = pos / N, total = 0, o = 3 - p;
            for (int d = 0; d < 8; d++)
            {
                int x = x0 + DX[d], y = y0 + DY[d], n = 0;
                while (x >= 0 && x < N && y >= 0 && y < N && board[y * N + x] == o) { x += DX[d]; y += DY[d]; n++; }
                if (n == 0 || x < 0 || x >= N || y < 0 || y >= N || board[y * N + x] != p) continue;
                total += n;
                if (apply)
                {
                    int fx = x0 + DX[d], fy = y0 + DY[d];
                    for (int k = 0; k < n; k++)
                    {
                        board[fy * N + fx] = p;
                        if (board == b) flipAt[fy * N + fx] = Hardware.Millis + k * 60;
                        fx += DX[d]; fy += DY[d];
                    }
                }
            }
            if (apply && total > 0) board[pos] = p;
            return total;
        }

        bool HasMove(int p)
        {
            for (int i = 0; i < b.Length; i++) if (Flips(b, i, p, false) > 0) return true;
            return false;
        }

        void Play(int pos, int p)
        {
            Flips(b, pos, p, true);
            flipAt[pos] = Hardware.Millis;
            lastMove = pos;
            Sound.Tone(p == 1 ? 700 : 520, 30);
            Score = Count(1);
            NextTurn(3 - p);
        }

        void NextTurn(int p)
        {
            if (HasMove(p))
            {
                turn = p;
                info = p == 1 ? "Giliran Anda (hitam)" : "CPU berpikir...";
                cpuAt = Hardware.Millis + 600;
                return;
            }
            if (HasMove(3 - p))
            {
                turn = 3 - p;
                info = (p == 1 ? "Anda" : "CPU") + " tidak bisa jalan, lewat";
                cpuAt = Hardware.Millis + 900;
                return;
            }
            int me = Count(1), cpu = Count(2);
            Score = me;
            if (me > cpu) GameOver("MENANG!", me + " vs " + cpu, true);
            else if (me < cpu) GameOver("KALAH", me + " vs " + cpu, false);
            else GameOver("SERI", me + " vs " + cpu, false);
        }

        protected override void Step(int dt)
        {
            if (turn == 2 && Hardware.Millis >= cpuAt)
            {
                int best = -1, bestScore = int.MinValue;
                var tmp = new int[b.Length];
                for (int i = 0; i < b.Length; i++)
                {
                    if (Flips(b, i, 2, false) == 0) continue;
                    Array.Copy(b, tmp, b.Length);
                    Flips(tmp, i, 2, true);
                    int s = Weights[i] * 3;
                    // mobilitas lawan setelah langkah
                    int opp = 0;
                    for (int k = 0; k < tmp.Length; k++) if (Flips(tmp, k, 1, false) > 0) opp++;
                    s -= opp * 4;
                    for (int k = 0; k < tmp.Length; k++) if (tmp[k] == 2) s += 1;
                    s += Mathx.Rand(4);
                    if (s > bestScore) { bestScore = s; best = i; }
                }
                if (best >= 0) Play(best, 2);
                else NextTurn(1);
            }
        }

        protected override void Up(int x, int y)
        {
            if (turn != 1) return;
            int cx = (x - BX) / Cell, cy = (y - BY) / Cell;
            if (x < BX || y < BY || cx >= N || cy >= N) return;
            int pos = cy * N + cx;
            if (Flips(b, pos, 1, false) > 0) Play(pos, 1);
            else Sound.Hit();
        }

        protected override void Render()
        {
            Gfx.Background();
            int size = N * Cell;
            Gfx.FillRound(BX - 6, BY - 2, size + 12, size + 8, 8, Color.FromArgb(70, 40, 20));
            Gfx.Fill(BX, BY, size, size, Color.FromArgb(20, 120, 60));
            for (int k = 0; k <= N; k++)
            {
                Gfx.Line(BX + k * Cell, BY, BX + k * Cell, BY + size, Color.FromArgb(10, 70, 35));
                Gfx.Line(BX, BY + k * Cell, BX + size, BY + k * Cell, Color.FromArgb(10, 70, 35));
            }
            long now = Hardware.Millis;
            for (int i = 0; i < b.Length; i++)
            {
                int cx = BX + (i % N) * Cell + Cell / 2, cy = BY + (i / N) * Cell + Cell / 2;
                if (b[i] == 0)
                {
                    if (turn == 1 && Flips(b, i, 1, false) > 0)
                        Gfx.FillCircle(cx, cy, 3 + (Mathx.ISin((int)Age * 2) * 1 >> 10), Color.FromArgb(120, 220, 150));
                    continue;
                }
                // animasi membalik: lebar elips mengecil lalu membesar
                double k = Mathx.Clamp((now - flipAt[i]) / 240.0, 0, 1);
                int r = 12;
                int w = (int)(r * Math.Abs(Math.Cos(k * Math.PI)));
                bool showNew = k >= 0.5;
                int col = showNew ? b[i] : 3 - b[i];
                if (k >= 1) { w = r; col = b[i]; }
                Gfx.FillEllipse(cx - w + 1, cy - r + 2, w * 2 + 1, r * 2, Color.FromArgb(0, 0, 0));
                Gfx.FillEllipse(cx - w, cy - r, w * 2 + 1, r * 2, col == 1 ? Color.FromArgb(30, 30, 36) : Color.FromArgb(240, 240, 240));
                if (w > 4) Gfx.FillCircle(cx - 3, cy - 4, 2, col == 1 ? Color.FromArgb(90, 90, 100) : Color.White);
            }
            if (lastMove >= 0)
                Gfx.Rect(BX + (lastMove % N) * Cell + 1, BY + (lastMove / N) * Cell + 1, Cell - 2, Cell - 2, Theme.Warn);

            int px = BX + size + 20;
            Gfx.Card(px, BY, Gfx.W - px - 10, size, Theme.Panel, Theme.Border);
            Gfx.FillCircle(px + 22, BY + 26, 12, Color.FromArgb(30, 30, 36));
            Gfx.TextBig(Count(1).ToString(), px + 42, BY + 12, 2, Color.White);
            Gfx.FillCircle(px + 122, BY + 26, 12, Color.FromArgb(240, 240, 240));
            Gfx.TextBig(Count(2).ToString(), px + 142, BY + 12, 2, Color.White);
            Gfx.Text("Anda", px + 12, BY + 46, Theme.TextDim);
            Gfx.Text("CPU", px + 112, BY + 46, Theme.TextDim);
            Gfx.Text(info, px + 12, BY + 80, turn == 1 ? Theme.Good : Theme.Warn);
            Gfx.Text("Apit keping lawan untuk", px + 12, BY + 130, Theme.TextDim);
            Gfx.Text("membaliknya. Titik hijau =", px + 12, BY + 146, Theme.TextDim);
            Gfx.Text("langkah yang valid.", px + 12, BY + 162, Theme.TextDim);
            Gfx.Text("Sudut sangat berharga!", px + 12, BY + 190, Accent);
        }
    }
}
