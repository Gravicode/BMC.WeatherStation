using System;
using System.Collections;
using System.Drawing;
using Weather.Monitor.Core;

namespace Weather.Monitor.Pets
{
    /// <summary>
    /// Pilih pet: carousel 10 spesies (geser kiri/kanan atau tombol panah), pratinjau hidup
    /// (ketuk untuk melihat tiap tahap hidup), pilih nama, lalu adopsi telur.
    /// </summary>
    internal class PetSelectScreen : Screen
    {
        const int PX = 8, PY = 40, PW = 224, PH = 186;
        readonly bool reborn;
        readonly PetView view = new PetView { X = PX + PW / 2, Gy = PY + PH - 24, Wander = false, BaseScale = 1.0 };
        readonly Pet preview = new Pet();
        readonly ButtonSet buttons = new ButtonSet();
        int index;
        int nameIdx;
        int stageIdx = 4; // Dewasa
        bool backPressed;
        bool previewPressed;
        string[] descLines = new string[0];
        double slide; // animasi geser

        static readonly double[] StageAge = { 10, Pet.EggEnd + 60, Pet.BabyEnd + 60, Pet.ChildEnd + 60, Pet.TeenEnd + 60, Pet.AdultEnd + 60 };

        public PetSelectScreen(bool reborn)
        {
            this.reborn = reborn;
            if (reborn && PetGame.Current != null) index = (int)PetGame.Current.Species;
            buttons.Add(new UiButton(244, 168, 104, 30, "Ganti Nama", Theme.PanelHi, () => { nameIdx++; Sound.Pop(); }));
            buttons.Add(new UiButton(356, 168, 116, 30, "Nama Acak", Theme.PanelHi, () => { nameIdx = Mathx.Rand(4); Sound.Pop(); }));
            buttons.Add(new UiButton(244, 206, 228, 34, reborn ? "Lahirkan Kembali!" : "Adopsi Telur!", Theme.Good, Adopt));
            SetSpecies(index);
        }

        SpeciesInfo Info => SpeciesInfo.All[index];
        string PetName => Info.Names[nameIdx % Info.Names.Length];

        void SetSpecies(int i)
        {
            int n = SpeciesInfo.All.Length;
            index = ((i % n) + n) % n;
            preview.Species = Info.Id;
            preview.AgeSec = StageAge[stageIdx];
            preview.Personality = 0;
            descLines = Wrap(Info.Desc, 222);
            view.ClearParticles();
            view.Start(PetAct.Happy, 900);
        }

        void Adopt()
        {
            if (reborn) PetGame.Reborn(Info.Id, PetName);
            else PetGame.Adopt(Info.Id, PetName);
            Sound.Win();
            App.Toast("Telur " + PetName + " siap dirawat!", Info.Accent, 3000);
            App.Replace(new PetHomeScreen());
        }

        public override void Swipe(SwipeDir dir)
        {
            if (dir == SwipeDir.Left) Next(1);
            else if (dir == SwipeDir.Right) Next(-1);
        }

        void Next(int d)
        {
            SetSpecies(index + d);
            slide = d * 60;
            Sound.Click();
        }

        public override void Update(int dt)
        {
            view.Update(dt, preview);
            slide = Mathx.Approach(slide, 0, 0.2, dt);
            if (view.Idle && view.Time % 5000 < dt) view.Start(PetAct.Quirk, 1500);
        }

        // ------------------------------------------------------------ input

        bool LeftArrow(int x, int y) => x < PX + 34 && y > PY + 60 && y < PY + 130;
        bool RightArrow(int x, int y) => x > PX + PW - 34 && x < PX + PW && y > PY + 60 && y < PY + 130;

        public override void TouchDown(int x, int y)
        {
            if (Ui.BackHit(x, y)) { backPressed = true; return; }
            if (buttons.Down(x, y)) return;
            if (LeftArrow(x, y)) { Next(-1); return; }
            if (RightArrow(x, y)) { Next(1); return; }
            if (x >= PX && x < PX + PW && y >= PY && y < PY + PH) previewPressed = true;
        }

        public override void TouchMove(int x, int y) => buttons.Move(x, y);

