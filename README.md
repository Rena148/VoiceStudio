<div align="center">
  <br>
  <p>
    <img src="docs/brand/voicestudio-icon.png" width="112" height="112" alt="Voice Studio icon">
  </p>
  <h1>Voice Studio</h1>
  <p>
    <b>English</b> · <a href="README.es.md">Español</a>
  </p>
  <p>
    <b>Shape your voice. Keep it lightweight.</b><br>
    A lightweight, native Windows x64 VST2/VST3 microphone effect host — route processed speech to Discord or OBS and compare Original vs. Processed audio in real time, without heavy mixers or browser runtimes.
  </p>
  <p>
    <a href="#releases--download"><img alt="Version 1.3.0" src="https://img.shields.io/badge/version-1.3.0-10b981?style=flat-square"></a>
    <img alt="Platform: Windows x64" src="https://img.shields.io/badge/Windows_x64-.NET_4.8-1e293b?style=flat-square">
    <a href="LICENSE"><img alt="License: MIT" src="https://img.shields.io/badge/license-MIT-3a3a3a?style=flat-square"></a>
    <img alt="No telemetry · Offline" src="https://img.shields.io/badge/offline-no_telemetry-16a34a?style=flat-square">
  </p>
  <p>
    <a href="https://github.com/Rena148/VoiceStudio/releases/download/v1.3.0/VoiceStudio-v1.3.0-win-x64.zip"><img alt="Download VoiceStudio-v1.3.0-win-x64.zip" src="https://img.shields.io/badge/Download-VoiceStudio_v1.3.0_(win--x64.zip)-10b981?style=for-the-badge" height="40"></a>
    <a href="https://github.com/Rena148/VoiceStudio/archive/refs/tags/v1.3.0.zip"><img alt="Download Source ZIP" src="https://img.shields.io/badge/Source_Archive-.zip-334155?style=for-the-badge" height="40"></a>
  </p>
  <p>
    <sub>Portable Windows x64 package (~286 KiB, zero installer) · <a href="#releases--download">All releases &amp; direct files</a></sub>
  </p>
  <p>
    <a href="#features">Features</a> ·
    <a href="#releases--download">Download</a> ·
    <a href="#quick-start">Quick start</a> ·
    <a href="#effects-ab--settings">Effects &amp; Settings</a> ·
    <a href="#behavior-and-limits">Behavior &amp; limits</a> ·
    <a href="#build--tests">Build &amp; tests</a> ·
    <a href="docs/GUIDE.md">User guide</a>
  </p>
</div>

<br>

<p align="center">
  <img src="docs/graphite.png" width="840" alt="Voice Studio 1.2.0 Studio Rack interface in Graphite / Mint showing signal chain, meters, and A/B monitoring">
  <br>
  <sub>Voice Studio 1.2.0 Studio Rack interface (Graphite / Mint) with peak-hold meters, ordered VST2/VST3 chain, Output Trim, and private A/B monitoring. Preview uses sample devices and effects.</sub>
</p>

<br>

<a id="features"></a>
<table>
  <tr>
    <td width="25%" valign="top">
      <h3>🎙️ WASAPI Low-Latency</h3>
      Event-driven shared-mode 32-bit float capture and rendering with automatic sample-rate conversion, full device names, endpoint ID matching, and WinMM legacy fallback.
    </td>
    <td width="25%" valign="top">
      <h3>🎛️ Ordered VST2 / VST3</h3>
      Run any compatible x64 VST2/VST3 chain top-to-bottom with lock-free order updates, inline ON/OFF pills, individual latency readouts, native plugin editors, and drag-and-drop.
    </td>
    <td width="25%" valign="top">
      <h3>🎧 A/B &amp; 5s Voice Loop</h3>
      Compare <b>Original</b> vs. <b>Processed</b> privately in your headphones, or record a 5-second clip and loop it live through your effects while Discord/OBS stay muted.
    </td>
    <td width="25%" valign="top">
      <h3>🪶 Lightweight &amp; Tray-Ready</h3>
      Pure WinForms + GDI+ and a tiny C++ VST3 bridge (~286 KiB ZIP). Features 3 dark themes, global hotkeys, crash-safe Windows sign-in launch, and silent tray operation.
    </td>
  </tr>
