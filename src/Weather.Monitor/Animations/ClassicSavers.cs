using System;
using System.Drawing;
using Weather.Monitor.Core;

namespace Weather.Monitor.Animations
{
    /// <summary>Warp bintang 3D klasik dengan garis jejak.</summary>
    internal class StarfieldAnim : Anim
    {
        public override string Name => "Warp Bintang";
        public override string Desc => "Terbang antar bintang";
        public override Color Color => Color.FromArgb(150, 180, 255);
        const int N = 140;
        readonly double[] x = new double[N], y = new double[N], z = new double[N], pz = new double[N];

        protected override void Init()
        {
            for (int i = 0; i < N; i++) Respawn(i, Mathx.RandD(1, 32));
        }

        void Respawn(int i, double depth)
        {
            x[i] = Mathx.RandD(-24, 24); y[i] = Mathx.RandD(-14, 14); z[i] = depth; pz[i] = depth;
        }

        protected override void Step(int dt)
        {
            double speed = 0.18 + 0.12 * Math.Sin(T / 4000.0);
            for (int i = 0; i < N; i++)
            {
                pz[i] = z[i];
                z[i] -= speed * dt / 16.0;
                if (z[i] <= 0.3) Respawn(i, 32);
            }
        }

        public override void Render()
        {
            Gfx.Clear(Color.Black);
            int cx = Gfx.W / 2, cy = Gfx.H / 2;
            for (int i = 0; i < N; i++)
            {
                int sx = cx + (int)(x[i] / z[i] * 160), sy = cy + (int)(y[i] / z[i] * 160);
                int ox = cx + (int)(x[i] / pz[i] * 160), oy = cy + (int)(y[i] / pz[i] * 160);
                if (sx < 0 || sx >= Gfx.W || sy < 0 || sy >= Gfx.H) { Respawn(i, 32); continue; }
                int br = (int)Mathx.Clamp(280 - z[i] * 8, 40, 255);
                Color c = Color.FromArgb(br, br, Math.Min(255, br + 30));
                if (Math.Abs(sx - ox) + Math.Abs(sy - oy) > 1) Gfx.Line(ox, oy, sx, sy, c, z[i] < 6 ? 2 : 1);
                else Gfx.Fill(sx, sy, z[i] < 8 ? 2 : 1, z[i] < 8 ? 2 : 1, c);
            }
        }
    }

    /// <summary>Dua poligon memantul dengan jejak warna (gaya screensaver garis klasik).</summary>
    internal class PolyTrailsAnim : Anim
    {
        public override string Name => "Garis Mistis";
        public override string Desc => "Poligon memantul";
        public override Color Color => Color.FromArgb(90, 200, 255);
        const int V = 4, Trail = 9;
        readonly double[][] px = new double[2][], py = new double[2][], vx = new double[2][], vy = new double[2][];
        readonly int[][] histX = new int[2][], histY = new int[2][];   // [Trail*V] (TinyCLR tidak mendukung array multi-dimensi)
        int head, frame;

        protected override void Init()
        {
            for (int p = 0; p < 2; p++)
            {
                px[p] = new double[V]; py[p] = new double[V]; vx[p] = new double[V]; vy[p] = new double[V];
                histX[p] = new int[Trail * V]; histY[p] = new int[Trail * V];
                for (int v = 0; v < V; v++)
                {
                    px[p][v] = Mathx.Rand(Gfx.W); py[p][v] = Mathx.Rand(Gfx.H);
                    vx[p][v] = Mathx.RandD(1.5, 3.5) * (Mathx.Rand(2) == 0 ? -1 : 1);
                    vy[p][v] = Mathx.RandD(1.2, 3.0) * (Mathx.Rand(2) == 0 ? -1 : 1);
                }
                for (int t = 0; t < Trail; t++)
                    for (int v = 0; v < V; v++) { histX[p][t * V + v] = (int)px[p][v]; histY[p][t * V + v] = (int)py[p][v]; }
            }
        }

