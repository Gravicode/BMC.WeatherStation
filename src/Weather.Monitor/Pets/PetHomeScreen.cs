using System;
using System.Drawing;
using Weather.Monitor.Core;

namespace Weather.Monitor.Pets
{
    /// <summary>
    /// Rumah pet: kamar + pet yang hidup, bar kebutuhan, 8 aksi (makan, minum, mandi, tidur, main,
    /// jalan-jalan, obat, info). Usap pet untuk membuatnya senang; ketuk kotoran untuk membersihkan.
    /// </summary>
    internal class PetHomeScreen : Screen
    {
        const int StatY = Ui.HeaderH + 2, RoomTop = 54, FloorY = 194, RoomBottom = 226, BarY = 226, Gy = 214;
        const int BtnW = 60;
        static readonly string[] Labels = { "Makan", "Minum", "Mandi", "Tidur", "Main", "Jalan", "Obat", "Info" };
        static readonly Color[] BtnColors =
        {
            Color.FromArgb(255, 140, 60), Color.FromArgb(60, 160, 255), Color.FromArgb(80, 210, 230), Color.FromArgb(130, 110, 255),
            Color.FromArgb(255, 90, 160), Color.FromArgb(70, 200, 110), Color.FromArgb(255, 80, 80), Color.FromArgb(150, 160, 190)
        };
        static readonly int[] PoopX = { 96, 384, 150, 330 };
        static readonly string[] Tips =
        {
            "Tip: usap pet untuk membuatnya senang",
            "Tip: Main & Jalan memberi koin untuk camilan",
            "Tip: ketuk chip x1 di atas untuk mempercepat waktu",
            "Tip: tidurkan pet saat energinya rendah",
            "Tip: pet yang dirawat baik hidup lebih lama"
        };

        enum Mode { Normal, Food, Bath, Info }

        readonly PetView view = new PetView { MinX = 80, MaxX = 400, Gy = Gy };
        Mode mode = Mode.Normal;
        int pressedBtn = -1;
        bool backPressed;
        bool stroking;
        int lastTX, lastTY;
        double strokeDist, scrubDist;
        long bathStart, bathFullAt;
        Stage prevStage;
        bool prevKnown;
        bool goneToMemorial;
        long confirmUntil;
        int infoPressed = -1;
        int foodPressed = -1;

        public static Screen Open()
        {
            PetGame.EnsureLoaded();
            PetGame.Tick();
            if (PetGame.Current == null) return new PetSelectScreen(false);
            if (PetGame.Current.Dead) return new PetMemorialScreen();
            return new PetHomeScreen();
        }

        Pet P => PetGame.Current;

        public override void Enter()
        {
            PetGame.Tick();
            if (P != null) { view.X = 240; prevStage = P.Stage; prevKnown = true; }
        }

        public override void Leave()
        {
            if (mode == Mode.Bath) PetGame.FinishBath();
            PetGame.Save();
        }

        // ------------------------------------------------------------ update

        public override void Update(int dt)
        {
            PetGame.Tick();
            var p = P;
            if (p == null) return;

            if (p.Dead)
            {
                if (!goneToMemorial) { goneToMemorial = true; Sound.Lose(); App.Replace(new PetMemorialScreen()); }
                return;
            }

            if (prevKnown && prevStage != p.Stage)
            {
                for (int i = 0; i < 14; i++) view.Emit(Fx.Sparkle, (int)view.X + Mathx.Rand(-60, 60), view.HeadTop(p) + Mathx.Rand(100), 1, p.Info.Accent);
                view.Start(PetAct.Happy, 1500);
            }
            prevStage = p.Stage;
            prevKnown = true;

            if (PetGame.Notices.Count > 0) App.Toast((string)PetGame.Notices.Dequeue(), p.Info.Accent, 3000);

            view.Wander = mode != Mode.Bath;
            view.Update(dt, p);

            if (mode == Mode.Bath)
            {
                if (Mathx.Rand(2) == 0) view.Emit(Fx.Drop, (int)view.X + Mathx.Rand(-40, 40), RoomTop + 30, 1, Color.FromArgb(150, 210, 255));
                if (p.Hygiene >= 99.5)
                {
                    if (bathFullAt == 0) bathFullAt = Hardware.Millis;
                    else if (Hardware.Millis - bathFullAt > 1200) EndBath();
                }
                if (Hardware.Millis - bathStart > 25000) EndBath();
            }
        }

