# Arsitektur

## Gambaran sistem

```mermaid
sequenceDiagram
    participant Sensor as Sensor cuaca
    participant Station as FEZ Raptor (BMC.WeatherStation)
    participant GW as Gateway LoRa
    participant Portal as FEZ Portal (Weather.Monitor)
    Sensor->>Station: frame ASCII 35 byte (UART 9600)
    Station->>Station: parse + konversi satuan -> SensorData JSON
    Station->>GW: mac tx uncnf 1 <hex(JSON)> (RN2483)
    GW->>Portal: UDP JSON {rx:{userdata:{payload: base64(hex)}}} :8888
    Portal->>Portal: decode -> WeatherReading -> dashboard
```

Format setiap tahap dijelaskan di [lora-protocol.md](lora-protocol.md).

## Weather.Monitor

### Struktur folder

```
Weather.Monitor/
├── Program.cs        Bootstrap: display, touch, buzzer, LED, watchdog, network, lalu App.Run
├── Config.cs         Semua pengaturan (WiFi, port, zona waktu, watchdog, info aplikasi)
├── Core/
│   ├── Hardware.cs   Display 480x272, touch FT5xx6, LED, watchdog, Millis monoton
│   ├── Gfx.cs        Theme (palet) + helper gambar (rounded rect, arc, gradien, teks besar)
│   ├── Screen.cs     Basis Screen + App loop (touch queue, navigasi, toast, crash guard)
│   ├── Ui.cs         UiButton/ButtonSet, header, ikon status, bar, banner
│   ├── Sound.cs      Buzzer PWM non-blocking + efek suara
│   └── Mathx.cs      Tabel sinus integer, HSV, easing, random
├── Services/
│   ├── NetworkService.cs  WiFi ATWINC1500, retry + supervisi link
│   ├── WeatherService.cs  Listener UDP, decode paket, riwayat, mode demo
│   └── TimeService.cs     Sinkron jam SNTP
├── Screens/          Splash, MainMenu, Weather, GamesMenu, Gallery (+AnimPlayer), Info
├── Games/            GameScreen (basis) + 8 game
├── Pets/             Virtual Pet (lihat di bawah)
└── Animations/       Anim + PixelCanvas (basis) + 12 animasi
```

### Pembagian assembly

TinyCLR membatasi bytecode per assembly maksimal 64 KB, jadi aplikasi dipecah menjadi beberapa assembly:

```mermaid
flowchart LR
    exe["Weather.Monitor (exe): Program, Screens"] --> core["Weather.Monitor.Core: Config, Core, Services"]
    exe --> games["Weather.Monitor.Games"] --> core
    exe --> anims["Weather.Monitor.Animations"] --> core
    exe --> pets["Weather.Monitor.Pets"] --> core
    core --> json["Json.TinyCLR"]
```

Sumber `.cs` tetap berada di `src/Weather.Monitor/<folder>`; proyek library me-link file-file tersebut. Namespace tidak berubah.

### Virtual Pet (`Pets/`)

| File | Isi |
|---|---|
| `PetSpecies.cs` | Data statis 10 spesies (jenis, gaya, makanan, warna habitat, nama) dan sifat. |
| `Pet.cs` | Status satu pet (kebutuhan 0..100, umur dalam "detik pet", tahap hidup) dan serialisasi `key=value`. |
| `PetGame.cs` | Simulasi: penurunan kebutuhan, kotoran, sakit, kesehatan, kematian, aksi, lahir kembali, silsilah, simpan/muat, catch-up waktu offline. |
| `PetStorage.cs` | Mount microSD (`FEZPortal.StorageController.SdCard`) dan baca/tulis file. Gagal mount atau tulis menjadi status, bukan exception. Mount dicoba lagi tiap 30 dtk. |
| `PetArt.cs`, `PetArt2.cs` | Gambar tiap spesies dengan primitif `Gfx` dalam koordinat "unit" (u ke depan, v ke atas dari tanah) dengan skala, squash, dan arah hadap. Juga wajah ekspresif (`EyeState`/`MouthState`) dan telur. Prisma memakai proyeksi 3D, shading Lambert, dan painter's sort. Bit memakai sprite string. |
| `PetView.cs` | Animasi hidup: jalan sendiri, kedip, napas, melayang/lompat, ekspresi dari mood/aksi, quirk khas spesies, partikel (hati, Zzz, gelembung, api, remah, koin), item makanan. |
| `PetRoom.cs` | Habitat per spesies + jendela siang/malam + mode gelap saat tidur. |
| `PetHomeScreen.cs`, `PetSelectScreen.cs`, `PetPlayScreen.cs`, `PetWalkScreen.cs`, `PetMemorialScreen.cs` | Layar-layar Virtual Pet. |

Waktu pet = waktu nyata × `PetGame.TimeScale` (1/10/60/300).
- `PetGame.Tick()` dipanggil tiap frame oleh layar pet, dan oleh menu utama setelah halaman pet pernah dibuka. Selisih `Hardware.Millis` disimulasikan dalam potongan 60 detik pet, jadi waktu di layar lain ikut terhitung.
- Waktu saat board mati dihitung dari `SavedUtcTicks`, hanya bila SNTP sinkron.

`App.Replace(screen)` dipakai untuk berpindah tanpa menyimpan layar sekarang di riwayat, misalnya pilih pet → rumah, atau rumah → kenangan.

