using System;
using System.Drawing;
using Weather.Monitor.Core;

namespace Weather.Monitor.Animations
{
    /// <summary>Plasma demoscene dengan palet berputar (kanvas resolusi rendah di-stretch).</summary>
    internal class PlasmaAnim : Anim
    {
        public override string Name => "Plasma";
        public override string Desc => "Efek demoscene";
        public override Color Color => Color.FromArgb(220, 80, 255);
        const int W = 60, H = 34;
        PixelCanvas canvas;
        readonly byte[] baseVal = new byte[W * H];

        protected override void Init()
        {
            if (canvas == null) canvas = new PixelCanvas(W, H);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    double v = Math.Sin(x / 6.0) + Math.Sin(y / 4.0) + Math.Sin((x + y) / 8.0)
                             + Math.Sin(Math.Sqrt((x - W / 2) * (x - W / 2) + (y - H / 2) * (y - H / 2)) / 4.0);
                    baseVal[y * W + x] = (byte)((v + 4) * 255 / 8);
                }
        }

        protected override void Step(int dt)
        {
            int shift = (int)(T / 12);
            for (int i = 0; i < 256; i++)
            {
                int k = (i + shift) & 255;
                canvas.Palette[i] = Color.FromArgb(
                    127 + (Mathx.ISin(k * 4) * 127 >> 10),
                    127 + (Mathx.ISin(k * 4 + 341) * 127 >> 10),
                    127 + (Mathx.ISin(k * 4 + 682) * 127 >> 10)); // tetap 0..254
            }
            canvas.Invalidate(); // palet berubah: semua piksel perlu ditulis ulang
            int wob = (int)(T / 40);
            for (int y = 0; y < H; y++)
            {
                int row = y * W;
                int off = Mathx.ISin(wob + y * 30) >> 7;
                for (int x = 0; x < W; x++)
                    canvas.Set(x, y, (baseVal[row + x] + off) & 255);
            }
        }

        public override void Render() => canvas.Blit();

