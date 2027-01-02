# ZSnip

Records what your PC is playing. One button.

<img src="img/zsnip.png" width="420" alt="ZSnip while recording: folder, name, quality and volume switches, Output or Input switch, timer, waveform and Stop button">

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
| **24-bit / 96 kHz** | On: saves 24-bit at 96 kHz. Off: saves 32-bit float at the rate Windows is using, usually 48 kHz. Set it before you record. |
| **Full volume** | On: turns a quiet recording up when you press Stop, until its loudest moment is just under the maximum. Off: saves it as quiet as it came in. |
| **Output** | Records what you hear. |
| **Input** | Records your microphone or line in. |
| **Ctrl+Alt+R** | Starts and stops from any window. If another app uses it, the shortcut is Ctrl+Shift+F9. The window shows which. |

Output and Input use the device Windows has set as the default.

## Files

`2026-12-27_river-chase_clip_v01.wav`

Date, name, take. Each new take gets the next number, so nothing is overwritten.

Recordings are WAV. With both switches off, the sound is saved as Windows mixes it, with no conversion. Surround outputs are folded to stereo.

## Volume

A recording is as quiet as the sliders it went through: the app's own, the app's slider in the Windows volume mixer and, on some devices, the main Windows volume. **Full volume** makes up for them, by up to 40 dB. It changes the whole clip by the same amount, so loud and quiet parts keep their balance, and it never clips. The clip shows how much it was changed.

It can't bring back sound from a slider that was muted or at zero. One loud sound, such as a notification, sets the level for the whole clip.

## 96 kHz

Windows mixes all sound at one rate. If that is 48 kHz, a 96 kHz file is a clean conversion and holds no extra detail, and ZSnip shows "from 48 kHz" while it records.

To record real 96 kHz, play something that is 96 kHz and set Windows to match: Settings > System > Sound > your output > Format > 24 bit, 96000 Hz, if your device offers it.

## Limits

- Output records every sound on the PC, including notifications.
- A recording can't be better than its source. Streamed music is already compressed.
- Bluetooth headsets drop to phone quality while their microphone is in use. ZSnip warns you when this happens.
- A recording stops at 4 GB, about 2.9 hours of 48 kHz stereo or 1.4 hours at 96 kHz. It is saved, and you can start another.
- Finishing a clip in 24-bit or at full volume needs room for a second copy until it is saved.
- Made for Windows 11. Not tested on Windows 10.

## Privacy

ZSnip never goes online. It saves only your recordings and one small settings file, `%APPDATA%\ZSnip\settings.txt`.

ZSnip was called TempTrack up to version 1.2.0. Your settings carry over.

## Rights

Recording music does not give you the right to use it. Clear or replace it before you release your work.

## Build

Run `build.cmd`. It uses the compiler that comes with Windows.

The code is one file, `ZSnip.cs`. `tests\test.cmd` checks the window at every display size and the files it saves.

## License

[MIT](LICENSE)
