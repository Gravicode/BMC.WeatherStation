using System;
using System.Drawing;
using Weather.Monitor.Core;

namespace Weather.Monitor.Pets
{
    internal enum PetAct { None, Eat, Snack, Drink, Happy, Refuse, Medicine, Quirk, Stroke, Hatch }

    /// <summary>Jenis partikel efek.</summary>
    internal static class Fx
    {
        public const int Heart = 0, Z = 1, Note = 2, Bubble = 3, Sparkle = 4, Crumb = 5, Fire = 6, Drop = 7, Smoke = 8, Coin = 9;
    }

    /// <summary>
    /// Tampilan hidup seekor pet: posisi, jalan-jalan sendiri, kedip, napas, ekspresi sesuai mood,
    /// animasi aksi (makan, minum, senang, menolak, obat), quirk khas tiap spesies, dan partikel.
    /// </summary>
    internal class PetView
    {
        public double X = 240;
        public int Gy = 200;
        public double BaseScale = 1;
        public int MinX = 70, MaxX = 410;
        public bool Wander = true;
        public bool ForceWalk;
        public int Face = 1;
        public int LookX;
        public bool Bathing;
        /// <summary>Wujud roh (layar kenangan): mata terpejam damai + lingkaran cahaya.</summary>
        public bool Spirit;
        public PetAct Act;
        public int Lift;

        long t, actT;
        int actDur;
        double targetX = 240;
        long nextWander = 1500, blinkUntil, nextBlink = 2000, nextQuirk = 7000, nextAmbient = 1000;
        Species lastSpecies;

        // partikel
        const int N = 56;
        readonly double[] px = new double[N], py = new double[N], vx = new double[N], vy = new double[N];
        readonly int[] life = new int[N], maxLife = new int[N], kind = new int[N], size = new int[N];
        readonly Color[] col = new Color[N];

        public long Time => t;
        public bool Idle => Act == PetAct.None;

        public static double StageScale(Stage s)
        {
            switch (s)
            {
                case Stage.Egg: return 0.75;
                case Stage.Baby: return 0.5;
                case Stage.Child: return 0.65;
                case Stage.Teen: return 0.82;
                case Stage.Elder: return 0.95;
                default: return 1.0;
            }
        }

        public double Scale(Pet p) => BaseScale * StageScale(p.Stage);

        public void Start(PetAct a, int durMs)
        {
            Act = a;
            actT = t;
            actDur = durMs;
        }

        public int ActElapsed => (int)(t - actT);

        /// <summary>Titik tertinggi kepala (untuk gelembung pikiran).</summary>
        public int HeadTop(Pet p) => Gy - Lift - (int)(110 * Scale(p));

        public bool Hit(int x, int y, Pet p)
        {
            double s = Scale(p);
            return Math.Abs(x - X) < 55 * s + 10 && y > Gy - Lift - 115 * s && y < Gy + 8;
        }

        static bool Floats(Species s) => s == Species.Alien || s == Species.Nebula || s == Species.Prisma;

        // ------------------------------------------------------------ update

