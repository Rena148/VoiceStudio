# Voice Studio User Guide

## 1. Signal Flow & Virtual Cable Routing

Voice Studio sits between your physical microphone and applications like Discord, OBS Studio, Zoom, or games:

```text
Microphone (e.g. FIFINE K688)
   └─► Voice Studio (48 kHz 32-bit float DSP chain + Output Trim)
          ├─► Send to apps (e.g. CABLE Input) ──► Discord / OBS reads CABLE Output
          └─► Listen on (e.g. Headphones) ─────► Private A/B comparison (Original vs. Processed)
```

- **Send to apps** always receives processed audio (unless **Mute** or **Bypass all** is turned on, or **Test 5s Loop** is actively playing back).
- **Listen on** only affects what you hear in your headphones. Setting Headphone Volume to `0%` mutes your private monitoring without altering what apps receive. At 0%, WASAPI waits to open headphones until you raise the volume. If they were absent during startup, stop audio, reconnect them, click **Refresh** and start audio again.

## 2. Adding & Managing Plugins

- **Scan or Browse:** Click **+ Add / Scan Plugins** to scan standard Windows `VST3` and `VST2` directories or browse manually for `.vst3` bundles / x64 `.dll` files.
- **Drag & Drop:** Drop `.vst3` bundles or `.dll` files directly onto the **Signal Chain** card to import and verify them in an isolated compatibility check (`--plugin-test`).
- **Inline Controls:** Each slot shows its order (`01`..`NN`), direct **ON / OFF** bypass pill, format (`VST3` / `VST2`), plugin-reported latency in milliseconds, editor sliders button, and ▲ / ▼ arrows (or drag vertically to reorder).
- **Remove from chain** keeps the plugin in `Data\Plugins\` so saved profiles can still load it. Keep the original format when moving profiles. A VST3 cannot substitute for a VST2 state.

## 3. Private Calibration with Test 5s Loop

1. Select your headphones under **Listen on** and raise **Headphone Volume** (for example `25%`–`50%`).
2. Start audio, then click **Test 5s Loop**.
3. Speak naturally for up to 5 seconds (or click **Rec...** again early to start looping immediately).
4. While the loop plays, open plugin editors (such as TDR Nova, Noise Gate, De-Esser, or Compressor) and switch between **A Original (Dry)** and **B Processed (Wet)** to compare changes hands-free.
5. Click **Stop 5s Loop** to return to your live microphone. During loop playback, **Send to apps** stays silent.

## 4. Profiles, Autosave & Hotkeys

- **Live profiles.** Open **Profiles** and choose a saved chain while audio runs. Save any edits you want to keep before switching. The new chain warms up and fades in over one block. Legacy Nova-only imports still require stopping audio.
- **Per-effect timing.** The DSP line under each effect shows its smoothed processing time and share of a 10 ms audio block. The separate value beside the format is the effect's reported delay. Measurements pause in the tray.
- **Reconnection.** After device loss or a capture stall, Voice Studio retries the saved WASAPI endpoint ID or unique WinMM name at intervals of 1, 2, 4 and then 5 seconds. If Windows assigns a new ID, choose **Cancel retry**, refresh the devices, select the correct microphone and start audio again.

- **Profiles menu:** Click **Profiles** to switch saved chains in `Data\Profiles\`, load external `.json` profiles, save under a new name, or start an empty chain.
- **Autosave:** Changes to order, bypass, trim, or plugin editors autosave shortly after edits, when hiding to the tray, and on clean exit.
- **Global Hotkeys:** When enabled in **Settings**, press `Ctrl+Shift+M` to mute/unmute your microphone or `Ctrl+Shift+B` to toggle **Bypass all** from any app.
- **Windows Sign-In Startup:** Enable **Start with Windows**, **Start audio automatically**, and **Start minimized to tray** inside **Settings** or from the tray menu. Keep Voice Studio in a permanent folder so the Startup shortcut stays valid.
