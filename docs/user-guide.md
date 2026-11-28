# Panduan Pengguna

Semua kontrol memakai layar sentuh 4.3" FEZ Portal.

## Navigasi umum

- **Tombol kembali** (panah, kiri atas): kembali ke layar sebelumnya.
- **Ikon status** (kanan atas):
  - **Jam**: tampil `--:--` sampai berhasil sinkron SNTP.
  - **WiFi**: hijau tersambung, kuning sedang menyambung, merah gagal.
  - **Titik LoRa**: hijau data segar, kuning data lama, abu-abu belum ada data. Titik berkedip saat paket baru masuk.
- **Toast** (bawah layar): notifikasi singkat, misalnya mode demo aktif atau error yang sudah ditangani.
- **Buzzer**: bunyi klik dan efek game. Bisa dimatikan di **Info > Tentang > Suara**.

## Layar pembuka & Menu utama

Layar pembuka menampilkan animasi matahari terbit. Ketuk untuk langsung masuk menu.

Menu utama punya 4 tile:
- **Weather Station**
- **Games Collection**
- **Animation Gallery**
- **Info**

Footer menampilkan status WiFi atau IP board.

## Weather Station

| Kartu | Isi |
|---|---|
| Suhu | °C, bar warna (biru dingin sampai merah panas), sparkline |
| Kelembapan | Gauge melingkar % |
| Angin | Kompas dengan jarum arah, kecepatan rata-rata dan maksimum (m/s), arah mata angin (U, TL, T, ...) |
| Tekanan | hPa, tren naik/turun/stabil, sparkline |
| Hujan | Bar 1 jam dan 24 jam (mm), animasi tetes saat hujan |
| Status LoRa | RSSI, SNR, jumlah paket/error, EUI node, bar sinyal |

**Interaksi:**
- **Ketuk kartu** untuk membuka grafik riwayat layar penuh (sampai 90 sampel terakhir), dengan min, max, dan rata-rata.
- **Geser kiri/kanan** di grafik untuk ganti metrik. **Ketuk** untuk menutup.
- Tombol **DEMO** menyalakan atau mematikan data simulasi. Mode demo mati otomatis begitu data asli masuk.

**Banner status** di bawah header:

| Banner | Arti |
|---|---|
| Kuning "WiFi: ..." | WiFi belum tersambung; board terus mencoba |
| Kuning "Menunggu data LoRa..." | WiFi OK, belum ada paket UDP |
| Kuning "Data kadaluarsa" | Tidak ada paket baru lebih dari 180 detik |
| Hijau "Online ..." | Data mengalir normal |

## Games Collection

Header setiap game berisi tombol **Ulang**, skor, dan skor terbaik (selama board menyala). Saat game selesai muncul pilihan **Main Lagi** atau **Keluar**.

| Game | Jenis | Cara main |
|---|---|---|
| **Tic Tac Toe** | Papan | Ketuk kotak. Mode *vs CPU* atau *2 Pemain*; CPU *Sulit* (minimax) atau *Mudah*. |
| **Empat Sejajar** | Papan | Ketuk kolom untuk menjatuhkan keping. Susun 4 mendatar, tegak, atau diagonal. |
| **Reversi** | Papan | Ketuk titik hijau (langkah valid) untuk mengapit dan membalik keping lawan. Sudut sangat berharga. |
| **Memory Match** | Puzzle | Buka 2 kartu, cari 9 pasang simbol dengan langkah dan waktu sesedikit mungkin. |
| **Brick Smash** | Arcade | Geser jari untuk menggerakkan paddle, lepas jari untuk meluncurkan bola. Level makin cepat. |
| **Ular Neon** | Arcade | Geser layar atau ketuk sisi kepala ular untuk belok. Makan titik merah; segitiga pelangi bernilai bonus. |
| **Sky Hopper** | Arcade | Ketuk untuk menaikkan drone, lewati celah menara kristal. |
| **Meteor Defender** | Arcade | Geser untuk menggerakkan pesawat; tembakan otomatis. Meteor besar pecah menjadi kecil. |

## Animation Gallery

Ketuk tile untuk memutar animasi layar penuh. Tombol **Auto** di header memutar semua animasi bergantian.

Saat animasi berjalan:
- **Ketuk**: tampilkan kontrol **Prev / Auto / Keluar / Next** (hilang sendiri setelah 3 detik).
- **Geser kiri/kanan**: animasi berikutnya atau sebelumnya.
- **Geser ke bawah**: keluar.
- Mode Auto berganti animasi tiap 25 detik.

| Animasi | Gaya |
|---|---|
| Spektrum | Visualizer bar LED dengan puncak jatuh (musik sintetis 124 BPM) |
| Osiloskop | Gelombang stereo dengan glow |
| Lissajous | Kurva harmonik pelangi yang bermorfosis |
| Warp Bintang | Terbang menembus bintang 3D |
| Garis Mistis | Poligon memantul dengan jejak warna |
| Pipa Labirin | Pipa 3D tumbuh berliku memenuhi layar |
| Labirin | Labirin dibangun lalu dipecahkan secara visual |
| Plasma | Efek plasma demoscene |
| Api Unggun | Simulasi api klasik |
| Hujan Kode | Karakter hijau berjatuhan |
| Kembang Api | Roket dan ledakan partikel di atas siluet kota |
| Terowongan | Cincin berputar dengan perspektif |

## Info

Geser kiri/kanan untuk pindah tab.

| Tab | Isi |
|---|---|
| **Board** | Nama device, pabrikan, firmware, versi library dan aplikasi, unique ID, sumber reset terakhir, spesifikasi hardware, uptime, FPS UI, status touch/buzzer/watchdog |
| **Memori** | Heap managed dan unmanaged (terpakai/total/sisa), CPU %, grafik live, tombol **Jalankan GC** |
| **Jaringan** | Status WiFi, SSID, IP, subnet, gateway, DNS, MAC, link; status listener UDP, paket/error, jam SNTP |
| **Tentang** | Kredit Gravicode Studios / Kang Fadhil, tombol **Suara ON/OFF**, **Reset Board** (ketuk dua kali untuk konfirmasi) |
