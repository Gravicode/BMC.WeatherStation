using System;
using System.Drawing;
using Weather.Monitor.Core;

namespace Weather.Monitor.Games
{
    /// <summary>Meteor Defender: geser pesawat, tembak otomatis. Meteor besar pecah jadi kecil.</summary>
    internal class MeteorDefenderGame : GameScreen
    {
        const int MaxM = 24, MaxB = 24;
        readonly double[] mx = new double[MaxM], my = new double[MaxM], mvx = new double[MaxM], mvy = new double[MaxM];
        readonly int[] mr = new int[MaxM], mrot = new int[MaxM];
        readonly bool[] mAlive = new bool[MaxM];
        readonly double[] bx = new double[MaxB], by = new double[MaxB];
        readonly bool[] bAlive = new bool[MaxB];
        readonly int[] starX = new int[50], starY = new int[50], starS = new int[50];
        double shipX = Gfx.W / 2, shipTarget = Gfx.W / 2;
        int shield;
        int fireAcc, spawnAcc;
        int wave;
        long hitFlash;
        readonly Particles fx = new Particles(200);
        const int ShipY = Gfx.H - 26;

        public MeteorDefenderGame() : base("Meteor Defender", Color.FromArgb(255, 70, 70))
        {
            for (int i = 0; i < starX.Length; i++) { starX[i] = Mathx.Rand(Gfx.W); starY[i] = Top + Mathx.Rand(AreaH); starS[i] = Mathx.Rand(1, 4); }
        }

        protected override string ScoreText => "Skor " + Score + "  Perisai " + shield;

        protected override void Reset()
        {
            for (int i = 0; i < MaxM; i++) mAlive[i] = false;
            for (int i = 0; i < MaxB; i++) bAlive[i] = false;
            Score = 0; shield = 3; wave = 1;
            fireAcc = spawnAcc = 0;
            fx.Clear();
        }

        protected override void Down(int x, int y) { shipTarget = x; }
        protected override void Moved(int x, int y) { shipTarget = x; }

        void Spawn(double x, double y, int r, double vx, double vy)
        {
            for (int i = 0; i < MaxM; i++)
            {
                if (mAlive[i]) continue;
                mAlive[i] = true; mx[i] = x; my[i] = y; mr[i] = r; mvx[i] = vx; mvy[i] = vy; mrot[i] = Mathx.Rand(1024);
                return;
            }
        }

        protected override void Step(int dt)
        {
            double k = dt / 16.0;
            shipX = Mathx.Approach(shipX, Mathx.Clamp(shipTarget, 16, Gfx.W - 16), 0.3, dt);
            for (int i = 0; i < starY.Length; i++)
            {
                starY[i] += (int)(starS[i] * k + 0.5);
                if (starY[i] > Gfx.H) { starY[i] = Top; starX[i] = Mathx.Rand(Gfx.W); }
            }
            fx.Step(dt, 0);

            fireAcc += dt;
            if (fireAcc > 220)
            {
                fireAcc = 0;
                for (int i = 0; i < MaxB; i++)
                    if (!bAlive[i]) { bAlive[i] = true; bx[i] = shipX; by[i] = ShipY - 12; Sound.Tone(1500, 8); break; }
            }
            for (int i = 0; i < MaxB; i++)
            {
                if (!bAlive[i]) continue;
                by[i] -= 9 * k;
                if (by[i] < Top) bAlive[i] = false;
            }

            spawnAcc += dt;
            int interval = Math.Max(450, 1400 - wave * 90);
            if (spawnAcc > interval)
            {
                spawnAcc = 0;
                int r = Mathx.Rand(3) == 0 ? 22 : (Mathx.Rand(2) == 0 ? 15 : 10);
                Spawn(Mathx.Rand(20, Gfx.W - 20), Top - r, r, Mathx.RandD(-0.8, 0.8), Mathx.RandD(0.8, 1.4) + wave * 0.08);
            }
            if (Score > wave * 300) { wave++; App.Toast("Gelombang " + wave + "!", Accent, 1200); }

            for (int i = 0; i < MaxM; i++)
            {
                if (!mAlive[i]) continue;
                mx[i] += mvx[i] * k; my[i] += mvy[i] * k; mrot[i] += (int)(4 * k);
                if (mx[i] < mr[i] || mx[i] > Gfx.W - mr[i]) mvx[i] = -mvx[i];
                // peluru
                for (int b = 0; b < MaxB; b++)
                {
                    if (!bAlive[b]) continue;
                    double dx = bx[b] - mx[i], dy = by[b] - my[i];
                    if (dx * dx + dy * dy < (mr[i] + 3) * (mr[i] + 3))
                    {
                        bAlive[b] = false;
                        Explode(i);
                        break;
                    }
                }
                if (!mAlive[i]) continue;
                // tabrak pesawat
                double sx = mx[i] - shipX, sy = my[i] - ShipY;
                if (sx * sx + sy * sy < (mr[i] + 12) * (mr[i] + 12))
                {
                    mAlive[i] = false;
                    fx.Burst((int)mx[i], (int)my[i], 30, Theme.Warn, 4);
                    shield--;
                    hitFlash = Hardware.Millis;
                    Sound.Lose();
                    if (shield < 0) { shield = 0; fx.Burst((int)shipX, ShipY, 60, Accent, 5); GameOver("HANCUR!", "Gelombang " + wave, false); return; }
                }
                else if (my[i] > Gfx.H + mr[i])
                {
                    mAlive[i] = false;
                    Score = Math.Max(0, Score - 5);
                }
            }
        }

