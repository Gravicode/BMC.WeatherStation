# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Overview

Weather station built on .NET Micro Framework and TinyCLR with LoRaWAN. A weather sensor board reads a serial weather-sensor kit and sends readings over LoRa. A LoRa gateway forwards uplinks as UDP JSON packets, and a **FEZ Portal** (TinyCLR OS 3) shows them on a touchscreen app. That app is Weather.Monitor, which also includes games, an animation gallery and an info screen.

All code lives under `src/`, and `src/BMC.WeatherStation.sln` holds all four projects.

## Building

- **Weather.Monitor** and **Json.TinyCLR**: TinyCLR OS **3.0.1.6000**, using the `GHIElectronics.TinyCLR.*` NuGet packages, net48 and C# 12.
  - The library version must match the firmware on the device exactly. If you upgrade one, upgrade the other.
  - Packages use `packages.config` and HintPaths into `src/packages/`, so restore them first.
  - Compile check without VS: `"C:/Program Files/Microsoft Visual Studio/2022/Community/Msbuild/Current/Bin/MSBuild.exe" src/Weather.Monitor/Weather.Monitor.csproj -v:m`. This works because the Core package's props supplies the TinyCLR mscorlib.
  - Deploy from Visual Studio with the TinyCLR extension installed, or from the CLI with `tools/TinyClrDeploy`:
    - Build it once with `dotnet build tools/TinyClrDeploy -c Release`.
    - Then run `tools/TinyClrDeploy/bin/Release/net48/tinyclr-deploy.exe src/Weather.Monitor -p SC20260 --monitor 20`.
    - It generates PEs, deploys over USB, reboots the board, then prints the device's `Debug.WriteLine` output and exception traces.
    - Use `--monitor-only --monitor 30` to watch a running board.
  - **TinyCLR caps bytecode at 64 KB per assembly**, so the app is split into class libraries that link sources from `src/Weather.Monitor/`:
    - `Weather.Monitor.Core`: Config, Core, Services
    - `Weather.Monitor.Games`
    - `Weather.Monitor.Animations`
    - `Weather.Monitor.Pets`
    - The exe keeps only Program, Screens and resources.
  - Types used across assemblies must be `public`. Each csproj lists every `.cs` explicitly, so add new files to the matching library csproj as a `<Compile Include="..\Weather.Monitor\X\File.cs"><Link>` item.
  - If MetadataProcessor reports `Exceeded maximum size of stream 'ByteCode'`, split further.
- **BMC.WeatherStation**: .NET Micro Framework 4.3 plus the Gadgeteer SDK on a FEZ Raptor, using `Json.NetMF` 1.3.1. It builds only in VS, with the NETMF and GHI Gadgeteer SDKs installed.
- **UDPServer**: a gateway simulator on net8.0. Run `dotnet run --project src/UDPServer -- <fez-portal-ip> [interval-ms]`. It sends packets in the real gateway format to UDP 8888.

There are no unit tests.

## Data flow

1. **BMC.WeatherStation**:
   - Parses 35-byte sensor frames from the Socket 10 UART (9600 baud).
   - Drives an RN2483 LoRa module on Socket 4 (57600 baud) with ABP keys hardcoded in `loop()`.
   - Sends `SensorData` JSON with `mac tx uncnf 1 <hex>`, where each JSON char becomes two uppercase hex digits.
2. **Gateway** (external): sends UDP `{rx:{moteeui, userdata:{payload: base64(<that hex string>)}, gwrx:[{rssi,lsnr,...}]}}`.
3. **Weather.Monitor**: `Services/WeatherService.Decode` reverses the encoding: base64 → hex → JSON → `WeatherReading`. It also accepts raw `SensorData` JSON. When you change `SensorData` fields or the encoding, update the firmware, `WeatherService.Decode` and `UDPServer` together.

## Weather.Monitor architecture

