using System;
using System.Drawing;
using Weather.Monitor.Core;
using Weather.Monitor.Pets;
using Weather.Monitor.Services;

namespace Weather.Monitor.Screens
{
    /// <summary>
    /// Menu utama: beberapa halaman yang bisa digeser kiri/kanan. Halaman 1 = 4 tile besar
    /// (Weather, Games, Animasi, Info); halaman 2 = Virtual Pet. Titik halaman, panah di tepi,
    /// dan animasi "intip" saat pertama tampil memberi tahu bahwa menu bisa digeser.
    /// </summary>
    internal class MainMenuScreen : Screen
    {
        const int TileW = 108, TileH = 150, TileY = 74, Gap = 10;
        static readonly string[] Titles = { "Weather", "Games", "Animasi", "Info" };
        static readonly string[] Subs = { "Station", "Collection", "Gallery", "Board" };
        static readonly Color[] Colors = { Theme.Weather, Theme.Games, Theme.Gallery, Theme.Info };

        readonly double[] px = new double[28], py = new double[28], pv = new double[28];
        readonly int[] pr = new int[28];
        int pressed = -1;
        int lastTap = -1;

        // ---- halaman (geser kiri/kanan) ----
        const int Pages = 2;
        const int SwipeMin = 60;
        const int PetCard = 10;
        int page;
        double pageOff;          // posisi animasi (px), target = -page * W
        int dragDx;
        bool dragging, touchDown;
        int downX, downY;
        int arrowPressed;        // -1 kiri, 1 kanan, 0 tidak
        bool hinted;             // animasi "intip" halaman berikut sudah diputar
        long hintAt = -1;

        // ---- pratinjau Virtual Pet ----
        readonly PetView petView = new PetView { Wander = false, BaseScale = 0.62 };
        readonly Pet showcase = new Pet { AgeSec = Pet.TeenEnd + 100, Name = "?" };
        int showcaseIdx;
        long showcaseNext;
        bool petLoaded;

        public MainMenuScreen()
        {
            for (int i = 0; i < px.Length; i++) SpawnParticle(i, true);
        }

        void SpawnParticle(int i, bool anywhere)
        {
            px[i] = Mathx.Rand(Gfx.W);
            py[i] = anywhere ? Mathx.Rand(Gfx.H) : Gfx.H + 10;
            pv[i] = Mathx.RandD(0.15, 0.6);
            pr[i] = Mathx.Rand(1, 4);
        }

        static int TileX(int i) => (Gfx.W - (4 * TileW + 3 * Gap)) / 2 + i * (TileW + Gap);

        int HitTile(int x, int y)
        {
            if (page != 0) return -1;
            for (int i = 0; i < 4; i++)
                if (x >= TileX(i) && x < TileX(i) + TileW && y >= TileY && y < TileY + TileH) return i;
            return -1;
        }

        public override void Update(int dt)
        {
            for (int i = 0; i < px.Length; i++)
            {
                py[i] -= pv[i] * dt / 16.0;
                px[i] += Math.Sin((py[i] + i * 40) / 40.0) * 0.3;
                if (py[i] < -10) SpawnParticle(i, false);
            }
            WeatherService.UpdateDemo();

            // animasi geser halaman
            double target = -page * Gfx.W;
            if (!dragging) pageOff = Mathx.Approach(pageOff, target, 0.22, dt);

            // "intip" sekali saat menu pertama tampil: geser sedikit lalu kembali
            if (!hinted && Age > 1500 && page == 0 && !touchDown)
            {
                if (hintAt < 0) hintAt = Age;
                long e = Age - hintAt;
                if (e < 900) pageOff = -Math.Sin(e / 900.0 * Math.PI) * 70;
                else { hinted = true; pageOff = 0; }
            }

            // pet: muat dari microSD saat halaman pet mulai terlihat, lalu tetap hidup
            if (!petLoaded && (page == 1 || pageOff < -Gfx.W / 3 || dragDx < -40))
            {
                petLoaded = true;
                PetGame.EnsureLoaded();
            }
            if (petLoaded)
            {
                PetGame.Tick();
                var pet = PetGame.HasLivePet ? PetGame.Current : showcase;
                if (pet == showcase && Age > showcaseNext)
                {
                    showcaseNext = Age + 3500;
                    showcaseIdx = (showcaseIdx + 1) % SpeciesInfo.All.Length;
                    showcase.Species = SpeciesInfo.All[showcaseIdx].Id;
                    petView.Start(PetAct.Happy, 800);
                }
                petView.Update(dt, pet);
                if (petView.Idle && Mathx.Rand(250) == 0 && !pet.Asleep) petView.Start(PetAct.Quirk, 1500);
            }
        }