        protected override void Step(int dt)
        {
            double k = dt / 16.0;
            for (int p = 0; p < 2; p++)
                for (int v = 0; v < V; v++)
                {
                    px[p][v] += vx[p][v] * k; py[p][v] += vy[p][v] * k;
                    if (px[p][v] < 0) { px[p][v] = 0; vx[p][v] = Math.Abs(vx[p][v]); }
                    if (px[p][v] >= Gfx.W) { px[p][v] = Gfx.W - 1; vx[p][v] = -Math.Abs(vx[p][v]); }
                    if (py[p][v] < 0) { py[p][v] = 0; vy[p][v] = Math.Abs(vy[p][v]); }
                    if (py[p][v] >= Gfx.H) { py[p][v] = Gfx.H - 1; vy[p][v] = -Math.Abs(vy[p][v]); }
                }
            if (++frame % 2 == 0)
            {
                head = (head + 1) % Trail;
                for (int p = 0; p < 2; p++)
                    for (int v = 0; v < V; v++) { histX[p][head * V + v] = (int)px[p][v]; histY[p][head * V + v] = (int)py[p][v]; }
            }
        }

        public override void Render()
        {
            Gfx.Clear(Color.Black);
            for (int p = 0; p < 2; p++)
            {
                int hue = (int)(T / 25) + p * 160;
                for (int t = 0; t < Trail; t++)
                {
                    int idx = (head - t + Trail) % Trail;
                    Color c = Mathx.Hsv(hue + t * 6, 230, 255 - t * 24);
                    for (int v = 0; v < V; v++)
                    {
                        int w = (v + 1) % V;
                        Gfx.Line(histX[p][idx * V + v], histY[p][idx * V + v], histX[p][idx * V + w], histY[p][idx * V + w], c);
                    }
                }
            }
        }
    }

    /// <summary>Pipa-pipa tumbuh berliku memenuhi layar, dengan shading tabung dan sambungan bola.</summary>
    internal class PipesAnim : Anim
    {
        public override string Name => "Pipa Labirin";
        public override string Desc => "Pipa tumbuh berliku";
        public override Color Color => Color.FromArgb(80, 160, 255);
        const int Cell = 16, GW = 30, GH = 17, Pipes = 3;
        bool[] used;
        readonly int[] cx = new int[Pipes], cy = new int[Pipes], dir = new int[Pipes];
        readonly Color[] col = new Color[Pipes];
        Bitmap canvas;
        Graphics cg;
        int segments, acc;

        protected override void Init()
        {
            used = new bool[GW * GH];
            if (canvas == null)
            {
                canvas = new Bitmap(Gfx.W, Gfx.H);
                cg = Graphics.FromImage(canvas);
            }
            ClearCanvas();
            for (int p = 0; p < Pipes; p++) NewPipe(p);
            segments = 0;
        }

        void ClearCanvas()
        {
            var saved = Gfx.G; Gfx.G = cg;
            Gfx.Clear(Color.Black);
            Gfx.G = saved;
            for (int i = 0; i < used.Length; i++) used[i] = false;
        }

        void NewPipe(int p)
        {
            for (int tries = 0; tries < 50; tries++)
            {
                int x = Mathx.Rand(GW), y = Mathx.Rand(GH);
                if (used[y * GW + x]) continue;
                cx[p] = x; cy[p] = y; dir[p] = Mathx.Rand(4);
                col[p] = Mathx.Hsv(Mathx.Rand(360), 200, 230);
                used[y * GW + x] = true;
                return;
            }
            cx[p] = -1;
        }

