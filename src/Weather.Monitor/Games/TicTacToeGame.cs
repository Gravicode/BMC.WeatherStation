using System;
using System.Drawing;
using Weather.Monitor.Core;

namespace Weather.Monitor.Games
{
    /// <summary>Tic Tac Toe vs CPU (minimax + alpha-beta) atau 2 pemain. Animasi goresan X/O.</summary>
    internal class TicTacToeGame : GameScreen
    {
        const int Cell = 66, BX = 40, BY = Top + 18;
        readonly int[] board = new int[9];       // 0 kosong, 1 X (pemain), 2 O
        readonly long[] placedAt = new long[9];
        int turn = 1;
        bool vsCpu = true;
        bool hard = true;
        long cpuAt;
        int[] winLine;
        int winsX, winsO, draws;
        readonly ButtonSet side = new ButtonSet();
        UiButton modeBtn, diffBtn;

        static readonly int[][] Lines =
        {
            new[] {0,1,2}, new[] {3,4,5}, new[] {6,7,8}, new[] {0,3,6},
            new[] {1,4,7}, new[] {2,5,8}, new[] {0,4,8}, new[] {2,4,6}
        };

        public TicTacToeGame() : base("Tic Tac Toe", Color.FromArgb(255, 90, 120))
        {
            modeBtn = side.Add(new UiButton(300, 170, 150, 30, "", Theme.Accent, () => { vsCpu = !vsCpu; ResetScores(); Reset(); }));
            diffBtn = side.Add(new UiButton(300, 210, 150, 30, "", Theme.Games, () => { hard = !hard; ResetScores(); Reset(); }));
        }

        protected override bool ShowScore => false;

        void ResetScores() { winsX = winsO = draws = 0; }

        protected override void Reset()
        {
            for (int i = 0; i < 9; i++) board[i] = 0;
            turn = 1;
            winLine = null;
            Score = winsX;
        }

        protected override void Step(int dt)
        {
            modeBtn.Label = vsCpu ? "Mode: vs CPU" : "Mode: 2 Pemain";
            diffBtn.Label = hard ? "CPU: Sulit" : "CPU: Mudah";
            diffBtn.Visible = vsCpu;
            if (vsCpu && turn == 2 && winLine == null && Hardware.Millis >= cpuAt)
            {
                int m = CpuMove();
                if (m >= 0) Place(m);
            }
        }

        int CpuMove()
        {
            int empty = 0;
            for (int i = 0; i < 9; i++) if (board[i] == 0) empty++;
            if (empty == 0) return -1;
            if (!hard && Mathx.Rand(100) < 45) return RandomEmpty();
            if (empty == 9) return 4;
            if (empty == 8 && board[4] == 0) return 4;
            int best = -1, bestScore = int.MinValue;
            for (int i = 0; i < 9; i++)
            {
                if (board[i] != 0) continue;
                board[i] = 2;
                int s = Minimax(false, -1000, 1000, 1);
                board[i] = 0;
                if (s > bestScore) { bestScore = s; best = i; }
            }
            return best;
        }

        int RandomEmpty()
        {
            int n = Mathx.Rand(9);
            for (int k = 0; k < 9; k++) { int i = (n + k) % 9; if (board[i] == 0) return i; }
            return -1;
        }

        int Minimax(bool cpuTurn, int alpha, int beta, int depth)
        {
            int w = Winner(out _);
            if (w == 2) return 10 - depth;
            if (w == 1) return depth - 10;
            if (w == 3) return 0;
            if (cpuTurn)
            {
                int best = -1000;
                for (int i = 0; i < 9; i++)
                {
                    if (board[i] != 0) continue;
                    board[i] = 2;
                    int s = Minimax(false, alpha, beta, depth + 1);
                    board[i] = 0;
                    if (s > best) best = s;
                    if (best > alpha) alpha = best;
                    if (alpha >= beta) break;
                }
                return best;
            }
            else
            {
                int best = 1000;
                for (int i = 0; i < 9; i++)
                {
                    if (board[i] != 0) continue;
                    board[i] = 1;
                    int s = Minimax(true, alpha, beta, depth + 1);
                    board[i] = 0;
                    if (s < best) best = s;
                    if (best < beta) beta = best;
                    if (alpha >= beta) break;
                }
                return best;
            }
        }

