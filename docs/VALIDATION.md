# Validation

## 1.3.0

- Automated tests cover strict endpoint matching, ambiguous names, profile warmup, trim smoothing, bypass, mute and invalid profile handling.
- A muted WASAPI integration run with five VST3 effects completed four live profile switches, including trim and individual bypass changes. Capture continued on the same engine with zero reported drops. Simulating a device-loss signal and withholding the saved ID kept the engine offline until the correct ID returned. A physical USB unplug was not tested.

## 1.2.1

- The Windows test suite covers mute on the first sample, pausing and resuming the headphone mix across a delay-buffer wrap, lazy voice-loop allocation, automatic loop playback, missing muted headphones, profile recovery, and the idle UI timer.
- In a local comparison against 1.2.0, a four-second synthetic tone at 48 kHz produced identical stereo float output (384,000 samples) through five effects in sequence.
- With monitoring at 0%, the measured median for the voice-loop, DSP and monitor functions without effects fell from 5.53 to 1.26 microseconds per 480-frame block. With all five effects it remained about 0.44 ms. These are local in-memory timings over seven runs, excluding device I/O and UI work.
- A separate muted WASAPI run with a USB microphone, virtual cable and headphones processed 190,560 frames with zero reported drops. The headphone stream stayed unopened at launch and resumed twice after raising the monitor level. This check did not include a Discord or OBS call.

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
