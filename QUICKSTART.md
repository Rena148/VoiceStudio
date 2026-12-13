# Voice Studio

Windows x64 portable microphone effect host. Extract the entire archive to a writable folder and open `VoiceStudio.exe`. Keep `VstBridge.dll` beside it. Requires .NET Framework 4.8 or later.

1. Add your own compatible x64 VST2/VST3 effects with **+ Add / Scan Plugins** (scans standard Windows VST folders or lets you browse) or by dragging `.vst3` / `.dll` files onto the chain. A fresh installation has no effects or private profiles.
2. Select your microphone. For a private test use **Preview only**, choose headphones under **Listen on**, then click **Start audio**.
3. For Discord/OBS install an independent virtual audio cable separately. Select its playback endpoint, such as **CABLE Input**, under **Send to apps**, and its recording endpoint, **CABLE Output**, as the microphone in your destination app. Headphones remain the destination app's playback device.
4. Use **A Original / B Processed** for headphone-only comparison, or **Test 5s Loop** to record up to 5 seconds and tune your effects hands-free (Discord/OBS receive silence during playback). At 0% volume, WASAPI starts without opening your headphones. Raise the volume to resume listening. If the headphones were disconnected at startup, stop audio, reconnect them, click **Refresh** and start audio again. **Mute** and **Bypass all** change what your apps receive.
5. Save profiles via **Save** or **Profiles**. The **X** hides to the tray while audio continues and autosaves your session. Double-click the tray icon to reopen; right-click **Exit (stop audio)** to save and exit.

Profiles and imported plugins are kept in the local `Data` folder (`Data\Profiles` and `Data\Plugins`). Keep that folder private and back it up before upgrading. **Remove from chain** leaves imported files available for other profiles. After a failed session restore, replacing the session saves a recovery copy in `Data`.

The engine runs at 48 kHz using 10 ms blocks and 32-bit float processing inside the plugin chain, defaulting to **WASAPI Low-Latency** with **WinMM Legacy** selectable in **Settings**. One mono/stereo main plugin bus is supported. Instruments, MIDI, external sidechains and surround effects are not supported.

The built-in output ceiling is `-1 dBFS` clipping protection, not a transparent mastering limiter. Adjust gain to avoid sustained clipping (`CLIP!`). Voice Studio makes no network requests and collects no telemetry. Windows startup is opt-in. Third-party plugins may have their own behavior.

## Live audio

- **Live profiles.** Open **Profiles** and choose a saved chain while audio runs. Save any edits you want to keep before switching. The new chain warms up and fades in over one block. Legacy Nova-only imports still require stopping audio.
- **Per-effect timing.** The DSP line under each effect shows its smoothed processing time and share of a 10 ms audio block. The separate value beside the format is the effect's reported delay. Measurements pause in the tray.
- **Reconnection.** After device loss or a capture stall, Voice Studio retries the saved WASAPI endpoint ID or unique WinMM name at intervals of 1, 2, 4 and then 5 seconds. If Windows assigns a new ID, choose **Cancel retry**, refresh the devices, select the correct microphone and start audio again.

## Settings, Hotkeys & Sign-In Startup

Click **Settings** in the header (or right-click the tray icon) to configure:

- **Start with Windows**: creates a user-level Startup shortcut (no admin required).
- **Start audio automatically**: waits up to 60 seconds for exact saved devices (migrates older truncated WinMM names automatically) and includes crash-loop protection if a plugin fails during boot.
- **Start minimized to tray**: launches quietly in the system tray.
- **Global hotkeys**: `Ctrl+Shift+M` toggles Mute, `Ctrl+Shift+B` toggles Bypass all.
- **Audio Backend & Dark Theme**: switch between `WASAPI Low-Latency` / `WinMM Legacy` and `Graphite / Mint`, `Obsidian / Cyan`, or `Carbon / Amber`.