        /// <summary>0 lanjut, 1 X menang, 2 O menang, 3 seri.</summary>
        int Winner(out int[] line)
        {
            line = null;
            for (int k = 0; k < Lines.Length; k++)
            {
                var l = Lines[k];
                int a = board[l[0]];
                if (a != 0 && a == board[l[1]] && a == board[l[2]]) { line = l; return a; }
            }
            for (int i = 0; i < 9; i++) if (board[i] == 0) return 0;
            return 3;
        }

        void Place(int i)
        {
            board[i] = turn;
            placedAt[i] = Hardware.Millis;
            Sound.Tone(turn == 1 ? 880 : 660, 40);
            int w = Winner(out var line);
            if (w == 0)
            {
                turn = 3 - turn;
                cpuAt = Hardware.Millis + 450;
                return;
            }
            winLine = line;
            if (w == 1) winsX++;
            else if (w == 2) winsO++;
            else draws++;
            Score = winsX;
            string title = w == 3 ? "SERI" : (vsCpu ? (w == 1 ? "MENANG!" : "CPU MENANG") : (w == 1 ? "X MENANG" : "O MENANG"));
            GameOver(title, "X " + winsX + "  -  O " + winsO + "  -  Seri " + draws, w == 1 || (!vsCpu && w != 3));
        }

        protected override void Down(int x, int y)
        {
            if (side.Down(x, y)) return;
            if (vsCpu && turn == 2) return;
            int cx = (x - BX) / Cell, cy = (y - BY) / Cell;
            if (x < BX || y < BY || cx > 2 || cy > 2) return;
            int i = cy * 3 + cx;
            if (board[i] == 0) Place(i);
        }

        protected override void Moved(int x, int y) => side.Move(x, y);
        protected override void Up(int x, int y) => side.Up(x, y);

        protected override void Render()
        {
            Gfx.Background();
            int size = Cell * 3;
            Gfx.Card(BX - 10, BY - 10, size + 20, size + 20, Theme.Panel, Accent);
            for (int k = 1; k < 3; k++)
            {
                Gfx.Line(BX + k * Cell, BY + 6, BX + k * Cell, BY + size - 6, Theme.Border, 3);
                Gfx.Line(BX + 6, BY + k * Cell, BX + size - 6, BY + k * Cell, Theme.Border, 3);
            }
            long now = Hardware.Millis;
            for (int i = 0; i < 9; i++)
            {
                if (board[i] == 0) continue;
                int cx = BX + (i % 3) * Cell + Cell / 2, cy = BY + (i / 3) * Cell + Cell / 2;
                double k = Mathx.Clamp((now - placedAt[i]) / 220.0, 0, 1);
                if (board[i] == 1)
                {
                    int r = 20;
                    double k1 = Math.Min(1, k * 2), k2 = Math.Max(0, k * 2 - 1);
                    Gfx.Line(cx - r, cy - r, cx - r + (int)(2 * r * k1), cy - r + (int)(2 * r * k1), Accent, 6);
                    if (k2 > 0) Gfx.Line(cx + r, cy - r, cx + r - (int)(2 * r * k2), cy - r + (int)(2 * r * k2), Accent, 6);
                }
                else
                {
                    Gfx.Arc(cx, cy, 20, -90, 360 * k, Theme.Accent, 6);
                }
            }
            if (winLine != null)
            {
                int a = winLine[0], b = winLine[2];
                Color c = ((now / 150) % 2 == 0) ? Color.White : Theme.Warn;
                Gfx.Line(BX + (a % 3) * Cell + Cell / 2, BY + (a / 3) * Cell + Cell / 2, BX + (b % 3) * Cell + Cell / 2, BY + (b / 3) * Cell + Cell / 2, c, 5);
            }

            // panel samping
            Gfx.Card(290, BY - 10, 170, 220, Theme.Panel, Theme.Border);
            Gfx.Text("Giliran", 300, BY, Theme.TextDim);
            Gfx.TextBig(turn == 1 ? "X" : "O", 300, BY + 16, 3, turn == 1 ? Accent : Theme.Accent);
            Gfx.Text(turn == 1 ? (vsCpu ? "Anda" : "Pemain 1") : (vsCpu ? "CPU berpikir..." : "Pemain 2"), 340, BY + 30, Theme.Text);
            Gfx.Text("X  " + winsX, 300, BY + 70, Accent);
            Gfx.Text("O  " + winsO, 360, BY + 70, Theme.Accent);
            Gfx.Text("Seri " + draws, 300, BY + 90, Theme.TextDim);
            side.Draw();
        }
    }
}