        void EndBath()
        {
            if (mode != Mode.Bath) return;
            mode = Mode.Normal;
            view.Bathing = false;
            PetGame.FinishBath();
            for (int i = 0; i < 10; i++) view.Emit(Fx.Sparkle, (int)view.X + Mathx.Rand(-50, 50), view.HeadTop(P) + Mathx.Rand(90), 1, Color.White);
            view.Start(PetAct.Happy, 1200);
            Sound.Score();
            App.Toast(P.Name + " segar dan wangi!", Theme.Good);
        }

        // ------------------------------------------------------------ input

        public override void TouchDown(int x, int y)
        {
            var p = P;
            if (p == null) return;
            lastTX = x; lastTY = y;
            view.LookX = x < view.X - 30 ? -1 : (x > view.X + 30 ? 1 : 0);

            if (mode == Mode.Info) { infoPressed = InfoHit(x, y); if (infoPressed >= 0) Sound.Click(); return; }
            if (mode == Mode.Food)
            {
                foodPressed = FoodHit(x, y);
                if (foodPressed < 0) mode = Mode.Normal;
                else Sound.Click();
                return;
            }
            if (Ui.BackHit(x, y)) { backPressed = true; return; }
            if (SpeedHit(x, y)) { PetGame.CycleTimeScale(); Sound.Click(); App.Toast("Kecepatan waktu x" + PetGame.TimeScale, Theme.Accent); return; }
            if (y >= BarY) { pressedBtn = Math.Min(7, x / BtnW); Sound.Click(); return; }
            if (mode == Mode.Bath && BathDoneHit(x, y)) { EndBath(); return; }

            // kotoran
            for (int i = 0; i < p.Poop && i < PoopX.Length; i++)
                if (Math.Abs(x - PoopX[i]) < 22 && y > FloorY - 10)
                {
                    PetGame.CleanPoop();
                    for (int k = 0; k < 6; k++) view.Emit(Fx.Sparkle, PoopX[i] + Mathx.Rand(-14, 14), Gy - 10 + Mathx.Rand(-10, 10), 1, Color.White);
                    Sound.Play(1400, 30, 1800, 40);
                    return;
                }

            if (view.Hit(x, y, p))
            {
                if (p.Stage == Stage.Egg)
                {
                    PetGame.WarmEgg();
                    view.Start(PetAct.Hatch, 400);
                    view.Emit(Fx.Heart, x, y - 10, 1, Color.FromArgb(255, 150, 90));
                    Sound.Tone(500 + (int)(P.AgeSec * 10) % 400, 30);
                    return;
                }
                stroking = true;
                strokeDist = 0;
                if (mode == Mode.Bath) view.Emit(Fx.Bubble, x, y, 2, Color.White);
            }
        }