        public void Update(int dt, Pet p)
        {
            t += dt;
            if (p == null) return;
            if (p.Species != lastSpecies) { lastSpecies = p.Species; nextQuirk = t + 5000; }
            if (actDur > 0 && t - actT > actDur) { Act = PetAct.None; actDur = 0; }

            Stage st = p.Stage;
            Mood mood = PetGame.MoodOf(p);
            double s = Scale(p);
            bool canMove = st != Stage.Egg && !p.Dead && !p.Asleep && mood != Mood.Sick && !Bathing;

            // jalan-jalan sendiri
            if (Wander && canMove && Act == PetAct.None)
            {
                if (t > nextWander)
                {
                    targetX = MinX + Mathx.Rand(Math.Max(1, MaxX - MinX));
                    int wait = p.Personality == 4 ? 2000 : (p.Personality == 2 ? 6000 : 3500);
                    nextWander = t + wait + Mathx.Rand(3000);
                }
                double speed = (mood == Mood.Sad ? 0.025 : 0.05) * (0.6 + s * 0.6);
                double d = targetX - X;
                if (Math.Abs(d) > 2)
                {
                    X += Math.Sign(d) * Math.Min(Math.Abs(d), speed * dt);
                    Face = d > 0 ? 1 : -1;
                }
            }
            else if (!Wander) targetX = X;

            // kedip
            if (t > nextBlink)
            {
                blinkUntil = t + 130;
                nextBlink = t + 1800 + Mathx.Rand(3500);
            }

            // quirk khas spesies
            if (canMove && Act == PetAct.None && t > nextQuirk && (mood == Mood.Normal || mood == Mood.Happy) && Wander)
            {
                nextQuirk = t + 9000 + Mathx.Rand(8000);
                StartQuirk(p);
            }
            if (Act == PetAct.Quirk) QuirkEffects(p, dt);

            // efek ambien
            if (t > nextAmbient)
            {
                nextAmbient = t + 900;
                int hx = (int)X + (int)(20 * s) * Face, hy = HeadTop(p) + (int)(10 * s);
                if (p.Asleep && !p.Dead) Emit(Fx.Z, hx, hy, 1, Color.FromArgb(220, 230, 255));
                else if (mood == Mood.Sick && Mathx.Rand(2) == 0) Emit(Fx.Drop, hx, hy + 6, 1, Color.FromArgb(120, 200, 255));
                else if (mood == Mood.Sad && Mathx.Rand(3) == 0) Emit(Fx.Drop, (int)X, hy + (int)(40 * s), 1, Color.FromArgb(120, 190, 255));
                else if (mood == Mood.Happy && Mathx.Rand(5) == 0) Emit(Fx.Heart, hx, hy, 1, Color.FromArgb(255, 90, 140));
                if (p.Species == Species.Nebula && st != Stage.Egg && !p.Dead) Emit(Fx.Sparkle, (int)X + Mathx.Rand(-40, 40), HeadTop(p) + Mathx.Rand(60), 1, p.Info.Accent);
            }

            // aksi makan: remah-remah
            if ((Act == PetAct.Eat || Act == PetAct.Snack) && ActElapsed > 450 && Mathx.Rand(6) == 0)
                Emit(Fx.Crumb, PetArt.P.MouthX, PetArt.P.MouthY, 1, Mathx.Mix(FoodColor(p.Species), Color.White, 40));
            if (Act == PetAct.Happy || Act == PetAct.Stroke)
                if (Mathx.Rand(5) == 0) Emit(Fx.Heart, (int)X + Mathx.Rand(-30, 30), HeadTop(p) + 10, 1, Color.FromArgb(255, 80 + Mathx.Rand(60), 150));

            UpdateParticles(dt);
        }

        void StartQuirk(Pet p)
        {
            int dur = 1600;
            switch (p.Species)
            {
                case Species.Dragon: Sound.Play(200, 60, 150, 90); break;
                case Species.Robot: Sound.Play(1200, 40, 1600, 40, 2000, 60); break;
                case Species.Bit: Sound.Play(988, 60, 1319, 140); break;
                case Species.Hero: dur = 2600; Sound.Play(523, 60, 784, 80, 1046, 120); break;
                case Species.Mochi: Sound.Play(700, 40, 900, 40); break;
                case Species.Dino: Sound.Play(180, 120, 140, 160); break;
                default: Sound.Play(880, 50, 1175, 70); break;
            }
            Start(PetAct.Quirk, dur);
        }

        void QuirkEffects(Pet p, int dt)
        {
            if (Mathx.Rand(3) != 0) return;
            var a = p.Info.Accent;
            int mx = PetArt.P.MouthX, my = PetArt.P.MouthY;
            switch (p.Species)
            {
                case Species.Dragon:
                    if (p.Stage >= Stage.Teen) EmitDir(Fx.Fire, mx, my, Face * 0.25, -0.02, Color.FromArgb(255, 200, 60));
                    else EmitDir(Fx.Smoke, mx, my, Face * 0.05, -0.04, Color.FromArgb(150, 150, 160));
                    break;
                case Species.Robot:
                case Species.Kitsune:
                case Species.Prisma:
                case Species.Nebula:
                    Emit(Fx.Sparkle, (int)X + Mathx.Rand(-40, 40), HeadTop(p) + Mathx.Rand(80), 1, a);
                    break;
                case Species.Bit:
                    if (ActElapsed < 200) Emit(Fx.Coin, (int)X, HeadTop(p), 1, Theme.Warn);
                    break;
                case Species.Alien:
                    Emit(Fx.Bubble, (int)X + Mathx.Rand(-30, 30), Gy - Lift - 20, 1, a);
                    break;
                case Species.Dino:
                case Species.Mochi:
                    Emit(Fx.Note, (int)X + Face * 30, HeadTop(p) + 10, 1, a);
                    break;
                case Species.Hero:
                    Emit(Fx.Sparkle, (int)X - Face * 30, Gy - Lift - 20, 1, Theme.Warn);
                    break;
            }
        }

