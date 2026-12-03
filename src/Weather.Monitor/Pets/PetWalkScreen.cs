using System;
using System.Drawing;
using Weather.Monitor.Core;
using Weather.Monitor.Services;

namespace Weather.Monitor.Pets
{
    /// <summary>
    /// Jalan-jalan: pemandangan parallax (gunung, bukit, pohon) bergulir, pet berjalan.
    /// Kejadian acak: koin (ketuk/lewati untuk ambil), bunga, kupu-kupu, genangan, dan bertemu
    /// teman pet lain. Ketuk layar agar pet melompat.
    /// </summary>
    internal class PetWalkScreen : Screen
    {
        const int Top = Ui.HeaderH, GroundY = 236, DurationMs = 32000, PetX = 150;
        const int MaxObj = 8;
        const int Coin = 0, Flower = 1, Friend = 2, Puddle = 3, Butterfly = 4;

        readonly PetView view = new PetView { Wander = false, ForceWalk = true, Gy = GroundY + 10, BaseScale = 0.85, X = PetX };
        readonly PetView friendView = new PetView { Wander = false, Gy = GroundY + 10, BaseScale = 0.8, Face = -1 };
        readonly Pet friendPet = new Pet { AgeSec = Pet.TeenEnd + 100, Name = "Teman" };
        readonly double[] ox = new double[MaxObj];
        readonly int[] ok = new int[MaxObj], oy = new int[MaxObj], ostate = new int[MaxObj];
        double scroll;
        long elapsed, nextSpawn = 1200, pauseUntil;
        int coins, fun;
        bool done, applied, backPressed, homePressed;
        bool night;

        public PetWalkScreen()
        {
            for (int i = 0; i < MaxObj; i++) ok[i] = -1;
            night = PetRoom.IsNight;
        }

        Pet P => PetGame.Current;

        void Apply()
        {
            if (applied) return;
            applied = true;
            PetGame.WalkResult(coins, fun);
        }

        public override void Leave() => Apply();

        void GoHome()
        {
            Apply();
            App.Toast("Pulang! +" + coins + " koin, " + fun + " momen seru", Theme.Good, 3000);
            App.Back();
        }

        public override void Update(int dt)
        {
            var p = P;
            if (p == null) { App.Back(); return; }
            view.Update(dt, p);
            friendView.Update(dt, friendPet);
            if (done) return;
            elapsed += dt;
            bool paused = elapsed < pauseUntil;
            view.ForceWalk = !paused;
            if (!paused) scroll += 0.07 * dt;

            if (elapsed > nextSpawn)
            {
                nextSpawn = elapsed + 1300 + Mathx.Rand(1700);
                Spawn();
            }

            for (int i = 0; i < MaxObj; i++)
            {
                if (ok[i] < 0) continue;
                int sx = (int)(ox[i] - scroll);
                if (sx < -80) { ok[i] = -1; continue; }
                switch (ok[i])
                {
                    case Coin:
                        if (ostate[i] == 0 && Math.Abs(sx - PetX) < 16) CollectCoin(i, sx);
                        break;
                    case Puddle:
                        if (ostate[i] == 0 && Math.Abs(sx - PetX) < 20)
                        {
                            ostate[i] = 1;
                            for (int k = 0; k < 6; k++) view.EmitDir(Fx.Drop, PetX, GroundY, Mathx.RandD(-0.1, 0.1), -Mathx.RandD(0.1, 0.2), Color.FromArgb(120, 180, 255));
                            fun++;
                            Sound.Play(300, 40, 500, 40);
                        }
                        break;
                    case Friend:
                        if (ostate[i] == 0 && sx - PetX < 90)
                        {
                            ostate[i] = 1;
                            pauseUntil = elapsed + 2600;
                            fun += 2;
                            view.Start(PetAct.Happy, 2200);
                            friendView.Start(PetAct.Happy, 2200);
                            for (int k = 0; k < 6; k++) view.Emit(Fx.Heart, (PetX + sx) / 2 + Mathx.Rand(-20, 20), GroundY - 80, 1, Color.FromArgb(255, 90, 150));
                            App.Toast(p.Name + " bertemu " + friendPet.Name + " si " + friendPet.Info.Kind + "!", friendPet.Info.Accent);
                            Sound.Win();
                        }
                        break;
                }
            }

            if (elapsed >= DurationMs) { done = true; view.ForceWalk = false; view.Start(PetAct.Happy, 1500); Sound.Score(); }
        }

