# FPV Compressor

FPV Compressor is a Windows app that compresses FPV video to H.265 (HEVC) with ffmpeg. The main use is analog DVR recordings from FPV goggles. Many goggle DVRs save MJPEG, and the analog picture is full of noise. Thus a few minutes of flight can take hundreds of megabytes. FPV Compressor makes these files 2 to 15 times smaller, so you can store them or send them in Telegram.

![FPV Compressor window](docs/screenshot.png)

## Goggles and DVRs

The app reads any video file that ffmpeg can read. Thus it works with DVR recordings from most FPV goggles, receivers and DVR modules. Some examples:

- Skyzone: SKY04X Pro, SKY04O Pro, SKY04X V2, SKY04O, SKY04L V2, SKY03X, SKY03O, SKY02X, SKY02O.
- Fat Shark: Dominator HDO2, HDO2.1, Scout.
- Eachine: EV800D, EV300O, EV200D.
- Other analog goggles: Aomway Commander, Orqa FPV.One, BetaFPV VR03, Emax Transporter.
- External DVR modules and analog receivers with a DVR.
- Digital systems: DJI Goggles, Walksnail Avatar, HDZero. Their files are already compressed, so the size gain is smaller. Use trim to cut clips from them.

The presets come from tests on one analog DVR recording: `.mov`, MJPEG, 720×576, 50 fps. The list above is not a list of tested devices. If a file from your goggles does not work, open an issue and attach a short sample.

Typical tasks:

- Compress FPV DVR footage to send it in Telegram, Discord or WhatsApp.
- Reduce the size of an FPV goggles recording before you upload it to YouTube or a cloud drive.
- Cut the crash, the best part of a freestyle run or a long-range flight from a long DVR file.
- Convert MJPEG `.mov` or `.avi` DVR files to H.265 `.mp4`.

## Features

- Presets for the CPU (x265) and for AMD GPUs (AMF). Each preset has a short description and the approximate output size.
- Manual settings: compression level, grain, denoise, encoding speed, audio bitrate.
- Trim: set a start time and an end time to cut a clip.
- A queue: add many files, and the app compresses them one by one.
- Drag and drop in both directions. Drop source files into the window. Drag the finished files from the results list into Telegram or Explorer.
- A results list with the size and the percent of the original. Right-click a result to open it, show it in Explorer, copy it to the clipboard or move it to the Recycle Bin.
- The app shows the full ffmpeg command, so you can copy it and run it yourself.
- The interface is in Ukrainian and English. You can switch the language without a restart.

The app keeps the audio track by default. Telegram shows a video without audio as a GIF.

## Requirements

- Windows 10 or 11, x64.
- ffmpeg (see below).
- .NET 10 Desktop Runtime. You do not need it if you use the self-contained build.
- For the GPU tab: an AMD GPU. The CPU tab works on any PC.

## Download

Download the latest version from the [Releases](../../releases/latest) page. Each release has two zip files:

- `FpvCompressor-<version>-win-x64.zip` is small and needs the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).
- `FpvCompressor-<version>-win-x64-selfcontained.zip` is about 50 MB and runs without .NET.

## ffmpeg

The app does not include ffmpeg. It needs `ffmpeg.exe` and `ffprobe.exe`. The app looks for them in this order:

1. The folder of `FpvCompressor.exe`.
2. The folders in `PATH`.

If the app cannot find them, it shows a message when you click "Compress".

To install ffmpeg:

1. Download a Windows build. Use one of these:
   - [gyan.dev](https://www.gyan.dev/ffmpeg/builds/): `ffmpeg-release-essentials.zip`.
   - [BtbN FFmpeg-Builds](https://github.com/BtbN/FFmpeg-Builds/releases): `ffmpeg-master-latest-win64-gpl.zip`.
2. Open the zip and find the `bin` folder.
3. Copy `ffmpeg.exe` and `ffprobe.exe` next to `FpvCompressor.exe`. Or add the `bin` folder to `PATH`.

You can also install ffmpeg with `winget install Gyan.FFmpeg`. This command adds ffmpeg to `PATH`.

Both builds support the AMD GPU encoder (`hevc_amf`).

## Usage

1. Drop video files into the window, or click "Add files". You can also drop files onto `FpvCompressor.exe`.
2. Select the CPU tab or the GPU tab.
3. Select a preset. Read its description below the list.
4. Click "Compress".

By default, the app writes each result next to its source file. The file name shows the settings, for example `VID00104_crf28_dn.mp4` or `VID00104_gpu_qp34_2-7s.mp4`. The app never overwrites a file. If the name exists, it adds `_1`, `_2` and so on.

The app saves your last settings in `settings.json` next to the exe.

## Presets

The sizes are from one analog DVR clip: 720×576, 50 fps, 28.7 s, 45.8 MB. Your sizes will be different. A noisy clip gives a larger file.

### CPU (libx265)

| Preset | Settings | Size |
|---|---|---|
| 1. Maximum quality | CRF 23, grain | ~55% |
| 2. Slightly stronger compression | CRF 26, grain | ~35% |
| 3. Noticeably stronger compression | CRF 28, grain | ~25% |
| 3b. No grain emulation | CRF 26 | ~25% |
| 4. Strong compression, grain kept | CRF 30, grain | ~17% |
| 5. Denoised, cleaner picture | CRF 28, `hqdn3d=3:3:6:6` | ~15% |
| 6. Minimum size, heavily blurred | CRF 32, `hqdn3d=4:4:8:8` | ~6% |

The CPU encoded the test clip in 10 to 20 s on a Ryzen 5 5600G.

### GPU (hevc_amf)

| Preset | Settings | Size | Time |
|---|---|---|---|
| 1. Nearly lossless | CQP 26/28 | ~88% | 2 s |
| 2. High quality | CQP 30/32 | ~53% | 2 s |
| 3. High quality, adaptive | QVBR 26 | ~43% | ~25 s |
| 4. Denoised + high quality | CQP 32/34, weak denoise | ~33% | 2 s |
| 5. Balanced (default) | CQP 34/36 | ~23% | 2 s |
| 6. Fixed bitrate 3 Mbit/s | VBR, pre-analysis | ~22% | ~20 s |
| 7. Strong denoise, small file | CQP 36/38, strong denoise | ~12% | 2 s |
| 8. Fixed bitrate 1.5 Mbit/s | VBR, pre-analysis | ~11% | ~20 s |
| 9. Minimum size | CQP 38/40 | ~8% | 2 s |

The GPU is about 10 times faster than the CPU. At the same file size, the CPU gives a slightly better picture. Presets 3, 6 and 8 use pre-analysis. Pre-analysis makes them slow, and on the test clip it did not improve quality.

## Build

```
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```

GitHub Actions builds both zip files on each push to `main`. To publish them on the Releases page, push a version tag:

```
git tag v1.0.0
git push origin v1.0.0
```
