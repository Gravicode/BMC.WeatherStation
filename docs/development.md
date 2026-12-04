# Panduan Pengembangan

## Menambah layar baru

```csharp
internal class MyScreen : Screen
{
    bool backPressed;

    public override void Update(int dt) { /* logika, dt dalam ms */ }

    public override void Draw()
    {
        Gfx.Background();
        Ui.Header("Judul", Theme.Accent, backPressed);
        Gfx.TextCenter("Halo FEZ Portal", Gfx.W / 2, 120, Theme.Text);
    }

    public override void TouchDown(int x, int y) { if (Ui.BackHit(x, y)) backPressed = true; }

    public override void TouchUp(int x, int y)
    {
        if (backPressed) { backPressed = false; if (Ui.BackHit(x, y)) App.Back(); }
    }
}
```

- Buka layar dengan `App.Push(new MyScreen())`.
- Untuk layar statis, override `Animated => false` lalu panggil `Invalidate()` saat ada perubahan. Layar hanya digambar ulang saat itu, sehingga hemat CPU.
- Untuk tombol, pakai `ButtonSet` + `UiButton` dan teruskan `Down/Move/Up`-nya.

## Menambah game

1. Buat class di `Games/` yang extends `GameScreen`:
   ```csharp
   internal class MyGame : GameScreen
   {
       public MyGame() : base("Nama Game", Color.FromArgb(255, 100, 0)) { }
       protected override void Reset() { Score = 0; /* state awal */ }
       protected override void Step(int dt) { /* fisika & aturan; panggil GameOver(...) bila selesai */ }
       protected override void Render() { Gfx.Background(); /* gambar area di bawah Top */ }
       protected override void Down(int x, int y) { }
       protected override void Swiped(SwipeDir d) { }
   }
   ```
   `GameScreen` sudah menyediakan header, tombol Ulang, skor terbaik, overlay game over, dan efek partikel (`Particles`).
2. Daftarkan game di `Screens/GamesMenuScreen.cs`:
   - Tambahkan entri di `Names`, `Cats`, dan `Cols`.
   - Tambahkan `case` di `Create()` dan `DrawIcon()`.
   - Grid saat ini 4x2. Untuk lebih dari 8 game, sesuaikan `TW/TH`.

## Menambah animasi

1. Buat class yang extends `Anim` (bisa di file baru dalam `Animations/`):
   ```csharp
   internal class MyAnim : Anim
   {
       public override string Name => "Nama";
       public override string Desc => "Deskripsi singkat";
       protected override void Init() { }          // dipanggil setiap kali mulai
       protected override void Step(int dt) { }    // T = ms sejak mulai
       public override void Render() { Gfx.Clear(Color.Black); }
       public override void Stop() { }             // lepas bitmap/kanvas
   }
   ```
2. Tambahkan ke `GalleryScreen.CreateAll()`. Grid saat ini 4x3.
3. Untuk efek per-piksel, pakai `PixelCanvas` (isi `Palette`, panggil `Set(x,y,idx)`, lalu `Blit()`).

## Menambah file ke project

Aplikasi dipecah menjadi beberapa assembly karena **TinyCLR membatasi bytecode per assembly maksimal 64 KB**. Semua sumber tetap berada di folder `src/Weather.Monitor/`; proyek library hanya me-link file-filenya.

| Proyek | Isi (folder sumber) |
|---|---|
| `Weather.Monitor` (exe) | `Program.cs`, `Screens/`, `Properties/` |
| `Weather.Monitor.Core` | `Config.cs`, `Core/`, `Services/` |
| `Weather.Monitor.Games` | `Games/` |
| `Weather.Monitor.Animations` | `Animations/` |
| `Weather.Monitor.Pets` | `Pets/` |

- Semua proyek memakai format lama yang mendaftar setiap `.cs` secara eksplisit. File baru di `Games/` ditambahkan ke `Weather.Monitor.Games.csproj` (sebagai link), dan seterusnya.
- Tipe yang dipakai lintas assembly harus `public`.
- Kalau sebuah assembly mendekati 64 KB (cek ukuran `.pe` dengan `tinyclr-deploy --pe-only`), pecah lagi.

## Batasan TinyCLR yang perlu diingat

| Hal | Keterangan |
|---|---|
| **Array multi-dimensi** (`int[,]`) | Lolos compile tetapi **gagal saat runtime**. Pakai array datar (`[y * W + x]`) atau jagged (`int[][]`). |
| Warna beralpha | `Pen`, `SolidBrush`, dan `DrawString` melempar `NotSupportedException` bila alpha ≠ 255. Selalu pakai `Color.FromArgb(r, g, b)` dengan nilai 0..255. |
| Ellipse | `FillEllipse/DrawEllipse(x, y, w, h)` memakai bounding box, sama seperti di desktop. Gunakan `Gfx.FillCircle(cx, cy, r, c)`. |
| Font | Hanya `NinaB` (tanpa glyph °). Pakai `Gfx.Degree()` untuk simbol derajat dan `Gfx.TextBig()` untuk teks besar. |
| GC | GC menghentikan UI sesaat. Hindari alokasi per frame: pakai ulang array, jangan `new` di `Draw`. |
| Timing | Pakai `Hardware.Millis`, bukan `DateTime`, karena jam bisa berubah saat SNTP. |
| Versi | Firmware dan NuGet harus sama persis (saat ini 3.0.1.6000). |
| Ukuran assembly | Maksimal 64 KB bytecode per assembly. Error `Exceeded maximum size of stream 'ByteCode'` berarti assembly perlu dipecah. |
| Yang didukung | Generics (`List<T>`), lambda, `Action/Func`, pattern matching, C# 12. |

## Troubleshooting

| Gejala | Penyebab & solusi |
|---|---|
| Deploy gagal, "version mismatch" | Versi firmware ≠ NuGet. Samakan keduanya, lihat [getting-started.md](getting-started.md#2-firmware). |
| Board reset sendiri saat debugging | Watchdog. Set `Config.EnableWatchdog = false`. |
| Banner "WiFi: Gagal ..." terus | Cek SSID/password di `Config.cs`; ATWINC1500 hanya mendukung 2.4 GHz. Detail error ada di **Info > Jaringan**. |
| "Menunggu data LoRa" padahal WiFi OK | Pastikan gateway atau simulator mengirim ke IP board dan port 8888, dalam satu subnet. Uji dengan `UDPServer`. |
| Jumlah error di Info naik | Paket UDP tidak sesuai format. Lihat [lora-protocol.md](lora-protocol.md). |
| Jam `--:--` | SNTP belum berhasil (tidak ada akses internet atau DNS). Tidak mengganggu fungsi lain. |
| Toast "Terjadi error" lalu kembali ke menu | Exception di sebuah layar. Lihat jendela **Output** di Visual Studio (`Debug.WriteLine`), atau jalankan `tinyclr-deploy --monitor-only --monitor 30`. |
| Virtual Pet: "Tidak ada microSD" | Masukkan kartu microSD (FAT32). Tanpa kartu, pet tetap bisa dimainkan tapi progres tidak tersimpan. |
| Animasi patah-patah | Turunkan beban per frame (lebih sedikit objek atau resolusi `PixelCanvas`), cek **Info > Board > FPS UI**. |

## Cek compile cepat dari terminal

```bash
"C:/Program Files/Microsoft Visual Studio/2022/Community/Msbuild/Current/Bin/MSBuild.exe" \
    src/Weather.Monitor/Weather.Monitor.csproj -v:m
dotnet build src/UDPServer
```
