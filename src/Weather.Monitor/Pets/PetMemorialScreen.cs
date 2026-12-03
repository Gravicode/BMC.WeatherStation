using System;
using System.Drawing;
using Weather.Monitor.Core;

namespace Weather.Monitor.Pets
{
    /// <summary>
    /// Kenangan saat pet mati: langit malam, nisan, roh pet melayang. Pilihan: lahir kembali
    /// sebagai spesies yang sama (generasi berikutnya) atau memilih wujud baru.
    /// </summary>
    internal class PetMemorialScreen : Screen
    {
        readonly PetView spirit = new PetView { Wander = false, Spirit = true, X = 340, Gy = 200, BaseScale = 0.8 };
        readonly ButtonSet buttons = new ButtonSet();
        bool backPressed;
        long rebirthAt = -1;

        public PetMemorialScreen()
        {
            buttons.Add(new UiButton(262, 222, 104, 36, "Lahir Kembali", Theme.Good, StartRebirth));
            buttons.Add(new UiButton(372, 222, 100, 36, "Wujud Baru", Theme.Accent2, () => App.Replace(new PetSelectScreen(true))));
        }

        Pet P => PetGame.Current;

        void StartRebirth()
        {
            if (rebirthAt >= 0) return;
            rebirthAt = spirit.Time;
            Sound.Play(523, 120, 659, 120, 784, 120, 1046, 160, 1318, 300);
        }

        public override void Update(int dt)
        {
            var p = P;
            if (p == null) { App.GoHome(); return; }
            spirit.Update(dt, p);
            long t = spirit.Time;
            if (rebirthAt < 0)
            {
                spirit.Gy = 190 + (Mathx.ISin((int)(t / 4)) * 8 >> 10);
                if (Mathx.Rand(8) == 0) spirit.Emit(Fx.Sparkle, (int)spirit.X + Mathx.Rand(-40, 40), spirit.Gy - Mathx.Rand(90), 1, Color.FromArgb(255, 240, 180));
            }
            else
            {
                long e = t - rebirthAt;
                // roh turun ke tanah, berubah jadi cahaya, lalu telur baru
                spirit.Gy = 190 + (int)(Math.Min(1.0, e / 1500.0) * 40);
                for (int k = 0; k < 2; k++)
                {
                    int a = Mathx.Rand(1024), r = 70 - (int)Math.Min(60, e / 30);
                    spirit.Emit(Fx.Sparkle, (int)spirit.X + (Mathx.ICos(a) * r >> 10), spirit.Gy - 40 + (Mathx.ISin(a) * r >> 10), 1, p.Info.Accent);
                }
                if (e > 2400)
                {
                    var info = p.Info;
                    string name = info.Names[Mathx.Rand(info.Names.Length)];
                    for (int k = 0; k < info.Names.Length && name == p.Name; k++) name = info.Names[k];
                    PetGame.Reborn(p.Species, name);
                    App.Toast(name + " lahir kembali sebagai generasi ke-" + PetGame.Current.Generation + "!", info.Accent, 3500);
                    App.Replace(new PetHomeScreen());
                }
            }
        }

        public override void TouchDown(int x, int y)
        {
            if (Ui.BackHit(x, y)) { backPressed = true; return; }
            if (rebirthAt < 0) buttons.Down(x, y);
        }

        public override void TouchMove(int x, int y) => buttons.Move(x, y);

        public override void TouchUp(int x, int y)
        {
            if (backPressed) { backPressed = false; if (Ui.BackHit(x, y)) App.GoHome(); return; }
            buttons.Up(x, y);
        }

        public override void Draw()
        {
            var p = P;
            if (p == null) return;
            long t = spirit.Time;
            var info = p.Info;

            Gfx.VGradient(0, Ui.HeaderH, Gfx.W, 190, Color.FromArgb(14, 12, 40), Color.FromArgb(70, 50, 100), 12);
            for (int i = 0; i < 30; i++)
            {
                bool tw = ((t / 300) + i) % 4 != 0;
                Gfx.Fill((i * 151) % Gfx.W, Ui.HeaderH + 4 + (i * 67) % 150, tw ? 2 : 1, tw ? 2 : 1, Color.White);
            }
            Gfx.FillCircle(420, 70, 18, Color.FromArgb(250, 245, 210));
            // bukit
            Gfx.FillCircle(150, 330, 160, Color.FromArgb(40, 70, 50));
            Gfx.FillCircle(420, 360, 170, Color.FromArgb(30, 55, 45));

            // nisan
            int nx = 130, ny = 112;
            Gfx.FillRound(nx - 58, ny + 4, 120, 130, 40, Color.FromArgb(40, 40, 50));
            Gfx.FillRound(nx - 60, ny, 120, 130, 40, Color.FromArgb(170, 170, 185));
            Gfx.FillRound(nx - 54, ny + 6, 108, 118, 36, Color.FromArgb(150, 150, 165));
            Gfx.TextCenter("Kenangan", nx, ny + 16, Color.FromArgb(70, 70, 90));
            Gfx.TextCenter(p.Name, nx, ny + 36, Color.FromArgb(40, 40, 60));
            Gfx.TextCenter("Generasi " + p.Generation, nx, ny + 54, Color.FromArgb(70, 70, 90));
            Gfx.TextCenter(p.AgeText(), nx, ny + 72, Color.FromArgb(70, 70, 90));
            // bunga di depan nisan
            for (int i = 0; i < 4; i++)
            {
                int fx = nx - 42 + i * 28, fy = ny + 126;
                Gfx.Line(fx, fy + 10, fx, fy, Color.FromArgb(60, 140, 60), 2);
                Gfx.FillCircle(fx, fy, 4, Mathx.Hsv(i * 70 + 300, 140, 255));
            }

            spirit.Draw(p, Color.FromArgb(40, 70, 50));

            // teks
            Gfx.FillRound(8, Ui.HeaderH + 4, 244, 40, 8, Mathx.Scale(Theme.Header, 220));
            Gfx.Text(p.Name + " telah pergi...", 16, Ui.HeaderH + 7, Color.White);
            Gfx.Text("Sebab: " + p.DeathCause, 16, Ui.HeaderH + 23, Theme.TextDim);

            Gfx.FillRound(8, 222, 248, 46, 8, Mathx.Scale(Theme.Header, 220));
            Gfx.Text("Makan " + p.TimesFed + "x  Main " + p.TimesPlayed + "x  Jalan " + p.Walks + "x", 14, 226, Theme.Text);
            Gfx.Text(rebirthAt >= 0 ? "Siklus hidup berlanjut..." : "Setiap akhir adalah awal baru.", 14, 245, Theme.Warn);

            if (rebirthAt < 0) buttons.Draw();
            else
            {
                long e = t - rebirthAt;
                if (e > 1800)
                {
                    int r = (int)((e - 1800) / 3);
                    Gfx.FillCircle((int)spirit.X, spirit.Gy - 40, r, Color.FromArgb(255, 250, 220));
                }
            }

            Ui.Header("Kenangan " + info.Kind, info.Accent, backPressed);
        }
    }
}
