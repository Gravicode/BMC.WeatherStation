using System;
using System.Collections;
using System.Drawing;

namespace Weather.Monitor.Core
{
    /// <summary>Palet warna tema aplikasi.</summary>
    internal static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(10, 14, 28);
        public static readonly Color BgTop = Color.FromArgb(18, 28, 60);
        public static readonly Color BgBottom = Color.FromArgb(6, 8, 18);
        public static readonly Color Panel = Color.FromArgb(24, 32, 58);
        public static readonly Color PanelHi = Color.FromArgb(36, 48, 84);
        public static readonly Color Border = Color.FromArgb(56, 72, 120);
        public static readonly Color Text = Color.FromArgb(232, 238, 255);
        public static readonly Color TextDim = Color.FromArgb(140, 152, 190);
        public static readonly Color Accent = Color.FromArgb(0, 200, 255);
        public static readonly Color Accent2 = Color.FromArgb(255, 90, 200);
        public static readonly Color Good = Color.FromArgb(60, 220, 120);
        public static readonly Color Warn = Color.FromArgb(255, 196, 40);
        public static readonly Color Bad = Color.FromArgb(255, 70, 70);
        public static readonly Color Header = Color.FromArgb(14, 20, 42);

        public static readonly Color Weather = Color.FromArgb(0, 150, 255);
        public static readonly Color Games = Color.FromArgb(170, 70, 255);
        public static readonly Color Gallery = Color.FromArgb(255, 120, 30);
        public static readonly Color Info = Color.FromArgb(0, 190, 160);
    }

    /// <summary>
    /// Pembungkus <see cref="Graphics"/> dengan brush/pen yang dipakai ulang (hemat GC),
    /// bentuk tambahan (rounded rect, segitiga, arc, gradien) dan teks besar (bitmap di-scale).
    /// </summary>
    internal static class Gfx
    {
        public static Graphics G;
        public static Font Font;
        public static int FontHeight = 14;
        public const int W = Hardware.Width;
        public const int H = Hardware.Height;

        static SolidBrush brush;
        static Pen pen;
        static readonly Hashtable bigTextCache = new Hashtable();
        static readonly Hashtable widthCache = new Hashtable();
        static Bitmap gradientBg;
        static Graphics gradientG;   // dipertahankan: Graphics & Bitmap berbagi surface native

        public static void Init(Graphics g, Font font)
        {
            G = g;
            Font = font;
            brush = new SolidBrush(Color.White);
            pen = new Pen(Color.White, 1);
            try { FontHeight = font.Height; } catch { FontHeight = 14; }
        }

        public static void Flush() => G.Flush();

        public static void Clear(Color c) => Fill(0, 0, W, H, c);

        public static void Fill(int x, int y, int w, int h, Color c)
        {
            if (w <= 0 || h <= 0) return;
            brush.Color = c;
            G.FillRectangle(brush, x, y, w, h);
        }

        public static void Rect(int x, int y, int w, int h, Color c)
        {
            pen.Color = c; pen.Width = 1;
            G.DrawRectangle(pen, x, y, w, h);
        }

        public static void Line(int x1, int y1, int x2, int y2, Color c)
        {
            pen.Color = c; pen.Width = 1;
            G.DrawLine(pen, x1, y1, x2, y2);
        }

        public static void Line(int x1, int y1, int x2, int y2, Color c, int width)
        {
            if (width <= 1) { Line(x1, y1, x2, y2, c); return; }
            pen.Color = c; pen.Width = width;
            G.DrawLine(pen, x1, y1, x2, y2);
            pen.Width = 1;
        }

        public static void Pixel(int x, int y, Color c) => G.SetPixel(x, y, c);

        public static void Circle(int cx, int cy, int r, Color c)
        {
            if (r <= 0) return;
            pen.Color = c; pen.Width = 1;
            G.DrawEllipse(pen, cx - r, cy - r, r * 2, r * 2);
        }

        public static void FillCircle(int cx, int cy, int r, Color c)
        {
            if (r <= 0) { if (r == 0) Fill(cx, cy, 1, 1, c); return; }
            brush.Color = c;
            G.FillEllipse(brush, cx - r, cy - r, r * 2, r * 2);
        }

        public static void FillEllipse(int x, int y, int w, int h, Color c)
        {
            if (w <= 0 || h <= 0) return;
            brush.Color = c;
            G.FillEllipse(brush, x, y, w, h);
        }

        public static void FillRound(int x, int y, int w, int h, int r, Color c)
        {
            if (w <= 0 || h <= 0) return;
            if (r * 2 > w) r = w / 2;
            if (r * 2 > h) r = h / 2;
            if (r <= 1) { Fill(x, y, w, h, c); return; }
            brush.Color = c;
            G.FillRectangle(brush, x + r, y, w - 2 * r, h);
            G.FillRectangle(brush, x, y + r, r, h - 2 * r);
            G.FillRectangle(brush, x + w - r, y + r, r, h - 2 * r);
            int d = r * 2;
            G.FillEllipse(brush, x, y, d, d);
            G.FillEllipse(brush, x + w - d - 1, y, d, d);
            G.FillEllipse(brush, x, y + h - d - 1, d, d);
            G.FillEllipse(brush, x + w - d - 1, y + h - d - 1, d, d);
        }

        /// <summary>Panel kartu: bayangan + isi + garis highlight atas.</summary>
        public static void Card(int x, int y, int w, int h, Color fill, Color border)
        {
            FillRound(x + 2, y + 3, w, h, 8, Color.FromArgb(0, 0, 0));
            FillRound(x, y, w, h, 8, border);
            FillRound(x + 1, y + 1, w - 2, h - 2, 7, fill);
            Line(x + 8, y + 1, x + w - 9, y + 1, Mathx.Mix(fill, Color.White, 50));
        }

        /// <summary>Gradien vertikal dengan pita-pita horizontal.</summary>
        public static void VGradient(int x, int y, int w, int h, Color top, Color bottom, int bands)
        {
            if (bands < 2) bands = 2;
            for (int i = 0; i < bands; i++)
            {
                int y0 = y + h * i / bands;
                int y1 = y + h * (i + 1) / bands;
                Fill(x, y0, w, y1 - y0, Mathx.Mix(top, bottom, i * 256 / (bands - 1)));
            }
        }

        public static void HGradient(int x, int y, int w, int h, Color left, Color right, int bands)
        {
            if (bands < 2) bands = 2;
            for (int i = 0; i < bands; i++)
            {
                int x0 = x + w * i / bands;
                int x1 = x + w * (i + 1) / bands;
                Fill(x0, y, x1 - x0, h, Mathx.Mix(left, right, i * 256 / (bands - 1)));
            }
        }

        /// <summary>Latar gradien layar penuh standar, di-cache sebagai bitmap (satu blit per frame).</summary>
        public static void Background()
        {
            if (gradientBg == null)
            {
                try
                {
                    gradientBg = new Bitmap(W, H);
                    gradientG = Graphics.FromImage(gradientBg);
                    var saved = G;
                    G = gradientG;
                    VGradient(0, 0, W, H, Theme.BgTop, Theme.BgBottom, 34);
                    G = saved;
                }
                catch
                {
                    gradientBg = null;
                }
            }
            if (gradientBg != null) G.DrawImage(gradientBg, 0, 0);
            else VGradient(0, 0, W, H, Theme.BgTop, Theme.BgBottom, 17);
        }

        public static void FillTriangle(int x1, int y1, int x2, int y2, int x3, int y3, Color c)
        {
            // urutkan berdasarkan y
            int t;
            if (y1 > y2) { t = y1; y1 = y2; y2 = t; t = x1; x1 = x2; x2 = t; }
            if (y1 > y3) { t = y1; y1 = y3; y3 = t; t = x1; x1 = x3; x3 = t; }
            if (y2 > y3) { t = y2; y2 = y3; y3 = t; t = x2; x2 = x3; x3 = t; }
            if (y3 == y1) { int a = Math.Min(x1, Math.Min(x2, x3)), b = Math.Max(x1, Math.Max(x2, x3)); Fill(a, y1, b - a + 1, 1, c); return; }
            brush.Color = c;
            for (int y = y1; y <= y3; y++)
            {
                int xa = x1 + (x3 - x1) * (y - y1) / (y3 - y1);
                int xb;
                if (y < y2) xb = y2 == y1 ? x2 : x1 + (x2 - x1) * (y - y1) / (y2 - y1);
                else xb = y3 == y2 ? x2 : x2 + (x3 - x2) * (y - y2) / (y3 - y2);
                if (xa > xb) { t = xa; xa = xb; xb = t; }
                G.FillRectangle(brush, xa, y, xb - xa + 1, 1);
            }
        }

        /// <summary>Busur dari startDeg sepanjang sweepDeg (0 = kanan, searah jarum jam).</summary>
        public static void Arc(int cx, int cy, int r, double startDeg, double sweepDeg, Color c, int width)
        {
            int steps = (int)(Math.Abs(sweepDeg) / 6) + 1;
            double a0 = Mathx.DegToRad(startDeg);
            int px = cx + (int)(Math.Cos(a0) * r), py = cy + (int)(Math.Sin(a0) * r);
            for (int i = 1; i <= steps; i++)
            {
                double a = Mathx.DegToRad(startDeg + sweepDeg * i / steps);
                int nx = cx + (int)(Math.Cos(a) * r), ny = cy + (int)(Math.Sin(a) * r);
                Line(px, py, nx, ny, c, width);
                px = nx; py = ny;
            }
        }

        // ---------------- Teks ----------------

        public static void Text(string s, int x, int y, Color c)
        {
            if (s == null) return;
            brush.Color = c;
            G.DrawString(s, Font, brush, x, y);
        }

        public static void TextShadow(string s, int x, int y, Color c)
        {
            Text(s, x + 1, y + 1, Color.Black);
            Text(s, x, y, c);
        }

        public static int TextWidth(string s)
        {
            if (s == null || s.Length == 0) return 0;
            var cached = widthCache[s];
            if (cached != null) return (int)cached;
            int w;
            try { w = (int)G.MeasureString(s, Font).Width; }
            catch { w = s.Length * 7; }
            if (widthCache.Count > 400) widthCache.Clear();
            widthCache[s] = w;
            return w;
        }

        public static void TextCenter(string s, int cx, int y, Color c) => Text(s, cx - TextWidth(s) / 2, y, c);
        public static void TextRight(string s, int right, int y, Color c) => Text(s, right - TextWidth(s), y, c);

        class BigEntry
        {
            public Bitmap Bmp;
            public Graphics G;
            public int W, Hh;
        }

        /// <summary>
        /// Teks besar: dirender sekali ke bitmap kecil (transparan) lalu di-stretch.
        /// Di-cache per (teks,warna); cache dibersihkan bila terlalu banyak.
        /// </summary>
        public static int TextBig(string s, int x, int y, int scale, Color c)
        {
            if (s == null || s.Length == 0) return 0;
            if (scale <= 1) { Text(s, x, y, c); return TextWidth(s); }
            var e = GetBig(s, c);
            if (e == null) { Text(s, x, y, c); return TextWidth(s); }
            G.StretchImage(x, y, e.W * scale, e.Hh * scale, e.Bmp, 0, 0, e.W, e.Hh, 255);
            return e.W * scale;
        }

        public static int BigWidth(string s, int scale) => scale <= 1 ? TextWidth(s) : TextWidth(s) * scale;

        public static void TextBigCenter(string s, int cx, int y, int scale, Color c) => TextBig(s, cx - BigWidth(s, scale) / 2, y, scale, c);

        public static void TextBigShadow(string s, int x, int y, int scale, Color c)
        {
            TextBig(s, x + scale, y + scale, scale, Color.FromArgb(8, 8, 12));
            TextBig(s, x, y, scale, c);
        }

        static BigEntry GetBig(string s, Color c)
        {
            string key = s + "|" + c.ToArgb();
            var e = (BigEntry)bigTextCache[key];
            if (e != null) return e;
            try
            {
                if (bigTextCache.Count > 60) ClearBigCache();
                int w = TextWidth(s) + 1;
                int h = FontHeight + 1;
                var bmp = new Bitmap(w, h);
                var bg = Graphics.FromImage(bmp);
                bg.Clear();
                // hitam = transparan, jadi teks hitam diganti hampir-hitam
                Color tc = (c.R | c.G | c.B) == 0 ? Color.FromArgb(8, 8, 8) : c;
                var b = new SolidBrush(tc);
                bg.DrawString(s, Font, b, 0, 0);
                b.Dispose();
                bmp.MakeTransparent(Color.Black);
                e = new BigEntry { Bmp = bmp, G = bg, W = w, Hh = h };
                bigTextCache[key] = e;
                return e;
            }
            catch
            {
                return null;
            }
        }

        public static void ClearBigCache()
        {
            foreach (var v in bigTextCache.Values)
            {
                var be = (BigEntry)v;
                try { be.G.Dispose(); } catch { }
                try { be.Bmp.Dispose(); } catch { }
            }
            bigTextCache.Clear();
        }

        /// <summary>Simbol derajat kecil (font bawaan tidak punya glyph °).</summary>
        public static void Degree(int x, int y, int r, Color c)
        {
            Circle(x + r, y + r, r, c);
            if (r > 2) Circle(x + r, y + r, r - 1, c);
        }
    }
}