        // ------------------------------------------------------------ gambar

        public void Draw(Pet p, Color shadow)
        {
            if (p == null) return;
            var P = PetArt.P;
            var info = p.Info;
            Stage st = p.Stage;
            Mood mood = PetGame.MoodOf(p);
            double s = Scale(p);
            int el = ActElapsed;

            // ketinggian: melayang, lompat senang, terbang
            int lift = 0;
            if (st != Stage.Egg && !p.Dead)
            {
                if (Floats(p.Species) && !p.Asleep) lift = (int)((12 + Mathx.ISin((int)(t / 3)) * 5.0 / 1024) * s);
                if (Act == PetAct.Happy || Act == PetAct.Stroke && p.Species == Species.Mochi)
                    lift += (int)(Math.Abs(Mathx.ISin((int)(el * 1024 / 520))) * 22.0 / 1024 * s);
                if (Act == PetAct.Quirk && (p.Species == Species.Hero && st >= Stage.Adult || p.Species == Species.Robot && st >= Stage.Teen))
                    lift += (int)(Math.Min(1.0, Math.Min(el, actDur - el) / 400.0) * 45 * s);
                if (Act == PetAct.Quirk && (p.Species == Species.Mochi || p.Species == Species.Bit))
                    lift += (int)(Math.Abs(Mathx.ISin((int)(el * 1024 / 600))) * 30.0 / 1024 * s);
                if (p.Species == Species.Mochi && (ForceWalk || IsMoving))
                    lift += (int)(Math.Abs(Mathx.ISin((int)(t * 1024 / 500))) * 8.0 / 1024 * s);
            }
            Lift = lift;

            // bayangan
            int sw = (int)(46 * s * (1 - Math.Min(0.6, lift / 120.0)));
            Gfx.FillEllipse((int)X - sw, Gy - (int)(5 * s) - 1, sw * 2, Math.Max(3, (int)(10 * s)), shadow);

            // pose
            P.Cx = (int)X;
            if (Act == PetAct.Refuse) P.Cx += Mathx.ISin(el * 6) * 6 >> 10;
            P.Gy = Gy;
            P.Lift = lift;
            P.S = s;
            double breath = p.Asleep ? 1600 : 900;
            double amp = p.Species == Species.Mochi ? 0.06 : 0.025;
            P.Sq = 1 + amp * Mathx.ISin((int)(t * 1024 / breath)) / 1024.0;
            if (p.Dead) P.Sq = 1;
            P.Face = Face;
            P.T = t;
            P.Stage = st;
            P.Mood = mood;
            P.LookX = LookX;
            P.Walking = ForceWalk || IsMoving;
            P.Special = Act == PetAct.Quirk || (Act == PetAct.Happy && (p.Species == Species.Robot || p.Species == Species.Hero && st >= Stage.Adult));
            if (p.Species == Species.Nebula && Act == PetAct.Happy) P.Special = true;

            Color main = info.Main, acc = info.Accent;
            if (st == Stage.Elder) { main = Mathx.Mix(main, Color.FromArgb(175, 175, 180), 80); }
            if (mood == Mood.Sick) main = Mathx.Mix(main, Color.FromArgb(150, 200, 120), 100);
            if (p.Dead) { main = Mathx.Mix(main, Color.FromArgb(200, 200, 210), 170); acc = Mathx.Mix(acc, Color.FromArgb(200, 200, 210), 170); }
            P.Main = main; P.Accent = acc;

            // telur
            if (st == Stage.Egg)
            {
                P.EggProgress = p.AgeSec / Pet.EggEnd;
                int freq = P.EggProgress > 0.7 ? 600 : 1800;
                bool wob = (t % freq) < 300 || Act == PetAct.Hatch;
                P.Shake = wob ? (Mathx.ISin((int)(t * 12)) * (Act == PetAct.Hatch ? 6 : 3) >> 10) : 0;
            }

            // ekspresi
            EyeState eyes = EyeState.Open;
            MouthState mouth = (p.Species == Species.Kitsune || p.Species == Species.Mochi) ? MouthState.Cat : MouthState.Smile;
            if (p.Dead) { eyes = Spirit ? EyeState.Closed : EyeState.Dead; mouth = Spirit ? MouthState.Smile : MouthState.Flat; }
            else if (p.Asleep) { eyes = EyeState.Closed; mouth = MouthState.Flat; }
            else if (Act == PetAct.Eat || Act == PetAct.Snack || Act == PetAct.Drink)
            {
                if (el < 450) { eyes = EyeState.Wide; mouth = MouthState.Grin; }
                else { eyes = Act == PetAct.Snack ? EyeState.Happy : EyeState.Closed; mouth = MouthState.Chew; }
            }
            else if (Act == PetAct.Refuse) { eyes = EyeState.Closed; mouth = MouthState.Frown; }
            else if (Act == PetAct.Medicine) { eyes = el < 600 ? EyeState.Wide : EyeState.Sad; mouth = el < 600 ? MouthState.O : MouthState.Frown; }
            else if (Act == PetAct.Happy || Act == PetAct.Stroke || Act == PetAct.Quirk) { eyes = EyeState.Happy; mouth = MouthState.Grin; }
            else if (Bathing) { eyes = EyeState.Happy; mouth = MouthState.Smile; }
            else if (mood == Mood.Sick) { eyes = EyeState.Dizzy; mouth = MouthState.Frown; }
            else if (mood == Mood.Sad) { eyes = EyeState.Sad; mouth = MouthState.Frown; }
            else if (mood == Mood.Happy && (t / 4000) % 3 == 0) { eyes = EyeState.Happy; }
            if (eyes == EyeState.Open && t < blinkUntil) eyes = EyeState.Closed;
            P.Eyes = eyes;
            P.Mouth = mouth;

            PetArt.Draw(p.Species);
            if (Spirit)
            {
                int hy = HeadTop(p) - 4, hw = (int)(24 * s) + 4;
                Gfx.FillEllipse((int)X - hw, hy - 5, hw * 2, 10, Color.FromArgb(255, 230, 120));
                Gfx.FillEllipse((int)X - hw + 4, hy - 2, hw * 2 - 8, 4, Color.FromArgb(60, 50, 90));
            }

            // item di mulut
            if (Act == PetAct.Eat || Act == PetAct.Snack || Act == PetAct.Drink || Act == PetAct.Medicine)
            {
                int which = Act == PetAct.Eat ? 0 : Act == PetAct.Snack ? 1 : Act == PetAct.Drink ? 2 : 3;
                double fall = Math.Min(1.0, el / 450.0);
                int ix = P.MouthX + Face * (int)(14 * s);
                int iy = (int)Mathx.Lerp(HeadTop(p) - 40, P.MouthY, Mathx.EaseOutCubic(fall));
                double left = el < 450 ? 1 : Math.Max(0, 1 - (el - 450) / (double)Math.Max(1, actDur - 700));
                int bites = (int)((1 - left) * 3.99);
                int r = (int)(Math.Max(6, 14 * s) * (1 - bites * 0.22));
                if (left > 0.05) Items.Draw(which, p.Species, ix, iy, r, t);
            }

            DrawParticles();
        }

