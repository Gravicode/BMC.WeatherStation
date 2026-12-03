using System;
using System.Drawing;
using Weather.Monitor.Core;

namespace Weather.Monitor.Pets
{
    internal enum EyeState { Open, Wide, Happy, Closed, Sad, Dead, Dizzy }
    internal enum MouthState { Smile, Grin, O, Frown, Chew, Flat, Cat }

    /// <summary>Parameter satu frame gambar pet (dipakai ulang, tanpa alokasi).</summary>
    internal class PetPose
    {
        public int Cx, Gy, Lift;          // pusat bawah (tanah) & ketinggian melayang (px)
        public double S = 1, Sq = 1;      // skala & squash vertikal
        public int Face = 1;              // 1 = hadap kanan, -1 = kiri
        public long T;                    // waktu animasi (ms)
        public EyeState Eyes;
        public MouthState Mouth;
        public Stage Stage;
        public Mood Mood;
        public Color Main, Accent;
        public int LookX;                 // arah bola mata -1..1
        public bool Walking;
        public bool Special;              // aksi khusus spesies (semburan api, jet, dll)
        public double EggProgress;        // 0..1 untuk telur
        public int Shake;                 // goyangan telur (px)
        // output dari gambar
        public int MouthX, MouthY;
    }

    /// <summary>
    /// Gambar semua spesies dengan primitif Gfx. Koordinat "unit": u ke depan (mengikuti arah hadap),
    /// v ke atas dari tanah; 1 unit = 1 px pada skala dewasa.
    /// </summary>
    internal static partial class PetArt
    {
        public static readonly PetPose P = new PetPose();
        static readonly Color Ink = Color.FromArgb(30, 22, 40);
        static readonly Color White = Color.FromArgb(255, 255, 255);
        static readonly Color Blush = Color.FromArgb(255, 120, 150);
        static readonly Color MouthIn = Color.FromArgb(130, 30, 50);
        static readonly Color Tongue = Color.FromArgb(255, 120, 140);

        // ------------------------------------------------------------ helper koordinat

        static int X(double u) => P.Cx + (int)(u * P.S) * P.Face;
        static int Y(double v) => P.Gy - P.Lift - (int)(v * P.S * P.Sq);
        static int L(double r) { int v = (int)(r * P.S); return v < 1 ? 1 : v; }
        static int Lv(double r) { int v = (int)(r * P.S * P.Sq); return v < 1 ? 1 : v; }
        static int Wd(double w) { int v = (int)(w * P.S + 0.5); return v < 1 ? 1 : v; }

        static void Ell(double u, double v, double rw, double rh, Color c)
        {
            int w = L(rw), h = Lv(rh);
            Gfx.FillEllipse(X(u) - w, Y(v) - h, w * 2, h * 2, c);
        }

        static void Circ(double u, double v, double r, Color c) => Ell(u, v, r, r, c);

        static void Tri(double u1, double v1, double u2, double v2, double u3, double v3, Color c)
            => Gfx.FillTriangle(X(u1), Y(v1), X(u2), Y(v2), X(u3), Y(v3), c);

        static void Ln(double u1, double v1, double u2, double v2, Color c, double w)
            => Gfx.Line(X(u1), Y(v1), X(u2), Y(v2), c, Wd(w));

        static void Box(double u, double v, double w, double h, double r, Color c)
        {
            int ww = L(w), hh = Lv(h);
            Gfx.FillRound(X(u) - ww / 2, Y(v) - hh / 2, ww, hh, (int)(r * P.S), c);
        }

        static void GradBox(double u, double v, double w, double h, Color top, Color bottom)
        {
            int ww = L(w), hh = Lv(h);
            Gfx.VGradient(X(u) - ww / 2, Y(v) - hh / 2, ww, hh, top, bottom, 6);
        }

