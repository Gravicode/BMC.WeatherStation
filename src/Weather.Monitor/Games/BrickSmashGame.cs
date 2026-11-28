using System;
using System.Drawing;
using Weather.Monitor.Core;

namespace Weather.Monitor.Games
{
    /// <summary>Brick Smash: geser paddle dengan jari, pecahkan semua bata. Level makin cepat.</summary>
    internal class BrickSmashGame : GameScreen
    {
        const int BCols = 10, BRows = 5, BW = 44, BH = 14, BGap = 3;
        const int BX0 = (Gfx.W - (BCols * BW + (BCols - 1) * BGap)) / 2, BY0 = Top + 22;
        const int PadY = Gfx.H - 18, PadH = 8;
        readonly int[] bricks = new int[BCols * BRows]; // hp: 0 hancur
        double padX = Gfx.W / 2, padTarget = Gfx.W / 2;
        int padW = 70;
        double bx, by, vx, vy;
        bool stuck = true;
        int lives, level;
        readonly Particles fx = new Particles(160);
        double shake;

        public BrickSmashGame() : base("Brick Smash", Color.FromArgb(255, 130, 40)) { }

        protected override string ScoreText => "Skor " + Score + "  Nyawa " + lives + "  Lv " + level;

        protected override void Reset()
        {
            Score = 0; lives = 3; level = 1;
            BuildLevel();
        }

        void BuildLevel()
        {
            for (int r = 0; r < BRows; r++)
                for (int c = 0; c < BCols; c++)
                {
                    int hp = 1;
                    if (level >= 2 && r < 2) hp = 2;
                    if (level >= 3 && r == 0) hp = 3;
                    // pola: level genap ada lubang
                    if (level % 2 == 0 && (c + r) % 5 == 0) hp = 0;
                    bricks[r * BCols + c] = hp;
                }
            padW = Math.Max(50, 80 - level * 5);
            ResetBall();
            fx.Clear();
        }

        void ResetBall()
        {
            stuck = true;
            bx = padX; by = PadY - 8;
            vx = 0; vy = 0;
        }

        void Launch()
        {
            if (!stuck) return;
            stuck = false;
            double speed = 4.0 + level * 0.5;
            double a = Mathx.RandD(-0.5, 0.5);
            vx = Math.Sin(a) * speed;
            vy = -Math.Cos(a) * speed;
            Sound.Pop();
        }

        protected override void Down(int x, int y) { padTarget = x; }
        protected override void Moved(int x, int y) { padTarget = x; }
        protected override void Up(int x, int y) { Launch(); }

        protected override void Step(int dt)
        {
            padX = Mathx.Approach(padX, Mathx.Clamp(padTarget, padW / 2, Gfx.W - padW / 2), 0.45, dt);
            fx.Step(dt, 0.12);
            if (shake > 0) shake -= dt * 0.02;
            if (stuck) { bx = padX; by = PadY - 8; return; }

            // sub-step supaya bola cepat tidak menembus bata
            int steps = 3;
            for (int s = 0; s < steps; s++)
            {
                bx += vx * dt / 16.0 / steps;
                by += vy * dt / 16.0 / steps;
                if (bx < 5) { bx = 5; vx = Math.Abs(vx); Sound.Hit(); }
                if (bx > Gfx.W - 5) { bx = Gfx.W - 5; vx = -Math.Abs(vx); Sound.Hit(); }
                if (by < Top + 5) { by = Top + 5; vy = Math.Abs(vy); Sound.Hit(); }

                // paddle
                if (vy > 0 && by + 5 >= PadY && by < PadY + PadH && bx > padX - padW / 2 - 5 && bx < padX + padW / 2 + 5)
                {
                    double hit = (bx - padX) / (padW / 2.0);           // -1..1
                    double speed = Math.Sqrt(vx * vx + vy * vy);
                    double ang = hit * 1.05;
                    vx = Math.Sin(ang) * speed;
                    vy = -Math.Abs(Math.Cos(ang) * speed);
                    by = PadY - 6;
                    Sound.Tone(520, 20);
                }

                // bata
                int col = (int)((bx - BX0) / (BW + BGap)), row = (int)((by - BY0) / (BH + BGap));
                if (bx >= BX0 && by >= BY0 && col >= 0 && col < BCols && row >= 0 && row < BRows)
                {
                    int i = row * BCols + col;
                    if (bricks[i] > 0)
                    {
                        bricks[i]--;
                        int cx = BX0 + col * (BW + BGap) + BW / 2, cy = BY0 + row * (BH + BGap) + BH / 2;
                        // pantul berdasarkan sisi tumbukan
                        double dx = (bx - cx) / (BW / 2.0), dy = (by - cy) / (BH / 2.0);
                        if (Math.Abs(dx) > Math.Abs(dy)) vx = -vx; else vy = -vy;
                        if (bricks[i] == 0)
                        {
                            Score += 10 * level;
                            fx.Burst(cx, cy, 14, RowColor(row), 3);
                            shake = 3;
                            Sound.Tone(900 + row * 120, 25);
                        }
                        else Sound.Tone(400, 20);
                        // speed-up perlahan
                        vx *= 1.005; vy *= 1.005;
                        break;
                    }
                }
            }

            if (by > Gfx.H + 10)
            {
                lives--;
                Sound.Lose();
                if (lives <= 0) { GameOver("GAME OVER", "Level " + level, false); return; }
                ResetBall();
            }

            bool any = false;
            for (int i = 0; i < bricks.Length; i++) if (bricks[i] > 0) { any = true; break; }
            if (!any)
            {
                level++;
                Score += 100;
                Sound.Win();
                App.Toast("Level " + level + "!", Accent, 1500);
                BuildLevel();
            }
        }

        static Color RowColor(int r) => Mathx.Hsv(r * 40, 220, 255);

        protected override void Render()
        {
            Gfx.Background();
            int sx = shake > 0 ? Mathx.Rand(-2, 3) : 0;
            for (int r = 0; r < BRows; r++)
                for (int c = 0; c < BCols; c++)
                {
                    int hp = bricks[r * BCols + c];
                    if (hp <= 0) continue;
                    int x = BX0 + c * (BW + BGap) + sx, y = BY0 + r * (BH + BGap);
                    Color col = RowColor(r);
                    if (hp >= 2) col = Mathx.Mix(col, Color.White, hp == 2 ? 70 : 140);
                    Gfx.Fill(x, y, BW, BH, Mathx.Scale(col, 150));
                    Gfx.Fill(x + 1, y + 1, BW - 2, BH - 4, col);
                    Gfx.Fill(x + 2, y + 2, BW - 4, 2, Mathx.Mix(col, Color.White, 120));
                }
            fx.Draw();
            int px = (int)padX - padW / 2;
            Gfx.FillRound(px, PadY, padW, PadH, 4, Accent);
            Gfx.Fill(px + 4, PadY + 1, padW - 8, 2, Mathx.Mix(Accent, Color.White, 150));
            // jejak bola
            Gfx.FillCircle((int)(bx - vx), (int)(by - vy), 3, Mathx.Scale(Color.White, 90));
            Gfx.FillCircle((int)bx, (int)by, 5, Color.White);
            for (int i = 0; i < lives; i++) Gfx.FillCircle(12 + i * 14, Gfx.H - 8, 4, Theme.Bad);
            if (stuck) Gfx.TextCenter("Geser paddle, lepas jari untuk meluncurkan bola", Gfx.W / 2, Gfx.H / 2 + 20, Theme.Text);
        }
    }
}
