# Voice Studio

Windows x64 portable microphone effect host. Extract the entire archive to a writable folder and open VoiceStudio.exe. Keep VstBridge.dll beside it. Requires .NET Framework 4.8 or later.

1. Add your own compatible x64 VST2/VST3 effects with **Add plugin**. A fresh installation has no effects or private profiles.
2. Select your microphone. For a private test use **Preview only**, choose headphones under **Listen on**, then **Start audio**.
3. For Discord/OBS install an independent virtual audio cable separately. Select its playback endpoint, such as **CABLE Input**, under **Send to apps**, and its recording endpoint, **CABLE Output**, as the microphone in your destination app. Headphones remain the destination app's playback device.
4. Use **Original / Processed** for headphone-only comparison. Listening volume 0 mutes monitoring without changing app output. **Bypass plugin / Bypass all effects** changes what your apps receive.
5. Save profiles. The X hides to the tray while audio continues. Double-click the tray icon to reopen; right-click **Exit (stop audio)** to save and exit. **Stop audio** stops feeding your apps.

Profiles and imported plugins are kept in the local Data folder. Keep that folder when upgrading your own installation; do not upload it to a public repository. Save your old profile before switching versions. Profiles referencing old plugin paths require those files to be available; import the same effects before migrating settings.

The engine uses 48 kHz mono microphone input, stereo duplicated output, a 10 ms processing block and 32-bit float processing inside the plugin chain. Audio I/O is currently 16-bit WinMM. One mono/stereo main plugin bus is supported. Plugin latency is not total device latency. Instruments, MIDI, external sidechains and surround effects are not supported. A plugin's compatibility probe does not guarantee long-term stability: live plugins run inside the app process.

The built-in output ceiling is -1 dBFS clipping protection, not a transparent mastering limiter. Adjust gain to avoid sustained clipping. No network requests, telemetry or startup registration are performed by Voice Studio itself. Third-party plugins may have their own behavior.

## Restore your setup at sign-in (v1.1.0)

Choose your Microphone, Send to apps and Listen on once, then set the headphone Volume (0 is supported). Start audio once to save the route. Voice Studio also saves these preferences when you hide or exit it.

Right-click the Voice Studio tray icon and enable **Start with Windows**, **Start audio automatically**, and **Start minimized to tray**. The Windows option applies to your user account at sign-in and does not require an administrator or a background service. Keep the app in a permanent writable folder. To disable automatic launch, uncheck Start with Windows in that same copy.

Your plugin chain is restored from Data/Last session.json; routing, monitor volume, A/B selection, bypass and startup preferences are stored separately in Data/Startup.json. Keep the Data folder when updating the executable. Exit Voice Studio normally after changing plugins so their settings are saved.

Automatic audio start waits up to 60 seconds for the exact saved device names. Missing or ambiguous names are never replaced with a different device. If it cannot start, the window opens with an explanation. If Windows renames a device, select it again and start audio to save the new name. The same output cannot be used for both Send to apps and Listen on.
