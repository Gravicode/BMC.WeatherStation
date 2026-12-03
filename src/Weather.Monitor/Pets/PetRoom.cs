using System;
using System.Drawing;
using Weather.Monitor.Core;
using Weather.Monitor.Services;

namespace Weather.Monitor.Pets
{
    /// <summary>Habitat tiap spesies: dinding, jendela (siang/malam), dekorasi khas, lantai.</summary>
    internal static class PetRoom
    {
        static readonly Color Black = Color.FromArgb(0, 0, 0);

        public static bool IsNight
        {
            get
            {
                if (!TimeService.Synced) return false;
                int h = TimeService.Now.Hour;
                return h >= 18 || h < 6;
            }
        }

        public static Color ShadowColor(Species s, bool dark) => Mathx.Scale(SpeciesInfo.Of(s).Floor, dark ? 45 : 140);

        public static void Draw(Species s, int top, int floorY, int bottom, bool dark, long t)
        {
            var info = SpeciesInfo.Of(s);
            int k = dark ? 85 : 256;
            Color wt = Mathx.Scale(info.RoomTop, k), wb = Mathx.Scale(info.RoomBottom, k), fl = Mathx.Scale(info.Floor, k);
            Gfx.VGradient(0, top, Gfx.W, floorY - top, wt, wb, 10);

            Window(Gfx.W - 128, top + 12, 96, 62, dark || IsNight, dark, t);
            Decor(s, top, floorY, dark, t, k);

            // lantai + papan
            Gfx.Fill(0, floorY - 3, Gfx.W, 3, Mathx.Scale(fl, 170));
            Gfx.Fill(0, floorY, Gfx.W, bottom - floorY, fl);
            Color line = Mathx.Scale(fl, 200);
            for (int x = 40; x < Gfx.W; x += 80) Gfx.Line(x, floorY, x - 30, bottom, line);
            Gfx.Line(0, floorY + (bottom - floorY) / 2, Gfx.W, floorY + (bottom - floorY) / 2, line);
        }

        static void Window(int x, int y, int w, int h, bool night, bool lightsOff, long t)
        {
            Color frame = lightsOff ? Color.FromArgb(50, 45, 50) : Color.FromArgb(180, 150, 110);
            Gfx.FillRound(x - 5, y - 5, w + 10, h + 10, 6, frame);
            if (night)
            {
                Gfx.VGradient(x, y, w, h, Color.FromArgb(10, 14, 40), Color.FromArgb(30, 30, 70), 5);
                Gfx.FillCircle(x + w - 22, y + 18, 10, Color.FromArgb(250, 245, 200));
                Gfx.FillCircle(x + w - 17, y + 14, 9, Color.FromArgb(20, 22, 55));
                for (int i = 0; i < 7; i++)
                {
                    bool tw = ((t / 400) + i) % 3 != 0;
                    Gfx.Fill(x + 8 + (i * 29) % (w - 16), y + 6 + (i * 17) % (h - 12), tw ? 2 : 1, tw ? 2 : 1, Color.FromArgb(255, 255, 220));
                }
            }
            else
            {
                Gfx.VGradient(x, y, w, h, Color.FromArgb(90, 170, 255), Color.FromArgb(190, 230, 255), 5);
                Gfx.FillCircle(x + 20, y + 18, 9, Color.FromArgb(255, 230, 90));
                int cx = x + (int)((t / 60) % (w + 40)) - 20;
                Cloud(cx, y + h - 22, x, x + w);
                Cloud(x + (int)((t / 90 + 50) % (w + 40)) - 20, y + 16, x, x + w);
            }
            Gfx.Fill(x + w / 2 - 2, y, 4, h, frame);
            Gfx.Fill(x, y + h / 2 - 2, w, 4, frame);
        }

        static void Cloud(int cx, int cy, int minX, int maxX)
        {
            if (cx - 14 < minX || cx + 14 > maxX) return;
            Color c = Color.FromArgb(250, 252, 255);
            Gfx.FillCircle(cx, cy, 7, c);
            Gfx.FillCircle(cx - 8, cy + 3, 5, c);
            Gfx.FillCircle(cx + 8, cy + 3, 5, c);
        }

        static Color D(int r, int g, int b, int k) => Mathx.Scale(Color.FromArgb(r, g, b), k);

