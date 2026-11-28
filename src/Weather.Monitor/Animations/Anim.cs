using System;
using System.Drawing;
using Weather.Monitor.Core;

namespace Weather.Monitor.Animations
{
    /// <summary>Basis animasi / screensaver. Render menggambar layar penuh 480x272.</summary>
    internal abstract class Anim
    {
        public abstract string Name { get; }
        public abstract string Desc { get; }
        public virtual Color Color => Theme.Gallery;
        protected long T;   // ms sejak mulai

        public void Start() { T = 0; Init(); }
        public void Tick(int dt) { T += dt; Step(dt); }

        protected virtual void Init() { }
        protected abstract void Step(int dt);
        public abstract void Render();
        public virtual void Stop() { }
    }

    /// <summary>
    /// Kanvas piksel resolusi rendah: diisi via indeks palet lalu di-stretch ke layar penuh.
    /// Dipakai efek per-piksel (plasma, api) supaya tetap lancar di MCU.
    /// </summary>
    internal class PixelCanvas
    {
        public readonly int W, H;
        public readonly Color[] Palette = new Color[256];
        readonly Bitmap bmp;
        readonly byte[] last;

        public PixelCanvas(int w, int h)
        {
            W = w; H = h;
            bmp = new Bitmap(w, h);
            last = new byte[w * h];
            for (int i = 0; i < last.Length; i++) last[i] = 255;
        }

        /// <summary>Set piksel; hanya memanggil native bila nilainya berubah (hemat waktu).</summary>
        public void Set(int x, int y, int index)
        {
            int k = y * W + x;
            byte v = (byte)index;
            if (last[k] == v) return;
            last[k] = v;
            bmp.SetPixel(x, y, Palette[v]);
        }

        public void Invalidate()
        {
            for (int i = 0; i < last.Length; i++) last[i] = 255;
        }

        public void Blit()
        {
            Gfx.G.StretchImage(0, 0, Gfx.W, Gfx.H, bmp, 0, 0, W, H, 255);
        }

        public void Dispose()
        {
            try { bmp.Dispose(); } catch { }
        }
    }
}
