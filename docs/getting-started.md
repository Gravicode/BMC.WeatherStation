# Getting Started

Panduan menyiapkan tools, firmware, build, dan deploy **Weather.Monitor** ke FEZ Portal.

## 1. Kebutuhan

| Kebutuhan | Keterangan |
|---|---|
| Windows + Visual Studio 2022/2026 | Workload **.NET desktop development** |
| TinyCLR extension untuk Visual Studio | Dari https://www.ghielectronics.com/docs/tinyclr/downloads |
| TinyCLR Config | Untuk update firmware board |
| FEZ Portal + kabel USB | Untuk deploy dan debug |
| .NET 8 SDK (opsional) | Untuk menjalankan simulator `UDPServer` |

## 2. Firmware

Versi **firmware di board dan library NuGet harus sama persis**. Proyek ini memakai **3.0.1.6000**.

1. Buka **TinyCLR Config**, lalu sambungkan FEZ Portal via USB.
2. Update firmware SC20xxx ke **3.0.1.6000**.
3. Cek versinya di menu **Info > Board > Firmware** setelah aplikasi jalan.

Kalau firmware di-upgrade ke versi lain (misalnya 3.0.3.1000), samakan versi package NuGet-nya:
- Ganti angka versi di `src/Weather.Monitor/packages.config`, `src/Weather.Monitor/Weather.Monitor.csproj`, dan `src/Json.TinyCLR/*`.
- Ubah `Config.TinyClrLibraryVersion`.
- Atau update lewat **Manage NuGet Packages** di Visual Studio.

## 3. Konfigurasi

Semua pengaturan ada di `src/Weather.Monitor/Config.cs`:

| Konstanta | Default | Fungsi |
|---|---|---|
| `WifiSsid` / `WifiPassword` | `WholeOffice_1` / `123qweasd` | Jaringan WiFi FEZ Portal |
| `UdpPort` | `8888` | Port UDP tempat gateway mengirim data |
| `DataStaleSeconds` | `180` | Lewat dari ini tanpa paket baru, data dianggap kadaluarsa |
| `TimeZoneOffsetMinutes` | `420` | Zona waktu jam (WIB = 420, WITA = 480, WIT = 540) |
| `EnableWatchdog` | `true` | Matikan saat debugging dengan breakpoint |
| `WatchdogTimeoutMs` | `15000` | Board reset jika UI macet selama ini |

> **Keamanan:** password WiFi tersimpan sebagai teks biasa. Jangan publikasikan repo dengan password asli.

## 4. Build & Deploy

1. Buka `src/BMC.WeatherStation.sln`.
2. Klik kanan solution, pilih **Restore NuGet Packages**. Package akan masuk ke `src/packages/`.
3. Klik kanan **Weather.Monitor**, pilih **Set as Startup Project**.
4. Tekan **F5** untuk build, deploy, dan debug, atau **Ctrl+F5** untuk jalan tanpa debugger.

Build tanpa membuka Visual Studio (cek compile saja, tanpa deploy):

```bash
"C:/Program Files/Microsoft Visual Studio/2022/Community/Msbuild/Current/Bin/MSBuild.exe" \
    src/Weather.Monitor/Weather.Monitor.csproj -v:m
```

Ini bisa jalan karena package `GHIElectronics.TinyCLR.Core` sudah menyediakan mscorlib TinyCLR.

### Deploy dari command line (tanpa Visual Studio)

Pakai mini tool [`tools/TinyClrDeploy`](../tools/TinyClrDeploy/README.md). Tool ini membuat file `.pe`, mengirimnya ke board lewat USB, lalu me-reboot board.

```bash
dotnet build tools/TinyClrDeploy -c Release                       # sekali saja
"C:/Program Files/Microsoft Visual Studio/2022/Community/Msbuild/Current/Bin/MSBuild.exe" src/Weather.Monitor/Weather.Monitor.csproj -v:m
tools/TinyClrDeploy/bin/Release/net48/tinyclr-deploy.exe src/Weather.Monitor --monitor 20
```

`--monitor 20` menampilkan status assembly di board dan output `Debug.WriteLine` selama 20 detik, termasuk stack trace exception.

## 5. Uji tanpa stasiun LoRa

Ada dua cara.

**a. Mode Demo di board:** buka *Weather Station*, lalu ketuk tombol **DEMO**. Dashboard akan diisi data simulasi.

**b. Simulator gateway di PC** (satu jaringan dengan FEZ Portal):

```bash
dotnet run --project src/UDPServer -- 192.168.1.43 3000
```

- Argumen 1 adalah IP FEZ Portal (lihat **Info > Jaringan**).
- Argumen 2 adalah interval pengiriman dalam ms.

Simulator mengirim paket dengan format yang sama persis dengan gateway asli. Penjelasannya ada di [lora-protocol.md](lora-protocol.md).

## 6. Firmware stasiun (BMC.WeatherStation)

Project ini **.NET Micro Framework 4.3 + Gadgeteer** untuk **FEZ Raptor**:
- Butuh NETMF SDK 4.3 dan GHI NETMF/Gadgeteer SDK, dan hanya bisa di-build di Visual Studio versi lama yang mendukung NETMF.
- Kunci ABP LoRa (`devaddr`, `appskey`, `nwkskey`) di-hardcode di `Program.cs`, method `loop()`.

Detail hardware ada di [hardware.md](hardware.md).
