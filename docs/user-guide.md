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

Menu utama punya 2 halaman. Geser layar ke kiri/kanan, atau ketuk panah kecil di tepi layar, untuk pindah halaman. Titik di bawah tile dan teks "geser untuk menu lainnya" menunjukkan posisi halaman. Saat menu pertama tampil, tile bergeser sedikit lalu kembali sebagai petunjuk bahwa menu bisa digeser.

- **Halaman 1**: 4 tile, yaitu **Weather Station**, **Games Collection**, **Animation Gallery**, **Info**.
- **Halaman 2**: kartu **Virtual Pet**, dengan pratinjau pet yang hidup dan statusnya (misalnya "Lapar!").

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

## Virtual Pet

Pelihara pet seperti Tamagotchi. Pet terus hidup walaupun kamu membuka menu lain.

### Pet yang bisa dipilih

| Pet | Jenis | Gaya visual | Ciri khas |
|---|---|---|---|
| Robot | Robot | 3D metalik | Mata LED, roda, jet saat senang |
| Naga | Hewan mistik | 2D vektor | Sayap mengepak, menyemburkan api saat remaja |
| Rubah Roh (Kitsune) | Hewan mistik | 2D bercahaya | Ekor bertambah seiring usia, sampai 9 |
| Bola Bulu (Mochi) | Hewan lucu berbulu | 2D berbulu | Kenyal, bulu bergoyang |
| Alien | Alien | 3D jelly | Bermata satu, bertentakel, punya UFO mini saat dewasa |
| Super Hero | Super hero | 2D jubah | Topeng dan jubah, bisa terbang saat dewasa |
| Golem Kristal (Prisma) | Kristal hidup | 3D low-poly | Berputar dan warnanya berubah sesuai suasana hati |
| Makhluk Retro (Bit) | Makhluk game | Pixel 8-bit | Serba kotak-kotak, ada koin |
| Roh Kosmik (Nebula) | Kosmik | Partikel | Debu bintang yang mengorbit |
| Dino Imut | Dinosaurus | 2D kartun | Duri warna-warni, ekor bergoyang |

Pertama kali masuk, pilih pet dengan cara menggeser atau mengetuk panah. Ketuk pratinjau untuk melihat tiap tahap hidupnya, pilih nama, lalu ketuk **Adopsi Telur!**. Setiap pet punya sifat acak (Ceria, Rakus, Pemalas, Rapi, Petualang, Manja) yang memengaruhi kebutuhannya.

### Siklus hidup

Telur → Bayi → Anak → Remaja → Dewasa → Tua → mati → lahir kembali.

| Tahap | Lama (kecepatan x1) |
|---|---|
| Telur | 1 menit. Ketuk telur untuk menghangatkannya supaya lebih cepat menetas. |
| Bayi | sampai 30 menit. Kebutuhan turun lebih cepat. |
| Anak | sampai 3 jam |
| Remaja | sampai 8 jam |
| Dewasa | sampai 32 jam |
| Tua | sampai ±40–48 jam, berkurang 30 menit untuk tiap kesalahan perawatan |

Pet bisa mati lebih cepat kalau kesehatannya habis karena kelaparan, kehausan, sakit, atau kurang perhatian. Setelah mati muncul layar **Kenangan** (nisan dan roh pet). Dari sana kamu bisa:
- **Lahir Kembali**: spesies yang sama menjadi telur generasi berikutnya.
- **Wujud Baru**: pilih spesies lain.

Koin dibawa ke generasi berikutnya, dan silsilah tercatat di Info.

### Layar pet

- **Atas**: nama dan tahap, jumlah koin, dan chip kecepatan waktu (**x1 / x10 / x60 / x300**). Ketuk chip untuk mengganti kecepatan, berguna untuk demo.
- **Bar kebutuhan**: Makan, Minum, Energi, Bersih, Senang, Sehat. Bar berkedip merah kalau di bawah 25%.
- **Kamar**: tiap spesies punya habitat sendiri. Jendelanya mengikuti siang/malam kalau jam sudah sinkron. Gelembung pikiran muncul saat pet butuh sesuatu.
- **Usap pet** dengan jari supaya ia senang (muncul hati).
- **Ketuk kotoran** di lantai untuk membersihkan.

| Tombol | Fungsi |
|---|---|
| Makan | Pilih **Makanan** (gratis) atau **Camilan** (1 koin, lebih membuat senang). Makanan khas tiap spesies. |
| Minum | Mengisi rasa haus. |
| Mandi | Shower menyala. **Gosok pet** dengan jari sampai bersih 100%, atau ketuk **Selesai**. |
| Tidur | Menidurkan atau membangunkan pet; kamar jadi gelap. Pet bangun sendiri saat energi penuh, dan tertidur sendiri kalau kelelahan. |
| Main | Minigame **Hujan Camilan**: geser jari untuk menggerakkan pet, tangkap bintang dan camilan, hindari awan petir. Skor menambah senang dan koin. |
| Jalan | Jalan-jalan dengan pemandangan bergulir. Ketuk koin, bunga, dan kupu-kupu. Pet bisa bertemu teman pet lain. |
| Obat | Menyembuhkan pet yang sakit. Rasanya pahit kalau pet tidak sedang sakit. |
| Info | Detail pet: sifat, berat, umur, statistik, kesalahan perawatan, status penyimpanan, silsilah. Di sini juga ada tombol **Lepas & Adopsi Baru** (ketuk dua kali untuk konfirmasi). |

Titik merah pada tombol menandakan aksi yang sedang dibutuhkan.

### Penyimpanan

Progres disimpan ke **microSD** (`\pet\pet.txt` dan cadangan `pet.bak`) tiap menit dan setiap ada kejadian penting.
- Tanpa kartu, pet tetap bisa dimainkan tapi progres hilang saat board dimatikan. Info menampilkan peringatan, bukan error.
- Kalau jam sudah sinkron SNTP, waktu selama board mati ikut dihitung saat menyala lagi, maksimal 24 jam waktu pet.

## Info

Geser kiri/kanan untuk pindah tab.

| Tab | Isi |
|---|---|
| **Board** | Nama device, pabrikan, firmware, versi library dan aplikasi, unique ID, sumber reset terakhir, spesifikasi hardware, uptime, FPS UI, status touch/buzzer/watchdog |
| **Memori** | Heap managed dan unmanaged (terpakai/total/sisa), CPU %, grafik live, tombol **Jalankan GC** |
| **Jaringan** | Status WiFi, SSID, IP, subnet, gateway, DNS, MAC, link; status listener UDP, paket/error, jam SNTP |
| **Tentang** | Kredit Gravicode Studios / Kang Fadhil, tombol **Suara ON/OFF**, **Reset Board** (ketuk dua kali untuk konfirmasi) |
