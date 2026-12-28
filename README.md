# ZSnip

Records what your PC is playing. One button.

<img src="img/zsnip.png" width="420" alt="ZSnip while recording: folder, name, Output or Input switch, timer, waveform and Stop button">

Made for grabbing pieces of music for a film's temp track. Works for any sound.

## Use

1. Download the zip from [Releases](https://github.com/ZenFrogStudio/ZSnip/releases/latest).
2. Drag `ZSnip.exe` out of the zip and run it. There is nothing to install.
3. Choose a folder.
4. Press Record. Press Stop.

The app is not signed, so Windows may warn you the first time. Click **More info**, then **Run anyway**.

## Controls

| Control | Function |
| :--- | :--- |
| **Save to** | The folder for new recordings. Change it at any time, even while recording. |
| **Name** | Becomes part of the file name. Type it before or during a recording. If you left it empty, type it afterward and press Enter. |
| **Output** | Records what you hear. |
| **Input** | Records your microphone or line in. |
| **Ctrl+Alt+R** | Starts and stops from any window. If another app uses it, the shortcut is Ctrl+Shift+F9. The window shows which. |

Output and Input use the device Windows has set as the default.

## Files

`2026-12-27_river-chase_clip_v01.wav`

Date, name, take. Each new take gets the next number, so nothing is overwritten.

Recordings are 32-bit float WAV at the rate Windows is using, usually 48 kHz stereo. The sound is saved as Windows mixes it, with no conversion. Surround outputs are folded to stereo.

## Limits

- Output records every sound on the PC, including notifications.
- A recording can't be better than its source. Streamed music is already compressed.
- Bluetooth headsets drop to phone quality while their microphone is in use. ZSnip warns you when this happens.
- A file stops at 4 GB, about 2.9 hours of 48 kHz stereo. It is saved, and you can start another.
- Made for Windows 11. Not tested on Windows 10.

## Privacy

ZSnip never goes online. It saves only your recordings and one small settings file, `%APPDATA%\ZSnip\settings.txt`.

ZSnip was called TempTrack up to version 1.2.0. Your settings carry over.

## Rights

Recording music does not give you the right to use it. Clear or replace it before you release your work.

## Build

Run `build.cmd`. It uses the compiler that comes with Windows.

The code is one file, `ZSnip.cs`. `tests\test.cmd` checks the window at every display size.

## License

[MIT](LICENSE)