        void Spawn()
        {
            int slot = -1;
            for (int i = 0; i < MaxObj; i++) if (ok[i] < 0) { slot = i; break; }
            if (slot < 0) return;
            bool friendActive = false;
            for (int i = 0; i < MaxObj; i++) if (ok[i] == Friend) friendActive = true;
            int r = Mathx.Rand(100);
            int kind = r < 40 ? Coin : r < 58 ? Flower : r < 72 ? Butterfly : r < 86 ? Puddle : (friendActive ? Coin : Friend);
            ok[slot] = kind;
            ostate[slot] = 0;
            ox[slot] = scroll + Gfx.W + 40;
            oy[slot] = kind == Coin ? GroundY - 30 - Mathx.Rand(50) : kind == Butterfly ? GroundY - 70 - Mathx.Rand(60) : GroundY;
            if (kind == Friend)
            {
                var all = SpeciesInfo.All;
                Species s;
                do { s = all[Mathx.Rand(all.Length)].Id; } while (P != null && s == P.Species && all.Length > 1);
                friendPet.Species = s;
                friendPet.Name = SpeciesInfo.Of(s).Names[Mathx.Rand(4)];
                friendPet.AgeSec = Mathx.Rand(2) == 0 ? Pet.TeenEnd + 100 : Pet.ChildEnd + 100;
                friendView.ClearParticles();
            }
        }

        void CollectCoin(int i, int sx)
        {
            ostate[i] = 1;
            ok[i] = -1;
            coins++;
            view.Emit(Fx.Sparkle, sx, oy[i], 4, Theme.Warn);
            Sound.Play(988, 50, 1319, 90);
        }

        // ------------------------------------------------------------ input

        static bool HomeHit(int x, int y) => y < Ui.HeaderH && x >= Gfx.W - 210 && x < Gfx.W - 130;

        public override void TouchDown(int x, int y)
        {
            if (Ui.BackHit(x, y)) { backPressed = true; return; }
            if (HomeHit(x, y) || (done && y > 150 && y < 200 && Math.Abs(x - 240) < 70)) { homePressed = true; Sound.Click(); return; }
            if (done) return;
            for (int i = 0; i < MaxObj; i++)
            {
                if (ok[i] < 0) continue;
                int sx = (int)(ox[i] - scroll);
                int oyy = ok[i] == Butterfly ? ButterflyY(i) : oy[i];
                if (Math.Abs(x - sx) < 26 && Math.Abs(y - oyy) < 26)
                {
                    if (ok[i] == Coin) { CollectCoin(i, sx); return; }
                    if (ok[i] == Flower && ostate[i] == 0)
                    {
                        ostate[i] = 1; fun++;
                        view.Emit(Fx.Heart, sx, oyy - 30, 3, Color.FromArgb(255, 120, 180));
                        Sound.Play(1046, 60, 1318, 80);
                        return;
                    }
                    if (ok[i] == Butterfly && ostate[i] == 0)
                    {
                        ostate[i] = 1; fun++;
                        view.Start(PetAct.Happy, 900);
                        view.Emit(Fx.Sparkle, sx, oyy, 4, Color.FromArgb(255, 180, 255));
                        Sound.Play(1318, 50, 1568, 60);
                        return;
                    }
                }
            }
            view.Start(PetAct.Happy, 700);
            Sound.Pop();
        }

        public override void TouchUp(int x, int y)
        {
            if (backPressed) { backPressed = false; if (Ui.BackHit(x, y)) App.Back(); return; }
            if (homePressed) { homePressed = false; GoHome(); }
        }

        int ButterflyY(int i) => oy[i] + (Mathx.ISin((int)(view.Time / 2) + i * 300) * 14 >> 10);

        // ------------------------------------------------------------ gambar