        static void Decor(Species s, int top, int floorY, bool dark, long t, int k)
        {
            switch (s)
            {
                case Species.Robot:
                    // stasiun pengisian + jalur sirkuit
                    for (int i = 0; i < 4; i++)
                    {
                        int y = top + 20 + i * 18;
                        Gfx.Line(10, y, 70 + i * 10, y, D(60, 200, 255, k / 3));
                        Gfx.FillCircle(70 + i * 10, y, 3, D(60, 200, 255, k / 2));
                    }
                    Gfx.FillRound(22, floorY - 70, 40, 70, 6, D(70, 80, 100, k));
                    Gfx.Fill(30, floorY - 60, 24, 30, D(15, 25, 40, k));
                    bool on = (t / 600) % 2 == 0;
                    Gfx.FillTriangle(44, floorY - 57, 36, floorY - 42, 44, floorY - 44, on ? D(80, 255, 120, k) : D(40, 120, 60, k));
                    Gfx.FillTriangle(40, floorY - 33, 48, floorY - 48, 40, floorY - 46, on ? D(80, 255, 120, k) : D(40, 120, 60, k));
                    break;
                case Species.Dragon:
                    // tumpukan harta + obor
                    for (int i = 0; i < 9; i++)
                        Gfx.FillCircle(30 + (i % 5) * 12 + (i / 5) * 6, floorY - 6 - (i / 5) * 9, 7, D(255, 200 - (i % 3) * 20, 40, k));
                    Gfx.FillTriangle(50, floorY - 40, 44, floorY - 24, 56, floorY - 24, D(120, 220, 255, k));
                    Gfx.Fill(24, top + 40, 6, 30, D(110, 70, 40, k));
                    if (!dark)
                    {
                        int fl = (int)(t / 80 % 3);
                        Gfx.FillCircle(27, top + 34 - fl, 7, Color.FromArgb(255, 150, 40));
                        Gfx.FillCircle(27, top + 32 - fl, 4, Color.FromArgb(255, 240, 150));
                    }
                    break;
                case Species.Kitsune:
                    // lentera kertas + gerbang torii
                    Gfx.Line(50, top, 50, top + 22, D(80, 60, 40, k));
                    Gfx.FillEllipse(34, top + 22, 32, 40, D(230, 60, 50, k));
                    Gfx.Fill(40, top + 22, 20, 3, D(40, 30, 30, k));
                    Gfx.Fill(40, top + 59, 20, 3, D(40, 30, 30, k));
                    if (!dark) Gfx.FillEllipse(42, top + 30, 16, 24, Color.FromArgb(255, 180, 90));
                    Gfx.Fill(90, floorY - 64, 8, 64, D(210, 50, 40, k));
                    Gfx.Fill(150, floorY - 64, 8, 64, D(210, 50, 40, k));
                    Gfx.Fill(80, floorY - 70, 88, 8, D(210, 50, 40, k));
                    Gfx.Fill(86, floorY - 54, 76, 5, D(210, 50, 40, k));
                    break;
                case Species.Mochi:
                    // bantal & bunga
                    Gfx.FillRound(20, floorY - 22, 80, 26, 12, D(255, 150, 180, k));
                    Gfx.FillRound(26, floorY - 20, 68, 10, 6, D(255, 200, 220, k));
                    for (int i = 0; i < 3; i++)
                    {
                        int fx = 130 + i * 22, fy = floorY - 24 - (i % 2) * 8;
                        Gfx.Line(fx, fy, fx, floorY, D(80, 170, 80, k), 2);
                        Color pc = Mathx.Scale(Mathx.Hsv(330 + i * 30, 120, 255), k);
                        for (int a = 0; a < 5; a++) Gfx.FillCircle(fx + (Mathx.ICos(a * 205) * 5 >> 10), fy + (Mathx.ISin(a * 205) * 5 >> 10), 4, pc);
                        Gfx.FillCircle(fx, fy, 3, D(255, 230, 100, k));
                    }
                    break;
                case Species.Alien:
                    // poster planet + bintang di dinding
                    for (int i = 0; i < 12; i++)
                    {
                        bool tw = ((t / 300) + i) % 4 != 0;
                        Gfx.Fill((i * 83) % 330, top + 6 + (i * 37) % 100, tw ? 2 : 1, tw ? 2 : 1, D(255, 255, 255, k));
                    }
                    Gfx.FillCircle(60, top + 50, 22, D(240, 140, 80, k));
                    Gfx.FillEllipse(28, top + 46, 64, 9, D(240, 220, 160, k));
                    Gfx.FillCircle(60, top + 46, 18, D(240, 140, 80, k));
                    Gfx.FillCircle(54, top + 40, 6, D(255, 190, 130, k));
                    break;
                case Species.Hero:
                    // poster lambang + samsak
                    Gfx.FillRound(24, top + 16, 56, 64, 4, D(240, 240, 250, k));
                    Gfx.FillTriangle(52, top + 26, 36, top + 46, 68, top + 46, D(230, 40, 50, k));
                    Gfx.FillTriangle(52, top + 68, 36, top + 46, 68, top + 46, D(230, 40, 50, k));
                    Gfx.FillCircle(52, top + 46, 6, D(255, 210, 40, k));
                    Gfx.Line(130, top, 130, floorY - 74, D(90, 90, 100, k), 2);
                    int sw = Mathx.ISin((int)(t / 3)) * 3 >> 10;
                    Gfx.FillRound(116 + sw, floorY - 74, 28, 54, 10, D(200, 50, 50, k));
                    Gfx.Fill(116 + sw, floorY - 62, 28, 4, D(240, 240, 240, k));
                    break;
                case Species.Prisma:
                    // gugus kristal
                    for (int i = 0; i < 5; i++)
                    {
                        int cx = 26 + i * 18, h = 26 + (i * 13) % 30;
                        Color c = Mathx.Scale(Mathx.Hsv(180 + i * 25 + (int)(t / 50) % 40, 150, 255), k);
                        Gfx.FillTriangle(cx - 8, floorY, cx + 8, floorY, cx, floorY - h, c);
                        Gfx.FillTriangle(cx, floorY, cx + 8, floorY, cx, floorY - h, Mathx.Scale(c, 170));
                    }
                    break;
                case Species.Bit:
                    // blok "?" + pipa hijau
                    int by = top + 34 + (Mathx.ISin((int)(t / 4)) * 2 >> 10);
                    Gfx.Fill(40, by, 30, 30, D(230, 150, 40, k));
                    Gfx.Rect(40, by, 30, 30, D(120, 60, 20, k));
                    Gfx.TextCenter("?", 55, by + 8, D(255, 255, 255, k));
                    Gfx.Fill(100, floorY - 44, 44, 44, D(40, 180, 60, k));
                    Gfx.Fill(94, floorY - 56, 56, 14, D(60, 210, 80, k));
                    Gfx.Fill(104, floorY - 40, 6, 40, D(130, 240, 140, k));
                    break;
                case Species.Nebula:
                    // galaksi spiral & bintang berkelip
                    for (int i = 0; i < 18; i++)
                    {
                        int a = i * 80 + (int)(t / 20);
                        int r = 6 + i * 2;
                        Gfx.Fill(70 + (Mathx.ICos(a) * r >> 10), top + 60 + (Mathx.ISin(a) * r / 2 >> 10), 2, 2, Mathx.Scale(Mathx.Hsv(260 + i * 5, 150, 255), k));
                    }
                    for (int i = 0; i < 16; i++)
                    {
                        bool tw = ((t / 250) + i) % 5 != 0;
                        Gfx.Fill((i * 97 + 150) % 330, top + 8 + (i * 41) % 110, tw ? 2 : 1, tw ? 2 : 1, D(255, 255, 255, k));
                    }
                    break;
                default:
                    // Dino: pakis & gunung berapi di dinding
                    Gfx.FillTriangle(30, top + 80, 90, top + 80, 60, top + 30, D(110, 80, 60, k));
                    Gfx.FillTriangle(52, top + 38, 68, top + 38, 60, top + 30, D(255, 100, 40, k));
                    if (!dark) Gfx.FillCircle(60 + (int)(t / 200 % 6), top + 24 - (int)(t / 100 % 10), 4, D(170, 170, 170, k));
                    for (int i = 0; i < 5; i++)
                    {
                        int fx = 130 + i * 8;
                        Gfx.Line(140, floorY, fx - 20 + i * 8, floorY - 30 - (i % 2) * 10, D(50, 150, 60, k), 3);
                    }
                    break;
            }
        }
    }
}
