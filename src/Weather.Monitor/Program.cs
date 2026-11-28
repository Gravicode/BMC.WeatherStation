using System;
using System.Diagnostics;
using Weather.Monitor.Core;
using Weather.Monitor.Properties;
using Weather.Monitor.Screens;
using Weather.Monitor.Services;

namespace Weather.Monitor
{
    /// <summary>
    /// BMC Weather Station untuk FEZ Portal (TinyCLR OS 3).
    /// Menu: Weather Station, Games Collection, Animation Gallery, Info.
    /// Dibuat oleh Gravicode Studios.
    /// </summary>
    internal static class Program
    {
        static void Main()
        {
            Hardware.InitDisplay();
            Gfx.Init(Hardware.Screen, Resources.GetFont(Resources.FontResources.NinaB));

            BootMessage("Memulai perangkat...");
            Hardware.InitLed();
            Sound.Init();
            Hardware.InitTouch(
                (s, e) => App.PostTouch(0, e.X, e.Y),
                (s, e) => App.PostTouch(2, e.X, e.Y),
                (s, e) => App.PostTouch(1, e.X, e.Y));
            Hardware.InitWatchdog();

            // jaringan berjalan di background; kegagalan hanya ditampilkan sebagai peringatan
            try { NetworkService.Start(); }
            catch (Exception ex) { Debug.WriteLine("Network start failed: " + ex.Message); }

            var menu = new MainMenuScreen();
            App.SetHome(menu);
            App.Run(new SplashScreen());
        }

        static void BootMessage(string text)
        {
            try
            {
                Gfx.Clear(Theme.Bg);
                Gfx.TextCenter(text, Gfx.W / 2, Gfx.H / 2, Theme.TextDim);
                Gfx.Flush();
            }
            catch { }
        }
    }
}