        /// <summary>Bola dengan shading 3D (cahaya dari kiri atas).</summary>
        static void Ball(double u, double v, double r, Color c)
        {
            Circ(u, v, r, Mathx.Scale(c, 120));
            Circ(u - r * 0.06, v + r * 0.06, r * 0.9, Mathx.Scale(c, 185));
            Circ(u - r * 0.14, v + r * 0.14, r * 0.72, c);
            Circ(u - r * 0.26, v + r * 0.3, r * 0.4, Mathx.Mix(c, White, 80));
            Circ(u - r * 0.36, v + r * 0.42, r * 0.15, Mathx.Mix(c, White, 210));
        }

        static int Sin(long t, int periodMs, int amp) => (int)(Mathx.ISin((int)(t * 1024 / periodMs)) * amp >> 10);
        static double SinD(long t, int periodMs) => Mathx.ISin((int)(t * 1024 / periodMs)) / 1024.0;

        static double StageGrow()
        {
            switch (P.Stage)
            {
                case Stage.Baby: return 0;
                case Stage.Child: return 0.35;
                case Stage.Teen: return 0.7;
                default: return 1;
            }
        }

        // ------------------------------------------------------------ wajah

        /// <summary>Gambar sepasang mata (atau satu bila gap=0) + mulut. led = mata layar robot.</summary>
        static void FaceAt(double u, double v, double gap, double er, double mouthDv, double mouthW, bool led, Color ledColor, bool blush)
        {
            int ey = Y(v), r = L(er);
            int ex1 = X(u - gap / 2), ex2 = X(u + gap / 2);
            Color ink = led ? ledColor : Ink;
            if (blush && P.Mood != Mood.Sick && P.Mood != Mood.Dead)
            {
                int br = Math.Max(2, r * 2 / 3);
                Gfx.FillEllipse(ex1 - r - br / 2 - (gap > 0 ? 0 : r), ey + r, br * 2, br, Blush);
                if (gap > 0) Gfx.FillEllipse(ex2 + r - br * 3 / 2, ey + r, br * 2, br, Blush);
            }
            Eye(ex1, ey, r, led, ink, gap > 0 ? (ex1 < ex2 ? -1 : 1) : 0);
            if (gap > 0) Eye(ex2, ey, r, led, ink, ex1 < ex2 ? 1 : -1);
            if (P.Stage == Stage.Elder && !led)
            {
                Color g = Color.FromArgb(200, 170, 90);
                Gfx.Circle(ex1, ey, r + 3, g);
                if (gap > 0) { Gfx.Circle(ex2, ey, r + 3, g); Gfx.Line(Math.Min(ex1, ex2) + r + 3, ey, Math.Max(ex1, ex2) - r - 3, ey, g); }
            }
            int mx = X(u), my = Y(v - mouthDv);
            P.MouthX = mx; P.MouthY = my;
            Mouth(mx, my, L(mouthW), led ? ledColor : Ink);
        }

