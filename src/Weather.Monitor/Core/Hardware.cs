using System;
using System.Diagnostics;
using System.Drawing;
using GHIElectronics.TinyCLR.Devices.Display;
using GHIElectronics.TinyCLR.Devices.Gpio;
using GHIElectronics.TinyCLR.Devices.I2c;
using GHIElectronics.TinyCLR.Devices.Watchdog;
using GHIElectronics.TinyCLR.Drivers.FocalTech.FT5xx6;
using GHIElectronics.TinyCLR.Pins;

namespace Weather.Monitor.Core
{
    /// <summary>
    /// Inisialisasi perangkat keras FEZ Portal (SCM20260N): display 4.3" 480x272,
    /// touch FT5xx6 (I2C1, IRQ PG9), LED user (PB0), watchdog.
    /// Setiap bagian dibungkus try/catch supaya kegagalan satu perangkat tidak menjatuhkan aplikasi.
    /// </summary>
    internal static class Hardware
    {
        public const int Width = 480;
        public const int Height = 272;

        public static DisplayController Display;
        public static Graphics Screen;

        public static bool TouchOk;
        public static bool LedOk;
        public static bool WatchdogOk;
        public static string TouchError = "";

        static GpioPin backlight;
        static GpioPin led;
        static FT5xx6Controller touch;
        static WatchdogController watchdog;
        static long bootTicks = DateTime.UtcNow.Ticks;

        /// <summary>Milidetik sejak boot.</summary>
        public static long Millis => (DateTime.UtcNow.Ticks - bootTicks) / 10000;

        /// <summary>Dipanggil saat jam sistem diubah (SNTP) agar <see cref="Millis"/> tidak melompat.</summary>
        public static void ShiftClock(long deltaTicks) => bootTicks += deltaTicks;

        public static void InitDisplay()
        {
            backlight = GpioController.GetDefault().OpenPin(SC20260.GpioPin.PA15);
            backlight.SetDriveMode(GpioPinDriveMode.Output);
            backlight.Write(GpioPinValue.High);

            Display = DisplayController.GetDefault();
            var settings = new ParallelDisplayControllerSettings
            {
                Width = Width,
                Height = Height,
                DataFormat = DisplayDataFormat.Rgb565,
                Orientation = DisplayOrientation.Degrees0,
                PixelClockRate = 10000000,
                PixelPolarity = false,
                DataEnablePolarity = false,
                DataEnableIsFixed = false,
                HorizontalFrontPorch = 2,
                HorizontalBackPorch = 2,
                HorizontalSyncPulseWidth = 41,
                HorizontalSyncPolarity = false,
                VerticalFrontPorch = 2,
                VerticalBackPorch = 2,
                VerticalSyncPulseWidth = 10,
                VerticalSyncPolarity = false,
            };
            Display.SetConfiguration(settings);
            Display.Enable();
            Screen = Graphics.FromHdc(Display.Hdc);
        }

        public static void SetBacklight(bool on)
        {
            try { backlight?.Write(on ? GpioPinValue.High : GpioPinValue.Low); } catch { }
        }

        public static void InitTouch(TouchEventHandler down, TouchEventHandler up, TouchEventHandler move)
        {
            try
            {
                var i2c = I2cController.FromName(SC20260.I2cBus.I2c1);
                var device = i2c.GetDevice(FT5xx6Controller.GetConnectionSettings());
                var irq = GpioController.GetDefault().OpenPin(SC20260.GpioPin.PG9);
                irq.SetDriveMode(GpioPinDriveMode.InputPullDown);
                touch = new FT5xx6Controller(device, irq)
                {
                    Orientation = FT5xx6Controller.TouchOrientation.Degrees0
                };
                touch.TouchDown += down;
                touch.TouchUp += up;
                touch.TouchMove += move;
                TouchOk = true;
            }
            catch (Exception ex)
            {
                TouchOk = false;
                TouchError = ex.Message;
                Debug.WriteLine("Touch init failed: " + ex.Message);
            }
        }

        public static void InitLed()
        {
            try
            {
                led = GpioController.GetDefault().OpenPin(SC20260.GpioPin.PB0);
                led.SetDriveMode(GpioPinDriveMode.Output);
                led.Write(GpioPinValue.Low);
                LedOk = true;
            }
            catch { LedOk = false; }
        }

        public static void SetLed(bool on)
        {
            if (!LedOk) return;
            try { led.Write(on ? GpioPinValue.High : GpioPinValue.Low); } catch { }
        }

        public static void InitWatchdog()
        {
            if (!Config.EnableWatchdog) return;
            try
            {
                watchdog = WatchdogController.GetDefault();
                watchdog.Enable(TimeSpan.FromTicks(Config.WatchdogTimeoutMs * 10000L));
                WatchdogOk = true;
            }
            catch (Exception ex)
            {
                WatchdogOk = false;
                Debug.WriteLine("Watchdog init failed: " + ex.Message);
            }
        }

        /// <summary>Dipanggil dari loop utama: jika UI macet, watchdog akan me-reset board.</summary>
        public static void FeedWatchdog()
        {
            if (!WatchdogOk) return;
            try { watchdog.Reset(); } catch { }
        }
    }
}
