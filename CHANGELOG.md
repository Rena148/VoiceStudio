# Changelog

## 1.3.0 — 2026-12-12

- Switch chain profiles while audio runs. The incoming chain fills its delay line before a one-block crossfade. A failed load keeps the previous chain.
- Recover from device loss or stalled capture using the saved endpoint identity. Use **Cancel retry** to end recovery.
- Show each active effect's average DSP time and percentage of the 10 ms block while the window is visible. Suspend measurements in the tray.

## 1.2.1 — 2026-12-12

- Skip silent headphone rendering after the fade. WASAPI opens headphones on demand at nonzero volume. Missing muted headphones no longer block a valid app output.
- Allocate the five-second recorder only on first use. Reduce audio buffer copies, idle meter updates, device enumeration and settings writes.
- Honor a saved microphone mute from the first sample and refresh the device list after switching audio backends.
- Keep imported plugins when removing a chain entry. Preserve an unreadable last session when exiting and keep a recovery copy when replacing it.

## 1.2.0 — 2026-12-04

- Redesigned lightweight native WinForms + GDI+ Studio Rack UI with dark native title bar (`dwmapi`), **Voice Pulse** vector brand icon across window/taskbar/tray/header, bordered cards, custom sliders, clickable per-plugin `ON/OFF` pills, quick editor/reorder buttons, and segmented A/B toggle.
- Added DPI-scaled Settings dialog with 3 live-switchable dark themes: Graphite / Mint (default), Obsidian / Cyan, and Carbon / Amber.
- Added native WASAPI shared-mode event-driven 32-bit float audio engine (`AUDCLNT_STREAMFLAGS_AUTOCONVERTPCM`) with full untruncated device names, endpoint ID matching, 31-char WinMM prefix migration, and selectable WinMM fallback.
- Added lock-free signal chain order snapshots for audio processing, smooth clickless microphone mute, true peak-hold + clip-detect VU meters, and a 5-second **Test 5s Loop** A/B calibration mode (apps stay silenced during playback).
- Added system VST2/VST3 folder scanner, drag-and-drop plugin import & chain reordering, automatic cleanup of removed `Data\Plugins` folders, portable profile filename fallback, debounced session autosave, tray Mute/Bypass controls, global hotkeys (`Ctrl+Shift+M`, `Ctrl+Shift+B`), and automatic-startup crash-loop protection.

## 1.1.0 — 2026-12-01

- Remember microphone, app output, monitoring device, monitor volume, A/B and bypass.
- Optional Windows sign-in shortcut, automatic audio and minimized tray startup.
- Retry saved devices for up to 60 seconds without selecting a different or ambiguous device.

## 1.0.0 — 2026-11-04

- Initial public source and portable Windows x64 package.
- Ordered VST2/VST3 chain, native editors, profiles and bypass.
- Independent original/processed headphone monitoring and virtual-cable output.
- Native tray support and single-instance window restoration.
- Graphite / Mint native interface.
- Clean first launch without bundled effects or personal profiles.