        public override void TouchMove(int x, int y)
        {
            var p = P;
            if (p == null) return;
            int dx = x - lastTX, dy = y - lastTY;
            double d = Math.Sqrt(dx * dx + dy * dy);
            lastTX = x; lastTY = y;
            view.LookX = x < view.X - 30 ? -1 : (x > view.X + 30 ? 1 : 0);

            if (pressedBtn >= 0 && y < BarY - 10) pressedBtn = -1;
            if (!stroking) return;
            if (!view.Hit(x, y, p)) return;

            if (mode == Mode.Bath)
            {
                scrubDist += d;
                if (scrubDist > 12)
                {
                    scrubDist = 0;
                    PetGame.Scrub(1.6);
                    view.Emit(Fx.Bubble, x, y, 1, Color.White);
                    if (Mathx.Rand(4) == 0) Sound.Tone(1500 + Mathx.Rand(600), 10);
                }
                return;
            }

            if (p.Asleep) return;
            strokeDist += d;
            if (strokeDist > 45)
            {
                strokeDist = 0;
                PetGame.Stroke();
                if (view.Act == PetAct.None || view.Act == PetAct.Stroke) view.Start(PetAct.Stroke, 700);
                view.Emit(Fx.Heart, x, y - 10, 1, Color.FromArgb(255, 90, 150));
                Sound.Tone(1100 + Mathx.Rand(400), 18);
            }
        }

        public override void TouchUp(int x, int y)
        {
            stroking = false;
            if (mode == Mode.Info)
            {
                int h = InfoHit(x, y);
                if (h >= 0 && h == infoPressed) InfoAction(h);
                infoPressed = -1;
                return;
            }
            if (mode == Mode.Food)
            {
                int h = FoodHit(x, y);
                if (h >= 0 && h == foodPressed) { mode = Mode.Normal; DoFood(h); }
                foodPressed = -1;
                return;
            }
            if (backPressed) { backPressed = false; if (Ui.BackHit(x, y)) App.Back(); return; }
            int b = pressedBtn;
            pressedBtn = -1;
            if (b >= 0 && y >= BarY - 10 && Math.Min(7, x / BtnW) == b) DoAction(b);
        }

        void Refuse(string msg)
        {
            if (msg == null) return;
            var p = P;
            if (p != null && !p.Asleep && p.Stage != Stage.Egg) view.Start(PetAct.Refuse, 700);
            Sound.Hit();
            App.Toast(msg, Theme.Warn);
        }

        void DoAction(int i)
        {
            var p = P;
            if (p == null) return;
            string msg;
            if (mode == Mode.Bath && i != 2) { App.Toast("Selesaikan mandi dulu", Theme.Warn); return; }
            switch (i)
            {
                case 0:
                    if (p.Stage == Stage.Egg || p.Asleep) { Refuse(p.Stage == Stage.Egg ? "Masih telur. Tunggu menetas!" : "Sstt... " + p.Name + " sedang tidur"); return; }
                    mode = Mode.Food;
                    break;
                case 1:
                    if (PetGame.Drink(out msg)) { view.Start(PetAct.Drink, 1700); Sound.Play(600, 40, 500, 40, 600, 40, 500, 40); App.Toast(msg, Theme.Accent); }
                    else Refuse(msg);
                    break;
                case 2:
                    if (mode == Mode.Bath) { EndBath(); return; }
                    if (!PetGame.CanBath(out msg)) { Refuse(msg); return; }
                    mode = Mode.Bath;
                    view.Bathing = true;
                    bathStart = Hardware.Millis;
                    bathFullAt = 0;
                    App.Toast("Gosok-gosok " + p.Name + " dengan jarimu!", Theme.Accent);
                    break;
                case 3:
                    if (PetGame.ToggleSleep(out msg)) { Sound.Play(p.Asleep ? 523 : 784, 80, p.Asleep ? 392 : 1046, 120); view.ClearParticles(); App.Toast(msg, Theme.Accent); }
                    else Refuse(msg);
                    break;
                case 4:
                    if (PetGame.CanPlay(out msg)) App.Push(new PetPlayScreen());
                    else Refuse(msg);
                    break;
                case 5:
                    if (PetGame.CanPlay(out msg)) App.Push(new PetWalkScreen());
                    else Refuse(msg);
                    break;
                case 6:
                    if (PetGame.Medicine(out msg)) { view.Start(PetAct.Medicine, 1600); Sound.Play(400, 60, 300, 120); App.Toast(msg, Theme.Good); }
                    else Refuse(msg);
                    break;
                case 7:
                    mode = Mode.Info;
                    confirmUntil = 0;
                    break;
            }
        }

