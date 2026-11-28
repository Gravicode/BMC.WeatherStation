using System;
using System.Drawing;
using Weather.Monitor.Core;

namespace Weather.Monitor.Games
{
    /// <summary>
    /// Basis game: header (kembali, judul, skor), area main di bawah header,
    /// overlay game-over dengan tombol main lagi / keluar, dan pause otomatis saat masuk.
    /// </summary>
    internal abstract class GameScreen : Screen
    {
        protected const int Top = Ui.HeaderH;
        protected const int AreaH = Gfx.H - Ui.HeaderH;

        protected int Score;
        protected bool Over;
        protected string OverTitle = "";
        protected string OverSub = "";
        protected Color Accent = Theme.Games;
        protected readonly string Title;

        static readonly System.Collections.Hashtable best = new System.Collections.Hashtable();

        bool backPressed;
        long overAt;
        readonly ButtonSet overButtons = new ButtonSet();
        readonly ButtonSet headerButtons = new ButtonSet();

        protected GameScreen(string title, Color accent)
        {
            Title = title;
            Accent = accent;
            overButtons.Add(new UiButton(150, 186, 84, 34, "Main Lagi", Theme.Good, () => { Over = false; Reset(); }));
            overButtons.Add(new UiButton(246, 186, 84, 34, "Keluar", Theme.Bad, () => App.Back()));
            headerButtons.Add(new UiButton(Gfx.W - 128, 5, 58, 22, "Ulang", Theme.PanelHi, () => { Over = false; Reset(); }));
        }

        protected int Best
        {
            get { var v = best[Title]; return v == null ? 0 : (int)v; }
        }

        protected virtual bool ShowScore => true;
        protected virtual string ScoreText => "Skor " + Score;

        public override void Enter() => Reset();

        /// <summary>Mulai ulang permainan.</summary>
        protected abstract void Reset();
        protected abstract void Step(int dt);
        protected abstract void Render();
        protected virtual void Down(int x, int y) { }
        protected virtual void Moved(int x, int y) { }
        protected virtual void Up(int x, int y) { }
        protected virtual void Swiped(SwipeDir d) { }

        protected void GameOver(string title, string sub, bool win)
        {
            if (Over) return;
            Over = true;
            OverTitle = title;
            OverSub = sub;
            overAt = Hardware.Millis;
            if (Score > Best) best[Title] = Score;
            if (win) Sound.Win(); else Sound.Lose();
        }

        public sealed override void Update(int dt)
        {
            if (!Over) Step(dt);
        }

        public sealed override void Draw()
        {
            Render();
            DrawHeader();
            if (Over) DrawOver();
        }

        void DrawHeader()
        {
            Ui.Header(Title, Accent, backPressed);
            headerButtons.Draw();
            if (ShowScore)
            {
                string s = ScoreText;
                Gfx.TextRight(s, Gfx.W - 138, (Ui.HeaderH - Gfx.FontHeight) / 2, Theme.Warn);
                if (Best > 0) Gfx.TextRight("Terbaik " + Best, Gfx.W - 150 - Gfx.TextWidth(s), (Ui.HeaderH - Gfx.FontHeight) / 2, Theme.TextDim);
            }
        }

        void DrawOver()
        {
            double k = Mathx.Clamp((Hardware.Millis - overAt) / 350.0, 0, 1);
            int h = (int)(150 * Mathx.EaseOutBack(k));
            if (h < 10) return;
            int y = 140 - h / 2 + 20;
            Gfx.Card(130, y, 220, h, Theme.Header, Accent);
            if (k < 0.9) return;
            Gfx.TextBigCenter(OverTitle, Gfx.W / 2, y + 14, 2, Color.White);
            Gfx.TextCenter(OverSub, Gfx.W / 2, y + 48, Theme.TextDim);
            Gfx.TextCenter("Skor " + Score + "   Terbaik " + Best, Gfx.W / 2, y + 66, Theme.Warn);
            overButtons.Draw();
        }

        public sealed override void TouchDown(int x, int y)
        {
            if (Ui.BackHit(x, y)) { backPressed = true; return; }
            if (Over) { overButtons.Down(x, y); return; }
            if (headerButtons.Down(x, y)) return;
            if (y < Top) return;
            Down(x, y);
        }

        public sealed override void TouchMove(int x, int y)
        {
            if (Over) { overButtons.Move(x, y); return; }
            headerButtons.Move(x, y);
            Moved(x, y);
        }

        public sealed override void TouchUp(int x, int y)
        {
            if (backPressed) { backPressed = false; if (Ui.BackHit(x, y)) App.Back(); return; }
            if (Over) { overButtons.Up(x, y); return; }
            if (headerButtons.Up(x, y)) return;
            Up(x, y);
        }

        public sealed override void Swipe(SwipeDir dir)
        {
            if (!Over) Swiped(dir);
        }

        // ---- util partikel bersama ----
        protected class Particles
        {
            readonly double[] x, y, vx, vy;
            readonly int[] life;
            readonly Color[] col;
            int next;

            public Particles(int n)
            {
                x = new double[n]; y = new double[n]; vx = new double[n]; vy = new double[n];
                life = new int[n]; col = new Color[n];
            }

            public void Burst(int cx, int cy, int count, Color c, double speed)
            {
                for (int i = 0; i < count; i++)
                {
                    int k = next; next = (next + 1) % x.Length;
                    double a = Mathx.RandD(0, Math.PI * 2), s = Mathx.RandD(0.3, 1) * speed;
                    x[k] = cx; y[k] = cy; vx[k] = Math.Cos(a) * s; vy[k] = Math.Sin(a) * s;
                    life[k] = Mathx.Rand(300, 700); col[k] = c;
                }
            }

            public void Step(int dt, double gravity)
            {
                for (int i = 0; i < x.Length; i++)
                {
                    if (life[i] <= 0) continue;
                    life[i] -= dt;
                    x[i] += vx[i] * dt / 16.0; y[i] += vy[i] * dt / 16.0;
                    vy[i] += gravity * dt / 16.0;
                }
            }

            public void Draw()
            {
                for (int i = 0; i < x.Length; i++)
                {
                    if (life[i] <= 0) continue;
                    int s = life[i] > 400 ? 3 : 2;
                    Gfx.Fill((int)x[i], (int)y[i], s, s, Mathx.Scale(col[i], Math.Min(256, life[i] / 2)));
                }
            }

            public void Clear() { for (int i = 0; i < life.Length; i++) life[i] = 0; }
        }
    }
}
