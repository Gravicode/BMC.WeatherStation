using System;
using System.Drawing;
using Weather.Monitor.Core;

namespace Weather.Monitor.Games
{
    /// <summary>Empat Sejajar (7x6). Keping jatuh dengan gravitasi + pantulan. CPU heuristik 2-ply.</summary>
    internal class FourInRowGame : GameScreen
    {
        const int Cols = 7, Rows = 6, Cell = 32;
        const int BX = 16, BY = Top + 34;
        readonly int[] grid = new int[Cols * Rows];  // 0 kosong, 1 merah (pemain), 2 kuning (CPU)
        int turn = 1;
        int hoverCol = 3;
        // animasi jatuh
        bool dropping;
        int dropCol, dropRow, dropPlayer;
        double dropY, dropV;
        long cpuAt;
        int[] winCells;
        int wins, losses;

        static readonly Color Red = Color.FromArgb(255, 70, 90);
        static readonly Color Yellow = Color.FromArgb(255, 210, 40);

        public FourInRowGame() : base("Empat Sejajar", Color.FromArgb(255, 200, 40)) { }

        protected override string ScoreText => "Menang " + wins + "  Kalah " + losses;

        protected override void Reset()
        {
            for (int i = 0; i < grid.Length; i++) grid[i] = 0;
            turn = 1;
            dropping = false;
            winCells = null;
            Score = wins;
        }

        int Get(int c, int r) => grid[r * Cols + c];

        int FreeRow(int c)
        {
            for (int r = Rows - 1; r >= 0; r--) if (grid[r * Cols + c] == 0) return r;
            return -1;
        }

        void StartDrop(int c, int player)
        {
            int r = FreeRow(c);
            if (r < 0) return;
            dropping = true;
            dropCol = c; dropRow = r; dropPlayer = player;
            dropY = -Cell; dropV = 0;
        }

        protected override void Step(int dt)
        {
            if (dropping)
            {
                double target = dropRow * Cell;
                dropV += 0.9 * dt / 16.0;
                dropY += dropV * dt / 16.0;
                if (dropY >= target)
                {
                    dropY = target;
                    if (dropV > 4) { dropV = -dropV * 0.3; Sound.Hit(); }
                    else Land();
                }
                return;
            }
            if (turn == 2 && winCells == null && Hardware.Millis >= cpuAt) StartDrop(CpuMove(), 2);
        }

        void Land()
        {
            dropping = false;
            grid[dropRow * Cols + dropCol] = dropPlayer;
            if (CheckWin(dropCol, dropRow, dropPlayer, out winCells))
            {
                if (dropPlayer == 1) { wins++; Score = wins; GameOver("MENANG!", "Empat sejajar!", true); }
                else { losses++; GameOver("CPU MENANG", "Coba lagi!", false); }
                return;
            }
            winCells = null;
            bool full = true;
            for (int c = 0; c < Cols; c++) if (FreeRow(c) >= 0) full = false;
            if (full) { GameOver("SERI", "Papan penuh", false); return; }
            turn = 3 - turn;
            cpuAt = Hardware.Millis + 350;
        }

        bool CheckWin(int c, int r, int p, out int[] cells)
        {
            int[] dc = { 1, 0, 1, 1 }, dr = { 0, 1, 1, -1 };
            cells = null;
            for (int d = 0; d < 4; d++)
            {
                int count = 1;
                int sc = c, sr = r;
                while (In(sc - dc[d], sr - dr[d]) && Get(sc - dc[d], sr - dr[d]) == p) { sc -= dc[d]; sr -= dr[d]; }
                int ec = c, er = r;
                while (In(ec + dc[d], er + dr[d]) && Get(ec + dc[d], er + dr[d]) == p) { ec += dc[d]; er += dr[d]; count++; }
                count = 1;
                int x = sc, y = sr;
                while (x != ec || y != er) { x += dc[d]; y += dr[d]; count++; }
                if (count >= 4)
                {
                    cells = new int[count * 2];
                    x = sc; y = sr;
                    for (int k = 0; k < count; k++) { cells[k * 2] = x; cells[k * 2 + 1] = y; x += dc[d]; y += dr[d]; }
                    return true;
                }
            }
            return false;
        }

        static bool In(int c, int r) => c >= 0 && c < Cols && r >= 0 && r < Rows;

        bool WouldWin(int c, int p)
        {
            int r = FreeRow(c);
            if (r < 0) return false;
            grid[r * Cols + c] = p;
            bool w = CheckWin(c, r, p, out _);
            grid[r * Cols + c] = 0;
            return w;
        }