        static void Eye(int x, int y, int r, bool led, Color ink, int side)
        {
            switch (P.Eyes)
            {
                case EyeState.Open:
                case EyeState.Wide:
                case EyeState.Sad:
                    {
                        int rr = P.Eyes == EyeState.Wide ? r + r / 4 : r;
                        if (led)
                        {
                            Gfx.FillRound(x - rr / 2 - 1, y - rr, rr + 2, rr * 2, rr / 2 + 1, ink);
                            Gfx.Fill(x - rr / 4, y - rr + 2, Math.Max(1, rr / 3), Math.Max(1, rr / 2), Mathx.Mix(ink, White, 180));
                        }
                        else
                        {
                            Gfx.FillCircle(x, y, rr, White);
                            int pr = P.Eyes == EyeState.Wide ? rr * 4 / 10 : rr * 6 / 10;
                            int px = x + P.LookX * rr / 3;
                            Gfx.FillCircle(px, y + (P.Eyes == EyeState.Sad ? rr / 4 : 0), Math.Max(1, pr), ink);
                            Gfx.FillCircle(px - rr / 4, y - rr / 4, Math.Max(1, rr / 4), White);
                        }
                        if (P.Eyes == EyeState.Sad)
                        {
                            // alis turun ke luar
                            int inner = side == 0 ? 0 : -side;
                            Gfx.Line(x - rr, y - rr - 2 + (inner < 0 ? -3 : 1), x + rr, y - rr - 2 + (inner > 0 ? -3 : 1), led ? ink : Ink, 2);
                        }
                        break;
                    }
                case EyeState.Happy:
                    Gfx.Line(x - r, y + r / 3, x, y - r / 2, ink, 2);
                    Gfx.Line(x, y - r / 2, x + r, y + r / 3, ink, 2);
                    break;
                case EyeState.Closed:
                    Gfx.Line(x - r, y, x - r / 2, y + r / 3, ink, 2);
                    Gfx.Line(x - r / 2, y + r / 3, x + r / 2, y + r / 3, ink, 2);
                    Gfx.Line(x + r / 2, y + r / 3, x + r, y, ink, 2);
                    break;
                case EyeState.Dead:
                    Gfx.Line(x - r, y - r, x + r, y + r, ink, 2);
                    Gfx.Line(x - r, y + r, x + r, y - r, ink, 2);
                    break;
                case EyeState.Dizzy:
                    if (!led) Gfx.FillCircle(x, y, r, White);
                    Gfx.Circle(x, y, r, ink);
                    Gfx.Circle(x, y, Math.Max(1, r / 2), ink);
                    int a = (int)(P.T / 2);
                    Gfx.FillCircle(x + (Mathx.ICos(a) * r / 2 >> 10), y + (Mathx.ISin(a) * r / 2 >> 10), Math.Max(1, r / 4), ink);
                    break;
            }
        }

        static void Mouth(int x, int y, int w, Color ink)
        {
            if (w < 3) w = 3;
            switch (P.Mouth)
            {
                case MouthState.Smile:
                    Gfx.Arc(x, y - w / 2, w / 2, 30, 120, ink, 2);
                    break;
                case MouthState.Grin:
                    Gfx.FillEllipse(x - w / 2, y - w / 4, w, w * 2 / 3, MouthIn);
                    Gfx.FillEllipse(x - w / 4, y + w / 8, w / 2, w / 4 + 1, Tongue);
                    break;
                case MouthState.O:
                    Gfx.FillEllipse(x - w / 4, y - w / 4, w / 2 + 1, w / 2 + 1, MouthIn);
                    break;
                case MouthState.Frown:
                    Gfx.Arc(x, y + w / 2, w / 2, 220, 100, ink, 2);
                    break;
                case MouthState.Chew:
                    if ((P.T / 130) % 2 == 0) Gfx.FillEllipse(x - w / 3, y - w / 5, w * 2 / 3, w / 2, MouthIn);
                    else Gfx.Line(x - w / 3, y, x + w / 3, y, ink, 2);
                    break;
                case MouthState.Flat:
                    Gfx.Line(x - w / 3, y, x + w / 3, y, ink, 2);
                    break;
                case MouthState.Cat:
                    Gfx.Arc(x - w / 4, y - w / 4, w / 4, 0, 180, ink, 2);
                    Gfx.Arc(x + w / 4, y - w / 4, w / 4, 0, 180, ink, 2);
                    break;
            }
        }

        // ------------------------------------------------------------ dispatcher

        public static void Draw(Species s)
        {
            if (P.Stage == Stage.Egg) { Egg(); return; }
            switch (s)
            {
                case Species.Robot: Robot(); break;
                case Species.Dragon: Dragon(); break;
                case Species.Kitsune: Kitsune(); break;
                case Species.Mochi: Mochi(); break;
                case Species.Alien: Alien(); break;
                case Species.Hero: Hero(); break;
                case Species.Prisma: Prisma(); break;
                case Species.Bit: Bit(); break;
                case Species.Nebula: Nebula(); break;
                default: Dino(); break;
            }
        }

        // ------------------------------------------------------------ telur

