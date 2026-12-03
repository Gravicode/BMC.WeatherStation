using System;
using System.Drawing;
using Weather.Monitor.Core;

namespace Weather.Monitor.Pets
{
    /// <summary>
    /// Bermain: "Hujan Camilan". Geser jari untuk menggerakkan pet, tangkap bintang & camilan,
    /// hindari awan petir. 30 detik; skor menambah kebahagiaan dan koin.
    /// </summary>
    internal class PetPlayScreen : Screen
    {
        const int Top = Ui.HeaderH, GroundY = 258, DurationMs = 30000;
        const int MaxItems = 14;
        readonly PetView view = new PetView { Wander = false, Gy = GroundY, BaseScale = 0.8, X = 240 };
        readonly double[] ix = new double[MaxItems], iy = new double[MaxItems], iv = new double[MaxItems];
        readonly int[] ik = new int[MaxItems]; // -1 kosong, 0 bintang, 1 camilan, 2 petir
        int score, lives = 3, combo;
        long elapsed, nextSpawn = 600;
        double targetX = 240;
        bool done, backPressed;
        int flash;
        readonly ButtonSet endButtons = new ButtonSet();

        public PetPlayScreen()
        {
            for (int i = 0; i < MaxItems; i++) ik[i] = -1;
            endButtons.Add(new UiButton(180, 200, 120, 36, "Selesai", Theme.Good, Finish));
        }

        Pet P => PetGame.Current;

        bool applied;

        void Apply()
        {
            if (applied) return;
            applied = true;
            PetGame.PlayResult(score);
        }

        void Finish()
        {
            Apply();
            App.Toast(P.Name + " senang bermain! +" + score / 3 + " koin", Theme.Good, 3000);
            App.Back();
        }

        public override void Leave() => Apply(); // keluar lebih awal: hasil tetap dihitung

        public override void Update(int dt)
        {
            var p = P;
            if (p == null) { App.Back(); return; }
            view.Update(dt, p);
            if (done) return;
            elapsed += dt;
            if (flash > 0) flash -= dt;

            double d = targetX - view.X;
            double move = Math.Sign(d) * Math.Min(Math.Abs(d), 0.5 * dt);
            view.X += move;
            if (Math.Abs(d) > 3) view.Face = d > 0 ? 1 : -1;
            view.ForceWalk = Math.Abs(d) > 3;

            // munculkan item, makin cepat seiring waktu
            if (elapsed > nextSpawn)
            {
                long gap = 750 - elapsed / 60;
                nextSpawn = elapsed + (gap < 260 ? 260 : gap);
                for (int i = 0; i < MaxItems; i++)
                {
                    if (ik[i] >= 0) continue;
                    int r = Mathx.Rand(10);
                    ik[i] = r < 6 ? 0 : (r < 8 ? 1 : 2);
                    ix[i] = 24 + Mathx.Rand(Gfx.W - 48);
                    iy[i] = Top + 4;
                    iv[i] = 0.08 + Mathx.RandD() * 0.06 + elapsed / 300000.0;
                    break;
                }
            }

            int catchY = GroundY - (int)(50 * view.Scale(p));
            for (int i = 0; i < MaxItems; i++)
            {
                if (ik[i] < 0) continue;
                iy[i] += iv[i] * dt;
                if (iy[i] > catchY - 12 && iy[i] < catchY + 26 && Math.Abs(ix[i] - view.X) < 38)
                {
                    if (ik[i] == 2)
                    {
                        lives--;
                        combo = 0;
                        flash = 300;
                        view.Start(PetAct.Refuse, 600);
                        Sound.Hit();
                        if (lives <= 0) End();
                    }
                    else
                    {
                        combo++;
                        int pts = (ik[i] == 1 ? 2 : 1) + (combo >= 5 ? 1 : 0);
                        score += pts;
                        view.Start(PetAct.Happy, 500);
                        view.Emit(Fx.Sparkle, (int)ix[i], (int)iy[i], 3, ik[i] == 1 ? p.Info.Accent : Theme.Warn);
                        Sound.Score();
                    }
                    ik[i] = -1;
                }
                else if (iy[i] > Gfx.H)
                {
                    if (ik[i] != 2) combo = 0;
                    ik[i] = -1;
                }
            }
            if (elapsed >= DurationMs) End();
        }

        void End()
        {
            if (done) return;
            done = true;
            view.ForceWalk = false;
            view.Start(PetAct.Happy, 1500);
            Sound.Win();
        }

        public override void TouchDown(int x, int y)
        {
            if (Ui.BackHit(x, y)) { backPressed = true; return; }
            if (done) { endButtons.Down(x, y); return; }
            targetX = x;
        }