        void GoPage(int p)
        {
            p = Mathx.Clamp(p, 0, Pages - 1);
            if (p != page) Sound.Pop();
            page = p;
            hinted = true;
        }

        static bool LeftArrowHit(int x, int y) => x < 26 && y > TileY && y < TileY + TileH;
        static bool RightArrowHit(int x, int y) => x > Gfx.W - 26 && y > TileY && y < TileY + TileH;

        public override void TouchDown(int x, int y)
        {
            touchDown = true;
            dragging = false;
            downX = x; downY = y;
            dragDx = 0;
            arrowPressed = 0;
            pressed = page == 1 ? (PetCardHit(x, y) ? PetCard : -1) : HitTile(x, y);
            if (pressed >= 0) { Sound.Click(); return; }
            if (page > 0 && LeftArrowHit(x, y)) { arrowPressed = -1; Sound.Click(); return; }
            if (page < Pages - 1 && RightArrowHit(x, y)) { arrowPressed = 1; Sound.Click(); }
        }

        public override void TouchMove(int x, int y)
        {
            int dx = x - downX;
            if (!dragging && Math.Abs(dx) > 14 && Math.Abs(dx) > Math.Abs(y - downY))
            {
                dragging = true;
                pressed = -1;
                arrowPressed = 0;
                hinted = true;
                pageOff = -page * Gfx.W;
            }
            if (dragging)
            {
                // tarikan "karet" di halaman pertama/terakhir
                if ((page == 0 && dx > 0) || (page == Pages - 1 && dx < 0)) dx /= 3;
                dragDx = dx;
                return;
            }
            if (pressed == PetCard) { if (!PetCardHit(x, y)) pressed = -1; }
            else if (pressed >= 0 && HitTile(x, y) != pressed) pressed = -1;
        }

        public override void TouchUp(int x, int y)
        {
            touchDown = false;
            if (dragging)
            {
                dragging = false;
                pageOff += dragDx;
                int dx = dragDx;
                dragDx = 0;
                if (dx <= -SwipeMin) GoPage(page + 1);
                else if (dx >= SwipeMin) GoPage(page - 1);
                return;
            }
            if (arrowPressed != 0)
            {
                int a = arrowPressed;
                arrowPressed = 0;
                if ((a < 0 && LeftArrowHit(x, y)) || (a > 0 && RightArrowHit(x, y))) GoPage(page + a);
                return;
            }
            int t = pressed;
            pressed = -1;
            if (t == PetCard)
            {
                if (PetCardHit(x, y)) App.Push(PetHomeScreen.Open());
                return;
            }
            if (t < 0 || HitTile(x, y) != t) return;
            lastTap = t;
            switch (t)
            {
                case 0: App.Push(new WeatherScreen()); break;
                case 1: App.Push(new GamesMenuScreen()); break;
                case 2: App.Push(new GalleryScreen()); break;
                case 3: App.Push(new InfoScreen()); break;
            }
        }

