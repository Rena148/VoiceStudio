# Validation

## 1.2.0

- Automated checks pass for WASAPI device enumeration, endpoint ID matching, 31-character WinMM prefix migration, ambiguous device rejection, and automatic-start crash-loop recovery (`PendingAutoStart`).
- Automated audio checks pass for float/PCM DSP processing, smooth clickless mute, peak-hold latch and clip detection, `-1 dBFS` output ceiling, bypass behavior, dry/wet monitoring alignment, and 5-second voice check loop playback.
- Automated chain checks pass for lock-free order snapshot updates, portable plugin filename fallback resolution, and strict `Data\Plugins` folder cleanup boundaries.
- UI and tray checks pass across all three dark themes (`Graphite / Mint`, `Obsidian / Cyan`, `Carbon / Amber`) with assembly version `1.2.0.0`, clean empty initial chain, GDI+ brand icon rendering, DPI-safe Settings layout bounds, and rendered UI preview verification.
- Hardware & plugin integration check verified against locally supplied `Basic Noise Gate`, `Elgato Noise Removal`, `TDR Nova`, `Elgato De-Esser`, and `Elgato Compressor` over WASAPI with FIFINE K688, VB-Audio Virtual Cable, and A50 Game: 72,000 frames processed in 1.5s at 0.46 ms/block with 0/0 drops and MMCSS scheduling active.

## 1.1.0

- Automated checks pass for startup settings, zero monitor volume, device reordering, missing or ambiguous device rejection, and preventing automatic audio start with missing devices.
- Existing audio, profile, tray and version checks pass with metadata 1.1.0.0.
- Automatic startup with the saved profile and devices was confirmed manually by the user.

## 1.0.0

- Native bridge and Graphite / Mint Windows x64 design compiled and passed automated audio/profile/tray tests and Steinberg SDK CI build (GitHub Actions run 41924606825).