        void DoFood(int which)
        {
            string msg;
            bool ok = which == 0 ? PetGame.Feed(out msg) : PetGame.Snack(out msg);
            if (ok)
            {
                view.Start(which == 0 ? PetAct.Eat : PetAct.Snack, 1900);
                Sound.Play(800, 30, 0, 120, 800, 30, 0, 120, 800, 30);
                App.Toast(msg, Theme.Good);
            }
            else Refuse(msg);
        }

        // ------------------------------------------------------------ hit area

        static bool SpeedHit(int x, int y) => y < Ui.HeaderH && x >= Gfx.W - 176 && x < Gfx.W - 126;
        static bool BathDoneHit(int x, int y) => x >= Gfx.W - 96 && y >= RoomTop + 6 && y < RoomTop + 36;

        // popup makanan: dua kartu di atas tombol Makan
        static int FoodHit(int x, int y)
        {
            if (y < BarY - 56 || y > BarY - 8) return -1;
            if (x >= 6 && x < 166) return 0;
            if (x >= 172 && x < 332) return 1;
            return -1;
        }

        const int IX = 30, IY = 40, IW = 420, IH = 222;

        int InfoHit(int x, int y)
        {
            int by = IY + IH - 40;
            if (y < by || y > by + 32) return -1;
            if (x >= IX + 12 && x < IX + 112) return 0;          // tutup
            if (x >= IX + 122 && x < IX + 232) return 1;         // kecepatan
            if (x >= IX + 242 && x < IX + IW - 12) return 2;     // adopsi baru
            return -1;
        }

        void InfoAction(int h)
        {
            switch (h)
            {
                case 0: mode = Mode.Normal; break;
                case 1: PetGame.CycleTimeScale(); break;
                case 2:
                    if (Hardware.Millis < confirmUntil)
                    {
                        PetGame.Save();
                        App.Replace(new PetSelectScreen(false));
                    }
                    else confirmUntil = Hardware.Millis + 3000;
                    break;
            }
        }

        // ------------------------------------------------------------ gambar

        public override void Draw()
        {
            var p = P;
            if (p == null) { Gfx.Background(); return; }
            bool dark = p.Asleep;
            long t = view.Time;

            PetRoom.Draw(p.Species, RoomTop, FloorY, RoomBottom, dark, t);

            // kotoran
            for (int i = 0; i < p.Poop && i < PoopX.Length; i++) Poop(PoopX[i], Gy - 2, t + i * 300);

            if (mode == Mode.Bath) Shower((int)view.X, t);
            view.Draw(p, PetRoom.ShadowColor(p.Species, dark));

            // gelembung pikiran
            string need = PetGame.Urgent(p);
            if (need != null && !p.Asleep && view.Idle && mode == Mode.Normal) Thought(p, need, t);

            // petunjuk
            if (p.Stage == Stage.Egg)
            {
                Gfx.FillRound(120, RoomTop + 8, 240, 34, 8, Mathx.Scale(Theme.Header, 220));
                Gfx.TextCenter("Ketuk telur untuk menghangatkannya!", 240, RoomTop + 11, Theme.Text);
                Ui.Bar(140, RoomTop + 29, 200, 7, p.AgeSec / Pet.EggEnd, p.Info.Accent);
            }
            else if (mode == Mode.Bath)
            {
                Gfx.FillRound(8, RoomTop + 6, 220, 30, 8, Mathx.Scale(Theme.Header, 220));
                Gfx.Text("Gosok! Bersih " + (int)p.Hygiene + "%", 16, RoomTop + 8, Theme.Text);
                Ui.Bar(16, RoomTop + 25, 200, 6, p.Hygiene / 100, Color.FromArgb(80, 210, 230));
                Gfx.FillRound(Gfx.W - 96, RoomTop + 6, 88, 30, 8, Theme.Good);
                Gfx.TextCenter("Selesai", Gfx.W - 52, RoomTop + 13, Color.White);
            }
            else if (p.Asleep)
                Gfx.TextCenter("Zzz... ketuk Tidur untuk membangunkan", 240, RoomBottom - 20, Color.FromArgb(150, 160, 200));
            else if (view.Idle && (t / 7000) % 3 == 2)
                Gfx.TextCenter(Tips[(int)(t / 21000) % Tips.Length], 240, RoomBottom - 20, Mathx.Scale(Theme.Text, 200));

            DrawStats(p, t);
            DrawBar(p);
            DrawHeader(p);

            if (mode == Mode.Food) DrawFoodMenu(p, t);
            if (mode == Mode.Info) DrawInfo(p);
        }

