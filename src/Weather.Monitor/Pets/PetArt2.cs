using System;
using System.Drawing;
using Weather.Monitor.Core;

namespace Weather.Monitor.Pets
{
    internal static partial class PetArt
    {
        // ------------------------------------------------------------ SUPER HERO (2D jubah)

        static void Hero()
        {
            long t = P.T;
            double g = StageGrow();
            Color suit = P.Main, cape = P.Accent, skin = Color.FromArgb(255, 210, 170);
            Color hair = P.Stage == Stage.Elder ? Color.FromArgb(210, 210, 220) : Color.FromArgb(40, 30, 30);
            bool flying = P.Special;
            int flut = Sin(t, flying ? 260 : 900, flying ? 8 : 4);
            double bh = 24 + 10 * g;
            double bv = 14 + bh / 2;

            // jubah di belakang
            double cl = bh + 14 + (flying ? 6 : 0);
            Tri(-10, bv + bh / 2, 10, bv + bh / 2, -22 - flut - (flying ? 14 : 0), bv + bh / 2 - cl, Mathx.Scale(cape, 170));
            Tri(-10, bv + bh / 2, 10, bv + bh / 2, -8 - flut / 2 - (flying ? 18 : 0), bv + bh / 2 - cl - 4, cape);
            if (flying)
                for (int k = 0; k < 3; k++)
                    Ln(-34 - k * 6, bv + 12 - k * 10, -54 - k * 6, bv + 12 - k * 10, Color.FromArgb(220, 240, 255), 1.5);

            // sepatu
            int step = P.Walking ? Sin(t, 360, 4) : 0;
            Box(-7, 7 + step, 10, 14, 4, cape);
            Box(7, 7 - step, 10, 14, 4, cape);
            // badan
            Box(0, bv, 26 + 6 * g, bh, 8, suit);
            Box(0, 14 + 3, 26 + 6 * g, 4, 1, Theme.Warn);
            // lambang
            double ev = bv + bh * 0.15;
            Tri(0, ev + 8, -7, ev, 7, ev, Theme.Warn);
            Tri(0, ev - 8, -7, ev, 7, ev, Theme.Warn);
            Circ(0, ev, 2.5, cape);
            // lengan: satu terangkat saat senang / terbang
            bool raise = flying || P.Mood == Mood.Happy;
            double sh = bv + bh / 2 - 4;
            Ln(13 + 3 * g, sh, 20 + 3 * g, raise ? sh + 16 : sh - 14, suit, 5);
            Circ(20 + 3 * g, raise ? sh + 18 : sh - 15, 4, skin);
            Ln(-13 - 3 * g, sh, -18 - 3 * g, sh - 14, suit, 5);
            Circ(-18 - 3 * g, sh - 15, 4, skin);

            // kepala
            double hv = bv + bh / 2 + 18;
            Circ(0, hv, 19, skin);
            // rambut jabrik
            for (int k = 0; k < 5; k++)
                Tri(-16 + k * 8, hv + 12, -8 + k * 8, hv + 12, -14 + k * 8 + Sin(t + k * 100, 1300, 2), hv + 25, hair);
            Ell(0, hv + 11, 18, 7, hair);
            // topeng
            Box(0, hv + 1, 38, 11, 5, Mathx.Scale(suit, 200));
            FaceAt(0, hv + 1, 14, 4.5, 11, 9, false, Color.Black, false);
        }

        // ------------------------------------------------------------ PRISMA (3D low-poly, rotasi & shading)

        static readonly double[] vx = new double[10], vy = new double[10], vz = new double[10];
        static readonly int[] sx = new int[10], sy = new int[10];