        int CpuMove()
        {
            // 1. menang langsung, 2. blokir, 3. hindari memberi kemenangan, 4. heuristik tengah
            for (int c = 0; c < Cols; c++) if (WouldWin(c, 2)) return c;
            for (int c = 0; c < Cols; c++) if (WouldWin(c, 1)) return c;
            int best = -1, bestScore = int.MinValue;
            int[] order = { 3, 2, 4, 1, 5, 0, 6 };
            for (int k = 0; k < Cols; k++)
            {
                int c = order[k];
                int r = FreeRow(c);
                if (r < 0) continue;
                grid[r * Cols + c] = 2;
                int s = Evaluate() - Math.Abs(3 - c) * 2 + Mathx.Rand(3);
                // jangan beri lawan peluang menang di atasnya
                if (r > 0)
                {
                    grid[(r - 1) * Cols + c] = 1;
                    if (CheckWin(c, r - 1, 1, out _)) s -= 500;
                    grid[(r - 1) * Cols + c] = 0;
                }
                grid[r * Cols + c] = 0;
                if (s > bestScore) { bestScore = s; best = c; }
            }
            return best < 0 ? 3 : best;
        }

        int Evaluate()
        {
            int score = 0;
            int[] dc = { 1, 0, 1, 1 }, dr = { 0, 1, 1, -1 };
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                    for (int d = 0; d < 4; d++)
                    {
                        int ec = c + dc[d] * 3, er = r + dr[d] * 3;
                        if (!In(ec, er)) continue;
                        int mine = 0, theirs = 0;
                        for (int k = 0; k < 4; k++)
                        {
                            int v = Get(c + dc[d] * k, r + dr[d] * k);
                            if (v == 2) mine++; else if (v == 1) theirs++;
                        }
                        if (theirs == 0) score += mine == 3 ? 20 : mine == 2 ? 5 : mine;
                        if (mine == 0) score -= theirs == 3 ? 25 : theirs == 2 ? 5 : theirs;
                    }
            return score;
        }

        protected override void Down(int x, int y) => Moved(x, y);

        protected override void Moved(int x, int y)
        {
            int c = (x - BX) / Cell;
            if (x >= BX && c < Cols) hoverCol = c;
        }

        protected override void Up(int x, int y)
        {
            if (dropping || turn != 1 || winCells != null) return;
            int c = (x - BX) / Cell;
            if (x < BX || c >= Cols) return;
            hoverCol = c;
            if (FreeRow(c) >= 0) StartDrop(c, 1);
        }

        protected override void Render()
        {
            Gfx.Background();
            int bw = Cols * Cell, bh = Rows * Cell;
            // penunjuk kolom
            if (!dropping && turn == 1)
            {
                int hx = BX + hoverCol * Cell + Cell / 2;
                int bob = Mathx.ISin((int)Age * 2) * 3 >> 10;
                Gfx.FillCircle(hx, BY - 18 + bob, 12, Red);
                Gfx.FillTriangle(hx - 6, BY - 4, hx + 6, BY - 4, hx, BY + 2, Red);
            }
            if (dropping)
                DrawDisc(BX + dropCol * Cell + Cell / 2, BY + (int)dropY + Cell / 2, dropPlayer == 1 ? Red : Yellow);

            Gfx.FillRound(BX - 6, BY - 4, bw + 12, bh + 10, 10, Color.FromArgb(24, 60, 200));
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                {
                    int cx = BX + c * Cell + Cell / 2, cy = BY + r * Cell + Cell / 2;
                    int v = Get(c, r);
                    if (v == 0) Gfx.FillCircle(cx, cy, 12, Theme.Bg);
                    else DrawDisc(cx, cy, v == 1 ? Red : Yellow);
                }
            if (winCells != null && (Age / 200) % 2 == 0)
                for (int k = 0; k < winCells.Length; k += 2)
                    Gfx.Circle(BX + winCells[k] * Cell + Cell / 2, BY + winCells[k + 1] * Cell + Cell / 2, 14, Color.White);

            int px = BX + bw + 24;
            Gfx.Card(px, BY - 4, Gfx.W - px - 10, bh + 10, Theme.Panel, Theme.Border);
            Gfx.Text("Anda", px + 34, BY + 8, Red);
            DrawDisc(px + 18, BY + 14, Red);
            Gfx.Text("CPU", px + 34, BY + 36, Yellow);
            DrawDisc(px + 18, BY + 42, Yellow);
            Gfx.Text(turn == 1 ? "Giliran Anda:" : "CPU berpikir...", px + 10, BY + 76, Theme.Text);
            Gfx.Text(turn == 1 ? "ketuk kolom" : "", px + 10, BY + 94, Theme.TextDim);
            Gfx.Text("Susun 4 keping", px + 10, BY + 140, Theme.TextDim);
            Gfx.Text("mendatar, tegak,", px + 10, BY + 156, Theme.TextDim);
            Gfx.Text("atau diagonal.", px + 10, BY + 172, Theme.TextDim);
        }

        static void DrawDisc(int cx, int cy, Color c)
        {
            Gfx.FillCircle(cx, cy, 12, Mathx.Scale(c, 160));
            Gfx.FillCircle(cx - 1, cy - 1, 10, c);
            Gfx.FillCircle(cx - 4, cy - 4, 3, Mathx.Mix(c, Color.White, 160));
        }
    }
}