        void DrawHeader(Pet p)
        {
            Ui.Header(p.Name + "  -  " + SpeciesInfo.StageName(p.Stage), p.Info.Accent, backPressed);
            // koin
            int cx = Gfx.W - 238;
            Gfx.FillRound(cx, 5, 58, 22, 8, Theme.PanelHi);
            Gfx.FillCircle(cx + 12, 16, 7, Theme.Warn);
            Gfx.Fill(cx + 11, 12, 2, 8, Color.FromArgb(190, 130, 20));
            Gfx.Text(p.Coins.ToString(), cx + 24, 16 - Gfx.FontHeight / 2, Theme.Warn);
            // kecepatan waktu
            int sx = Gfx.W - 176;
            Gfx.FillRound(sx, 5, 48, 22, 8, PetGame.TimeScale > 1 ? Theme.Accent2 : Theme.PanelHi);
            Gfx.TextCenter("x" + PetGame.TimeScale, sx + 24, 16 - Gfx.FontHeight / 2, Color.White);
        }

        readonly double[] statVals = new double[6];
        static readonly Color[] StatColors = { BtnColors[0], BtnColors[1], Theme.Warn, BtnColors[2], BtnColors[4], Theme.Good };

        void DrawStats(Pet p, long t)
        {
            Gfx.Fill(0, StatY - 2, Gfx.W, RoomTop - StatY + 2, Theme.Header);
            var v = statVals;
            v[0] = p.Hunger; v[1] = p.Thirst; v[2] = p.Energy; v[3] = p.Hygiene; v[4] = p.Happy; v[5] = p.Health;
            var c = StatColors;
            bool egg = p.Stage == Stage.Egg;
            for (int i = 0; i < 6; i++)
            {
                int x = i * 80 + 4;
                double val = egg ? 100 : v[i];
                bool low = val < 25;
                Color cc = low && (t / 300) % 2 == 0 ? Theme.Bad : c[i];
                StatIcon(i, x + 7, StatY + 9, cc);
                Ui.Bar(x + 17, StatY + 5, 56, 8, val / 100, cc);
            }
        }

        static void StatIcon(int i, int x, int y, Color c)
        {
            switch (i)
            {
                case 0: Gfx.FillCircle(x - 1, y - 1, 5, c); Gfx.Line(x + 2, y + 2, x + 6, y + 6, Color.White, 2); break;
                case 1: Gfx.FillCircle(x, y + 2, 4, c); Gfx.FillTriangle(x - 4, y + 2, x + 4, y + 2, x, y - 6, c); break;
                case 2: Gfx.FillTriangle(x + 2, y - 7, x - 4, y + 1, x + 1, y + 1, c); Gfx.FillTriangle(x - 1, y - 1, x + 4, y - 1, x - 2, y + 7, c); break;
                case 3: Gfx.Circle(x - 2, y + 1, 4, c); Gfx.Circle(x + 3, y - 3, 3, c); Gfx.FillCircle(x + 4, y + 4, 2, c); break;
                case 4:
                    Gfx.FillCircle(x - 3, y - 2, 3, c); Gfx.FillCircle(x + 3, y - 2, 3, c);
                    Gfx.FillTriangle(x - 6, y - 1, x + 6, y - 1, x, y + 6, c); break;
                default: Gfx.Fill(x - 2, y - 6, 4, 12, c); Gfx.Fill(x - 6, y - 2, 12, 4, c); break;
            }
        }

