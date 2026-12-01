# Validation

## 1.1.0

- Automated checks pass for startup settings, zero monitor volume, device reordering, missing or ambiguous device rejection, and preventing automatic audio start with missing devices.
- Existing audio, profile, tray and version checks pass with metadata 1.1.0.0.
- Automatic startup with the saved profile and devices was confirmed manually by the user. A full Windows reboot was not part of that check.
- New installations have no personal data and automatic startup remains opt-in.

## 1.0.0

Local verification of the initial public candidate:

- Native bridge and the selected Graphite / Mint Windows x64 design compile successfully.
- Automated checks pass for empty-chain PCM processing, gain smoothing, output protection, bypass, dry/wet alignment, zero-delay original monitoring, and independent monitor volume.
- Driver-owned audio header fields remain preserved.
- Empty public profiles serialize and validate correctly.
- The selected design starts with an empty chain and supports tray hide, restore, and explicit exit.
- Assembly metadata starts at 1.0.0.0; the title is Voice Studio.
- Separate compatibility probes passed for the locally supplied Basic Noise Gate 1.0.2, Elgato Noise Removal 1.1.2.119, TDR Nova, Elgato De-Esser 1.0.1.133, and Elgato Compressor 1.0.1.142: load, state round trip, finite float processing, and restart. Those plugins are not distributed here.

Preview images use example devices and effects, without opening the microphone. Automated tests and plugin probes do not certify sound quality, every plugin parameter, all hardware, or end-to-end latency. The user confirmed successful Discord routing with the earlier private v2.2 build. End-to-end listening with this exact public executable has not yet been confirmed. GitHub Actions successfully fetched the pinned SDK, built the native bridge and app, ran the tests, and packaged the runtime on 2026-11-04 (run 41924606825).
