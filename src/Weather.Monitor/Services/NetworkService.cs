using System;
using System.Diagnostics;
using System.Drawing;
using System.Net;
using System.Threading;
using GHIElectronics.TinyCLR.Devices.Gpio;
using GHIElectronics.TinyCLR.Devices.Network;
using GHIElectronics.TinyCLR.Devices.Spi;
using GHIElectronics.TinyCLR.Native;
using GHIElectronics.TinyCLR.Pins;
using Weather.Monitor.Core;

namespace Weather.Monitor.Services
{
    internal enum NetState { Off, Starting, Connecting, Connected, Error }

    /// <summary>
    /// WiFi ATWINC1500 on-board FEZ Portal (SPI3, CS PA6, IRQ PF10, RST PC3, EN PA8).
    /// Berjalan di thread sendiri, retry otomatis dengan backoff. Tidak pernah melempar ke UI.
    /// </summary>
    internal static class NetworkService
    {
        public static NetState State = NetState.Off;
        public static string Ip = "-";
        public static string Subnet = "-";
        public static string Gateway = "-";
        public static string Dns = "-";
        public static string Mac = "-";
        public static string LastError = "";
        public static bool LinkUp;
        public static int Attempts;
        public static long ConnectedSince = -1;

        static NetworkController controller;
        static Thread worker;
        static long linkDownSince = -1;

        public static bool IsOnline => State == NetState.Connected;

        public static void Start()
        {
            if (worker != null) return;
            worker = new Thread(Worker) { Priority = ThreadPriority.BelowNormal };
            worker.Start();
        }

        public static Color StateColor()
        {
            switch (State)
            {
                case NetState.Connected: return Theme.Good;
                case NetState.Starting:
                case NetState.Connecting: return Theme.Warn;
                case NetState.Error: return Theme.Bad;
                default: return Theme.TextDim;
            }
        }

        public static string StateText()
        {
            switch (State)
            {
                case NetState.Connected: return "Terhubung";
                case NetState.Starting: return "Menyiapkan modul WiFi";
                case NetState.Connecting: return "Menghubungkan ke " + Config.WifiSsid;
                case NetState.Error: return "Gagal: " + LastError;
                default: return "Mati";
            }
        }

        static void Worker()
        {
            while (true)
            {
                try
                {
                    if (controller == null)
                    {
                        State = NetState.Starting;
                        Setup();
                    }
                    State = NetState.Connecting;
                    Attempts++;
                    controller.Enable();
                    // tunggu alamat IP (event NetworkAddressChanged akan mengisi)
                    for (int i = 0; i < 300 && State != NetState.Connected; i++)
                    {
                        Thread.Sleep(100);
                        PollAddress();
                    }
                    if (State != NetState.Connected) throw new Exception("timeout DHCP");
                    Supervise();
                }
                catch (Exception ex)
                {
                    LastError = ex.Message ?? ex.GetType().Name;
                    State = NetState.Error;
                    LinkUp = false;
                    Debug.WriteLine("WiFi error: " + LastError);
                    try { controller?.Disable(); } catch { }
                    int wait = Math.Min(60, 5 * Attempts);
                    Thread.Sleep(wait * 1000);
                }
            }
        }

        /// <summary>Pantau koneksi; kembali (lempar) bila link putus terlalu lama sehingga worker reconnect.</summary>
        static void Supervise()
        {
            while (true)
            {
                Thread.Sleep(2000);
                bool link;
                try { link = controller.GetLinkConnected(); }
                catch { link = false; }
                LinkUp = link;
                if (link)
                {
                    linkDownSince = -1;
                    if (State != NetState.Connected) PollAddress();
                }
                else
                {
                    if (linkDownSince < 0) linkDownSince = Hardware.Millis;
                    State = NetState.Connecting;
                    if (Hardware.Millis - linkDownSince > 45000)
                    {
                        linkDownSince = -1;
                        throw new Exception("link WiFi terputus");
                    }
                }
            }
        }