        public override void Draw()
        {
            var p = P;
            if (p == null) return;
            long t = view.Time;

            // langit
            if (night) Gfx.VGradient(0, Top, Gfx.W, GroundY - Top, Color.FromArgb(10, 12, 40), Color.FromArgb(50, 40, 90), 10);
            else Gfx.VGradient(0, Top, Gfx.W, GroundY - Top, Color.FromArgb(70, 150, 240), Color.FromArgb(200, 230, 255), 10);
            if (night) { Gfx.FillCircle(400, Top + 40, 16, Color.FromArgb(250, 245, 210)); for (int i = 0; i < 20; i++) Gfx.Fill((i * 97) % Gfx.W, Top + 6 + (i * 53) % 110, 2, 2, Color.White); }
            else Gfx.FillCircle(400, Top + 40, 20, Color.FromArgb(255, 230, 100));

            // gunung jauh
            Color mnt = night ? Color.FromArgb(40, 40, 80) : Color.FromArgb(120, 150, 200);
            int off = (int)(scroll * 0.15) % 160;
            for (int k = -1; k < 5; k++)
            {
                int bx = k * 160 - off;
                Gfx.FillTriangle(bx, GroundY - 40, bx + 160, GroundY - 40, bx + 80, GroundY - 130 - (k & 1) * 25, mnt);
                Gfx.FillTriangle(bx + 62, GroundY - 116 - (k & 1) * 25, bx + 98, GroundY - 116 - (k & 1) * 25, bx + 80, GroundY - 130 - (k & 1) * 25, night ? Color.FromArgb(150, 150, 190) : Color.White);
            }
            // bukit
            Color hill = night ? Color.FromArgb(30, 70, 50) : Color.FromArgb(90, 190, 100);
            off = (int)(scroll * 0.4) % 120;
            for (int k = -1; k < 6; k++) Gfx.FillCircle(k * 120 - off + 60, GroundY + 20, 70, hill);
            // pohon & rumah
            off = (int)(scroll * 0.75) % 200;
            for (int k = -1; k < 4; k++)
            {
                int bx = k * 200 - off;
                Tree(bx + 40, GroundY, night);
                if (k % 2 == 0) House(bx + 120, GroundY, night);
                else Tree(bx + 140, GroundY, night);
            }
            // tanah & jalan
            Gfx.Fill(0, GroundY, Gfx.W, Gfx.H - GroundY, night ? Color.FromArgb(40, 70, 40) : Color.FromArgb(110, 180, 80));
            Gfx.Fill(0, GroundY + 8, Gfx.W, 18, night ? Color.FromArgb(80, 70, 60) : Color.FromArgb(200, 170, 120));
            off = (int)scroll % 40;
            for (int x = -off; x < Gfx.W; x += 40) Gfx.Fill(x, GroundY + 16, 16, 2, night ? Color.FromArgb(110, 100, 80) : Color.FromArgb(230, 210, 160));

            // objek
            for (int i = 0; i < MaxObj; i++)
            {
                if (ok[i] < 0) continue;
                int sx = (int)(ox[i] - scroll);
                switch (ok[i])
                {
                    case Coin:
                        {
                            int w = Math.Max(1, Math.Abs(Mathx.ICos((int)(t / 2) + i * 100) * 8 >> 10));
                            int y = oy[i] + (Mathx.ISin((int)(t / 3) + i * 200) * 4 >> 10);
                            Gfx.FillEllipse(sx - w, y - 8, w * 2, 16, Theme.Warn);
                            Gfx.Fill(sx - 1, y - 5, 2, 10, Color.FromArgb(200, 140, 20));
                            break;
                        }
                    case Flower:
                        Gfx.Line(sx, oy[i], sx, oy[i] - 22, Color.FromArgb(50, 140, 50), 2);
                        Color pc = ostate[i] == 1 ? Color.FromArgb(255, 120, 200) : Color.FromArgb(255, 90, 90);
                        for (int a = 0; a < 5; a++) Gfx.FillCircle(sx + (Mathx.ICos(a * 205) * 6 >> 10), oy[i] - 24 + (Mathx.ISin(a * 205) * 6 >> 10), 5, pc);
                        Gfx.FillCircle(sx, oy[i] - 24, 3, Theme.Warn);
                        break;
                    case Butterfly:
                        {
                            int y = ButterflyY(i);
                            int flap = Math.Abs(Mathx.ISin((int)(t * 3) + i * 100) * 8 >> 10) + 1;
                            Color bc = ostate[i] == 1 ? Color.FromArgb(255, 200, 255) : Color.FromArgb(255, 150, 60);
                            Gfx.FillEllipse(sx - 2 - flap, y - 6, flap + 1, 8, bc);
                            Gfx.FillEllipse(sx + 2, y - 6, flap + 1, 8, bc);
                            Gfx.Fill(sx - 1, y - 6, 2, 10, Color.FromArgb(40, 30, 30));
                            break;
                        }
                    case Puddle:
                        Gfx.FillEllipse(sx - 26, GroundY + 8, 52, 12, Color.FromArgb(90, 150, 230));
                        Gfx.FillEllipse(sx - 14, GroundY + 10, 18, 4, Color.FromArgb(180, 220, 255));
                        break;
                    case Friend:
                        friendView.X = sx;
                        friendView.Draw(friendPet, Color.FromArgb(70, 110, 60));
                        break;
                }
            }

            view.Draw(p, Color.FromArgb(70, 110, 60));

            Ui.Header("Jalan-jalan", p.Info.Accent, backPressed);
            Gfx.FillRound(Gfx.W - 210, 5, 76, 22, 8, homePressed ? Theme.Good : Mathx.Scale(Theme.Good, 150));
            Gfx.TextCenter("Pulang", Gfx.W - 172, 16 - Gfx.FontHeight / 2, Color.White);
            Gfx.FillCircle(170, 16, 7, Theme.Warn);
            Gfx.Text(coins.ToString(), 182, 16 - Gfx.FontHeight / 2, Theme.Warn);
            Gfx.Text("Seru " + fun, 206, 16 - Gfx.FontHeight / 2, Color.FromArgb(255, 150, 200));
            Ui.Bar(0, Top, Gfx.W, 4, elapsed / (double)DurationMs, p.Info.Accent);
            if (elapsed < 3000) Gfx.TextCenter("Ketuk koin, bunga & kupu-kupu!", 240, Top + 14, night ? Color.White : Color.FromArgb(20, 30, 60));

            if (done)
            {
                Gfx.FillRound(140, 88, 200, 120, 14, Color.Black);
                Gfx.FillRound(138, 84, 200, 120, 14, p.Info.Accent);
                Gfx.FillRound(140, 86, 196, 116, 13, Theme.Panel);
                Gfx.TextCenter("Jalan-jalan selesai!", 238, 96, Color.White);
                Gfx.TextCenter("+" + coins + " koin, " + fun + " momen seru", 238, 118, Theme.Warn);
                Gfx.FillRound(170, 152, 136, 40, 10, homePressed ? Theme.Good : Mathx.Scale(Theme.Good, 180));
                Gfx.TextCenter("Pulang", 238, 165, Color.White);
            }
        }