        void Explode(int i)
        {
            mAlive[i] = false;
            Score += mr[i] >= 20 ? 20 : mr[i] >= 14 ? 30 : 50;
            fx.Burst((int)mx[i], (int)my[i], mr[i], Color.FromArgb(255, 170, 90), 3);
            Sound.Tone(300 + mr[i] * 10, 25);
            if (mr[i] >= 14)
            {
                int nr = mr[i] >= 20 ? 14 : 9;
                Spawn(mx[i], my[i], nr, -1.2, mvy[i] * 0.8);
                Spawn(mx[i], my[i], nr, 1.2, mvy[i] * 0.8);
            }
        }

        protected override void Render()
        {
            bool flash = Hardware.Millis - hitFlash < 120;
            Gfx.Fill(0, Top, Gfx.W, AreaH, flash ? Color.FromArgb(80, 10, 10) : Color.FromArgb(4, 4, 14));
            for (int i = 0; i < starX.Length; i++)
                Gfx.Fill(starX[i], starY[i], 1, starS[i], Mathx.Scale(Color.White, 60 + starS[i] * 50));

            for (int i = 0; i < MaxM; i++)
            {
                if (!mAlive[i]) continue;
                int x = (int)mx[i], y = (int)my[i], r = mr[i];
                Gfx.FillCircle(x, y, r, Color.FromArgb(110, 80, 60));
                Gfx.FillCircle(x - r / 4, y - r / 4, r * 3 / 4, Color.FromArgb(150, 110, 80));
                for (int c = 0; c < 3; c++)
                {
                    int a = mrot[i] + c * 341;
                    int cx = x + (Mathx.ICos(a) * r / 2 >> 10), cy = y + (Mathx.ISin(a) * r / 2 >> 10);
                    Gfx.FillCircle(cx, cy, Math.Max(1, r / 5), Color.FromArgb(90, 60, 45));
                }
            }
            for (int i = 0; i < MaxB; i++)
                if (bAlive[i]) { Gfx.Fill((int)bx[i] - 1, (int)by[i] - 6, 3, 10, Color.FromArgb(120, 255, 200)); }
            fx.Draw();

            int s = (int)shipX;
            int flame = 4 + (int)(Age / 40) % 4;
            Gfx.FillTriangle(s - 5, ShipY + 10, s + 5, ShipY + 10, s, ShipY + 10 + flame, Theme.Warn);
            Gfx.FillTriangle(s, ShipY - 14, s - 14, ShipY + 10, s + 14, ShipY + 10, Color.FromArgb(220, 230, 255));
            Gfx.FillTriangle(s, ShipY - 6, s - 5, ShipY + 6, s + 5, ShipY + 6, Theme.Accent);
            if (shield > 0) Gfx.Circle(s, ShipY, 20, Mathx.Scale(Theme.Accent, 60 + shield * 40));
            if (Age < 2500) Gfx.TextCenter("Geser jari untuk bergerak, tembakan otomatis", Gfx.W / 2, Top + 40, Theme.Text);
        }
    }
}
