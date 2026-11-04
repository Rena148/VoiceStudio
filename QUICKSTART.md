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