        void DrawBar(Pet p)
        {
            Gfx.Fill(0, BarY, Gfx.W, Gfx.H - BarY, Theme.Header);
            Gfx.HGradient(0, BarY, Gfx.W, 2, p.Info.Accent, Mathx.Scale(p.Info.Accent, 60), 12);
            for (int i = 0; i < 8; i++)
            {
                int x = i * BtnW;
                bool down = pressedBtn == i;
                bool active = (i == 3 && p.Asleep) || (i == 2 && mode == Mode.Bath) || (i == 7 && mode == Mode.Info) || (i == 0 && mode == Mode.Food);
                Color c = BtnColors[i];
                bool disabled = p.Stage == Stage.Egg && i != 7;
                Color face = disabled ? Theme.Panel : (down || active ? c : Mathx.Scale(c, 90));
                Gfx.FillRound(x + 3, BarY + 4 + (down ? 1 : 0), BtnW - 6, 40, 8, face);
                Color ic = disabled ? Theme.TextDim : Color.White;
                ActionIcon(i, x + BtnW / 2, BarY + 17 + (down ? 1 : 0), ic, face);
                Gfx.TextCenter(Labels[i], x + BtnW / 2, BarY + 27 + (down ? 1 : 0), ic);
                // tanda perhatian pada aksi yang dibutuhkan
                if (!disabled && Needs(p, i)) Gfx.FillCircle(x + BtnW - 10, BarY + 9, 4, Theme.Bad);
            }
        }

        static bool Needs(Pet p, int i)
        {
            switch (i)
            {
                case 0: return p.Hunger < 25;
                case 1: return p.Thirst < 25;
                case 2: return p.Hygiene < 25;
                case 3: return p.Energy < 15 && !p.Asleep;
                case 4: return p.Happy < 25;
                case 6: return p.Sick;
                default: return false;
            }
        }

        static void ActionIcon(int i, int cx, int cy, Color c, Color bg)
        {
            switch (i)
            {
                case 0: // paha ayam
                    Gfx.FillCircle(cx - 2, cy - 2, 6, c);
                    Gfx.Line(cx + 2, cy + 2, cx + 7, cy + 7, c, 3);
                    Gfx.FillCircle(cx + 8, cy + 6, 2, c);
                    Gfx.FillCircle(cx + 6, cy + 8, 2, c);
                    break;
                case 1: // gelas
                    Gfx.Rect(cx - 5, cy - 7, 11, 15, c);
                    Gfx.Fill(cx - 4, cy - 1, 9, 8, c);
                    Gfx.Line(cx + 3, cy - 10, cx + 1, cy, c, 2);
                    break;
                case 2: // gelembung
                    Gfx.Circle(cx - 3, cy + 2, 5, c);
                    Gfx.Circle(cx + 5, cy - 3, 4, c);
                    Gfx.Circle(cx + 4, cy + 6, 2, c);
                    break;
                case 3: // bulan sabit
                    Gfx.FillCircle(cx, cy, 7, c);
                    Gfx.FillCircle(cx + 4, cy - 3, 6, bg);
                    break;
                case 4: // bola
                    Gfx.FillCircle(cx, cy, 7, c);
                    Gfx.Line(cx - 7, cy, cx + 7, cy, bg);
                    Gfx.Arc(cx - 9, cy, 7, -40, 80, bg, 1);
                    Gfx.Arc(cx + 9, cy, 7, 140, 80, bg, 1);
                    break;
                case 5: // jejak kaki
                    Gfx.FillEllipse(cx - 8, cy - 2, 6, 9, c);
                    Gfx.FillEllipse(cx + 2, cy - 8, 6, 9, c);
                    break;
                case 6: // kapsul
                    Gfx.FillRound(cx - 8, cy - 3, 9, 7, 3, c);
                    Gfx.FillRound(cx, cy - 3, 9, 7, 3, Mathx.Scale(c, 170));
                    break;
                default: // info
                    Gfx.Circle(cx, cy, 7, c);
                    Gfx.Fill(cx - 1, cy - 1, 3, 6, c);
                    Gfx.Fill(cx - 1, cy - 4, 3, 2, c);
                    break;
            }
        }