        static void Prisma()
        {
            long t = P.T;
            int ring = P.Stage == Stage.Baby ? 4 : (P.Stage == Stage.Child ? 5 : 6);
            double R = 30;
            double cv = 52;
            int hue = P.Mood == Mood.Happy ? 300 : P.Mood == Mood.Sad ? 230 : P.Mood == Mood.Sick ? 95 : 195;
            hue = (hue + (int)(t / 60) % 30) % 360;

            // titik model: 0 = puncak, 1 = dasar, 2.. = cincin
            double ang = t / 700.0;
            double tilt = 0.35 + SinD(t, 3000) * 0.1;
            double ct = Math.Cos(tilt), st = Math.Sin(tilt);
            for (int i = 0; i < ring + 2; i++)
            {
                double x, y, z;
                if (i == 0) { x = 0; y = 1.45; z = 0; }
                else if (i == 1) { x = 0; y = -1.25; z = 0; }
                else
                {
                    double a = ang + (i - 2) * 2 * Math.PI / ring;
                    x = Math.Cos(a); z = Math.Sin(a); y = 0.25;
                }
                // tilt sekitar sumbu X
                double y2 = y * ct - z * st, z2 = y * st + z * ct;
                vx[i] = x; vy[i] = y2; vz[i] = z2;
                sx[i] = X(x * R);
                sy[i] = Y(cv + y2 * R);
            }

            // kilau di bawah kristal
            Ell(0, cv - R * 1.35, R * 0.7, R * 0.16, Mathx.Hsv(hue, 120, 200));

            // 2*ring sisi segitiga; urutkan dari belakang ke depan (painter's algorithm)
            int nf = ring * 2;
            for (int i = 0; i < nf; i++)
            {
                int k = i % ring;
                fa[i] = i < ring ? 0 : 1; fb[i] = 2 + k; fc[i] = 2 + (k + 1) % ring;
                fz[i] = vz[fa[i]] + vz[fb[i]] + vz[fc[i]];
                order[i] = i;
            }
            for (int i = 1; i < nf; i++)
            {
                int o = order[i]; int j = i - 1;
                while (j >= 0 && fz[order[j]] > fz[o]) { order[j + 1] = order[j]; j--; }
                order[j + 1] = o;
            }
            for (int i = 0; i < nf; i++) Face3(order[i], hue);

            // serpihan yang mengorbit (remaja ke atas)
            if (P.Stage >= Stage.Teen)
                for (int k = 0; k < 3; k++)
                {
                    int oa = (int)(t / 3) + k * 341;
                    double u = Mathx.ICos(oa) * 46.0 / 1024, v = cv + Mathx.ISin(oa) * 10.0 / 1024 + Sin(t + k * 300, 1000, 4);
                    double r = 4;
                    Color c = Mathx.Hsv(hue + 40 * k, 160, 255);
                    Tri(u, v + r, u - r, v, u + r, v, c);
                    Tri(u, v - r, u - r, v, u + r, v, Mathx.Scale(c, 170));
                }

            FaceAt(0, cv + 4, 16, 4.5, 11, 9, false, Color.Black, P.Mood == Mood.Happy);
        }

        static readonly int[] fa = new int[16], fb = new int[16], fc = new int[16], order = new int[16];
        static readonly double[] fz = new double[16];

        static void Face3(int f, int hue)
        {
            int a = fa[f], b = fb[f], c = fc[f];
            double ux = vx[b] - vx[a], uy = vy[b] - vy[a], uz = vz[b] - vz[a];
            double wx = vx[c] - vx[a], wy = vy[c] - vy[a], wz = vz[c] - vz[a];
            double nx = uy * wz - uz * wy, ny = uz * wx - ux * wz, nz = ux * wy - uy * wx;
            double len = Math.Sqrt(nx * nx + ny * ny + nz * nz);
            if (len < 1e-6) return;
            // paksa normal menghadap keluar (dari pusat ke titik berat sisi)
            double cx = vx[a] + vx[b] + vx[c], cy = vy[a] + vy[b] + vy[c] - 0.3, cz = vz[a] + vz[b] + vz[c];
            if (nx * cx + ny * cy + nz * cz < 0) len = -len;
            nx /= len; ny /= len; nz /= len;
            // cahaya dari kiri-atas-depan (z positif = ke arah penonton)
            double light = nx * -0.45 + ny * 0.6 + nz * 0.66;
            if (light < 0) light = 0;
            int v = 60 + (int)(195 * light);
            if (v > 255) v = 255;
            Gfx.FillTriangle(sx[a], sy[a], sx[b], sy[b], sx[c], sy[c], Mathx.Hsv(hue + (f % 3) * 8, 140 + (f % 2) * 50, v));
        }

        // ------------------------------------------------------------ BIT (pixel art 8-bit)

        static readonly string[] BitBody =
        {
            "..D......D..",
            ".DAD....DAD.",
            ".DMMDDDDMMD.",
            "DMMMMMMMMMMD",
            "DMLLMMMMMMMD",
            "DMLMMMMMMMMD",
            "DMMMMMMMMMMD",
            "DMMMMMMMMMMD",
            "DMMMMMMMMMMD",
            ".DMMMMMMMMD.",
        };
        static readonly string[] BitFeetA = { "..DAD..DAD..", "..DDD..DDD.." };
        static readonly string[] BitFeetB = { ".DAD....DAD.", ".DDD....DDD." };

