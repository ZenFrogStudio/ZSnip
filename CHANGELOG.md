# Changelog

## 1.3.0 — 2027-01-01

- New switch, **24-bit / 96 kHz**. Off by default. While it records, ZSnip shows when the sound is being converted from another rate.
- New switch, **Full volume**. On by default. Quiet recordings are turned up when you press Stop, without clipping.
- The window and the saved clip now show the bit depth as well as the rate.
- You can start the next recording while the last one is still being saved.

## 1.2.1 — 2026-12-28

- Renamed TempTrack to ZSnip. Settings saved by TempTrack carry over, and recordings are named the same way as before.

## 1.2.0 — 2026-12-27

First public release.

- Records the output (what you hear) or the input (microphone or line in), using the Windows default device.
- Asks for a folder first, and lets you change it at any time.
- Saves 32-bit float WAV at the rate Windows is using, with no conversion.
- Skips the silence before the music starts.
- Starts and stops from any window with Ctrl+Alt+R.
- Stays sharp at every display size from 100% to 250%.