        static void Poop(int x, int y, long t)
        {
            Color b = Color.FromArgb(130, 80, 40), l = Color.FromArgb(170, 110, 60);
            Gfx.FillEllipse(x - 13, y - 8, 26, 10, b);
            Gfx.FillEllipse(x - 9, y - 15, 18, 9, l);
            Gfx.FillEllipse(x - 5, y - 21, 10, 8, b);
            Gfx.FillTriangle(x - 2, y - 20, x + 3, y - 20, x + 2, y - 25, b);
            Gfx.FillCircle(x - 3, y - 12, 1, Color.White);
            // garis bau bergelombang
            Color s = Color.FromArgb(150, 170, 110);
            for (int k = -1; k <= 1; k++)
            {
                int ox = x + k * 8, w = Mathx.ISin((int)(t / 3) + k * 200) * 2 >> 10;
                Gfx.Line(ox + w, y - 28, ox - w, y - 34, s);
                Gfx.Line(ox - w, y - 34, ox + w, y - 40, s);
            }
        }

        static void Shower(int x, long t)
        {
            Color pipe = Color.FromArgb(170, 180, 200);
            Gfx.Fill(x - 3, RoomTop, 6, 18, pipe);
            Gfx.FillRound(x - 26, RoomTop + 16, 52, 10, 4, pipe);
            Color w = Color.FromArgb(150, 210, 255);
            for (int i = 0; i < 9; i++)
            {
                int dx = -22 + i * 5 + (i % 2) * 2;
                int len = Gy - RoomTop - 40;
                int off = (int)((t / 3 + i * 37) % 28);
                for (int y = RoomTop + 30 + off; y < RoomTop + 30 + len; y += 28)
                    Gfx.Line(x + dx + (dx / 4), y, x + dx + (dx / 4), y + 9, w);
            }
        }

        void Thought(Pet p, string text, long t)
        {
            int hx = (int)view.X + (int)(46 * view.Scale(p)) * (view.X > 300 ? -1 : 1);
            int hy = view.HeadTop(p) - 16 + (Mathx.ISin((int)(t / 4)) * 3 >> 10);
            if (hy < RoomTop + 20) hy = RoomTop + 20;
            int w = Gfx.TextWidth(text) + 20;
            int bx = hx - w / 2;
            if (bx < 4) bx = 4;
            if (bx + w > Gfx.W - 4) bx = Gfx.W - 4 - w;
            int tx = view.X > 300 ? hx + 14 : hx - 14;
            Gfx.FillCircle(tx, hy + 22, 3, Color.White);
            Gfx.FillCircle((tx + (int)view.X) / 2 + (view.X > 300 ? 6 : -6), hy + 30, 2, Color.White);
            Gfx.FillRound(bx, hy - 10, w, 24, 11, Color.White);
            Gfx.TextCenter(text, bx + w / 2, hy + 2 - Gfx.FontHeight / 2, (t / 400) % 2 == 0 ? Theme.Bad : Color.FromArgb(60, 40, 60));
        }

        void DrawFoodMenu(Pet p, long t)
        {
            var info = p.Info;
            for (int k = 0; k < 2; k++)
            {
                int x = 6 + k * 166, y = BarY - 56;
                bool down = foodPressed == k;
                Gfx.FillRound(x + 2, y + 3, 160, 48, 10, Color.Black);
                Gfx.FillRound(x, y + (down ? 2 : 0), 160, 48, 10, down ? BtnColors[0] : Theme.PanelHi);
                Items.Draw(k == 0 ? 0 : 1, p.Species, x + 24, y + 24 + (down ? 2 : 0), 12, t);
                Gfx.Text(k == 0 ? "Makanan" : "Camilan (1 koin)", x + 44, y + 6 + (down ? 2 : 0), Theme.TextDim);
                Gfx.Text(k == 0 ? info.Food : info.Snack, x + 44, y + 24 + (down ? 2 : 0), Color.White);
            }
        }