        static void Egg()
        {
            int wob = P.Shake;
            double u = wob / Math.Max(0.3, P.S);
            Color shell = Mathx.Mix(P.Main, White, 150);
            Ell(u, 30, 22, 30, Mathx.Scale(shell, 170));
            Ell(u - 1.5, 31.5, 20, 28, shell);
            Ell(u - 7, 44, 6, 9, Mathx.Mix(shell, White, 160));
            // bintik
            Circ(u + 8, 36, 4, P.Accent);
            Circ(u - 9, 22, 3, P.Accent);
            Circ(u + 4, 14, 3.5, Mathx.Mix(P.Accent, P.Main, 120));
            Circ(u - 3, 50, 2.5, P.Accent);
            // retak menjelang menetas
            if (P.EggProgress > 0.55)
            {
                Color k = Color.FromArgb(70, 50, 40);
                Ln(u - 14, 34, u - 8, 40, k, 1.5);
                Ln(u - 8, 40, u - 2, 33, k, 1.5);
                if (P.EggProgress > 0.75) { Ln(u - 2, 33, u + 5, 41, k, 1.5); Ln(u + 5, 41, u + 13, 35, k, 1.5); }
                if (P.EggProgress > 0.9) { Ln(u - 5, 52, u, 46, k, 1.5); Ln(u + 2, 22, u + 8, 27, k, 1.5); }
            }
        }

        // ------------------------------------------------------------ ROBOT (3D metalik)

        static void Robot()
        {
            long t = P.T;
            double g = StageGrow();
            Color metal = P.Main, dark = Mathx.Scale(P.Main, 110), light = Mathx.Mix(P.Main, White, 120);
            int spin = (int)(t / (P.Walking ? 40 : 400));

            // roda / tread
            Box(0, 9, 46, 18, 9, Color.FromArgb(50, 54, 64));
            Box(0, 11, 42, 6, 3, Color.FromArgb(80, 86, 100));
            for (int k = -1; k <= 1; k++)
            {
                Circ(k * 14, 9, 6, Color.FromArgb(120, 126, 140));
                int a = spin * 60 + k * 100;
                Ln(k * 14, 9, k * 14 + Mathx.ICos(a) * 5.0 / 1024, 9 + Mathx.ISin(a) * 5.0 / 1024, Color.FromArgb(40, 40, 50), 1.5);
            }
            // nyala jet saat aksi spesial
            if (P.Special)
            {
                int fl = 8 + (int)(t / 50 % 3) * 4;
                Tri(-12, 0, -4, 0, -8, -fl, Color.FromArgb(255, 200, 60));
                Tri(4, 0, 12, 0, 8, -fl, Color.FromArgb(255, 200, 60));
                Tri(-10, 0, -6, 0, -8, -fl / 2, White);
                Tri(6, 0, 10, 0, 8, -fl / 2, White);
            }

            double headV;
            if (P.Stage == Stage.Baby)
            {
                headV = 38;
            }
            else
            {
                // badan: kotak 3D (sisi samping gelap + depan gradien)
                double bw = 34 + 12 * g, bh = 26 + 8 * g, bv = 18 + bh / 2;
                Box(5, bv + 4, bw, bh, 6, dark);
                GradBox(0, bv, bw, bh, light, metal);
                Box(0, bv - bh / 2 + 2, bw - 4, 3, 1, Mathx.Scale(metal, 150));
                int pulse = 150 + Sin(t, 900, 100);
                Circ(0, bv, 5, Mathx.Scale(P.Accent, pulse));
                Circ(-1, bv + 1, 2, White);
                // lengan (remaja ke atas)
                if (P.Stage >= Stage.Teen)
                {
                    int sw = Sin(t, P.Walking ? 500 : 1600, P.Special ? 14 : 6);
                    double sx = bw / 2 + 3;
                    Ln(sx, bv + 6, sx + 8, bv - 10 + sw, Color.FromArgb(90, 96, 110), 4);
                    Ln(-sx, bv + 6, -sx - 8, bv - 10 - sw, Color.FromArgb(90, 96, 110), 4);
                    Circ(sx + 8, bv - 10 + sw, 5, light);
                    Circ(-sx - 8, bv - 10 - sw, 5, light);
                }
                headV = bv + bh / 2 + 22;
            }

            // kepala 3D
            double hw = 52 + 6 * g, hh = 38;
            Box(6, headV + 5, hw, hh, 9, dark);
            Box(0, headV, hw, hh, 9, light);
            Box(0, headV - 1, hw - 4, hh - 4, 8, metal);
            Box(-hw / 2 + 8, headV + 8, 6, 14, 3, Mathx.Mix(metal, White, 170)); // kilap
            // layar wajah
            Box(0, headV - 2, hw - 14, hh - 14, 6, Color.FromArgb(10, 18, 30));
            // telinga baut
            Circ(hw / 2 + 2, headV, 4, Color.FromArgb(90, 96, 110));
            Circ(-hw / 2 - 2, headV, 4, Color.FromArgb(90, 96, 110));
            // antena
            double top = headV + hh / 2;
            Ln(0, top, 0, top + 12, Color.FromArgb(90, 96, 110), 2);
            bool blink = (t / 500) % 2 == 0;
            Circ(0, top + 14, 4, blink ? Theme.Bad : Mathx.Scale(Theme.Bad, 120));
            if (blink) Circ(-1, top + 15, 1.5, White);
            // karat saat tua
            if (P.Stage == Stage.Elder)
            {
                Color rust = Color.FromArgb(150, 90, 50);
                Circ(-hw / 2 + 6, headV - 12, 3, rust);
                Circ(hw / 2 - 10, headV + 12, 2, rust);
            }
            FaceAt(0, headV, 20, 6, 10, 14, true, P.Accent, false);
        }

