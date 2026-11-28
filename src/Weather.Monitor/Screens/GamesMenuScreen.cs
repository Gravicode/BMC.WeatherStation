using System;
using System.Drawing;
using Weather.Monitor.Core;
using Weather.Monitor.Games;

namespace Weather.Monitor.Screens
{
    /// <summary>Daftar game: 4 board/puzzle + 4 arcade, tile 4x2 dengan ikon animasi.</summary>
    internal class GamesMenuScreen : Screen
    {
        static readonly string[] Names = { "Tic Tac Toe", "Empat Sejajar", "Reversi", "Memory Match", "Brick Smash", "Ular Neon", "Sky Hopper", "Meteor Defender" };
        static readonly string[] Cats = { "Papan", "Papan", "Papan", "Puzzle", "Arcade", "Arcade", "Arcade", "Arcade" };
        static readonly Color[] Cols =
        {
            Color.FromArgb(255, 90, 120), Color.FromArgb(255, 200, 40), Color.FromArgb(40, 200, 110), Color.FromArgb(160, 110, 255),
            Color.FromArgb(255, 130, 40), Color.FromArgb(60, 230, 160), Color.FromArgb(70, 170, 255), Color.FromArgb(255, 70, 70)
        };

        const int TW = 110, TH = 110, GX = 8, GY = 40;
        int pressed = -1;
        bool backPressed;

        static int TX(int i) => (Gfx.W - (4 * TW + 3 * GX)) / 2 + (i % 4) * (TW + GX);
        static int TY(int i) => GY + (i / 4) * (TH + 6);

        int Hit(int x, int y)
        {
            for (int i = 0; i < Names.Length; i++)
                if (x >= TX(i) && x < TX(i) + TW && y >= TY(i) && y < TY(i) + TH) return i;
            return -1;
        }

        public override void TouchDown(int x, int y)
        {
            if (Ui.BackHit(x, y)) { backPressed = true; return; }
            pressed = Hit(x, y);
            if (pressed >= 0) Sound.Click();
        }

        public override void TouchMove(int x, int y)
        {
            if (pressed >= 0 && Hit(x, y) != pressed) pressed = -1;
        }

        public override void TouchUp(int x, int y)
        {
            if (backPressed) { backPressed = false; if (Ui.BackHit(x, y)) App.Back(); return; }
            int p = pressed;
            pressed = -1;
            if (p < 0 || Hit(x, y) != p) return;
            App.Push(Create(p));
        }

        static Screen Create(int i)
        {
            switch (i)
            {
                case 0: return new TicTacToeGame();
                case 1: return new FourInRowGame();
                case 2: return new ReversiGame();
                case 3: return new MemoryMatchGame();
                case 4: return new BrickSmashGame();
                case 5: return new SnakeGame();
                case 6: return new SkyHopperGame();
                default: return new MeteorDefenderGame();
            }
        }

        public override void Draw()
        {
            Gfx.Background();
            Ui.Header("Games Collection", Theme.Games, backPressed);
            for (int i = 0; i < Names.Length; i++)
            {
                double k = Mathx.Clamp((Age - i * 50) / 350.0, 0, 1);
                if (k <= 0) continue;
                double s = Mathx.EaseOutBack(k);
                int w = (int)(TW * s), h = (int)(TH * s);
                int x = TX(i) + (TW - w) / 2, y = TY(i) + (TH - h) / 2;
                bool down = pressed == i;
                Color c = Cols[i];
                Gfx.Card(x, y, w, h, down ? Mathx.Scale(c, 120) : Theme.Panel, down ? c : Mathx.Scale(c, 160));
                if (k < 1) continue;
                int cx = x + w / 2, cy = y + 42;
                Gfx.FillCircle(cx, cy, 30, Mathx.Scale(c, 60));
                DrawIcon(i, cx, cy, c);
                Gfx.TextCenter(Names[i], cx, y + h - 36, Color.White);
                Gfx.TextCenter(Cats[i], cx, y + h - 20, c);
            }
        }