        void DrawInfo(Pet p)
        {
            var info = p.Info;
            Gfx.FillRound(IX + 3, IY + 4, IW, IH, 12, Color.Black);
            Gfx.FillRound(IX, IY, IW, IH, 12, info.Accent);
            Gfx.FillRound(IX + 2, IY + 2, IW - 4, IH - 4, 11, Theme.Panel);
            Gfx.TextShadow(p.Name + " (" + info.Kind + ")", IX + 14, IY + 8, Color.White);
            Gfx.TextRight("Gen " + p.Generation, IX + IW - 14, IY + 8, Theme.Warn);

            int x1 = IX + 14, x2 = IX + 220, y = IY + 32, lh = 17;
            Row(x1, y, "Tahap", SpeciesInfo.StageName(p.Stage)); Row(x2, y, "Umur", p.AgeText()); y += lh;
            Row(x1, y, "Sifat", Personality.Names[p.Personality]); Row(x2, y, "", Personality.Desc[p.Personality]); y += lh;
            Row(x1, y, "Berat", p.Weight.ToString("F1") + " kg"); Row(x2, y, "Gaya", info.Style); y += lh;
            Row(x1, y, "Diberi makan", p.TimesFed + "x"); Row(x2, y, "Bermain", p.TimesPlayed + "x"); y += lh;
            Row(x1, y, "Jalan-jalan", p.Walks + "x"); Row(x2, y, "Kesalahan", p.CareMistakes.ToString()); y += lh;
            Row(x1, y, "Waktu", "x" + PetGame.TimeScale + (PetGame.TimeScale == 1 ? " (nyata)" : " (cepat)")); y += lh;
            Gfx.Text("Simpan: " + PetStorage.Status, x1, y, PetStorage.Available ? Theme.Good : Theme.Warn); y += lh;
            string anc = "Silsilah: ";
            if (PetGame.Ancestors.Count == 0) anc += "generasi pertama";
            for (int i = 0; i < PetGame.Ancestors.Count && i < 2; i++)
            {
                var a = (Ancestor)PetGame.Ancestors[i];
                anc += (i > 0 ? ", " : "") + a.Name + " (G" + a.Generation + ")";
            }
            Gfx.Text(anc, x1, y, Theme.TextDim);

            int by = IY + IH - 40;
            InfoBtn(IX + 12, by, 100, "Tutup", Theme.PanelHi, infoPressed == 0);
            InfoBtn(IX + 122, by, 110, "Waktu x" + PetGame.TimeScale, Theme.Accent2, infoPressed == 1);
            bool confirm = Hardware.Millis < confirmUntil;
            InfoBtn(IX + 242, by, IW - 254, confirm ? "Yakin? Ketuk lagi" : "Lepas & Adopsi Baru", confirm ? Theme.Bad : Mathx.Scale(Theme.Bad, 150), infoPressed == 2);
        }

        static void Row(int x, int y, string k, string v)
        {
            if (k.Length > 0) Gfx.Text(k, x, y, Theme.TextDim);
            Gfx.Text(v, x + (k.Length > 0 ? 92 : 0), y, Theme.Text);
        }

        static void InfoBtn(int x, int y, int w, string label, Color c, bool down)
        {
            Gfx.FillRound(x, y + (down ? 2 : 0), w, 30, 8, down ? Mathx.Mix(c, Color.White, 60) : c);
            Gfx.TextCenter(label, x + w / 2, y + 8 + (down ? 2 : 0), Color.White);
        }
    }
}