        static void Bit()
        {
            long t = P.T;
            int px = Math.Max(2, (int)(7 * P.S));
            int rows = BitBody.Length + 2;
            int w = 12 * px;
            // posisi dikunci ke grid piksel agar terasa retro
            int hop = P.Walking ? ((t / 200) % 2 == 0 ? px : 0) : 0;
            int left = (P.Cx - w / 2) / px * px;
            int top = (P.Gy - P.Lift - rows * px - hop) / px * px;
            Color dark = Mathx.Scale(P.Main, 90), light = Mathx.Mix(P.Main, White, 160);

            for (int r = 0; r < rows; r++)
            {
                string line = r < BitBody.Length ? BitBody[r] : ((t / 200) % 2 == 0 || !P.Walking ? BitFeetA : BitFeetB)[r - BitBody.Length];
                for (int c = 0; c < 12; c++)
                {
                    char ch = line[P.Face == 1 ? c : 11 - c];
                    if (ch == '.') continue;
                    Color col = ch == 'M' ? P.Main : ch == 'A' ? P.Accent : ch == 'L' ? light : dark;
                    Gfx.Fill(left + c * px, top + r * px, px, px, col);
                }
            }
            // mata & mulut piksel
            int e1 = P.Face == 1 ? 4 : 3, e2 = P.Face == 1 ? 8 : 7, er = 4;
            BitEye(left + e1 * px, top + er * px, px);
            BitEye(left + e2 * px, top + er * px, px);
            int mc = P.Face == 1 ? 6 : 5, mr = 7;
            int mx = left + mc * px, my = top + mr * px;
            P.MouthX = mx; P.MouthY = my;
            switch (P.Mouth)
            {
                case MouthState.Smile:
                case MouthState.Cat:
                    Gfx.Fill(mx - px, my, px, px, Ink); Gfx.Fill(mx, my + px, px, px, Ink); Gfx.Fill(mx + px, my, px, px, Ink);
                    break;
                case MouthState.Grin:
                case MouthState.O:
                    Gfx.Fill(mx - px / 2, my, px * 2, px * 2, MouthIn); Gfx.Fill(mx, my + px, px, px, Tongue);
                    break;
                case MouthState.Frown:
                    Gfx.Fill(mx - px, my + px, px, px, Ink); Gfx.Fill(mx, my, px, px, Ink); Gfx.Fill(mx + px, my + px, px, px, Ink);
                    break;
                case MouthState.Chew:
                    if ((t / 130) % 2 == 0) Gfx.Fill(mx - px / 2, my, px * 2, px * 2, MouthIn);
                    else Gfx.Fill(mx - px, my + px / 2, px * 3, px / 2 + 1, Ink);
                    break;
                default:
                    Gfx.Fill(mx - px, my + px / 2, px * 3, Math.Max(1, px / 2), Ink);
                    break;
            }
            // kacamata piksel saat tua
            if (P.Stage == Stage.Elder)
            {
                Color gl = Color.FromArgb(220, 200, 90);
                Gfx.Rect(left + e1 * px - px, top + er * px - px, px * 3, px * 3, gl);
                Gfx.Rect(left + e2 * px - px, top + er * px - px, px * 3, px * 3, gl);
            }
        }

        static void BitEye(int x, int y, int px)
        {
            switch (P.Eyes)
            {
                case EyeState.Happy:
                    Gfx.Fill(x - px, y + px / 2, px, px / 2 + 1, Ink); Gfx.Fill(x, y, px, px / 2 + 1, Ink); Gfx.Fill(x + px, y + px / 2, px, px / 2 + 1, Ink);
                    break;
                case EyeState.Closed:
                    Gfx.Fill(x - px / 2, y + px / 2, px * 2, Math.Max(1, px / 2), Ink);
                    break;
                case EyeState.Dead:
                case EyeState.Dizzy:
                    Gfx.Fill(x - px / 2, y - px / 2, px / 2, px / 2, Ink); Gfx.Fill(x + px, y - px / 2, px / 2, px / 2, Ink);
                    Gfx.Fill(x, y, px, px, Ink);
                    Gfx.Fill(x - px / 2, y + px, px / 2, px / 2, Ink); Gfx.Fill(x + px, y + px, px / 2, px / 2, Ink);
                    break;
                default:
                    Gfx.Fill(x, y - (P.Eyes == EyeState.Wide ? px : 0), px, px * (P.Eyes == EyeState.Wide ? 3 : 2), Ink);
                    Gfx.Fill(x, y - (P.Eyes == EyeState.Wide ? px : 0), Math.Max(1, px / 2), Math.Max(1, px / 2), White);
                    if (P.Eyes == EyeState.Sad) Gfx.Fill(x - px / 2, y - px, px * 2, Math.Max(1, px / 3), Ink);
                    break;
            }
        }