- **No TinyCLR.UI.** Everything is drawn directly with `System.Drawing.Graphics` from `Graphics.FromHdc(display.Hdc)` and pushed with `Flush()` each frame.
  - `Core/Gfx.cs` wraps the drawing calls with reused brushes and pens to keep GC low.
  - It adds rounded rects, triangles, arcs and gradients.
  - Large text is drawn as cached transparent bitmaps scaled up with `StretchImage`. The only font is the `NinaB` resource.
- **`Core/Screen.cs`** holds the base class and the app loop.
  - `App.Run` is a ~30 fps loop that feeds the watchdog, drains a thread-safe touch queue (FT5xx6 events arrive on a driver thread) and detects swipes.
  - It handles navigation (`App.Push`/`Back`/`GoHome`) and toasts.
  - It catches any exception from a screen, shows a toast and returns to the main menu. Keep it this way: a failure should become a warning, never a crash.
  - A screen whose `Animated` is false redraws only when `Dirty`.
- **`Services/`** (`NetworkService`, `WeatherService`, `TimeService`) run on their own background threads.
  - They retry with backoff and expose status fields that the UI shows as banners or warnings. Never throw from them into the UI.
  - `TimeService` does SNTP and calls `Hardware.ShiftClock` so `Hardware.Millis` stays monotonic. Use `Hardware.Millis`, not `DateTime`, for timing.
- **`Games/`**: each game extends `GameScreen`, which provides the header, restart, game-over overlay and best score, and implements `Reset/Step/Render/Down/Moved/Up/Swiped`. Games are registered in `Screens/GamesMenuScreen.cs`.
- **`Pets/`**: Virtual Pet (Tamagotchi).
  - `PetGame` is the static simulation and save/load. `PetArt`/`PetView` draw and animate the 10 species. `PetRoom` draws habitats. The `Pet*Screen` classes are the screens.
  - Progress is saved to microSD via `PetStorage`. A missing card becomes a status string, never an exception.
  - Pet time = real time × `PetGame.TimeScale`. `PetGame.Tick()` catches up from `Hardware.Millis`.
  - Test species art on desktop by compiling `Pets/*.cs` + `Core/Mathx.cs` against a `System.Drawing` shim of `Gfx`.
- **Main menu** has swipeable pages, handled inside `MainMenuScreen` via drag; `App.Swipe` is not used there. Page 1 is the original 4 tiles; page 2 is Virtual Pet. Add new menu pages by bumping `Pages`.
- `App.Replace(screen)` navigates without pushing the current screen onto history.
- **`Animations/`**: each animation extends `Anim` (`Init/Step/Render/Stop`) and is registered in `GalleryScreen.CreateAll()`. Per-pixel effects use `PixelCanvas`, a low-res bitmap stretched to full screen.
- Hardware pins (FEZ Portal / SCM20260N):
  - Backlight PA15, user LED PB0, buzzer PB1 (PWM Controller3).
  - Touch on I2C1 with IRQ PG9.
  - WiFi ATWINC1500 on SPI3: CS PA6, IRQ PF10, RST PC3, EN PA8.
  - microSD: `FEZPortal.StorageController.SdCard`, mounted with `GHIElectronics.TinyCLR.IO.FileSystem.Mount`.
- Settings live in `Config.cs`: WiFi SSID/password, UDP port, time zone, watchdog. Set `EnableWatchdog=false` when debugging with breakpoints.

## TinyCLR gotchas

- **No multi-dimensional arrays** (`int[,]`). They compile but fail at runtime. Use flat or jagged arrays.
- `Pen`, `SolidBrush` and `DrawString` throw `NotSupportedException` when the color's alpha is not 255. `Color.FromArgb(r,g,b)` components must stay in 0..255.
- `FillEllipse`/`DrawEllipse` take a bounding box (x, y, w, h), like desktop. `Graphics.FromImage(bmp)` shares the bitmap's surface, so disposing that Graphics does not free the bitmap.
- Generics (`List<T>`), lambdas and pattern matching work. Keep per-frame allocations low because the GC pauses the UI.
- The original NETMF code still on BMC.WeatherStation has none of these features: no generics, LINQ or reflection.