        protected override void Step(int dt)
        {
            acc += dt;
            if (acc < 40) return;
            acc = 0;
            var saved = Gfx.G; Gfx.G = cg;
            for (int p = 0; p < Pipes; p++)
            {
                if (cx[p] < 0) { NewPipe(p); continue; }
                int nd = dir[p];
                if (Mathx.Rand(100) < 25) nd = (dir[p] + (Mathx.Rand(2) == 0 ? 1 : 3)) % 4;
                bool moved = false;
                for (int k = 0; k < 4 && !moved; k++)
                {
                    int d = (nd + k) % 4;
                    int nx = cx[p] + (d == 0 ? 1 : d == 2 ? -1 : 0), ny = cy[p] + (d == 1 ? 1 : d == 3 ? -1 : 0);
                    if (nx < 0 || ny < 0 || nx >= GW || ny >= GH || used[ny * GW + nx]) continue;
                    DrawSegment(cx[p], cy[p], nx, ny, col[p], d != dir[p]);
                    used[ny * GW + nx] = true;
                    cx[p] = nx; cy[p] = ny; dir[p] = d; moved = true;
                    segments++;
                }
                if (!moved) { Ball(cx[p], cy[p], col[p]); NewPipe(p); }
            }
            Gfx.G = saved;
            if (segments > GW * GH * 7 / 10) Init();
        }

        static void Ball(int gx, int gy, Color c)
        {
            int x = gx * Cell + Cell / 2, y = gy * Cell + Cell / 2;
            Gfx.FillCircle(x, y, 7, Mathx.Scale(c, 140));
            Gfx.FillCircle(x - 1, y - 1, 5, c);
            Gfx.FillCircle(x - 3, y - 3, 2, Mathx.Mix(c, Color.White, 180));
        }

        static void DrawSegment(int x0, int y0, int x1, int y1, Color c, bool joint)
        {
            int ax = x0 * Cell + Cell / 2, ay = y0 * Cell + Cell / 2, bx = x1 * Cell + Cell / 2, by = y1 * Cell + Cell / 2;
            bool horiz = y0 == y1;
            // shading tabung: gelap - warna - terang
            for (int o = -4; o <= 4; o++)
            {
                int shade = 256 - Math.Abs(o + 1) * 38;
                Color sc = o == -2 ? Mathx.Mix(c, Color.White, 150) : Mathx.Scale(c, shade);
                if (horiz) Gfx.Line(Math.Min(ax, bx), ay + o, Math.Max(ax, bx), ay + o, sc);
                else Gfx.Line(ax + o, Math.Min(ay, by), ax + o, Math.Max(ay, by), sc);
            }
            if (joint) Ball(x0, y0, c);
        }

        public override void Render()
        {
            if (canvas != null) Gfx.G.DrawImage(canvas, 0, 0);
        }

        public override void Stop()
        {
            try { cg?.Dispose(); canvas?.Dispose(); } catch { }
            cg = null; canvas = null;
        }
    }

    /// <summary>Labirin: dibangun dengan recursive backtracker (terlihat), lalu diselesaikan BFS.</summary>
    internal class MazeAnim : Anim
    {
        public override string Name => "Labirin";
        public override string Desc => "Bangun & pecahkan";
        public override Color Color => Color.FromArgb(255, 200, 80);
        const int C = 16, MW = 29, MH = 16;
        const int OX = (Gfx.W - MW * C) / 2, OY = (Gfx.H - MH * C) / 2;
        int[] walls;          // bit 1 kanan, 2 bawah
        bool[] visited;
        int[] stack; int sp;
        int[] prev; int[] queue; int qh, qt;
        int[] path; int pathLen, pathShown;
        int phase, acc, hold, cur;
        readonly int[] cand = new int[4];

        protected override void Init()
        {
            walls = new int[MW * MH]; visited = new bool[MW * MH]; stack = new int[MW * MH];
            prev = new int[MW * MH]; queue = new int[MW * MH]; path = new int[MW * MH];
            for (int i = 0; i < walls.Length; i++) { walls[i] = 3; visited[i] = false; }
            sp = 0; stack[sp++] = 0; visited[0] = true; cur = 0;
            phase = 0; pathLen = pathShown = 0; hold = 0;
        }

        protected override void Step(int dt)
        {
            acc += dt;
            int steps = acc / 8;
            acc %= 8;
            for (int s = 0; s < steps; s++)
            {
                if (phase == 0) Carve();
                else if (phase == 1) Solve();
                else if (phase == 2) { if (pathShown < pathLen) pathShown++; else phase = 3; }
                else { hold += 8; if (hold > 2500) Init(); }
            }
        }

