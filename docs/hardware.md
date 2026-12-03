# Hardware

## FEZ Portal (monitor, Weather.Monitor)

Single board computer GHI Electronics berbasis SoM **SCM20260N**. Sumber: https://www.ghielectronics.com/docs/tinyclr/sbc/

| Spesifikasi | Nilai |
|---|---|
| CPU | ARM Cortex-M7 480 MHz |
| RAM | 1 MB internal + 32 MB SDRAM |
| Flash | 2 MB internal + 16 MB QSPI |
| Layar | 4.3" 480x272, touch kapasitif (ER-TFT043-3) |
| WiFi | ATWINC1500 (SPI) |
| Lainnya | microSD, USB host/client, buzzer, LED, tombol |

### Pin yang dipakai aplikasi

| Fungsi | Pin / Bus | Dipakai di |
|---|---|---|
| Backlight LCD | PA15 | `Core/Hardware.InitDisplay` |
| LED user | PB0 | `Core/Hardware.InitLed` |
| Buzzer | PB1 (PWM Controller3) | `Core/Sound` |
| Touch FT5xx6 | I2C1 (0x38), IRQ PG9 | `Core/Hardware.InitTouch` |
| WiFi SPI | SPI3 | `Services/NetworkService.Setup` |
| WiFi CS | PA6 | |
| WiFi IRQ | PF10 | |
| WiFi Reset | PC3 (aktif low) | |
| WiFi Enable | PA8 | |
| microSD | SD card controller (`FEZPortal.StorageController.SdCard`) | `Pets/PetStorage` (simpan Virtual Pet) |
| Tombol LDR / APP | PE3 / PB7 | belum dipakai |

### Timing display

Lebar 480, tinggi 272, RGB565, pixel clock 10 MHz.

| Parameter | H | V |
|---|---|---|
| Front porch | 2 | 2 |
| Back porch | 2 | 2 |
| Sync pulse | 41 | 10 |

Semua polaritas `false`.

## FEZ Raptor (stasiun, BMC.WeatherStation)

Mainboard Gadgeteer GHI, .NET Micro Framework 4.3.

| Fungsi | Socket / Pin | Keterangan |
|---|---|---|
| Sensor cuaca | Socket 10 UART, 9600 baud | Frame 35 byte, lihat [lora-protocol.md](lora-protocol.md) |
| Modul LoRa RN2483 | Socket 4 UART, 57600 baud | Perintah teks `sys` / `mac` |
| Reset RN2483 | Socket 4 Pin 6 dan Pin 3 | Di-toggle saat start |
| LED debug | LED mainboard | Berkedip setiap kali data terkirim |

Watchdog hardware 5 detik di-reset tiap 3 detik oleh thread terpisah.