        bool IsMoving => Math.Abs(targetX - X) > 2 && Wander;

        // ------------------------------------------------------------ partikel

        public void Emit(int k, int x, int y, int n, Color c)
        {
            for (int i = 0; i < n; i++)
                Spawn(k, x + Mathx.Rand(-4, 5), y + Mathx.Rand(-4, 5), Mathx.RandD(-0.03, 0.03), -Mathx.RandD(0.02, 0.06), c);
        }

        public void EmitDir(int k, int x, int y, double dx, double dy, Color c)
            => Spawn(k, x, y, dx + Mathx.RandD(-0.02, 0.02), dy + Mathx.RandD(-0.02, 0.02), c);

        void Spawn(int k, double x, double y, double dx, double dy, Color c)
        {
            int slot = -1;
            for (int i = 0; i < N; i++) if (life[i] <= 0) { slot = i; break; }
            if (slot < 0) slot = Mathx.Rand(N);
            px[slot] = x; py[slot] = y; vx[slot] = dx; vy[slot] = dy;
            kind[slot] = k; col[slot] = c;
            int l = k == Fx.Crumb ? 600 : k == Fx.Fire ? 700 : k == Fx.Z ? 1800 : k == Fx.Bubble ? 1500 : 1200;
            life[slot] = maxLife[slot] = l;
            size[slot] = k == Fx.Bubble ? Mathx.Rand(3, 8) : Mathx.Rand(2, 5);
            if (k == Fx.Crumb) { vx[slot] = Mathx.RandD(-0.08, 0.08); vy[slot] = -Mathx.RandD(0.05, 0.12); }
            if (k == Fx.Drop) { vy[slot] = 0.01; vx[slot] = 0; }
        }

