using System;
using System.Collections;
using System.Diagnostics;
using System.Threading;

namespace Weather.Monitor.Core
{
    internal enum SwipeDir { Left, Right, Up, Down }

    /// <summary>Basis semua layar. Semua callback dipanggil dari thread UI (loop utama).</summary>
    internal abstract class Screen
    {
        /// <summary>true = digambar ulang tiap frame. false = hanya saat <see cref="Invalidate"/>.</summary>
        public virtual bool Animated => true;
        public bool Dirty = true;

        /// <summary>Milidetik sejak layar ini ditampilkan.</summary>
        protected long Age;

        public void Invalidate() => Dirty = true;

        internal void Tick(int dt)
        {
            Age += dt;
            Update(dt);
        }

        public virtual void Enter() { }
        public virtual void Leave() { }
        public virtual void Update(int dt) { }
        public abstract void Draw();
        public virtual void TouchDown(int x, int y) { }
        public virtual void TouchMove(int x, int y) { }
        public virtual void TouchUp(int x, int y) { }
        public virtual void Swipe(SwipeDir dir) { }

        internal void ResetAge() => Age = 0;
    }

    /// <summary>
    /// Loop aplikasi: antrian event sentuh (thread-safe), navigasi layar, toast notifikasi,
    /// penanganan exception per frame (fault tolerant), watchdog dan buzzer.
    /// </summary>
    internal static class App
    {
        const int FrameMs = 33;

        struct TouchEvt
        {
            public int Kind; // 0 down, 1 move, 2 up
            public int X, Y;
        }

        static readonly object touchLock = new object();
        static readonly Queue touchQueue = new Queue();
        static readonly Stack history = new Stack();
        static Screen current;
        static Screen pending;
        static bool pendingIsBack;
        static Screen home;

        static string toastText;
        static System.Drawing.Color toastColor;
        static long toastUntil;

        static int downX, downY, lastX, lastY;
        static long downAt;
        static bool touching;

        public static int Fps;
        public static long FrameCount;
        public static bool IsTouching => touching;
        public static int TouchX => lastX;
        public static int TouchY => lastY;
        public static Screen Current => current;

        // ---- dipanggil dari thread driver touch ----
        public static void PostTouch(int kind, int x, int y)
        {
            lock (touchLock)
            {
                // buang event move bila antrian menumpuk (UI sedang sibuk)
                if (kind == 1 && touchQueue.Count > 12) return;
                if (touchQueue.Count > 64) touchQueue.Dequeue();
                touchQueue.Enqueue(new TouchEvt { Kind = kind, X = x, Y = y });
            }
        }

        public static void SetHome(Screen s) => home = s;

        public static void Push(Screen s)
        {
            pending = s;
            pendingIsBack = false;
        }

        /// <summary>Ganti layar sekarang tanpa menyimpannya di riwayat (Back akan melewatinya).</summary>
        public static void Replace(Screen s)
        {
            pending = s;
            pendingIsBack = true;
        }

        public static void Back()
        {
            if (history.Count == 0) return;
            pending = (Screen)history.Pop();
            pendingIsBack = true;
        }

        public static void GoHome()
        {
            if (current == home && pending == null) return;
            history.Clear();
            pending = home;
            pendingIsBack = true;
        }

        public static void Toast(string text, System.Drawing.Color color, int ms = 2500)
        {
            toastText = text;
            toastColor = color;
            toastUntil = Hardware.Millis + ms;
            if (current != null) current.Dirty = true;
        }