        public override void Draw()
        {
            Gfx.Background();
            for (int i = 0; i < px.Length; i++)
                Gfx.FillCircle((int)px[i], (int)py[i], pr[i], Mathx.Scale(Theme.Accent, 60 + pr[i] * 30));

            // judul
            Gfx.TextBigShadow("BMC WEATHER STATION", 16, 10, 2, Color.White);
            Gfx.Text("FEZ Portal  -  pilih menu", 18, 44, Theme.TextDim);
            Ui.StatusIcons(Gfx.W - 12, 14);

            int ox = (int)(pageOff + dragDx);
            for (int i = 0; i < 4; i++)
            {
                // animasi masuk bertahap
                double k = Mathx.Clamp((Age - i * 90) / 450.0, 0, 1);
                if (k <= 0) continue;
                int dy = (int)((1 - Mathx.EaseOutBack(k)) * 120);
                int tx = TileX(i) + ox;
                if (tx >= Gfx.W || tx + TileW <= 0) continue;
                DrawTile(i, tx, TileY + dy, pressed == i);
            }
            if (ox < 0) DrawPetCard(ox + Gfx.W, pressed == PetCard);
            DrawPageHint();

            // footer
            Gfx.Fill(0, Gfx.H - 26, Gfx.W, 26, Mathx.Scale(Theme.Header, 220));
            string net = NetworkService.IsOnline ? "WiFi " + NetworkService.Ip : "WiFi: " + NetworkService.StateText();
            Gfx.FillCircle(14, Gfx.H - 13, 4, NetworkService.StateColor());
            Gfx.Text(net, 24, Gfx.H - 13 - Gfx.FontHeight / 2, Theme.TextDim);
            Gfx.TextRight("(c) " + Config.Studio, Gfx.W - 10, Gfx.H - 13 - Gfx.FontHeight / 2, Theme.TextDim);
        }

        // ------------------------------------------------------------ halaman 2: Virtual Pet

        const int CardW = 4 * TileW + 3 * Gap;

        static bool PetCardHit(int x, int y) => x >= TileX(0) && x < TileX(0) + CardW && y >= TileY && y < TileY + TileH;

        void DrawPetCard(int ox, bool down)
        {
            int x = TileX(0) + ox, y = TileY;
            if (x >= Gfx.W || x + CardW <= 0) return;
            Color c = Color.FromArgb(255, 110, 170);
            int o = down ? 3 : 0;
            int lift = down ? 0 : (int)(Mathx.ISin((int)Age / 2) * 3 >> 10);
            y += o - lift;
            x += o;
            int w = CardW - o * 2, h = TileH - o * 2;
            Gfx.FillRound(x + 3, y + 5, w, h, 14, Color.FromArgb(0, 0, 0));
            Gfx.FillRound(x, y, w, h, 14, Mathx.Mix(c, Color.White, 90));
            Gfx.FillRound(x + 2, y + 2, w - 4, h - 4, 12, Mathx.Scale(c, down ? 255 : 190));
            Gfx.FillRound(x + 2, y + 2, w - 4, h / 2, 12, Mathx.Mix(Mathx.Scale(c, 190), Color.White, 40));
            Gfx.Fill(x + 2, y + h / 2 - 10, w - 4, 12, Mathx.Scale(c, down ? 255 : 190));

            // jendela mini berisi pet yang hidup
            bool live = PetGame.HasLivePet;
            var pet = live ? PetGame.Current : showcase;
            var info = pet.Info;
            int rx = x + 10, ry = y + 10, rw = 190, rh = h - 20;
            bool dark = live && pet.Asleep;
            Gfx.FillRound(rx - 2, ry - 2, rw + 4, rh + 4, 10, Color.White);
            Gfx.VGradient(rx, ry, rw, rh - 24, Mathx.Scale(info.RoomTop, dark ? 90 : 256), Mathx.Scale(info.RoomBottom, dark ? 90 : 256), 6);
            Gfx.Fill(rx, ry + rh - 24, rw, 24, Mathx.Scale(info.Floor, dark ? 90 : 256));
            if (petLoaded)
            {
                petView.X = rx + rw / 2;
                petView.Gy = ry + rh - 10;
                petView.Draw(pet, Mathx.Scale(info.Floor, 150));
            }
            else Icons.Egg(rx + rw / 2, ry + rh / 2, Age);

            // teks
            int tx = rx + rw + 16;
            Gfx.TextBigShadow("Virtual Pet", tx, y + 12, 2, Color.White);
            if (live)
            {
                Gfx.Text(pet.Name + " | " + SpeciesInfo.StageName(pet.Stage) + " | " + pet.AgeText(), tx, y + 50, Color.White);
                Gfx.Text(info.Kind + "  |  Gen " + pet.Generation, tx, y + 68, Mathx.Mix(c, Color.White, 200));
                string need = PetGame.Urgent(pet);
                string st = need != null ? need + "!" : (pet.Asleep ? "Sedang tidur" : "Senang & sehat");
                Color sc = need != null ? Theme.Bad : Theme.Good;
                int sw = Gfx.TextWidth(st) + 20;
                bool blink = need != null && (Age / 400) % 2 == 0;
                Gfx.FillRound(tx, y + 92, sw, 22, 10, blink ? Mathx.Mix(sc, Color.White, 80) : sc);
                Gfx.Text(st, tx + 10, y + 95, Color.White);
            }
            else
            {
                Gfx.Text("Rawat pet dari telur sampai tua", tx, y + 50, Color.White);
                Gfx.Text("Robot, naga, alien, hero, dll", tx, y + 68, Mathx.Mix(c, Color.White, 200));
                Gfx.Text(PetGame.Current != null && PetGame.Current.Dead ? "Pet-mu menunggu lahir kembali" : "10 pet unik  -  3D, 2D, pixel", tx, y + 86, Mathx.Mix(c, Color.White, 200));
            }
            Gfx.Text("Ketuk untuk masuk  >", tx, y + h - 26, Mathx.Mix(c, Color.White, 230));
        }