        public override void TouchMove(int x, int y)
        {
            if (done) { endButtons.Move(x, y); return; }
            if (!backPressed) targetX = x;
        }

        public override void TouchUp(int x, int y)
        {
            if (backPressed) { backPressed = false; if (Ui.BackHit(x, y)) App.Back(); return; }
            if (done) { if (endButtons.Up(x, y)) return; }
        }

        public override void Draw()
        {
            var p = P;
            if (p == null) return;
            var info = p.Info;
            long t = view.Time;
            Color top = flash > 0 ? Color.FromArgb(120, 40, 40) : info.RoomTop;
            Gfx.VGradient(0, Top, Gfx.W, GroundY - Top, top, info.RoomBottom, 10);
            Gfx.Fill(0, GroundY, Gfx.W, Gfx.H - GroundY, info.Floor);
            Gfx.Fill(0, GroundY, Gfx.W, 2, Mathx.Scale(info.Floor, 170));

            for (int i = 0; i < MaxItems; i++)
            {
                if (ik[i] < 0) continue;
                int x = (int)ix[i], y = (int)iy[i];
                if (ik[i] == 0) Star(x, y, 10, t);
                else if (ik[i] == 1) Items.Draw(1, p.Species, x, y, 11, t);
                else Storm(x, y, t);
            }

            view.Draw(p, Mathx.Scale(info.Floor, 140));

            Ui.Header("Main: Hujan Camilan", info.Accent, backPressed);
            Gfx.Text("Skor " + score, 220, (Ui.HeaderH - Gfx.FontHeight) / 2, Theme.Warn);
            for (int i = 0; i < 3; i++)
            {
                Color hc = i < lives ? Color.FromArgb(255, 80, 120) : Theme.Panel;
                int hx = 300 + i * 18, hy = 13;
                Gfx.FillCircle(hx - 3, hy, 4, hc); Gfx.FillCircle(hx + 3, hy, 4, hc);
                Gfx.FillTriangle(hx - 7, hy + 1, hx + 7, hy + 1, hx, hy + 9, hc);
            }
            if (combo >= 5) Gfx.TextShadow("COMBO x" + combo, 12, Top + 8, Theme.Warn);
            Ui.Bar(0, Top, Gfx.W, 4, 1 - elapsed / (double)DurationMs, info.Accent);
            if (elapsed < 2500) Gfx.TextCenter("Geser jari untuk menggerakkan " + p.Name + "!", 240, Top + 40, Color.White);

            if (done)
            {
                Gfx.FillRound(122, 90, 236, 156, 14, Color.Black);
                Gfx.FillRound(120, 86, 236, 156, 14, info.Accent);
                Gfx.FillRound(122, 88, 232, 152, 13, Theme.Panel);
                Gfx.TextBigCenter(lives > 0 ? "WAKTU HABIS!" : "OUCH!", 238, 98, 2, Color.White);
                Gfx.TextCenter("Skor: " + score, 238, 134, Theme.Warn);
                Gfx.TextCenter("+" + score / 3 + " koin,  " + p.Name + " lebih senang", 238, 154, Theme.Text);
                Gfx.TextCenter("Energi berkurang", 238, 172, Theme.TextDim);
                endButtons.Draw();
            }
        }

        static void Star(int x, int y, int r, long t)
        {
            Color c = Color.FromArgb(255, 220, 60);
            Gfx.FillTriangle(x, y - r, x - r * 3 / 5, y + r * 2 / 3, x + r * 3 / 5, y + r * 2 / 3, c);
            Gfx.FillTriangle(x - r, y - r / 4, x + r, y - r / 4, x, y + r / 3, c);
            Gfx.FillTriangle(x - r * 3 / 5, y + r * 2 / 3, x, y + r / 6, x - r, y - r / 4, c);
            Gfx.FillTriangle(x + r * 3 / 5, y + r * 2 / 3, x, y + r / 6, x + r, y - r / 4, c);
            if ((t / 150) % 2 == 0) Gfx.Fill(x - 1, y - 1, 2, 2, Color.White);
        }

        static void Storm(int x, int y, long t)
        {
            Color c = Color.FromArgb(90, 90, 110);
            Gfx.FillCircle(x - 8, y, 8, c);
            Gfx.FillCircle(x + 6, y - 2, 10, c);
            Gfx.FillCircle(x + 14, y + 3, 6, c);
            Gfx.Fill(x - 8, y, 22, 8, c);
            Color b = (t / 100) % 2 == 0 ? Color.FromArgb(255, 240, 80) : Color.FromArgb(255, 180, 40);
            Gfx.FillTriangle(x + 2, y + 8, x - 4, y + 18, x + 2, y + 17, b);
            Gfx.FillTriangle(x + 2, y + 15, x + 6, y + 15, x - 2, y + 27, b);
        }
    }
}