</table>

<br>

## Releases & Download

Voice Studio is portable and requires **no installer** (Windows x64 with .NET Framework 4.8 or later). Extract the archive into a writable folder and keep `VstBridge.dll` beside `VoiceStudio.exe`.

| Download option | What you get | Link |
|---|---|---|
| **Portable Windows x64 (Recommended)** | `VoiceStudio.exe`, `VstBridge.dll`, licenses, and quick start (~286 KiB) | [`VoiceStudio-v1.3.0-win-x64.zip`](https://github.com/Rena148/VoiceStudio/releases/download/v1.3.0/VoiceStudio-v1.3.0-win-x64.zip) |
| **All Releases** | Release notes, checksums, and prior builds | [GitHub Releases](https://github.com/Rena148/VoiceStudio/releases) |
| **Source Archive** | Full C# & C++ source code and test suite (MIT) | [`v1.3.0.zip`](https://github.com/Rena148/VoiceStudio/archive/refs/tags/v1.3.0.zip) |

> [!NOTE]
> Fresh installations start with an empty chain. Third-party VST plugins, virtual audio cables (such as VB-CABLE), and personal presets are not bundled and keep their own publisher licenses.

## Quick start

1. **Extract & launch:** Unzip [`VoiceStudio-v1.3.0-win-x64.zip`](https://github.com/Rena148/VoiceStudio/releases/download/v1.3.0/VoiceStudio-v1.3.0-win-x64.zip) into a permanent writable folder and open `VoiceStudio.exe`.
2. **Add effects:** Click **+ Add / Scan Plugins** to scan standard Windows VST2/VST3 folders (or drag and drop `.vst3` / `.dll` files straight onto the signal chain). Each plugin is verified in an isolated probe process before being added.
3. **Route audio:**
   - **Input Microphone:** select your physical mic (e.g. FIFINE K688).
   - **Send to apps:** select your virtual cable input (e.g. `CABLE Input`), or **Preview only** to test privately first.
   - **Listen on:** select your headphones for private A/B comparison, or **Off** if you do not want live sidetone.
4. **Connect Discord / OBS:** Select `CABLE Output` as your microphone input in Discord, OBS, or streaming software. Keep your headphones as the destination app's playback device.
5. **Save & minimize:** Press **Start audio**, save your chain under **Profiles**, and close with **X** to keep audio running silently in the system tray. Right-click the tray icon → **Exit (stop audio)** to stop and exit cleanly.

## Effects, A/B & Settings

<p align="center">
  <img src="docs/settings.png" width="460" alt="Voice Studio Startup and Engine Settings dialog showing Windows startup, WASAPI backend, global hotkeys, and 3 dark themes">
  <br>
  <sub>Startup &amp; Engine Settings: sign-in launch, auto-start with 60s device retry, global hotkeys, audio backend, and live dark theme switcher.</sub>
</p>

- **Live profiles.** Open **Profiles** and choose a saved chain while audio runs. Save any edits you want to keep before switching. The new chain warms up and fades in over one block. Legacy Nova-only imports still require stopping audio.
- **Per-effect timing.** The DSP line under each effect shows its smoothed processing time and share of a 10 ms audio block. The separate value beside the format is the effect's reported delay. Measurements pause in the tray.
- **Reconnection.** After device loss or a capture stall, Voice Studio retries the saved WASAPI endpoint ID or unique WinMM name at intervals of 1, 2, 4 and then 5 seconds. If Windows assigns a new ID, choose **Cancel retry**, refresh the devices, select the correct microphone and start audio again.
- **Inline chain control:** Toggle any effect **ON / OFF** directly in its card, click the sliders icon to open its native plugin editor, drag cards (or click ▲ / ▼) to reorder processing, and adjust **Output Trim** (`-24.0` to `+24.0 dB`).
- **Test 5s Loop:** Click **Test 5s Loop** to record up to 5 seconds of raw speech and loop it continuously through your live plugins while tweaking EQ or compression — **Send to apps** automatically receives silence during loop playback so calls never hear your calibration.
- **Tray & global hotkeys:** Use `Ctrl+Shift+M` to toggle **Mute** (smooth clickless fade) and `Ctrl+Shift+B` to toggle **Bypass all**, or control both directly from the tray menu.
- **Portable profiles:** Save chains to `Data\Profiles\`. When importing profiles across installations, Voice Studio automatically resolves matching plugin filenames inside `Data\Plugins\` when unambiguous.

## Updating

Back up your local `Data\` folder (`Last session.json`, `Startup.json`, `Profiles\`, and `Plugins\`). Exit Voice Studio from the system tray (**Exit (stop audio)**), replace `VoiceStudio.exe` and `VstBridge.dll` from the new release ZIP, and reopen `VoiceStudio.exe`. Older `Startup.json` truncated WinMM device names migrate automatically to full WASAPI endpoints on first run.

## Behavior and limits

<details>
<summary>Expand technical details on audio engine, plugin isolation, and storage</summary>

- Audio processes at **48 kHz** in **480-sample (10 ms)** blocks using **32-bit float** inside the plugin chain (`-1 dBFS` output ceiling protection).
- Default backend is **WASAPI shared-mode event-driven** (`AUDCLNT_STREAMFLAGS_AUTOCONVERTPCM | EVENTCALLBACK`), allowing devices configured at different Windows sample rates (e.g., 44.1 kHz) to work seamlessly; **WinMM Legacy** remains selectable in **Settings**.
- Supports one mono/stereo main audio bus (`IComponent` + `IAudioProcessor` for VST3, replacing x64 `VSTPluginMain` with chunk state for VST2). MIDI instruments, external sidechains, and surround buses are unsupported.
- Plugins are verified once via `--plugin-test` in an isolated subprocess during import; during live audio processing, plugins execute in-process.
- **Boot-loop guard:** Automatic startup sets a transient `PendingAutoStart` flag cleared after 2.5 seconds of healthy live audio; if a third-party plugin crashes during boot, the next launch pauses auto-start and restores the window with a notice.
- All personal data (`Data\`) stays portable beside the executable; Voice Studio performs zero network requests or telemetry.

</details>

## Build & Tests

Requirements: **Windows x64**, **Windows PowerShell 5.1**, **Git**, **Visual Studio 2022 or newer** (Desktop development with C++), and the Windows **.NET Framework 4.8** compiler (`csc.exe`).

```powershell
./scripts/fetch-sdk.ps1
./scripts/build.ps1 -Design Graphite -SdkRoot .vendor/vst3sdk
./scripts/test.ps1
./scripts/package.ps1 -Design Graphite
```

The SDK script pins official Steinberg VST3 commits. Native compilation uses the static C++ runtime (`/MT`), outputting to `dist/Graphite` and `artifacts/VoiceStudio-v1.3.0-win-x64.zip`. After the first native build, you can omit `-SdkRoot` to reuse the cached `VstBridge.dll`.

> [!IMPORTANT]
> Automated tests validate DSP math, peak latching, voice loop playback, WASAPI enumeration, profile portability, tray lifecycle, and UI bounds, but do not certify every third-party plugin or hardware combination. Test live audio routing with your microphone and headphones after importing plugins.

## Documentation & License

- [User guide (English)](docs/GUIDE.md) · [Guía de usuario (Español)](docs/GUIDE.es.md)
- [Quick start](QUICKSTART.md) · [Changelog](CHANGELOG.md) · [Validation report](docs/VALIDATION.md)
- **License:** [MIT](LICENSE) — Steinberg SDK components retain their [MIT notice](licenses/Steinberg-MIT.txt); see [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md). Third-party VST plugins and virtual cable drivers remain under their respective publisher licenses.
