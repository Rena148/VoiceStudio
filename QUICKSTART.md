# Voice Studio

Windows x64 portable microphone effect host. Extract the entire archive to a writable folder and open `VoiceStudio.exe`. Keep `VstBridge.dll` beside it. Requires .NET Framework 4.8 or later.

1. Add your own compatible x64 VST2/VST3 effects with **+ Add / Scan Plugins** (scans standard Windows VST folders or lets you browse) or by dragging `.vst3` / `.dll` files onto the chain. A fresh installation has no effects or private profiles.
2. Select your microphone. For a private test use **Preview only**, choose headphones under **Listen on**, then click **Start audio**.
3. For Discord/OBS install an independent virtual audio cable separately. Select its playback endpoint, such as **CABLE Input**, under **Send to apps**, and its recording endpoint, **CABLE Output**, as the microphone in your destination app. Headphones remain the destination app's playback device.
4. Use **A Original / B Processed** for headphone-only comparison, or **Test 5s Loop** to record up to 5 seconds and tune your effects hands-free (Discord/OBS receive silence during playback). Listening volume 0 mutes monitoring without changing app output. **Mute** and **Bypass all** change what your apps receive.
5. Save profiles via **Save** or **Profiles**. The **X** hides to the tray while audio continues and autosaves your session. Double-click the tray icon to reopen; right-click **Exit (stop audio)** to save and exit.

Profiles and imported plugins are kept in the local `Data` folder (`Data\Profiles` and `Data\Plugins`). Keep that folder when upgrading your own installation; do not upload it to a public repository.

The engine runs at 48 kHz using 10 ms blocks and 32-bit float processing inside the plugin chain, defaulting to **WASAPI Low-Latency** with **WinMM Legacy** selectable in **Settings**. One mono/stereo main plugin bus is supported. Instruments, MIDI, external sidechains and surround effects are not supported.

The built-in output ceiling is `-1 dBFS` clipping protection, not a transparent mastering limiter. Adjust gain to avoid sustained clipping (`CLIP!`). No network requests, telemetry or startup registration are performed by Voice Studio itself. Third-party plugins may have their own behavior.

## Settings, Hotkeys & Sign-In Startup

Click **Settings** in the header (or right-click the tray icon) to configure:

- **Start with Windows**: creates a user-level Startup shortcut (no admin required).
- **Start audio automatically**: waits up to 60 seconds for exact saved devices (migrates older truncated WinMM names automatically) and includes crash-loop protection if a plugin fails during boot.
- **Start minimized to tray**: launches quietly in the system tray.
- **Global hotkeys**: `Ctrl+Shift+M` toggles Mute, `Ctrl+Shift+B` toggles Bypass all.
- **Audio Backend & Dark Theme**: switch between `WASAPI Low-Latency` / `WinMM Legacy` and `Graphite / Mint`, `Obsidian / Cyan`, or `Carbon / Amber`.
