using System;
using System.Drawing;
using Weather.Monitor.Services;

namespace Weather.Monitor.Core
{
    /// <summary>Tombol sentuh sederhana dengan efek tekan.</summary>
    internal class UiButton
    {
        public int X, Y, W, H;
        public string Label;
        public Color Color;
        public Action OnClick;
        public bool Pressed;
        public bool Visible = true;
        public bool Toggled;

        public UiButton(int x, int y, int w, int h, string label, Color color, Action onClick)
        {
            X = x; Y = y; W = w; H = h; Label = label; Color = color; OnClick = onClick;
        }

        public bool Hit(int x, int y) => Visible && x >= X - 4 && x < X + W + 4 && y >= Y - 4 && y < Y + H + 4;

        public void Draw()
        {
            if (!Visible) return;
            int off = Pressed ? 2 : 0;
            Color face = Pressed ? Mathx.Mix(Color, Color.White, 60) : (Toggled ? Color : Mathx.Scale(Color, 150));
            Gfx.FillRound(X + 2, Y + 3, W, H, 8, Color.Black);
            Gfx.FillRound(X + off, Y + off, W, H, 8, Mathx.Mix(face, Color.White, 70));
            Gfx.FillRound(X + off + 1, Y + off + 1, W - 2, H - 2, 7, face);
            Gfx.Fill(X + off + 6, Y + off + 2, W - 12, H / 3, Mathx.Mix(face, Color.White, 40));
            Gfx.TextCenter(Label, X + off + W / 2, Y + off + (H - Gfx.FontHeight) / 2, Color.White);
        }
    }

    /// <summary>Kumpulan tombol: urus press/release/klik.</summary>
    internal class ButtonSet
    {
        readonly System.Collections.ArrayList items = new System.Collections.ArrayList();
        UiButton active;

        public UiButton Add(UiButton b) { items.Add(b); return b; }
        public void Clear() { items.Clear(); active = null; }

        public bool Down(int x, int y)
        {
            for (int i = items.Count - 1; i >= 0; i--)
            {
                var b = (UiButton)items[i];
                if (b.Hit(x, y)) { b.Pressed = true; active = b; Sound.Click(); return true; }
            }
            return false;
        }

        public void Move(int x, int y)
        {
            if (active != null) active.Pressed = active.Hit(x, y);
        }

        public bool Up(int x, int y)
        {
            var b = active;
            active = null;
            if (b == null) return false;
            bool hit = b.Hit(x, y);
            b.Pressed = false;
            if (hit) b.OnClick?.Invoke();
            return hit;
        }

        public void Draw()
        {
            for (int i = 0; i < items.Count; i++) ((UiButton)items[i]).Draw();
        }
    }

    /// <summary>Elemen UI umum: header, tombol kembali, ikon status.</summary>
    internal static class Ui
    {
        public const int HeaderH = 32;

        public static bool BackHit(int x, int y) => x < 64 && y < HeaderH + 6;

        public static void Header(string title, Color accent, bool backPressed)
        {
            Gfx.Fill(0, 0, Gfx.W, HeaderH, Theme.Header);
            Gfx.HGradient(0, HeaderH - 2, Gfx.W, 2, accent, Mathx.Scale(accent, 60), 12);
            // tombol kembali
            Color bc = backPressed ? accent : Theme.PanelHi;
            Gfx.FillRound(4, 4, 52, 24, 8, bc);
            Gfx.FillTriangle(14, 16, 24, 9, 24, 23, Color.White);
            Gfx.Fill(24, 14, 20, 5, Color.White);
            Gfx.TextShadow(title, 66, (HeaderH - Gfx.FontHeight) / 2, Theme.Text);
            StatusIcons(Gfx.W - 8, 8);
        }

        /// <summary>Ikon jam + WiFi + LoRa, rata kanan di posisi right.</summary>
        public static void StatusIcons(int right, int y)
        {
            string time = TimeService.ClockText;
            int tw = Gfx.TextWidth(time);
            Gfx.Text(time, right - tw, y, Theme.TextDim);
            int x = right - tw - 22;
            WifiIcon(x, y + 12, NetworkService.StateColor());
            x -= 22;
            // LoRa: titik berkedip saat data segar
            Color lc = WeatherService.HasFreshData ? Theme.Good : (WeatherService.HasAnyData ? Theme.Warn : Theme.TextDim);
            bool blink = WeatherService.MsSinceUpdate < 600;
            Gfx.FillCircle(x + 6, y + 6, blink ? 6 : 4, lc);
            Gfx.Circle(x + 6, y + 6, 8, Mathx.Scale(lc, 120));
        }

        public static void WifiIcon(int x, int y, Color c)
        {
            // titik dasar + 3 busur
            Gfx.FillCircle(x + 8, y - 1, 2, c);
            Gfx.Arc(x + 8, y, 5, 225, 90, c, 2);
            Gfx.Arc(x + 8, y, 9, 225, 90, Mathx.Scale(c, 200), 2);
            Gfx.Arc(x + 8, y, 13, 225, 90, Mathx.Scale(c, 150), 2);
        }

        /// <summary>Bar progres horizontal.</summary>
        public static void Bar(int x, int y, int w, int h, double frac, Color c)
        {
            frac = Mathx.Clamp(frac, 0, 1);
            Gfx.FillRound(x, y, w, h, h / 2, Theme.Bg);
            int fw = (int)(w * frac);
            if (fw > 2) Gfx.FillRound(x, y, fw, h, h / 2, c);
            Gfx.Fill(x + h / 2, y + 1, Math.Max(0, fw - h), Math.Max(1, h / 3), Mathx.Mix(c, Color.White, 80));
        }

        /// <summary>Banner peringatan / status di bawah header.</summary>
        public static void Banner(int y, string text, Color c, bool pulse, long age)
        {
            Color bg = c;
            if (pulse)
            {
                int k = 170 + (Mathx.ISin((int)(age / 2)) * 60 >> 10);
                bg = Mathx.Scale(c, k);
            }
            Gfx.Fill(0, y, Gfx.W, 20, Mathx.Scale(bg, 70));
            Gfx.Fill(0, y, 4, 20, c);
            // ikon segitiga peringatan
            Gfx.FillTriangle(12, y + 16, 20, y + 3, 28, y + 16, c);
            Gfx.Fill(19, y + 7, 2, 5, Color.Black);
            Gfx.Fill(19, y + 13, 2, 2, Color.Black);
            Gfx.Text(text, 36, y + (20 - Gfx.FontHeight) / 2, Theme.Text);
        }
    }
}