        // ------------------------------------------------------------ NAGA (2D vektor)

        static void Dragon()
        {
            long t = P.T;
            double g = StageGrow();
            Color main = P.Main, dark = Mathx.Scale(P.Main, 150), belly = Color.FromArgb(250, 230, 150);
            int sway = Sin(t, 1400, 8);

            // ekor (rantai lingkaran) + ujung sekop
            for (int k = 4; k >= 1; k--)
            {
                double u = -18 - k * 9, v = 14 + k * 3 + Sin(t + k * 120, 1400, k * 2);
                Circ(u, v, 9 - k * 1.2, k % 2 == 0 ? main : dark);
            }
            double tu = -18 - 5 * 9, tv = 14 + 15 + sway;
            Tri(tu, tv - 6, tu, tv + 6, tu - 12, tv + 2, P.Accent);

            // sayap (anak ke atas), mengepak
            if (P.Stage >= Stage.Child)
            {
                double ws = 0.6 + 0.4 * g;
                int flap = Sin(t, P.Special ? 300 : 1100, 14);
                Color wing = Mathx.Mix(P.Accent, main, 110);
                Tri(-6, 44, -10 - 30 * ws, 66 * ws + 20 + flap, -26 * ws - 4, 34, Mathx.Scale(wing, 170));
                Tri(-2, 48, -6 - 38 * ws, 74 * ws + 16 + flap, -20 * ws - 4, 38, wing);
                Ln(-2, 48, -6 - 38 * ws, 74 * ws + 16 + flap, dark, 2);
            }

            // kaki
            int step = P.Walking ? Sin(t, 400, 4) : 0;
            Ell(-12, 6 + step, 8, 7, dark);
            Ell(12, 6 - step, 8, 7, dark);
            // badan
            Ell(0, 26, 26, 23, main);
            Ell(6, 24, 15, 17, belly);
            for (int k = 0; k < 3; k++) Ln(0, 16 + k * 7, 12, 16 + k * 7, Mathx.Scale(belly, 200), 1);
            // duri punggung
            for (int k = 0; k < 4; k++)
                Tri(-24 + k * 7, 34 + k * 5, -18 + k * 7, 38 + k * 5, -22 + k * 7, 44 + k * 5, P.Accent);
            // kepala
            Circ(12, 58, 21, main);
            Ell(28, 52, 13, 10, Mathx.Mix(main, belly, 70));
            Circ(34, 55, 1.6, Ink);
            Circ(29, 56, 1.6, Ink);
            // tanduk
            double hn = 6 + 10 * g;
            Tri(2, 72, 8, 74, 0, 74 + hn, Color.FromArgb(250, 240, 220));
            Tri(14, 76, 20, 76, 16 + 4 * g, 78 + hn, Color.FromArgb(250, 240, 220));
            // pipi
            Circ(-2, 52, 5, dark);
            FaceAt(16, 62, 14, 5.5, 13, 10, false, Color.Black, P.Mood == Mood.Happy);
            P.MouthX = X(36); P.MouthY = Y(48);
        }

