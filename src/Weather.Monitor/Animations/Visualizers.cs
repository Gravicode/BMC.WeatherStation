using System;
using System.Drawing;
using Weather.Monitor.Core;

namespace Weather.Monitor.Animations
{
    /// <summary>
    /// Sumber "musik" sintetis untuk visualizer: kick drum, bass, melodi dan noise,
    /// menghasilkan spektrum & gelombang yang terasa hidup tanpa input audio.
    /// </summary>
    internal static class SynthMusic
    {
        public const int Bands = 32;
        public static readonly double[] Spectrum = new double[Bands];
        static double beatPhase;

        public static void Step(long t)
        {
            double bpm = 124;
            double beat = t * bpm / 60000.0;
            double frac = beat - Math.Floor(beat);
            double kick = Math.Exp(-frac * 6);
            double snare = ((int)beat % 2 == 1) ? Math.Exp(-frac * 9) : 0;
            double hat = Math.Exp(-((beat * 2) - Math.Floor(beat * 2)) * 14);
            beatPhase = beat;
            for (int i = 0; i < Bands; i++)
            {
                double f = i / (double)Bands;
                double v = 0;
                v += kick * Math.Max(0, 1 - f * 4) * 0.95;
                v += 0.35 * (0.5 + 0.5 * Math.Sin(t / 260.0 + i * 0.5)) * Math.Max(0, 1 - Math.Abs(f - 0.3) * 3);
                v += snare * Math.Max(0, 1 - Math.Abs(f - 0.55) * 2.5) * 0.7;
                v += hat * Math.Max(0, f - 0.6) * 1.4;
                v += 0.25 * (0.5 + 0.5 * Math.Sin(t / 170.0 * (1 + f) + i)) * (1 - f * 0.5);
                v += Mathx.RandD(0, 0.08);
                Spectrum[i] = Mathx.Clamp(v, 0, 1);
            }
        }

        public static double Beat => beatPhase;

        /// <summary>Sampel gelombang (-1..1) pada waktu t + offset.</summary>
        public static double Wave(long t, double x, int channel)
        {
            double b = beatPhase - Math.Floor(beatPhase);
            double env = 0.4 + 0.6 * Math.Exp(-b * 4);
            double ph = t / 1000.0;
            double s = Math.Sin(x * 0.11 + ph * 7 + channel) * 0.5
                     + Math.Sin(x * 0.31 + ph * 11) * 0.25 * (channel == 0 ? 1 : -1)
                     + Math.Sin(x * 0.047 - ph * 3) * 0.3;
            return Mathx.Clamp(s * env, -1, 1);
        }
    }

    /// <summary>Visualizer spektrum gaya pemutar musik klasik: bar LED bersegmen + puncak jatuh + pantulan.</summary>
    internal class SpectrumAnim : Anim
    {
        public override string Name => "Spektrum";
        public override string Desc => "Visualizer bar LED";
        public override Color Color => Color.FromArgb(60, 230, 90);
        readonly double[] level = new double[SynthMusic.Bands];
        readonly double[] peak = new double[SynthMusic.Bands];
        readonly int[] peakHold = new int[SynthMusic.Bands];

        protected override void Step(int dt)
        {
            SynthMusic.Step(T);
            for (int i = 0; i < level.Length; i++)
            {
                double v = SynthMusic.Spectrum[i];
                level[i] = v > level[i] ? v : level[i] - dt * 0.0016;
                if (level[i] < 0) level[i] = 0;
                if (level[i] >= peak[i]) { peak[i] = level[i]; peakHold[i] = 400; }
                else if ((peakHold[i] -= dt) <= 0) peak[i] -= dt * 0.0006;
            }
        }

