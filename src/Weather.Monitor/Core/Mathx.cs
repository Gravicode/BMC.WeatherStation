using System;
using System.Drawing;

namespace Weather.Monitor.Core
{
    /// <summary>Helper matematika cepat (tabel sinus integer, warna HSV, easing).</summary>
    internal static class Mathx
    {
        /// <summary>sin dalam skala 1024 untuk sudut 0..1023 (satu putaran = 1024).</summary>
        public static readonly int[] SinTab = new int[1024];
        public static readonly Random Rnd = new Random();

        static Mathx()
        {
            for (int i = 0; i < 1024; i++)
                SinTab[i] = (int)(Math.Sin(i * Math.PI * 2 / 1024.0) * 1024);
        }

        /// <summary>sin(a) * 1024, a dalam unit 1/1024 putaran.</summary>
        public static int ISin(int a) => SinTab[a & 1023];
        public static int ICos(int a) => SinTab[(a + 256) & 1023];

        public static double DegToRad(double d) => d * Math.PI / 180.0;

        public static int Clamp(int v, int lo, int hi) => v < lo ? lo : (v > hi ? hi : v);
        public static double Clamp(double v, double lo, double hi) => v < lo ? lo : (v > hi ? hi : v);

        public static double Lerp(double a, double b, double t) => a + (b - a) * t;

        /// <summary>Ease menuju target, framerate-independent kira-kira.</summary>
        public static double Approach(double current, double target, double rate, int dtMs)
        {
            double t = rate * dtMs / 16.0;
            if (t > 1) t = 1;
            return current + (target - current) * t;
        }

        public static double EaseOutBack(double t)
        {
            const double c1 = 1.70158, c3 = c1 + 1;
            double u = t - 1;
            return 1 + c3 * u * u * u + c1 * u * u;
        }

        public static double EaseOutCubic(double t)
        {
            double u = 1 - t;
            return 1 - u * u * u;
        }

        public static int Rand(int maxExclusive) => Rnd.Next(maxExclusive);
        public static int Rand(int min, int maxExclusive) => min + Rnd.Next(maxExclusive - min);
        public static double RandD() => Rnd.NextDouble();
        public static double RandD(double min, double max) => min + Rnd.NextDouble() * (max - min);

        /// <summary>Warna dari HSV. h: 0..359, s,v: 0..255.</summary>
        public static Color Hsv(int h, int s, int v)
        {
            h %= 360; if (h < 0) h += 360;
            int region = h / 60;
            int rem = (h - region * 60) * 255 / 60;
            int p = (v * (255 - s)) >> 8;
            int q = (v * (255 - ((s * rem) >> 8))) >> 8;
            int t = (v * (255 - ((s * (255 - rem)) >> 8))) >> 8;
            switch (region)
            {
                case 0: return Color.FromArgb(v, t, p);
                case 1: return Color.FromArgb(q, v, p);
                case 2: return Color.FromArgb(p, v, t);
                case 3: return Color.FromArgb(p, q, v);
                case 4: return Color.FromArgb(t, p, v);
                default: return Color.FromArgb(v, p, q);
            }
        }

        /// <summary>Campur dua warna, t: 0..256.</summary>
        public static Color Mix(Color a, Color b, int t)
        {
            if (t <= 0) return a;
            if (t >= 256) return b;
            int it = 256 - t;
            return Color.FromArgb((a.R * it + b.R * t) >> 8, (a.G * it + b.G * t) >> 8, (a.B * it + b.B * t) >> 8);
        }

        public static Color Scale(Color c, int t256)
        {
            if (t256 >= 256) return c;
            if (t256 <= 0) return Color.Black;
            return Color.FromArgb((c.R * t256) >> 8, (c.G * t256) >> 8, (c.B * t256) >> 8);
        }
    }
}
