using System;
using System.Drawing;
using Weather.Monitor.Animations;
using Weather.Monitor.Core;

namespace Weather.Monitor.Screens
{
    /// <summary>Galeri animasi / screensaver: grid 4x3, ketuk untuk memutar layar penuh.</summary>
    internal class GalleryScreen : Screen
    {
        internal static Anim[] CreateAll() => new Anim[]
        {
            new SpectrumAnim(), new ScopeAnim(), new LissajousAnim(), new StarfieldAnim(),
            new PolyTrailsAnim(), new PipesAnim(), new MazeAnim(), new PlasmaAnim(),
            new FireAnim(), new DigitalRainAnim(), new FireworksAnim(), new TunnelAnim()
        };

        readonly Anim[] anims = CreateAll();
        const int TW = 110, TH = 70, G = 8, GY = 40;
        int pressed = -1;
        bool backPressed;
        readonly ButtonSet buttons = new ButtonSet();

        public GalleryScreen()
        {
            buttons.Add(new UiButton(Gfx.W - 128, 5, 58, 22, "Auto", Theme.Gallery, () => App.Push(new AnimPlayerScreen(anims, 0, true))));
        }

        static int TX(int i) => (Gfx.W - (4 * TW + 3 * G)) / 2 + (i % 4) * (TW + G);
        static int TY(int i) => GY + (i / 4) * (TH + 6);

        int Hit(int x, int y)
        {
            for (int i = 0; i < anims.Length; i++)
                if (x >= TX(i) && x < TX(i) + TW && y >= TY(i) && y < TY(i) + TH) return i;
            return -1;
        }

        public override void TouchDown(int x, int y)
        {
            if (Ui.BackHit(x, y)) { backPressed = true; return; }
            if (buttons.Down(x, y)) return;
            pressed = Hit(x, y);
            if (pressed >= 0) Sound.Click();
        }

        public override void TouchMove(int x, int y)
        {
            buttons.Move(x, y);
            if (pressed >= 0 && Hit(x, y) != pressed) pressed = -1;
        }

        public override void TouchUp(int x, int y)
        {
            if (backPressed) { backPressed = false; if (Ui.BackHit(x, y)) App.Back(); return; }
            if (buttons.Up(x, y)) return;
            int p = pressed;
            pressed = -1;
            if (p >= 0 && Hit(x, y) == p) App.Push(new AnimPlayerScreen(anims, p, false));
        }

        public override void Draw()
        {
            Gfx.Background();
            Ui.Header("Animation Gallery", Theme.Gallery, backPressed);
            buttons.Draw();
            for (int i = 0; i < anims.Length; i++)
            {
                double k = Mathx.Clamp((Age - i * 40) / 300.0, 0, 1);
                if (k <= 0) continue;
                int x = TX(i), y = TY(i) + (int)((1 - Mathx.EaseOutCubic(k)) * 30);
                var a = anims[i];
                bool down = pressed == i;
                Gfx.Card(x, y, TW, TH, down ? Mathx.Scale(a.Color, 110) : Theme.Panel, Mathx.Scale(a.Color, down ? 255 : 150));
                Thumb(i, x + 6, y + 6, TW - 12, 30, a.Color);
                Gfx.Text(a.Name, x + 8, y + 38, Color.White);
                Gfx.Text(a.Desc, x + 8, y + 53, Theme.TextDim);
            }
        }

        /// <summary>Thumbnail mini animasi ringan per jenis.</summary>
        void Thumb(int i, int x, int y, int w, int h, Color c)
        {
            Gfx.Fill(x, y, w, h, Color.Black);
            long t = Age;
            switch (i)
            {
                case 0:
                    for (int k = 0; k < 12; k++)
                    {
                        int bh = 4 + Math.Abs(Mathx.ISin((int)(t / 3) + k * 90) * (h - 6) >> 10);
                        Gfx.Fill(x + 2 + k * 8, y + h - bh, 6, bh, bh > h * 2 / 3 ? Theme.Bad : bh > h / 3 ? Theme.Warn : Theme.Good);
                    }
                    break;
                case 1:
                case 2:
                    int px = x, py = y + h / 2;
                    for (int k = 4; k < w; k += 4)
                    {
                        int ny = y + h / 2 + (Mathx.ISin(k * (i == 1 ? 20 : 34) + (int)t / 2) * (h / 2 - 2) >> 10);
                        Gfx.Line(px, py, x + k, ny, i == 1 ? c : Mathx.Hsv(k * 3 + (int)(t / 10), 200, 255));
                        px = x + k; py = ny;
                    }
                    break;
                case 3:
                    for (int k = 0; k < 14; k++)
                    {
                        int d = (int)((t / 8 + k * 37) % 50);
                        int sx = x + w / 2 + (Mathx.ICos(k * 73) * d >> 10), sy = y + h / 2 + (Mathx.ISin(k * 73) * d / 2 >> 10);
                        if (sx > x && sx < x + w && sy > y && sy < y + h) Gfx.Fill(sx, sy, 2, 2, Color.White);
                    }
                    break;
                case 7:
                case 8:
                    for (int k = 0; k < 12; k++)
                        Gfx.Fill(x + k * 8 + 1, y, 8, h, i == 7 ? Mathx.Hsv(k * 30 + (int)(t / 8), 200, 255) : Mathx.Hsv(10 + (Mathx.ISin(k * 80 + (int)t) >> 7), 255, 255));
                    break;
                default:
                    int r = 6 + (int)((t / 30 + i * 7) % 10);
                    Gfx.Circle(x + w / 2, y + h / 2, r, c);
                    Gfx.Circle(x + w / 2, y + h / 2, r / 2, Mathx.Scale(c, 150));
                    break;
            }
        }
    }

