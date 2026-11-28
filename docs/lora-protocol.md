# Protokol Data: Sensor → LoRa → UDP

## 1. Frame sensor (UART 9600, ke FEZ Raptor)

Frame ASCII **35 byte** yang diawali karakter `c`. Field berupa digit desimal di posisi tetap. Parsing dan konversinya ada di `BMC.WeatherStation/Program.cs`.

| Posisi | Field | Satuan mentah | Konversi | Hasil |
|---|---|---|---|---|
| 1–3 | `WindDirection` | derajat | tidak ada | ° |
| 5–7 | `WindSpeedAverage` (1 menit) | mph | × 0.44704 | m/s |
| 9–11 | `WindSpeedMax` (5 menit) | mph | × 0.44704 | m/s |
| 13–15 | `Temperature` | °F | (F − 32) × 5/9 | °C |
| 17–19 | `RainfallOneHour` | 0.01 inch | × 25.4 × 0.01 | mm |
| 21–23 | `RainfallOneDay` | 0.01 inch | × 25.4 × 0.01 | mm |
| 25–26 | `Humidity` | % | tidak ada | % |
| 28–32 | `BarPressure` | 0.1 hPa | ÷ 10 | hPa |

## 2. Payload LoRa (RN2483)

`SensorData` di-serialize ke JSON oleh Json.NetMF, misalnya:

```json
{"WindSpeedAverage":1.78816,"WindDirection":225,"WindSpeedMax":3.12928,"RainfallOneHour":0.254,"RainfallOneDay":5.08,"Temperature":27.78,"Humidity":81,"BarPressure":1008.5}
```

Setiap karakter JSON dikirim sebagai **2 digit hex uppercase** dengan perintah:

```
mac tx uncnf 1 7B2257696E64...
```

Pengaturan LoRa (ABP, hardcoded di `loop()`):
- `mac set devaddr AAABBBDD`
- `appskey` dan `nwkskey` ditulis langsung di kode
- `adr off`
- `rx2 3 868400000`

## 3. Paket UDP dari gateway (ke FEZ Portal :8888)

Gateway membungkus payload menjadi **base64 dari string hex** tersebut:

```json
{
  "rx": {
    "moteeui": "00000000AAABBBDD",
    "userdata": {
      "seqno": 12,
      "port": 1,
      "payload": "N0IyMjU3Njk2RTY0...",
      "motetx": { "freq": 868.1, "modu": "LORA", "datr": "SF7BW125", "codr": "4/5" }
    },
    "gwrx": [ { "time": "2026-11-28T10:00:00Z", "chan": 0, "rfch": 0, "rssi": -87, "lsnr": 7.5 } ]
  }
}
```

## 4. Decoding di Weather.Monitor

`Services/WeatherService.Decode(string)`:

```
rx.userdata.payload --base64--> "7B2257..." --hex--> '{"WindSpeedAverage":...}' --JSON--> WeatherReading
rx.moteeui          --> MoteEui
rx.gwrx[0].rssi     --> Rssi
rx.gwrx[0].lsnr     --> Snr
```

- Kalau paket **bukan** format gateway tetapi JSON yang punya field `Temperature`, paket itu langsung dianggap `SensorData`. Ini berguna untuk tes manual.
- Field yang hilang diberi nilai `NaN` dan tampil `--` di dashboard.
- Paket rusak (JSON invalid, base64 atau hex salah) tidak membuat crash. Paket hanya dihitung sebagai error dan tampil di **Info > Jaringan**.

> Kalau field `SensorData` atau cara encoding diubah, ubah juga ketiga bagian ini bersamaan: firmware stasiun (`sendData`), `WeatherService.Decode`, dan simulator `UDPServer`.

## 5. Simulator gateway (UDPServer)

```bash
dotnet run --project src/UDPServer -- <ip-fez-portal> [interval-ms]
```

Simulator membuat data cuaca bergelombang yang realistis, meng-encode-nya persis seperti stasiun dan gateway, lalu mengirim ke `<ip>:8888`. Setiap paket yang dikirim tercetak di konsol.

Tes manual cepat dengan JSON langsung, misalnya memakai `ncat`:

```bash
echo '{"Temperature":30.5,"Humidity":65,"BarPressure":1010,"WindSpeedAverage":2,"WindSpeedMax":4,"WindDirection":90,"RainfallOneHour":0,"RainfallOneDay":1.2}' | ncat -u <ip-fez-portal> 8888
```