        public override void TouchUp(int x, int y)
        {
            if (backPressed) { backPressed = false; if (Ui.BackHit(x, y)) App.Back(); return; }
            if (buttons.Up(x, y)) return;
            if (previewPressed)
            {
                previewPressed = false;
                if (x >= PX && x < PX + PW && y >= PY && y < PY + PH && Math.Abs(x - (PX + PW / 2)) < 70)
                {
                    stageIdx = (stageIdx + 1) % StageAge.Length;
                    preview.AgeSec = StageAge[stageIdx];
                    view.Start(PetAct.Happy, 700);
                    Sound.Pop();
                }
            }
        }

        // ------------------------------------------------------------ gambar

        public override void Draw()
        {
            Gfx.Background();
            var info = Info;
            long t = view.Time;

            // panggung pratinjau
            Gfx.FillRound(PX + 3, PY + 4, PW, PH, 12, Color.Black);
            Gfx.FillRound(PX, PY, PW, PH, 12, info.Accent);
            Gfx.VGradient(PX + 2, PY + 2, PW - 4, PH - 30, info.RoomTop, info.RoomBottom, 8);
            Gfx.Fill(PX + 2, PY + PH - 30, PW - 4, 28, info.Floor);
            Gfx.FillEllipse(PX + PW / 2 - 60, PY + PH - 34, 120, 18, Mathx.Scale(info.Floor, 200));
            view.X = PX + PW / 2 + (int)slide;
            view.Draw(preview, Mathx.Scale(info.Floor, 140));
            Gfx.TextCenter(SpeciesInfo.StageName(preview.Stage) + " (ketuk)", PX + PW / 2, PY + 6, Mathx.Mix(info.RoomTop, Color.White, 200));
            // panah
            Arrow(PX + 14, PY + 95, -1, info.Accent);
            Arrow(PX + PW - 14, PY + 95, 1, info.Accent);
            // titik halaman
            int n = SpeciesInfo.All.Length;
            int dx0 = PX + PW / 2 - n * 6;
            for (int i = 0; i < n; i++)
                Gfx.FillCircle(dx0 + i * 12 + 6, PY + PH - 12, i == index ? 4 : 2, i == index ? Color.White : Mathx.Scale(Color.White, 120));

            // panel info
            int x = 244, y = 40;
            int paren = info.Kind.IndexOf('(');
            Gfx.TextBigShadow(paren > 0 ? info.Kind.Substring(0, paren).Trim() : info.Kind, x, y, 2, info.Accent);
            y += 32;
            int cw = Gfx.TextWidth(info.Style) + 16;
            Gfx.FillRound(x, y, cw, 18, 8, Mathx.Scale(info.Accent, 120));
            Gfx.Text(info.Style, x + 8, y + 2, Color.White);
            if (paren > 0) Gfx.Text(info.Kind.Substring(paren), x + cw + 8, y + 2, Theme.TextDim);
            y += 24;
            for (int i = 0; i < descLines.Length && i < 3; i++) { Gfx.Text(descLines[i], x, y, Theme.Text); y += 15; }
            y = 146;
            Gfx.Text("Nama:", x, y, Theme.TextDim);
            Gfx.TextShadow(PetName, x + 48, y, Theme.Warn);

            buttons.Draw();

            Ui.Header(reborn ? "Lahir Kembali - pilih wujud" : "Pilih Pet Kamu", info.Accent, backPressed);
            Gfx.TextRight("geser < >", Gfx.W - 120, (Ui.HeaderH - Gfx.FontHeight) / 2, Theme.TextDim);
        }

        static void Arrow(int cx, int cy, int dir, Color c)
        {
            Gfx.FillCircle(cx, cy, 12, Mathx.Scale(c, 150));
            Gfx.FillTriangle(cx + dir * 6, cy, cx - dir * 4, cy - 7, cx - dir * 4, cy + 7, Color.White);
        }

        /// <summary>Bungkus teks per kata agar muat dalam lebar piksel tertentu.</summary>
        public static string[] Wrap(string text, int width)
        {
            var lines = new ArrayList();
            var words = text.Split(' ');
            string cur = "";
            for (int i = 0; i < words.Length; i++)
            {
                string tryS = cur.Length == 0 ? words[i] : cur + " " + words[i];
                if (Gfx.TextWidth(tryS) > width && cur.Length > 0) { lines.Add(cur); cur = words[i]; }
                else cur = tryS;
            }
            if (cur.Length > 0) lines.Add(cur);
            var r = new string[lines.Count];
            for (int i = 0; i < r.Length; i++) r[i] = (string)lines[i];
            return r;
        }
    }
}