        public override void Render()
        {
            Gfx.Clear(Color.FromArgb(4, 6, 10));
            const int segs = 20, segH = 9, baseY = 196;
            int n = level.Length;
            int bw = (Gfx.W - 20) / n;
            for (int i = 0; i < n; i++)
            {
                int x = 10 + i * bw;
                int lit = (int)(level[i] * segs);
                for (int s = 0; s < segs; s++)
                {
                    int y = baseY - s * segH;
                    Color c = s < 12 ? Color.FromArgb(40, 230, 80) : s < 17 ? Color.FromArgb(240, 220, 40) : Color.FromArgb(255, 60, 40);
                    if (s < lit)
                    {
                        Gfx.Fill(x, y - segH + 2, bw - 3, segH - 2, c);
                        // pantulan
                        if (s < 6) Gfx.Fill(x, baseY + 6 + s * 6, bw - 3, 4, Mathx.Scale(c, 70 - s * 10));
                    }
                    else Gfx.Fill(x, y - segH + 2, bw - 3, segH - 2, Mathx.Scale(c, 18));
                }
                int py = baseY - (int)(peak[i] * segs) * segH;
                Gfx.Fill(x, py - segH + 2, bw - 3, 3, Color.White);
            }
            Gfx.Text("BMC Player  -  124 BPM  -  synth", 12, 8, Color.FromArgb(40, 230, 80));
            Gfx.TextRight(((int)(T / 60000)).ToString("D2") + ":" + ((int)(T / 1000 % 60)).ToString("D2"), Gfx.W - 12, 8, Color.FromArgb(40, 230, 80));
        }
    }

    /// <summary>Osiloskop dua kanal dengan efek glow dan grid fosfor.</summary>
    internal class ScopeAnim : Anim
    {
        public override string Name => "Osiloskop";
        public override string Desc => "Gelombang stereo";
        public override Color Color => Color.FromArgb(0, 230, 200);

        protected override void Step(int dt) => SynthMusic.Step(T);

        public override void Render()
        {
            Gfx.Clear(Color.FromArgb(0, 12, 10));
            Color grid = Color.FromArgb(0, 40, 34);
            for (int x = 0; x < Gfx.W; x += 40) Gfx.Line(x, 0, x, Gfx.H, grid);
            for (int y = 16; y < Gfx.H; y += 40) Gfx.Line(0, y, Gfx.W, y, grid);
            Gfx.Line(0, 136, Gfx.W, 136, Color.FromArgb(0, 70, 60));
            DrawWave(0, 86, Color.FromArgb(0, 255, 180));
            DrawWave(1, 190, Color.FromArgb(255, 200, 0));
            Gfx.Text("CH1", 8, 6, Color.FromArgb(0, 255, 180));
            Gfx.Text("CH2", 8, 254, Color.FromArgb(255, 200, 0));
        }

        void DrawWave(int ch, int cy, Color c)
        {
            const int step = 6;
            int px = 0, py = cy + (int)(SynthMusic.Wave(T, 0, ch) * 44);
            for (int x = step; x <= Gfx.W; x += step)
            {
                int ny = cy + (int)(SynthMusic.Wave(T, x, ch) * 44);
                Gfx.Line(px, py + 2, x, ny + 2, Mathx.Scale(c, 60), 3);
                Gfx.Line(px, py, x, ny, c, 2);
                px = x; py = ny;
            }
        }
    }

    /// <summary>Kurva Lissajous / spirograf yang terus bermorfosis dengan warna pelangi.</summary>
    internal class LissajousAnim : Anim
    {
        public override string Name => "Lissajous";
        public override string Desc => "Kurva harmonik";
        public override Color Color => Color.FromArgb(255, 100, 220);

        protected override void Step(int dt) { }

        public override void Render()
        {
            Gfx.Clear(Color.FromArgb(6, 2, 14));
            double a = 3 + Math.Sin(T / 7000.0) * 2, b = 2 + Math.Cos(T / 9000.0) * 1.5;
            double delta = T / 1500.0;
            int cx = Gfx.W / 2, cy = Gfx.H / 2;
            const int n = 220;
            int px = 0, py = 0;
            for (int i = 0; i <= n; i++)
            {
                double t = i * Math.PI * 2 / n;
                int x = cx + (int)(Math.Sin(a * t + delta) * 200);
                int y = cy + (int)(Math.Sin(b * t) * 120);
                if (i > 0) Gfx.Line(px, py, x, y, Mathx.Hsv(i * 360 / n + (int)(T / 20), 230, 255), 2);
                px = x; py = y;
            }
        }
    }
}