        // ------------------------------------------------------------ KITSUNE (2D bercahaya)

        static readonly int[] TailCount = { 1, 1, 3, 5, 7, 9 };

        static void Kitsune()
        {
            long t = P.T;
            double g = StageGrow();
            Color main = P.Main, cream = Color.FromArgb(255, 245, 230), tip = Mathx.Mix(P.Accent, White, 120);
            int n = TailCount[(int)P.Stage];

            // wisp roh (di belakang)
            for (int k = 0; k < 3; k++)
            {
                int a = (int)(t / 4) + k * 341;
                double u = Mathx.ICos(a) * 50.0 / 1024, v = 50 + Mathx.ISin(a) * 18.0 / 1024;
                if (Mathx.ISin(a) < 0) Wisp(u, v, 5);
            }

            // ekor berkipas
            double len = 26 + 14 * g;
            for (int i = 0; i < n; i++)
            {
                double spread = n == 1 ? 0 : (i / (double)(n - 1) - 0.5) * 2.0; // -1..1
                double ang = 2.2 + spread * 0.9 + SinD(t + i * 90, 1500) * 0.15;  // radian, arah ke belakang-atas
                double dx = Math.Cos(ang), dy = Math.Sin(ang);
                for (int k = 0; k < 5; k++)
                {
                    double d = 8 + k * len / 5;
                    double curl = k * k * 0.6 * SinD(t + i * 70, 1800);
                    double u = -10 + dx * d + curl, v = 18 + dy * d;
                    double r = 9 - k * 0.8;
                    Circ(u, v, r, k == 4 ? tip : (k == 3 ? Mathx.Mix(main, cream, 120) : main));
                }
            }

            int step = P.Walking ? Sin(t, 380, 4) : 0;
            Ell(-10, 6 + step, 6, 7, Mathx.Scale(main, 170));
            Ell(10, 6 - step, 6, 7, Mathx.Scale(main, 170));
            Ell(0, 24, 20, 20, main);
            Ell(6, 24, 11, 15, cream);

            // kepala
            double hv = 52;
            Tri(-14, hv + 10, -4, hv + 16, -14, hv + 34 + 4 * g, main);
            Tri(18, hv + 10, 8, hv + 16, 18, hv + 34 + 4 * g, main);
            Tri(-12, hv + 14, -7, hv + 16, -12, hv + 28, Mathx.Scale(P.Accent, 200));
            Tri(16, hv + 14, 11, hv + 16, 16, hv + 28, Mathx.Scale(P.Accent, 200));
            Circ(2, hv, 20, main);
            Ell(4, hv - 8, 15, 9, cream);
            Circ(6, hv - 3, 2.5, Ink);
            // tanda dahi
            Tri(2, hv + 14, 0, hv + 10, 4, hv + 10, P.Accent);
            Tri(2, hv + 6, 0, hv + 10, 4, hv + 10, P.Accent);
            FaceAt(2, hv + 3, 16, 5, 11, 10, false, Color.Black, true);

            for (int k = 0; k < 3; k++)
            {
                int a = (int)(t / 4) + k * 341;
                double u = Mathx.ICos(a) * 50.0 / 1024, v = 50 + Mathx.ISin(a) * 18.0 / 1024;
                if (Mathx.ISin(a) >= 0) Wisp(u, v, 6);
            }
        }

        static void Wisp(double u, double v, double r)
        {
            Circ(u, v, r * 1.8, Mathx.Scale(P.Accent, 50));
            Circ(u, v, r * 1.3, Mathx.Scale(P.Accent, 110));
            Circ(u, v, r, P.Accent);
            Circ(u, v + r * 0.2, r * 0.5, White);
        }

