# Contributing

Keep the application native and lightweight. Avoid adding runtime dependencies without a concrete need. Keep UI work off the audio processing path and preserve plugin order, state restoration, and independent monitoring.

Build with the README instructions and run `scripts/test.ps1`. Changes to audio routing, native hosting, or device lifecycle also need manual hardware checks. Report the Windows version, device setup, plugin version, and minimal reproduction when filing an issue. Do not attach private profiles or proprietary plugin binaries.

Contributions to this repository are supplied under its MIT license. Do not add third-party effects or driver installers to the repository or release archives.