        public static void Run(Screen first)
        {
            current = first;
            current.ResetAge();
            SafeCall(() => current.Enter());
            long last = Hardware.Millis;
            long fpsTimer = last;
            int frames = 0;

            while (true)
            {
                long now = Hardware.Millis;
                int dt = (int)(now - last);
                if (dt > 100) dt = 100; // hindari lompatan besar setelah GC/jeda
                last = now;

                Hardware.FeedWatchdog();
                Sound.Update();

                ProcessTouch();
                ApplyNavigation();

                bool toastActive = toastText != null && now < toastUntil;
                if (toastText != null && now >= toastUntil) { toastText = null; current.Dirty = true; }

                try
                {
                    current.Tick(dt);
                    if (current.Animated || current.Dirty || toastActive)
                    {
                        current.Dirty = false;
                        current.Draw();
                        if (toastActive) DrawToast();
                        Gfx.Flush();
                        frames++;
                        FrameCount++;
                    }
                }
                catch (Exception ex)
                {
                    HandleCrash(ex);
                }

                if (now - fpsTimer >= 1000)
                {
                    Fps = frames;
                    frames = 0;
                    fpsTimer = now;
                }

                int spent = (int)(Hardware.Millis - now);
                int sleep = FrameMs - spent;
                Thread.Sleep(sleep > 1 ? sleep : 1);
            }
        }

        static void HandleCrash(Exception ex)
        {
            Debug.WriteLine("Screen error: " + ex.ToString());
            Toast("Terjadi error: " + ex.Message, Theme.Bad, 4000);
            Sound.Warning();
            if (current != home && home != null)
            {
                history.Clear();
                pending = home;
                pendingIsBack = true;
            }
            try { Gfx.ClearBigCache(); } catch { }
        }

        static void ApplyNavigation()
        {
            if (pending == null) return;
            var next = pending;
            pending = null;
            SafeCall(() => current.Leave());
            if (!pendingIsBack && current != null) history.Push(current);
            current = next;
            current.ResetAge();
            current.Dirty = true;
            touching = false;
            SafeCall(() => current.Enter());
        }

        static void SafeCall(Action a)
        {
            try { a(); }
            catch (Exception ex) { HandleCrash(ex); }
        }

        static void ProcessTouch()
        {
            while (true)
            {
                TouchEvt e;
                lock (touchLock)
                {
                    if (touchQueue.Count == 0) return;
                    e = (TouchEvt)touchQueue.Dequeue();
                }
                if (pending != null) continue; // sedang pindah layar
                var s = current;
                try
                {
                    switch (e.Kind)
                    {
                        case 0:
                            touching = true;
                            downX = lastX = e.X; downY = lastY = e.Y;
                            downAt = Hardware.Millis;
                            s.TouchDown(e.X, e.Y);
                            break;
                        case 1:
                            if (!touching) break;
                            lastX = e.X; lastY = e.Y;
                            s.TouchMove(e.X, e.Y);
                            break;
                        case 2:
                            touching = false;
                            s.TouchUp(e.X, e.Y);
                            DetectSwipe(s, e.X, e.Y);
                            break;
                    }
                }
                catch (Exception ex)
                {
                    HandleCrash(ex);
                }
            }
        }

        static void DetectSwipe(Screen s, int x, int y)
        {
            int dx = x - downX, dy = y - downY;
            long dur = Hardware.Millis - downAt;
            if (dur > 700) return;
            int ax = Math.Abs(dx), ay = Math.Abs(dy);
            if (ax > 70 && ax > ay * 2) s.Swipe(dx < 0 ? SwipeDir.Left : SwipeDir.Right);
            else if (ay > 60 && ay > ax * 2) s.Swipe(dy < 0 ? SwipeDir.Up : SwipeDir.Down);
        }

        static void DrawToast()
        {
            int w = Gfx.TextWidth(toastText) + 28;
            if (w > Gfx.W - 20) w = Gfx.W - 20;
            int x = (Gfx.W - w) / 2, y = Gfx.H - 44;
            Gfx.FillRound(x + 2, y + 3, w, 30, 10, System.Drawing.Color.Black);
            Gfx.FillRound(x, y, w, 30, 10, toastColor);
            Gfx.FillRound(x + 2, y + 2, w - 4, 26, 9, Theme.Header);
            Gfx.FillCircle(x + 14, y + 15, 4, toastColor);
            Gfx.Text(toastText, x + 22, y + 15 - Gfx.FontHeight / 2, Theme.Text);
        }
    }
}