        static void Tree(int x, int y, bool night)
        {
            Gfx.Fill(x - 4, y - 30, 8, 30, night ? Color.FromArgb(60, 40, 30) : Color.FromArgb(120, 80, 40));
            Color l = night ? Color.FromArgb(30, 80, 50) : Color.FromArgb(40, 150, 60);
            Gfx.FillCircle(x, y - 42, 18, l);
            Gfx.FillCircle(x - 12, y - 32, 12, l);
            Gfx.FillCircle(x + 12, y - 32, 12, l);
            Gfx.FillCircle(x - 5, y - 48, 7, Mathx.Mix(l, Color.White, 50));
        }

        static void House(int x, int y, bool night)
        {
            Gfx.Fill(x - 22, y - 34, 44, 34, night ? Color.FromArgb(120, 100, 90) : Color.FromArgb(250, 230, 200));
            Gfx.FillTriangle(x - 28, y - 34, x + 28, y - 34, x, y - 56, night ? Color.FromArgb(120, 40, 40) : Color.FromArgb(220, 70, 60));
            Gfx.Fill(x - 6, y - 18, 12, 18, Color.FromArgb(120, 80, 50));
            Gfx.Fill(x + 10, y - 28, 9, 9, night ? Color.FromArgb(255, 220, 120) : Color.FromArgb(140, 200, 255));
        }
    }
}
