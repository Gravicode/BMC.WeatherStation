# BMC.WeatherStation

Stasiun cuaca berbasis **.NET Micro Framework + LoRa**, dengan monitor layar sentuh **FEZ Portal (TinyCLR OS 3)** yang juga berisi koleksi game, galeri animasi, dan info board.

Dibuat oleh **Gravicode Studios**, dipimpin oleh **Kang Fadhil**.

```mermaid
flowchart LR
    S["Sensor cuaca<br/>(UART 9600)"] --> R["FEZ Raptor<br/>BMC.WeatherStation<br/>NETMF 4.3"]
    R -- "LoRa (RN2483)<br/>mac tx uncnf" --> G["Gateway LoRa"]
    G -- "UDP JSON :8888<br/>via WiFi/LAN" --> P["FEZ Portal<br/>Weather.Monitor<br/>TinyCLR OS 3"]
    U["UDPServer<br/>(simulator gateway)"] -. "tes tanpa hardware" .-> P
```

## Fitur Weather.Monitor (FEZ Portal)

| Menu | Isi |
|---|---|
| **Weather Station** | Dashboard interaktif: suhu, kelembapan, angin (kompas animasi), tekanan, hujan, status LoRa (RSSI/SNR). Ketuk kartu untuk grafik riwayat. Kalau WiFi atau data tidak ada, yang muncul banner peringatan, bukan error. Ada mode **DEMO**. |
| **Games Collection** | 8 game sentuh: Tic Tac Toe, Empat Sejajar, Reversi, Memory Match, Brick Smash, Ular Neon, Sky Hopper, Meteor Defender. |
| **Animation Gallery** | 12 animasi bergaya screensaver/visualizer: Spektrum, Osiloskop, Lissajous, Warp Bintang, Garis Mistis, Pipa Labirin, Labirin, Plasma, Api Unggun, Hujan Kode, Kembang Api, Terowongan. Mode Auto tersedia. |
| **Info** | Detail board dan firmware, memori dan CPU live, status jaringan/LoRa/jam, serta kredit. |
| **Virtual Pet** (geser menu ke kiri) | Tamagotchi dengan 10 pet: Robot (3D metalik), Naga, Rubah Roh, Bola Bulu, Alien (3D jelly), Super Hero, Golem Kristal (3D low-poly), Makhluk Retro (pixel 8-bit), Roh Kosmik (partikel), Dino. Siklus hidup telur → bayi → anak → remaja → dewasa → tua → mati → lahir kembali. Makan, minum, mandi (gosok layar), tidur, main (minigame), jalan-jalan, obat. Progres disimpan di microSD. |

Menu utama punya beberapa halaman. Geser kiri/kanan (atau ketuk panah di tepi layar) untuk pindah halaman. Titik halaman di bawah tile menunjukkan posisi.

Fitur lain:
- WiFi, listener UDP, dan sinkron jam (SNTP) berjalan di background dan mencoba lagi otomatis.
- Watchdog aktif.
- Kalau sebuah layar error, aplikasi kembali ke menu, tidak crash.

## Struktur repositori

```
src/
├── BMC.WeatherStation.sln
├── BMC.WeatherStation/   Firmware stasiun (FEZ Raptor, NETMF 4.3 + Gadgeteer, LoRa RN2483)
├── Weather.Monitor/      Aplikasi monitor FEZ Portal (TinyCLR OS 3.0.1.6000)
├── Json.TinyCLR/         Library JSON untuk TinyCLR (port dari Json.NetMF)
└── UDPServer/            Simulator gateway LoRa (.NET 8, desktop)
docs/                     Dokumentasi lengkap
```

## Mulai cepat

1. Update firmware FEZ Portal ke **TinyCLR 3.0.1.6000** dengan TinyCLR Config.
2. Install TinyCLR extension untuk Visual Studio.
3. Buka `src/BMC.WeatherStation.sln`, lalu **Restore NuGet Packages**.
4. Atur WiFi di `src/Weather.Monitor/Config.cs`.
5. Jadikan **Weather.Monitor** startup project, lalu tekan **F5** untuk deploy.
   Bisa juga dari terminal dengan [`tools/TinyClrDeploy`](tools/TinyClrDeploy/README.md): `tinyclr-deploy src/Weather.Monitor --monitor 20`.
6. Tanpa stasiun LoRa, kirim data simulasi dengan:
   ```
   dotnet run --project src/UDPServer -- <IP-FEZ-Portal>
   ```

Langkah lengkapnya ada di [docs/getting-started.md](docs/getting-started.md).

## Dokumentasi

| Dokumen | Isi |
|---|---|
| [Getting Started](docs/getting-started.md) | Instalasi tools, firmware, build, deploy, konfigurasi |
| [Panduan Pengguna](docs/user-guide.md) | Cara memakai setiap menu, game, dan animasi |
| [Arsitektur](docs/architecture.md) | Alur data, app loop, service, struktur kode |
| [Protokol LoRa & UDP](docs/lora-protocol.md) | Format frame sensor, encoding LoRa, paket gateway, simulator |
| [Hardware](docs/hardware.md) | Pin FEZ Portal dan FEZ Raptor, modul yang dipakai |
| [Pengembangan](docs/development.md) | Menambah game/animasi/layar, batasan TinyCLR, troubleshooting |

## Versi

| Komponen | Versi |
|---|---|
| Weather.Monitor | 2.0.0 |
| TinyCLR OS (firmware dan NuGet) | 3.0.1.6000 (harus sama persis) |
| BMC.WeatherStation | .NET Micro Framework 4.3, Json.NetMF 1.3.1 |
| UDPServer | .NET 8 |
