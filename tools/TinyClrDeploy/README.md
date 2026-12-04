# tinyclr-deploy

Deployer command line untuk aplikasi **TinyCLR OS 3**. Tool ini melakukan hal yang sama dengan tombol *Deploy* di Visual Studio, tanpa perlu membuka VS:

1. Membaca `.exe` aplikasi dan semua assembly yang direferensikan (dari `bin/<Config>`).
2. Mengubah `.resources` menjadi `.tinyresources`, lalu membuat file `.pe` dengan `MetadataProcessor` (hanya yang berubah).
3. Mengirim semua `.pe` ke board lewat USB, lalu me-reboot board.
4. Opsional: memantau board, yaitu status assembly dan output `Debug.WriteLine` termasuk stack trace exception.

## Kebutuhan

- Windows dan .NET Framework 4.8.
- **TinyCLR Config** terpasang di `%LOCALAPPDATA%\GHI Electronics\TinyCLR Config`. Dari sana tool memakai `GHIElectronics.TinyCLR.Debugger.dll` dan `MetadataProcessor.exe`.
- **Ekstensi TinyCLR untuk Visual Studio** hanya dibutuhkan kalau aplikasi punya resource (`.resx`), karena konversi `.tinyresources` memakai DLL ekstensi itu. VS tidak perlu dibuka.

## Build tool

```bash
dotnet build tools/TinyClrDeploy -c Release
# hasil: tools/TinyClrDeploy/bin/Release/net48/tinyclr-deploy.exe
```

## Pemakaian

```bash
# 1) build aplikasi
"C:/Program Files/Microsoft Visual Studio/2022/Community/Msbuild/Current/Bin/MSBuild.exe" src/Weather.Monitor/Weather.Monitor.csproj -v:m

# 2) deploy + pantau 20 detik
tools/TinyClrDeploy/bin/Release/net48/tinyclr-deploy.exe src/Weather.Monitor --monitor 20
```

| Opsi | Fungsi |
|---|---|
| `[target]` | `.csproj`, folder proyek, atau `.exe`. Default: folder sekarang. |
| `-c, --config <nama>` | Konfigurasi build (default `Debug`). |
| `-p, --port <teks>` | Pilih board yang namanya mengandung teks ini, misalnya `SC20260`. |
| `--list` | Tampilkan board yang terhubung. |
| `--pe-only` | Hanya membuat `.pe`, tanpa deploy. |
| `--force` | Membuat ulang semua `.pe`. |
| `--no-reboot` | Tidak me-reboot board setelah deploy. |
| `--monitor <dtk>` | Setelah deploy, tampilkan status assembly dan output debug. |
| `--monitor-only` | Hanya memantau board yang sudah berjalan (pakai bersama `--monitor <dtk>`). |
| `--tools <folder>` | Lokasi TinyCLR Config lain. |

Kode keluar: `0` sukses, `4` board tidak ditemukan, `5` tidak bisa terhubung, `6` deploy gagal, `7` ada assembly yang tidak ter-resolve (biasanya versi library tidak cocok dengan firmware).

## Catatan

- Tutup sesi debug Visual Studio dulu supaya port USB bebas.
- Batas TinyCLR adalah **64 KB bytecode per assembly**. Kalau `MetadataProcessor` melaporkan `Exceeded maximum size of stream 'ByteCode'`, pecah kode ke beberapa class library. Weather.Monitor sudah dipecah: `Weather.Monitor.Core`, `.Games`, `.Animations`, `.Pets`.
- File `.pe` disimpan di `bin/<Config>/pe/`.
