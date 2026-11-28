namespace Weather.Monitor
{
    /// <summary>
    /// Konfigurasi aplikasi. Ubah nilai di sini sebelum deploy.
    /// </summary>
    internal static class Config
    {
        // ---- WiFi (ATWINC1500 on-board FEZ Portal) ----
        public const string WifiSsid = "WholeOffice_1";
        public const string WifiPassword = "123qweasd";

        // ---- Data LoRa dari gateway (UDP JSON) ----
        public const int UdpPort = 8888;

        /// <summary>Data dianggap kadaluarsa jika tidak ada paket baru selama ini (detik).</summary>
        public const int DataStaleSeconds = 180;

        // ---- Jam (SNTP) ----
        /// <summary>Offset zona waktu dalam menit. WIB = +420, WITA = +480, WIT = +540.</summary>
        public const int TimeZoneOffsetMinutes = 420;

        // ---- Watchdog ----
        /// <summary>Matikan saat debugging dengan breakpoint, agar board tidak reset sendiri.</summary>
        public const bool EnableWatchdog = true;
        public const int WatchdogTimeoutMs = 15000;

        // ---- Info ----
        public const string AppName = "BMC Weather Station";
        public const string AppVersion = "2.0.0";
        public const string BoardName = "FEZ Portal";
        public const string TinyClrLibraryVersion = "3.0.1.6000";
        public const string Studio = "Gravicode Studios";
        public const string Lead = "Kang Fadhil";
    }
}