        public void ClearParticles()
        {
            for (int i = 0; i < N; i++) life[i] = 0;
        }

        void UpdateParticles(int dt)
        {
            for (int i = 0; i < N; i++)
            {
                if (life[i] <= 0) continue;
                life[i] -= dt;
                px[i] += vx[i] * dt;
                py[i] += vy[i] * dt;
                switch (kind[i])
                {
                    case Fx.Crumb: vy[i] += 0.0006 * dt; break;
                    case Fx.Drop: vy[i] += 0.0003 * dt; break;
                    case Fx.Z: px[i] += Math.Sin(life[i] / 200.0) * 0.3; break;
                    case Fx.Bubble: px[i] += Math.Sin(life[i] / 150.0) * 0.4; break;
                    case Fx.Fire: vy[i] -= 0.00005 * dt; break;
                }
            }
        }

        void DrawParticles()
        {
            for (int i = 0; i < N; i++)
            {
                if (life[i] <= 0) continue;
                int x = (int)px[i], y = (int)py[i];
                double f = life[i] / (double)maxLife[i]; // 1 → 0
                Color c = col[i];
                int sz = size[i];
                switch (kind[i])
                {
                    case Fx.Heart:
                        {
                            int r = 3 + (int)((1 - f) * 2);
                            Gfx.FillCircle(x - r + 1, y, r, c);
                            Gfx.FillCircle(x + r - 1, y, r, c);
                            Gfx.FillTriangle(x - r * 2 + 1, y + 1, x + r * 2 - 1, y + 1, x, y + r * 2 + 1, c);
                            break;
                        }
                    case Fx.Z:
                        Gfx.TextShadow(f > 0.5 ? "z" : "Z", x, y, c);
                        break;
                    case Fx.Note:
                        Gfx.FillCircle(x, y + 8, 3, c);
                        Gfx.Line(x + 2, y + 8, x + 2, y - 2, c, 2);
                        Gfx.Line(x + 2, y - 2, x + 7, y + 1, c, 2);
                        break;
                    case Fx.Bubble:
                        Gfx.Circle(x, y, sz, Mathx.Mix(c, Color.White, 160));
                        Gfx.FillCircle(x - sz / 3, y - sz / 3, Math.Max(1, sz / 4), Color.White);
                        break;
                    case Fx.Sparkle:
                        {
                            int r = (int)(2 + 4 * Math.Sin(f * Math.PI));
                            Gfx.Line(x - r, y, x + r, y, c);
                            Gfx.Line(x, y - r, x, y + r, c);
                            Gfx.Fill(x - 1, y - 1, 2, 2, Color.White);
                            break;
                        }
                    case Fx.Crumb:
                        Gfx.Fill(x, y, 2, 2, c);
                        break;
                    case Fx.Fire:
                        {
                            Color fc = f > 0.7 ? Color.FromArgb(255, 240, 150) : f > 0.45 ? Color.FromArgb(255, 170, 40) : f > 0.2 ? Color.FromArgb(230, 70, 30) : Color.FromArgb(110, 100, 100);
                            Gfx.FillCircle(x, y, 2 + (int)((1 - f) * 6), fc);
                            break;
                        }
                    case Fx.Drop:
                        Gfx.FillCircle(x, y + 2, 2, c);
                        Gfx.FillTriangle(x - 2, y + 2, x + 2, y + 2, x, y - 3, c);
                        break;
                    case Fx.Smoke:
                        Gfx.FillCircle(x, y, 3 + (int)((1 - f) * 7), Mathx.Scale(c, 80 + (int)(f * 150)));
                        break;
                    case Fx.Coin:
                        {
                            int w = Math.Max(1, Math.Abs(Mathx.ICos((int)(life[i] * 2)) * 5 >> 10));
                            Gfx.FillEllipse(x - w, y - 5, w * 2, 10, Theme.Warn);
                            Gfx.Fill(x - 1, y - 3, 2, 6, Color.FromArgb(200, 140, 20));
                            break;
                        }
                }
            }
        }