    /// <summary>
    /// Pemutar animasi layar penuh. Ketuk = tampilkan kontrol (sebelumnya / berikutnya / auto / keluar).
    /// Geser kiri/kanan = ganti animasi. Mode auto berganti tiap 25 detik.
    /// </summary>
    internal class AnimPlayerScreen : Screen
    {
        readonly Anim[] anims;
        int index;
        bool auto;
        long hudUntil;
        long switchAt;
        long titleUntil;
        readonly ButtonSet hud = new ButtonSet();
        UiButton autoBtn;
        bool failed;

        public AnimPlayerScreen(Anim[] anims, int index, bool auto)
        {
            this.anims = anims;
            this.index = index;
            this.auto = auto;
            int y = Gfx.H - 50;
            hud.Add(new UiButton(20, y, 80, 36, "< Prev", Theme.PanelHi, () => Go(-1)));
            autoBtn = hud.Add(new UiButton(140, y, 90, 36, "Auto", Theme.Gallery, () => { this.auto = !this.auto; switchAt = Hardware.Millis + 25000; }));
            hud.Add(new UiButton(250, y, 90, 36, "Keluar", Theme.Bad, () => App.Back()));
            hud.Add(new UiButton(380, y, 80, 36, "Next >", Theme.PanelHi, () => Go(1)));
        }

        public override void Enter() => StartCurrent();

        public override void Leave()
        {
            try { anims[index].Stop(); } catch { }
        }

        void StartCurrent()
        {
            failed = false;
            try { anims[index].Start(); }
            catch (Exception ex) { failed = true; App.Toast("Animasi gagal: " + ex.Message, Theme.Warn); }
            titleUntil = Hardware.Millis + 2500;
            switchAt = Hardware.Millis + 25000;
        }

        void Go(int d)
        {
            try { anims[index].Stop(); } catch { }
            Gfx.ClearBigCache();
            index = (index + d + anims.Length) % anims.Length;
            StartCurrent();
            hudUntil = Hardware.Millis + 3000;
        }

        public override void Update(int dt)
        {
            autoBtn.Toggled = auto;
            if (failed) return;
            try { anims[index].Tick(dt); }
            catch (Exception ex) { failed = true; App.Toast("Animasi error: " + ex.Message, Theme.Warn); }
            if (auto && Hardware.Millis >= switchAt) Go(1);
        }

        bool HudVisible => Hardware.Millis < hudUntil;

        public override void TouchDown(int x, int y)
        {
            if (HudVisible) { hudUntil = Hardware.Millis + 3000; hud.Down(x, y); }
        }

        public override void TouchMove(int x, int y) => hud.Move(x, y);

        public override void TouchUp(int x, int y)
        {
            if (HudVisible) { if (!hud.Up(x, y)) hudUntil = Hardware.Millis + 3000; return; }
            hudUntil = Hardware.Millis + 3000;
            titleUntil = hudUntil;
        }

        public override void Swipe(SwipeDir dir)
        {
            if (dir == SwipeDir.Left) Go(1);
            else if (dir == SwipeDir.Right) Go(-1);
            else if (dir == SwipeDir.Down) App.Back();
        }

        public override void Draw()
        {
            var a = anims[index];
            if (failed)
            {
                Gfx.Clear(Color.Black);
                Gfx.TextCenter("Animasi tidak dapat diputar. Geser untuk yang lain.", Gfx.W / 2, Gfx.H / 2, Theme.Warn);
            }
            else
            {
                try { a.Render(); }
                catch (Exception ex) { failed = true; App.Toast("Render error: " + ex.Message, Theme.Warn); }
            }
            long now = Hardware.Millis;
            if (now < titleUntil)
            {
                Gfx.FillRound(10, 10, Gfx.TextWidth(a.Name) * 2 + 24, 36, 10, Mathx.Scale(Theme.Header, 230));
                Gfx.TextBig(a.Name, 22, 14, 2, a.Color);
                Gfx.Text((index + 1) + "/" + anims.Length + (auto ? "  AUTO" : ""), 22, 48, Theme.TextDim);
            }
            if (HudVisible)
            {
                Gfx.Fill(0, Gfx.H - 60, Gfx.W, 60, Mathx.Scale(Theme.Header, 200));
                hud.Draw();
            }
        }
    }
}