        void DrawIcon(int i, int cx, int cy, Color c)
        {
            long t = Age;
            switch (i)
            {
                case 0:
                    Gfx.Line(cx - 18, cy - 6, cx + 18, cy - 6, Theme.TextDim);
                    Gfx.Line(cx - 18, cy + 6, cx + 18, cy + 6, Theme.TextDim);
                    Gfx.Line(cx - 6, cy - 18, cx - 6, cy + 18, Theme.TextDim);
                    Gfx.Line(cx + 6, cy - 18, cx + 6, cy + 18, Theme.TextDim);
                    Gfx.Line(cx - 16, cy - 16, cx - 8, cy - 8, c, 2); Gfx.Line(cx - 8, cy - 16, cx - 16, cy - 8, c, 2);
                    Gfx.Circle(cx, cy, 4, Theme.Accent); Gfx.Circle(cx + 12, cy + 12, 4, Theme.Accent);
                    break;
                case 1:
                    Gfx.FillRound(cx - 20, cy - 16, 40, 34, 4, Color.FromArgb(30, 60, 200));
                    for (int r = 0; r < 3; r++)
                        for (int q = 0; q < 4; q++)
                            Gfx.FillCircle(cx - 14 + q * 9, cy - 8 + r * 10, 3, (r * 4 + q + (int)(t / 300)) % 3 == 0 ? Theme.Bad : (r == 2 ? c : Theme.Bg));
                    break;
                case 2:
                    Gfx.Fill(cx - 18, cy - 18, 36, 36, Color.FromArgb(20, 110, 60));
                    Gfx.FillCircle(cx - 8, cy - 8, 7, Color.White); Gfx.FillCircle(cx + 8, cy + 8, 7, Color.White);
                    int fw = Math.Abs(Mathx.ICos((int)(t / 2)) * 7 >> 10);
                    Gfx.FillEllipse(cx + 8 - fw, cy - 15, fw * 2 + 1, 14, Color.Black); Gfx.FillCircle(cx - 8, cy + 8, 7, Color.Black);
                    break;
                case 3:
                    for (int k = 0; k < 4; k++)
                    {
                        int x = cx - 18 + (k % 2) * 20, y = cy - 18 + (k / 2) * 20;
                        bool open = (t / 700 + k) % 4 == 0;
                        Gfx.FillRound(x, y, 16, 16, 3, open ? Color.White : c);
                        if (open) Gfx.FillCircle(x + 8, y + 8, 4, Theme.Bad);
                    }
                    break;
                case 4:
                    for (int k = 0; k < 4; k++) Gfx.Fill(cx - 22 + k * 11, cy - 16, 10, 6, Mathx.Hsv(k * 60, 220, 255));
                    int bx = cx + (Mathx.ISin((int)(t / 2)) * 16 >> 10);
                    Gfx.FillCircle(bx, cy + 2 + (Math.Abs(Mathx.ICos((int)(t / 2))) * 8 >> 10), 3, Color.White);
                    Gfx.Fill(bx - 10, cy + 16, 20, 4, c);
                    break;
                case 5:
                    for (int k = 0; k < 6; k++)
                    {
                        int a = (int)(t / 2) + k * 60;
                        Gfx.FillCircle(cx - 15 + k * 6, cy + (Mathx.ISin(a) * 8 >> 10), k == 5 ? 5 : 4, Mathx.Scale(c, 120 + k * 25));
                    }
                    Gfx.FillCircle(cx + 18, cy - 12, 3, Theme.Bad);
                    break;
                case 6:
                    int hy = cy + (Mathx.ISin((int)(t)) * 8 >> 10);
                    Gfx.Fill(cx + 8, cy - 26, 10, 16, Theme.Accent2); Gfx.Fill(cx + 8, cy + 10, 10, 16, Theme.Accent2);
                    Gfx.FillEllipse(cx - 16, hy - 5, 20, 10, c);
                    Gfx.Fill(cx - 14, hy - 8, 16, 2, Color.White);
                    break;
                default:
                    Gfx.FillTriangle(cx, cy + 4, cx - 10, cy + 20, cx + 10, cy + 20, Color.White);
                    int my = cy - 22 + (int)((t / 20) % 24);
                    Gfx.FillCircle(cx + 10, my, 7, Color.FromArgb(150, 110, 80));
                    Gfx.Line(cx, cy + 2, cx, cy - 14, c, 2);
                    break;
            }
        }
    }
}