        public override void Stop() { canvas?.Dispose(); canvas = null; }
    }

    /// <summary>Api klasik (propagasi panas ke atas) pada kanvas resolusi rendah.</summary>
    internal class FireAnim : Anim
    {
        public override string Name => "Api Unggun";
        public override string Desc => "Simulasi api";
        public override Color Color => Color.FromArgb(255, 110, 20);
        const int W = 64, H = 36;
        PixelCanvas canvas;
        readonly int[] heat = new int[W * H];

        protected override void Init()
        {
            if (canvas == null) canvas = new PixelCanvas(W, H);
            for (int i = 0; i < 256; i++)
            {
                int r = Math.Min(255, i * 3), g = Math.Max(0, Math.Min(255, i * 3 - 255)), b = Math.Max(0, Math.Min(255, i * 3 - 510));
                canvas.Palette[i] = Color.FromArgb(r, g, b);
            }
            canvas.Invalidate();
            for (int i = 0; i < heat.Length; i++) heat[i] = 0;
        }

        protected override void Step(int dt)
        {
            int bottom = (H - 1) * W;
            for (int x = 0; x < W; x++) heat[bottom + x] = Mathx.Rand(4) == 0 ? 0 : 160 + Mathx.Rand(96);
            for (int y = 0; y < H - 1; y++)
            {
                int row = y * W, below = row + W;
                for (int x = 0; x < W; x++)
                {
                    int xl = x == 0 ? 0 : x - 1, xr = x == W - 1 ? x : x + 1;
                    int b2 = y + 2 < H ? below + W + x : below + x;
                    int v = (heat[below + xl] + heat[below + x] + heat[below + xr] + heat[b2]) * 63 / 256;
                    heat[row + x] = v;
                }
            }
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    canvas.Set(x, y, heat[y * W + x]);
        }

        public override void Render() => canvas.Blit();

        public override void Stop() { canvas?.Dispose(); canvas = null; }
    }

    /// <summary>Hujan kode digital: kolom karakter jatuh dengan kepala terang.</summary>
    internal class DigitalRainAnim : Anim
    {
        public override string Name => "Hujan Kode";
        public override string Desc => "Karakter jatuh";
        public override Color Color => Color.FromArgb(40, 255, 90);
        const int ColW = 12, Rows = 18, Trail = 12;
        const int Cols = Gfx.W / ColW;
        readonly double[] head = new double[Cols], speed = new double[Cols];
        readonly char[] chars = new char[Cols * Rows];
        static readonly string Glyphs = "01ABCDEFGHJKLMNPQRSTUVWXYZ23456789$#@%&*+=<>";
        readonly string[] glyphStr;

        public DigitalRainAnim()
        {
            glyphStr = new string[Glyphs.Length];
            for (int i = 0; i < Glyphs.Length; i++) glyphStr[i] = Glyphs[i].ToString();
        }

        protected override void Init()
        {
            for (int c = 0; c < Cols; c++) { head[c] = Mathx.RandD(-Rows, Rows); speed[c] = Mathx.RandD(0.12, 0.35); }
            for (int i = 0; i < chars.Length; i++) chars[i] = (char)Mathx.Rand(Glyphs.Length);
        }

        protected override void Step(int dt)
        {
            for (int c = 0; c < Cols; c++)
            {
                head[c] += speed[c] * dt / 16.0;
                if (head[c] - Trail > Rows) { head[c] = -Mathx.Rand(8); speed[c] = Mathx.RandD(0.12, 0.35); }
            }
            for (int k = 0; k < 6; k++) chars[Mathx.Rand(chars.Length)] = (char)Mathx.Rand(Glyphs.Length);
        }

        public override void Render()
        {
            Gfx.Clear(Color.Black);
            int rowH = Gfx.H / Rows;
            for (int c = 0; c < Cols; c++)
            {
                int h = (int)head[c];
                for (int t = 0; t < Trail; t++)
                {
                    int r = h - t;
                    if (r < 0 || r >= Rows) continue;
                    Color col = t == 0 ? Color.FromArgb(220, 255, 220) : Color.FromArgb(0, 255 - t * 19, 40 + (t == 1 ? 60 : 0));
                    Gfx.Text(glyphStr[chars[r * Cols + c]], c * ColW + 1, r * rowH, col);
                }
            }
        }
    }

    /// <summary>Kembang api: roket naik lalu meledak menjadi partikel berwarna dengan gravitasi.</summary>
    internal class FireworksAnim : Anim
    {
        public override string Name => "Kembang Api";
        public override string Desc => "Pesta langit malam";
        public override Color Color => Color.FromArgb(255, 220, 60);
        const int P = 260;
        readonly double[] x = new double[P], y = new double[P], vx = new double[P], vy = new double[P];
        readonly int[] life = new int[P];
        readonly Color[] col = new Color[P];
        int next;
        double rx, ry, rvy; bool rocket; int launchAcc;
        Color rocketCol;

        protected override void Step(int dt)
        {
            double k = dt / 16.0;
            launchAcc += dt;
            if (!rocket && launchAcc > 700)
            {
                launchAcc = Mathx.Rand(400);
                rocket = true; rx = Mathx.Rand(60, Gfx.W - 60); ry = Gfx.H; rvy = -Mathx.RandD(5.5, 7.5);
                rocketCol = Mathx.Hsv(Mathx.Rand(360), 220, 255);
            }
            if (rocket)
            {
                ry += rvy * k; rvy += 0.09 * k;
                if (rvy > -1.2) { rocket = false; Explode((int)rx, (int)ry, rocketCol); }
            }
            for (int i = 0; i < P; i++)
            {
                if (life[i] <= 0) continue;
                life[i] -= dt;
                x[i] += vx[i] * k; y[i] += vy[i] * k;
                vy[i] += 0.05 * k; vx[i] *= 0.99; vy[i] *= 0.99;
            }
        }

        void Explode(int cx, int cy, Color c)
        {
            int n = 60;
            bool ring = Mathx.Rand(2) == 0;
            for (int i = 0; i < n; i++)
            {
                int k = next; next = (next + 1) % P;
                double a = i * Math.PI * 2 / n, s = ring ? 3.2 : Mathx.RandD(0.5, 3.5);
                x[k] = cx; y[k] = cy; vx[k] = Math.Cos(a) * s; vy[k] = Math.Sin(a) * s;
                life[k] = Mathx.Rand(900, 1600);
                col[k] = Mathx.Rand(5) == 0 ? Color.White : c;
            }
        }

        public override void Render()
        {
            Gfx.VGradient(0, 0, Gfx.W, Gfx.H, Color.FromArgb(2, 2, 12), Color.FromArgb(16, 10, 40), 8);
            // siluet kota
            for (int b = 0; b < 16; b++)
            {
                int h = 20 + (b * 37) % 50;
                Gfx.Fill(b * 30, Gfx.H - h, 28, h, Color.FromArgb(6, 6, 16));
                if (b % 3 == 0) Gfx.Fill(b * 30 + 8, Gfx.H - h + 8, 4, 4, Color.FromArgb(80, 70, 20));
            }
            if (rocket) { Gfx.Line((int)rx, (int)ry, (int)rx, (int)(ry + 10), rocketCol); Gfx.Fill((int)rx - 1, (int)ry - 1, 3, 3, Color.White); }
            for (int i = 0; i < P; i++)
            {
                if (life[i] <= 0) continue;
                int a = Math.Min(256, life[i] / 4);
                int s = life[i] > 800 ? 2 : 1;
                Gfx.Fill((int)x[i], (int)y[i], s, s, Mathx.Scale(col[i], a));
            }
        }
    }

    /// <summary>Terowongan cincin berputar dengan perspektif.</summary>
    internal class TunnelAnim : Anim
    {
        public override string Name => "Terowongan";
        public override string Desc => "Cincin perspektif";
        public override Color Color => Color.FromArgb(0, 200, 255);

        protected override void Step(int dt) { }

        public override void Render()
        {
            Gfx.Clear(Color.Black);
            double t = T / 1000.0;
            for (int i = 14; i >= 1; i--)
            {
                double z = i - (t * 2.5 % 1.0);
                if (z <= 0.2) continue;
                int r = (int)(220 / z);
                int cx = Gfx.W / 2 + (int)(Math.Sin(t + z * 0.4) * 50 / z * 3);
                int cy = Gfx.H / 2 + (int)(Math.Cos(t * 0.8 + z * 0.3) * 30 / z * 3);
                int br = (int)Mathx.Clamp(300 - z * 18, 30, 255);
                Color c = Mathx.Scale(Mathx.Hsv((int)(z * 25 + t * 60), 220, 255), br);
                // cincin poligon 12 sisi berputar
                int rot = (int)(t * 120) + i * 30;
                int px = 0, py = 0;
                for (int k = 0; k <= 12; k++)
                {
                    int a = rot + k * 1024 / 12;
                    int x = cx + (Mathx.ICos(a) * r >> 10), y = cy + (Mathx.ISin(a) * r >> 10);
                    if (k > 0) Gfx.Line(px, py, x, y, c, z < 3 ? 2 : 1);
                    px = x; py = y;
                }
            }
        }
    }
}