        // ------------------------------------------------------------ MOCHI (bola bulu)

        static void Mochi()
        {
            long t = P.T;
            Color fur = P.Main, fluff = P.Accent, dark = Mathx.Scale(P.Main, 190);
            double R = 32;
            double cv = R + 2;
            int step = P.Walking ? Sin(t, 300, 3) : 0;
            Ell(-13, 4 + step, 8, 5, dark);
            Ell(13, 4 - step, 8, 5, dark);
            // bulu: lingkaran kecil di keliling yang bergoyang
            for (int i = 0; i < 18; i++)
            {
                int a = i * 57;
                double wob = 1 + Mathx.ISin((int)(t / 3) + i * 170) / 1024.0 * 0.08;
                double u = Mathx.ICos(a) * (R - 2) * wob / 1024, v = cv + Mathx.ISin(a) * (R - 2) * wob / 1024;
                Circ(u, v, 9, i % 2 == 0 ? fur : dark);
            }
            Circ(0, cv, R, fur);
            Circ(-8, cv + 10, R * 0.55, Mathx.Mix(fur, fluff, 110));
            Circ(-12, cv + 16, R * 0.22, fluff);
            // jambul
            for (int k = -1; k <= 1; k++) Circ(k * 5, cv + R + 2 + (k == 0 ? 4 : 0), 5, fluff);
            // telinga bulu
            Circ(-20, cv + R - 6, 8, fur);
            Circ(20, cv + R - 6, 8, fur);
            Circ(-20, cv + R - 6, 4, Blush);
            Circ(20, cv + R - 6, 4, Blush);
            FaceAt(0, cv + 4, 24, 7, 11, 10, false, Color.Black, true);
        }

        // ------------------------------------------------------------ ALIEN (3D jelly)

        static void Alien()
        {
            long t = P.T;
            double g = StageGrow();
            Color main = P.Main, dark = Mathx.Scale(main, 130);
            double cv = 40;

            bool ufo = P.Stage >= Stage.Adult;
            int oa = (int)(t / 3);
            if (ufo && Mathx.ISin(oa) < 0) MiniUfo(oa, cv);

            // tentakel
            for (int i = 0; i < 4; i++)
            {
                double bu = -15 + i * 10;
                for (int k = 0; k < 5; k++)
                {
                    double u = bu + Mathx.ISin((int)(t / 2) + i * 250 + k * 120) * (k * 1.2) / 1024;
                    double v = cv - 16 - k * 5;
                    Circ(u, v, 5 - k * 0.7, k % 2 == 0 ? dark : main);
                }
            }
            // antena
            int bob = Sin(t, 900, 3);
            Ln(-10, cv + 24, -18, cv + 40 + bob, dark, 2);
            Ln(10, cv + 24, 18, cv + 40 - bob, dark, 2);
            Ball(-18, cv + 42 + bob, 4.5, P.Accent);
            Ball(18, cv + 42 - bob, 4.5, P.Accent);
            // badan bola 3D
            Ball(0, cv, 28 + 2 * g, main);
            // bintik
            Circ(16, cv - 8, 3, dark);
            Circ(-17, cv - 12, 2, dark);
            FaceAt(0, cv + 4, 0, 11, 16, 12, false, Color.Black, P.Mood == Mood.Happy);

            if (ufo && Mathx.ISin(oa) >= 0) MiniUfo(oa, cv);
        }

        static void MiniUfo(int a, double cv)
        {
            double u = Mathx.ICos(a) * 46.0 / 1024, v = cv + 26 + Mathx.ISin(a) * 8.0 / 1024;
            Ell(u, v + 3, 5, 4, Color.FromArgb(150, 230, 255));
            Ell(u, v, 11, 3.5, Color.FromArgb(170, 175, 190));
            Circ(u - 6, v, 1.2, Theme.Warn);
            Circ(u + 6, v, 1.2, Theme.Warn);
        }
    }
}