        public static Color FoodColor(Species s)
        {
            switch (s)
            {
                case Species.Robot: return Color.FromArgb(80, 220, 90);
                case Species.Dragon: return Color.FromArgb(170, 90, 50);
                case Species.Kitsune: return Color.FromArgb(230, 180, 80);
                case Species.Mochi: return Color.FromArgb(255, 140, 40);
                case Species.Alien: return Color.FromArgb(255, 210, 80);
                case Species.Hero: return Color.FromArgb(230, 170, 60);
                case Species.Prisma: return Color.FromArgb(150, 220, 255);
                case Species.Bit: return Color.FromArgb(240, 120, 160);
                case Species.Nebula: return Color.FromArgb(255, 240, 120);
                default: return Color.FromArgb(70, 170, 60);
            }
        }
    }

    /// <summary>Gambar item: makanan (khas spesies), camilan, minuman, obat.</summary>
    internal static class Items
    {
        public static void Draw(int which, Species s, int x, int y, int r, long t)
        {
            switch (which)
            {
                case 0: Food(s, x, y, r); break;
                case 1: Candy(s, x, y, r, t); break;
                case 2: Glass(s, x, y, r); break;
                default: Pill(x, y, r); break;
            }
        }

        static void Food(Species s, int x, int y, int r)
        {
            Color c = PetView.FoodColor(s);
            switch (s)
            {
                case Species.Robot: // baterai
                    Gfx.FillRound(x - r / 2, y - r, r, r * 2, 3, Color.FromArgb(40, 40, 50));
                    Gfx.Fill(x - r / 2 + 2, y - r + 2 + r / 2, r - 4, r * 3 / 2 - 4, c);
                    Gfx.Fill(x - r / 5, y - r - 3, r * 2 / 5, 3, Color.FromArgb(200, 200, 210));
                    break;
                case Species.Mochi: // wortel
                    Gfx.FillTriangle(x - r / 2, y - r / 2, x + r / 2, y - r / 2, x, y + r, c);
                    Gfx.FillTriangle(x - r / 3, y - r / 2, x, y - r, x + r / 3, y - r / 2, Color.FromArgb(60, 180, 60));
                    break;
                case Species.Alien: // pizza
                    Gfx.FillTriangle(x - r, y - r / 2, x + r, y - r / 2, x, y + r, c);
                    Gfx.Fill(x - r, y - r / 2 - 3, r * 2, 4, Color.FromArgb(190, 120, 50));
                    Gfx.FillCircle(x - r / 3, y - r / 6, Math.Max(1, r / 5), Theme.Bad);
                    Gfx.FillCircle(x + r / 4, y + r / 5, Math.Max(1, r / 5), Theme.Bad);
                    break;
                case Species.Kitsune: // tahu goreng
                case Species.Bit:     // kue
                    Gfx.FillRound(x - r, y - r * 2 / 3, r * 2, r * 4 / 3, 3, c);
                    Gfx.Fill(x - r + 2, y - r * 2 / 3 + 2, r * 2 - 4, r / 3, Mathx.Mix(c, Color.White, 120));
                    if (s == Species.Bit) Gfx.Fill(x - 2, y - r * 2 / 3 - 4, 4, 4, Theme.Bad);
                    break;
                case Species.Prisma: // mineral
                    Gfx.FillTriangle(x, y - r, x - r, y, x + r, y, c);
                    Gfx.FillTriangle(x, y + r, x - r, y, x + r, y, Mathx.Scale(c, 160));
                    break;
                case Species.Nebula: // cahaya bintang
                    Gfx.FillCircle(x, y, r, Mathx.Scale(c, 90));
                    Gfx.FillTriangle(x, y - r, x - r / 3, y, x + r / 3, y, c);
                    Gfx.FillTriangle(x, y + r, x - r / 3, y, x + r / 3, y, c);
                    Gfx.FillTriangle(x - r, y, x, y - r / 3, x, y + r / 3, c);
                    Gfx.FillTriangle(x + r, y, x, y - r / 3, x, y + r / 3, c);
                    break;
                case Species.Dino: // daun
                    Gfx.FillEllipse(x - r, y - r / 2, r * 2, r, c);
                    Gfx.Line(x - r, y, x + r, y, Mathx.Scale(c, 150));
                    break;
                case Species.Hero: // mangkuk nasi goreng
                    Gfx.FillEllipse(x - r, y - r / 2, r * 2, r, c);
                    Gfx.FillRound(x - r, y, r * 2, r * 2 / 3, 4, Color.FromArgb(230, 230, 240));
                    Gfx.FillCircle(x + r / 3, y - r / 3, Math.Max(1, r / 4), Color.FromArgb(255, 230, 80));
                    break;
                default: // daging
                    Gfx.FillEllipse(x - r, y - r * 2 / 3, r * 2 - r / 3, r * 4 / 3, c);
                    Gfx.Fill(x + r / 2, y - 2, r * 2 / 3, 4, Color.FromArgb(240, 235, 220));
                    Gfx.FillCircle(x + r + r / 6, y - 2, 3, Color.FromArgb(240, 235, 220));
                    Gfx.FillCircle(x + r + r / 6, y + 2, 3, Color.FromArgb(240, 235, 220));
                    break;
            }
        }

