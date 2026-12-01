# Voice Studio

A lightweight, native Windows microphone effects host. Arrange your own VST plugins, send processed speech to a virtual cable, and compare original and processed audio in your headphones.

The current version is **1.1.0**. The window title stays **Voice Studio**. The interface uses Graphite / Mint.

## Features

- Ordered VST2/VST3 effect chain with native plugin editors and individual bypass.
- Profile save/load, plugin state restoration, and output trim.
- Original/processed headphone comparison independent of the output sent to apps.
- Native system tray: closing the window keeps audio running; Exit stops it.
- Remember devices and monitoring preferences, with optional Windows sign-in launch and automatic audio startup.
- Windows Forms UI and a small C++ VST3 bridge; no browser runtime or installer.

![Graphite / Mint interface preview](docs/graphite.png)

*Preview with example devices and effects. The public app starts with an empty chain.*

## Get started

Download the portable ZIP from [Releases](https://github.com/Rena148/VoiceStudio/releases).


Extract the portable package into a writable folder on Windows x64 with .NET Framework 4.8. Run `VoiceStudio.exe`. The first launch has an empty chain: import your own compatible x64 plugins.

For Discord or OBS, select your microphone in **Microphone**, **CABLE Input** in **Send to apps**, and **CABLE Output** as the input device in the receiving app. The virtual cable is installed separately. Press **Start audio** and leave audio running. See [QUICKSTART.md](QUICKSTART.md) for setup, monitoring, and troubleshooting.

Third-party effects, drivers, and personal presets are not bundled. Download plugins from their publishers. Portable personal data is stored in `Data` beside the executable; do not commit it.

## Build

Requirements: Windows x64, Windows PowerShell 5.1, Git, Visual Studio 2022 or newer with Desktop development with C++, and the Windows .NET Framework compiler.

```powershell
./scripts/fetch-sdk.ps1
./scripts/build.ps1 -Design Graphite -SdkRoot .vendor/vst3sdk
./scripts/test.ps1
./scripts/package.ps1 -Design Graphite
```

The SDK fetch script pins official Steinberg source revisions. Native compilation uses the static C++ runtime. Output is `dist/Graphite`; archives are written to `artifacts`. `-VcVars` can specify a custom `vcvars64.bat` path.

The public build uses Graphite / Mint: a charcoal interface with mint accents and the signal chain on the left. After the first native build, the cached bridge can be reused by omitting `-SdkRoot`.

## Scope and validation

The engine uses Windows multimedia audio at 48 kHz, 480-sample blocks, PCM16 capture and float plugin processing. Device buffering and plugins add latency. This is a voice-oriented mono/stereo host, not a full DAW. Plugins run in the application process and may affect its stability. See [validation](docs/VALIDATION.md) for what has been tested and the remaining limits.

## License

Our code is [MIT licensed](LICENSE). Steinberg SDK components retain their [MIT notice](licenses/Steinberg-MIT.txt). See [third-party notices](THIRD-PARTY-NOTICES.md). Plugin and driver licenses remain with their respective publishers.