        /// <summary>Titik halaman + panah berdenyut di tepi + teks petunjuk geser.</summary>
        void DrawPageHint()
        {
            int y = TileY + TileH + 11;
            double pos = -(pageOff + dragDx) / Gfx.W; // 0..Pages-1
            int cx = Gfx.W / 2 - (Pages - 1) * 9;
            for (int i = 0; i < Pages; i++)
            {
                double near = 1 - Math.Min(1, Math.Abs(pos - i));
                int r = 3 + (int)(near * 2);
                Gfx.FillCircle(cx + i * 18, y, r, Mathx.Mix(Theme.TextDim, Color.White, (int)(near * 256)));
            }
            string hint = page == 0 ? "geser untuk menu lainnya" : "geser kembali ke menu utama";
            Gfx.Text(hint, cx + Pages * 18 + 2, y - Gfx.FontHeight / 2, Theme.TextDim);
            Gfx.TextRight(page == 0 ? "1 / 2" : "2 / 2", cx - 14, y - Gfx.FontHeight / 2, Theme.TextDim);

            // panah tepi: berdenyut menunjukkan masih ada halaman
            int pulse = Math.Abs(Mathx.ISin((int)(Age / 2)) * 6 >> 10);
            int ay = TileY + TileH / 2;
            if (page < Pages - 1) EdgeArrow(Gfx.W - 9 - pulse, ay, 1, arrowPressed == 1);
            if (page > 0) EdgeArrow(9 + pulse, ay, -1, arrowPressed == -1);
        }

        static void EdgeArrow(int x, int y, int dir, bool down)
        {
            Color c = down ? Theme.Accent : Mathx.Scale(Color.White, 200);
            Gfx.FillTriangle(x + dir * 6, y, x - dir * 4, y - 12, x - dir * 4, y + 12, c);
            Gfx.FillTriangle(x + dir * 6 - dir * 7, y, x - dir * 11, y - 9, x - dir * 11, y + 9, Mathx.Scale(c, 130));
        }

        void DrawTile(int i, int x, int y, bool down)
        {
            Color c = Colors[i];
            int o = down ? 3 : 0;
            int lift = down ? 0 : (int)(Mathx.ISin((int)Age / 2 + i * 200) * 3 >> 10);
            y += o - lift;
            x += o;
            int w = TileW - o * 2, h = TileH - o * 2;
            Gfx.FillRound(x + 3, y + 5, w, h, 14, Color.FromArgb(0, 0, 0));
            Gfx.FillRound(x, y, w, h, 14, Mathx.Mix(c, Color.White, 90));
            Gfx.FillRound(x + 2, y + 2, w - 4, h - 4, 12, Mathx.Scale(c, down ? 255 : 200));
            Gfx.FillRound(x + 2, y + 2, w - 4, h / 2, 12, Mathx.Mix(Mathx.Scale(c, 200), Color.White, 40));
            Gfx.Fill(x + 2, y + h / 2 - 10, w - 4, 12, Mathx.Scale(c, down ? 255 : 200));

            int cx = x + w / 2, cy = y + 56;
            Gfx.FillCircle(cx, cy, 36, Mathx.Scale(c, 110));
            switch (i)
            {
                case 0: Icons.Weather(cx, cy, Age); break;
                case 1: Icons.Gamepad(cx, cy, Age); break;
                case 2: Icons.Spectrum(cx, cy, Age); break;
                case 3: Icons.Info(cx, cy, Age); break;
            }
            Gfx.TextCenter(Titles[i], cx, y + h - 46, Color.White);
            Gfx.TextCenter(Subs[i], cx, y + h - 28, Mathx.Mix(c, Color.White, 180));
        }
    }