        static void Candy(Species s, int x, int y, int r, long t)
        {
            var info = SpeciesInfo.Of(s);
            Color c = info.Accent;
            Gfx.FillTriangle(x - r, y - r / 2, x - r, y + r / 2, x - r / 2, y, Mathx.Scale(c, 180));
            Gfx.FillTriangle(x + r, y - r / 2, x + r, y + r / 2, x + r / 2, y, Mathx.Scale(c, 180));
            Gfx.FillCircle(x, y, r * 2 / 3, c);
            Gfx.Arc(x, y, r / 3, (t / 4) % 360, 200, Color.White, 2);
        }

        static void Glass(Species s, int x, int y, int r)
        {
            var info = SpeciesInfo.Of(s);
            Color liquid = s == Species.Robot ? Color.FromArgb(60, 50, 40) : s == Species.Mochi ? Color.FromArgb(250, 250, 250) : Mathx.Mix(info.Accent, Color.FromArgb(80, 160, 255), 120);
            int w = r, h = r * 2;
            Gfx.Fill(x - w / 2 - 1, y - h / 2 - 1, w + 2, h + 2, Color.FromArgb(200, 230, 255));
            Gfx.Fill(x - w / 2 + 1, y - h / 2 + h / 3, w - 2, h * 2 / 3 - 1, liquid);
            Gfx.Fill(x - w / 2 + 2, y - h / 2 + 2, 2, h - 4, Color.White);
            Gfx.Line(x + w / 4, y - h / 2 - r / 2, x, y + h / 4, Theme.Bad, 2);
        }

        static void Pill(int x, int y, int r)
        {
            Gfx.FillRound(x - r, y - r / 3, r, r * 2 / 3, r / 3, Theme.Bad);
            Gfx.FillRound(x, y - r / 3, r, r * 2 / 3, r / 3, Color.White);
        }
    }
}