        static void Setup()
        {
            var gpio = GpioController.GetDefault();
            var enablePin = gpio.OpenPin(SC20260.GpioPin.PA8);
            enablePin.SetDriveMode(GpioPinDriveMode.Output);
            enablePin.Write(GpioPinValue.High);

            var cs = gpio.OpenPin(SC20260.GpioPin.PA6);
            var spiSettings = new SpiConnectionSettings
            {
                ChipSelectLine = cs,
                ClockFrequency = 4000000,
                Mode = SpiMode.Mode0,
                ChipSelectType = SpiChipSelectType.Gpio,
                ChipSelectHoldTime = TimeSpan.FromTicks(10),
                ChipSelectSetupTime = TimeSpan.FromTicks(10)
            };

            var comm = new SpiNetworkCommunicationInterfaceSettings
            {
                SpiApiName = SC20260.SpiBus.Spi3,
                GpioApiName = SC20260.GpioPin.Id,
                SpiSettings = spiSettings,
                InterruptPin = gpio.OpenPin(SC20260.GpioPin.PF10),
                InterruptEdge = GpioPinEdge.FallingEdge,
                InterruptDriveMode = GpioPinDriveMode.InputPullUp,
                ResetPin = gpio.OpenPin(SC20260.GpioPin.PC3),
                ResetActiveState = GpioPinValue.Low
            };

            var wifi = new WiFiNetworkInterfaceSettings
            {
                Ssid = Config.WifiSsid,
                Password = Config.WifiPassword,
                DhcpEnable = true,
                DynamicDnsEnable = true,
                MacAddress = BuildMac()
            };

            controller = NetworkController.FromName(SC20260.NetworkController.ATWinc15x0);
            controller.SetInterfaceSettings(wifi);
            controller.SetCommunicationInterfaceSettings(comm);
            controller.SetAsDefaultController();
            controller.NetworkAddressChanged += (s, e) => PollAddress();
            controller.NetworkLinkConnectedChanged += (s, e) =>
            {
                LinkUp = e.Connected;
                if (!e.Connected && State == NetState.Connected) State = NetState.Connecting;
            };
        }

        /// <summary>MAC unik dari UniqueId chip (locally administered).</summary>
        static byte[] BuildMac()
        {
            var mac = new byte[] { 0x02, 0x04, 0x00, 0x00, 0x00, 0x01 };
            try
            {
                var id = DeviceInformation.GetUniqueId();
                if (id != null && id.Length >= 4)
                {
                    mac[2] = id[id.Length - 4];
                    mac[3] = id[id.Length - 3];
                    mac[4] = id[id.Length - 2];
                    mac[5] = id[id.Length - 1];
                }
            }
            catch { }
            return mac;
        }

        static void PollAddress()
        {
            try
            {
                var ipp = controller.GetIPProperties();
                var a = ipp.Address.GetAddressBytes();
                Ip = Fmt(a);
                Subnet = ipp.SubnetMask != null ? Fmt(ipp.SubnetMask.GetAddressBytes()) : "-";
                Gateway = ipp.GatewayAddress != null ? Fmt(ipp.GatewayAddress.GetAddressBytes()) : "-";
                var dns = ipp.DnsAddresses;
                Dns = dns != null && dns.Length > 0 && dns[0] != null ? Fmt(dns[0].GetAddressBytes()) : "-";
                try
                {
                    var m = controller.GetInterfaceProperties().MacAddress;
                    if (m != null && m.Length == 6) Mac = FmtMac(m);
                }
                catch { }

                bool valid = a[0] != 0 && !(a[0] == 0 && a[1] == 0 && a[2] == 0 && a[3] == 0);
                if (valid)
                {
                    if (State != NetState.Connected) ConnectedSince = Hardware.Millis;
                    State = NetState.Connected;
                    LinkUp = true;
                    Attempts = 0;
                    WeatherService.NetworkReady();
                    TimeService.NetworkReady();
                }
            }
            catch { }
        }

        static string Fmt(byte[] a) => a[0] + "." + a[1] + "." + a[2] + "." + a[3];

        static string FmtMac(byte[] m)
        {
            const string hex = "0123456789ABCDEF";
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < m.Length; i++)
            {
                if (i > 0) sb.Append(':');
                sb.Append(hex[m[i] >> 4]);
                sb.Append(hex[m[i] & 15]);
            }
            return sb.ToString();
        }
    }
}