        // ------------------------------------------------------------ NEBULA (partikel kosmik)

        static readonly int[] NebulaCount = { 0, 12, 20, 28, 36, 36 };

        static void Nebula()
        {
            long t = P.T;
            int n = NebulaCount[(int)P.Stage];
            double cv = 52;
            int speed = P.Special ? 1 : 4;
            // partikel di belakang inti
            NebulaParticles(n, cv, t, speed, false);
            // inti bercahaya berlapis
            int pulse = Sin(t, 1400, 3);
            if (P.Stage == Stage.Elder) Circ(0, cv, 44, Mathx.Scale(P.Accent, 40));
            Circ(0, cv, 38 + pulse, Mathx.Scale(P.Main, 45));
            Circ(0, cv, 32 + pulse, Mathx.Scale(P.Main, 90));
            Circ(0, cv, 26, Mathx.Scale(P.Main, 170));
            Circ(0, cv, 20, P.Main);
            Circ(-6, cv + 7, 8, Mathx.Mix(P.Main, White, 150));
            Circ(-8, cv + 10, 3, White);
            FaceAt(0, cv + 2, 16, 4.5, 9, 9, false, Color.Black, P.Mood == Mood.Happy);
            NebulaParticles(n, cv, t, speed, true);
        }

        static void NebulaParticles(int n, double cv, long t, int speed, bool front)
        {
            for (int i = 0; i < n; i++)
            {
                int a = (int)(t / (speed + i % 3)) + i * 1024 / Math.Max(1, n) * 7;
                int z = Mathx.ISin(a);
                if ((z >= 0) != front) continue;
                double r = 34 + (i * 37 % 30);
                double u = Mathx.ICos(a) * r / 1024;
                double v = cv + z * r * 0.32 / 1024 + ((i % 5) - 2) * 4;
                Color c = Mathx.Hsv((i * 25 + (int)(t / 30)) % 360 < 180 ? 270 + i * 3 : 170 + i * 2, 160, front ? 255 : 120);
                double sz = front ? 2.2 + (i % 3) * 0.6 : 1.4;
                Circ(u, v, sz, c);
            }
        }

        // ------------------------------------------------------------ DINO (2D kartun)

        static readonly int[] SpikeCount = { 0, 3, 4, 5, 6, 6 };

        static void Dino()
        {
            long t = P.T;
            double g = StageGrow();
            Color main = P.Main, dark = Mathx.Scale(main, 150), belly = Color.FromArgb(245, 240, 200);
            int wag = Sin(t, P.Mood == Mood.Happy ? 350 : 1100, 8);

            // ekor
            Tri(-18, 30, -18, 12, -52 - 6 * g, 14 + wag, main);
            Tri(-18, 30, -30, 20, -52 - 6 * g, 14 + wag, dark);
            // duri warna-warni sepanjang punggung
            int ns = SpikeCount[(int)P.Stage];
            for (int k = 0; k < ns; k++)
            {
                double f = k / (double)Math.Max(1, ns - 1);
                double u = -40 + f * 46, v = 22 + Math.Sin(f * 3.0) * 26;
                Color c = Mathx.Hsv(20 + k * 40, 200, 255);
                Tri(u - 5, v, u + 5, v + 2, u - 1, v + 12, c);
            }
            // kaki
            int step = P.Walking ? Sin(t, 380, 5) : 0;
            Ell(-10, 7 + step, 8, 8, dark);
            Ell(12, 7 - step, 8, 8, dark);
            // badan
            Ell(0, 26, 26, 22, main);
            Ell(7, 22, 15, 14, belly);
            Circ(-12, 32, 3.5, dark);
            Circ(-4, 40, 2.5, dark);
            // tangan kecil
            Ln(16, 30, 24, 26 + (P.Mood == Mood.Happy ? Sin(t, 250, 4) : 0), dark, 3.5);
            // kepala
            Ell(16, 54, 22, 18, main);
            Ell(26, 48, 14, 9, Mathx.Mix(main, belly, 80));
            Circ(34, 52, 1.5, Ink);
            Circ(6, 64, 3, dark);
            FaceAt(18, 59, 14, 5.5, 13, 10, false, Color.Black, P.Mood == Mood.Happy);
            P.MouthX = X(30); P.MouthY = Y(46);
        }
    }
}