    /// <summary>Ikon yang digambar dengan primitif (tanpa aset bitmap).</summary>
    internal static class Icons
    {
        public static void Weather(int cx, int cy, long t)
        {
            int sx = cx - 8, sy = cy - 8;
            int a = (int)(t / 6);
            for (int k = 0; k < 8; k++)
            {
                int ang = a + k * 128;
                int x1 = sx + (Mathx.ICos(ang) * 16 >> 10), y1 = sy + (Mathx.ISin(ang) * 16 >> 10);
                int x2 = sx + (Mathx.ICos(ang) * 23 >> 10), y2 = sy + (Mathx.ISin(ang) * 23 >> 10);
                Gfx.Line(x1, y1, x2, y2, Color.FromArgb(255, 220, 60), 2);
            }
            Gfx.FillCircle(sx, sy, 12, Color.FromArgb(255, 210, 40));
            int dx = Mathx.ISin((int)(t / 4)) * 3 >> 10;
            Color cl = Color.FromArgb(240, 245, 255);
            Gfx.FillCircle(cx + 2 + dx, cy + 8, 11, cl);
            Gfx.FillCircle(cx + 14 + dx, cy + 12, 8, cl);
            Gfx.FillCircle(cx - 8 + dx, cy + 13, 7, cl);
            Gfx.Fill(cx - 8 + dx, cy + 13, 22, 8, cl);
        }

        public static void Gamepad(int cx, int cy, long t)
        {
            Color body = Color.FromArgb(230, 230, 245);
            Gfx.FillRound(cx - 26, cy - 12, 52, 26, 12, body);
            Gfx.FillCircle(cx - 18, cy + 10, 9, body);
            Gfx.FillCircle(cx + 18, cy + 10, 9, body);
            Color d = Color.FromArgb(60, 60, 80);
            Gfx.Fill(cx - 22, cy - 2, 14, 4, d);
            Gfx.Fill(cx - 17, cy - 7, 4, 14, d);
            bool blink = (t / 400) % 2 == 0;
            Gfx.FillCircle(cx + 13, cy - 3, 3, blink ? Theme.Bad : Mathx.Scale(Theme.Bad, 140));
            Gfx.FillCircle(cx + 20, cy + 3, 3, !blink ? Theme.Good : Mathx.Scale(Theme.Good, 140));
        }

        public static void Spectrum(int cx, int cy, long t)
        {
            for (int k = 0; k < 7; k++)
            {
                int h = 8 + Math.Abs(Mathx.ISin((int)(t / 3) + k * 150) * 22 >> 10);
                int x = cx - 24 + k * 7;
                Gfx.Fill(x, cy + 16 - h, 5, h, Mathx.Hsv(k * 30 + (int)(t / 20), 220, 255));
            }
        }

        public static void Egg(int cx, int cy, long t)
        {
            int wob = Mathx.ISin((int)(t * 3)) * 3 >> 10;
            Gfx.FillEllipse(cx - 20 + wob, cy - 28, 40, 54, Color.FromArgb(255, 240, 220));
            Gfx.FillCircle(cx + 6 + wob, cy - 4, 5, Color.FromArgb(255, 110, 170));
            Gfx.FillCircle(cx - 8 + wob, cy + 10, 4, Color.FromArgb(120, 200, 255));
        }

        public static void Info(int cx, int cy, long t)
        {
            int r = 22 + (Mathx.ISin((int)(t / 3)) * 2 >> 10);
            Gfx.FillCircle(cx, cy, r, Color.White);
            Gfx.FillCircle(cx, cy - 10, 4, Theme.Info);
            Gfx.Fill(cx - 3, cy - 3, 7, 17, Theme.Info);
        }
    }
}