        void Carve()
        {
            if (sp == 0)
            {
                for (int i = 0; i < prev.Length; i++) prev[i] = -2;
                qh = qt = 0; queue[qt++] = 0; prev[0] = -1;
                phase = 1;
                return;
            }
            int c = stack[sp - 1];
            cur = c;
            int x = c % MW, y = c / MW;
            int n = 0;
            if (x > 0 && !visited[c - 1]) cand[n++] = c - 1;
            if (x < MW - 1 && !visited[c + 1]) cand[n++] = c + 1;
            if (y > 0 && !visited[c - MW]) cand[n++] = c - MW;
            if (y < MH - 1 && !visited[c + MW]) cand[n++] = c + MW;
            if (n == 0) { sp--; return; }
            int nx = cand[Mathx.Rand(n)];
            if (nx == c + 1) walls[c] &= ~1;
            else if (nx == c - 1) walls[nx] &= ~1;
            else if (nx == c + MW) walls[c] &= ~2;
            else walls[nx] &= ~2;
            visited[nx] = true;
            stack[sp++] = nx;
        }

        void Solve()
        {
            int goal = MW * MH - 1;
            if (qh >= qt || prev[goal] != -2)
            {
                pathLen = 0;
                for (int c = goal; c >= 0; c = prev[c]) path[pathLen++] = c;
                // balik urutan: dari start ke goal
                for (int i = 0; i < pathLen / 2; i++) { int t = path[i]; path[i] = path[pathLen - 1 - i]; path[pathLen - 1 - i] = t; }
                phase = 2;
                return;
            }
            int cell = queue[qh++];
            cur = cell;
            int x = cell % MW;
            Try(cell, cell + 1, x < MW - 1 && (walls[cell] & 1) == 0);
            Try(cell, cell - 1, x > 0 && (walls[cell - 1] & 1) == 0);
            Try(cell, cell + MW, cell + MW < walls.Length && (walls[cell] & 2) == 0);
            Try(cell, cell - MW, cell - MW >= 0 && (walls[cell - MW] & 2) == 0);
        }

        void Try(int from, int to, bool open)
        {
            if (!open || prev[to] != -2) return;
            prev[to] = from;
            queue[qt++] = to;
        }

        public override void Render()
        {
            Gfx.Clear(Color.FromArgb(8, 8, 16));
            Color wall = Color.FromArgb(120, 140, 220);
            for (int i = 0; i < walls.Length; i++)
            {
                int x = OX + (i % MW) * C, y = OY + (i / MW) * C;
                if (phase == 0 && !visited[i]) { Gfx.Fill(x, y, C, C, Color.FromArgb(24, 24, 40)); continue; }
                if (phase >= 1 && prev[i] != -2 && phase == 1) Gfx.Fill(x + 1, y + 1, C - 1, C - 1, Color.FromArgb(30, 50, 40));
                if ((walls[i] & 1) != 0) Gfx.Line(x + C, y, x + C, y + C, wall);
                if ((walls[i] & 2) != 0) Gfx.Line(x, y + C, x + C, y + C, wall);
            }
            Gfx.Rect(OX, OY, MW * C, MH * C, wall);
            for (int i = 1; i < pathShown; i++)
            {
                int a = path[i - 1], b = path[i];
                Gfx.Line(OX + (a % MW) * C + C / 2, OY + (a / MW) * C + C / 2, OX + (b % MW) * C + C / 2, OY + (b / MW) * C + C / 2, Color.FromArgb(255, 200, 60), 3);
            }
            int hx = OX + (cur % MW) * C + C / 2, hy = OY + (cur / MW) * C + C / 2;
            if (phase < 2) Gfx.FillCircle(hx, hy, 5, phase == 0 ? Theme.Accent2 : Theme.Good);
            Gfx.FillCircle(OX + C / 2, OY + C / 2, 4, Theme.Good);
            Gfx.FillCircle(OX + (MW - 1) * C + C / 2, OY + (MH - 1) * C + C / 2, 4, Theme.Bad);
        }
    }
}