### Menu utama berhalaman

`MainMenuScreen` menangani geser sendiri lewat TouchDown/Move/Up. Tile mengikuti jari, dengan efek karet di halaman pertama dan terakhir, lalu berpindah halaman bila digeser ≥60 px.
- Halaman 1 tidak berubah: 4 tile.
- Halaman 2 adalah kartu Virtual Pet.
- Petunjuk geser: titik halaman, teks, panah berdenyut di tepi, dan animasi "intip" sekali saat menu pertama tampil.

### Rendering

Aplikasi **tidak memakai TinyCLR.UI** (WPF-like) supaya animasi dan game bisa lancar.

- `Graphics.FromHdc(display.Hdc)` adalah buffer off-screen. Setiap frame layar digambar ulang, lalu `Flush()` mendorong buffer ke LCD.
- `Gfx` memakai satu `SolidBrush` dan satu `Pen` yang warnanya diganti-ganti, supaya tidak ada alokasi per gambar dan GC tetap rendah.
- **Teks besar**: font hanya `NinaB` (kecil). Teks dirender sekali ke bitmap transparan, di-cache per (teks, warna), lalu di-scale dengan `StretchImage`.
- **Latar gradien** dirender sekali ke bitmap 480x272, lalu cukup satu blit per frame.
- **Efek per-piksel** (plasma, api) memakai `PixelCanvas`: bitmap resolusi rendah (60x34 atau 64x36) yang diisi lewat indeks palet, lalu di-stretch ke layar penuh. `SetPixel` hanya dipanggil bila nilainya berubah.

### App loop (`Core/Screen.cs`)

```mermaid
flowchart TD
    A[mulai frame] --> B[FeedWatchdog + Sound.Update]
    B --> C[proses antrian touch: Down/Move/Up + deteksi swipe]
    C --> D[terapkan navigasi tertunda: Push/Back/GoHome]
    D --> E["current.Tick(dt) -> Update"]
    E --> F{Animated / Dirty / toast?}
    F -- ya --> G[Draw + toast + Flush]
    F -- tidak --> H[lewati gambar]
    G --> I[sleep sampai ~33 ms]
    H --> I
    I --> A
    E -. exception .-> X[toast error + kembali ke menu]
```

- **Touch thread-safe:** event FT5xx6 datang dari thread driver. Event dimasukkan ke `Queue` ber-lock lalu diproses di thread UI. Event *move* dibuang bila antrian menumpuk.
- **Swipe:** dihitung saat `TouchUp`, yaitu bila jarak lebih dari 60–70 px dalam waktu kurang dari 700 ms.
- **Navigasi:** memakai stack riwayat. `App.Push` menyimpan layar saat ini, `App.Back` kembali, dan `App.GoHome` mengosongkan riwayat lalu ke menu utama.
- **Fault tolerance:** exception di `Enter/Update/Draw/Touch` ditangkap. Aplikasi menampilkan toast "Terjadi error", membunyikan nada peringatan, lalu kembali ke menu.
- **Watchdog:** diberi makan dari loop UI. Kalau UI benar-benar macet lebih dari 15 detik, board reset.

### Service background

Semua service berjalan di thread sendiri berprioritas rendah dan **tidak pernah melempar exception ke UI**. Status dibaca UI lewat field statis.

| Service | Perilaku |
|---|---|
| `NetworkService` | Setup ATWINC1500, lalu `Enable()` dan menunggu DHCP sampai 30 detik. Kalau gagal: `Disable`, tunggu (5 × percobaan, maks 60 detik), coba lagi. Setelah tersambung, link dipantau tiap 2 detik; kalau putus lebih dari 45 detik, sambung ulang. Saat IP valid, `WeatherService` dan `TimeService` dimulai. |
| `WeatherService` | Bind UDP `:8888` lalu `Poll` dan `ReceiveFrom`. Paket di-decode dan disimpan ke `Latest` plus riwayat (ring buffer 90 sampel per metrik). Socket error: tutup, tunggu 3 detik, bind ulang. Paket rusak hanya menambah `ErrorCount`. |
| `TimeService` | SNTP ke `pool.ntp.org`, `time.google.com`, `time.windows.com`. Kalau berhasil, `SystemTime.SetTime` dan `Hardware.ShiftClock` (agar `Millis` tidak melompat), ulang tiap 6 jam. Kalau gagal, ulang tiap 60 detik. |

### Waktu

- Gunakan **`Hardware.Millis`** untuk semua timing (animasi, timeout, cooldown). Nilainya monoton walau jam sistem diubah SNTP.
- Gunakan **`TimeService.Now` / `ClockText`** untuk tampilan jam lokal.

## Json.TinyCLR

Hasil decompile dan port Json.NetMF ke TinyCLR. `JsonSerializer.DeserializeString` menghasilkan `Hashtable`, `ArrayList`, `double`, `long`, `string`, `bool`, atau `null`. Perlakukan library ini sebagai kode vendor.

## BMC.WeatherStation (stasiun)

Loop utama (`Program.loop`):
1. Reset dan inisialisasi RN2483.
2. Join ABP.
3. Berulang:
   - Baca frame sensor.
   - Buat `SensorData`.
   - Serialize dengan Json.NetMF.
   - Kirim lewat `mac tx uncnf 1 <hex>`.
   - Kedipkan LED.

Watchdog 5 detik di-reset oleh thread terpisah tiap 3 detik.
