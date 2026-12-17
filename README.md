# Video Compressor Service

A lightweight C# Windows Service that automatically monitors a target directory (including subdirectories) for newly added video files, compresses them using **FFmpeg** with NVIDIA hardware acceleration (`h264_nvenc`), and deletes the original uncompressed file upon completion.

## Features

- **Real-time Monitoring:** Uses `FileSystemWatcher` to detect newly created files in a directory and all its subdirectories.
- **Supported Formats:** `.mp4`, `.mkv`, `.avi`, `.mov`, `.wmv`.
- **Smart File Locking Detection:** Waits for files to finish copying/writing before starting compression (up to 20 retries with a 5-second delay between attempts).
- **Hardware-Accelerated Compression:** Compresses videos using FFmpeg's `h264_nvenc` encoder (`-preset slow -b:v 2M`) while copying the original audio stream (`-c:a copy`).
- **Auto-Cleanup:** Appends `c` to the compressed filename (e.g., `video.mp4` → `videoc.mp4`) and deletes the original file after a successful compression.
- **Loop Prevention:** Tracks compressed outputs in memory to prevent re-compressing them when `FileSystemWatcher` detects the newly created output file.

## Prerequisites

- **Windows** (uses `System.ServiceProcess` / Windows Services).
- **.NET Framework** (with Visual Studio or MSBuild to compile the service).
- **FFmpeg** installed on the machine.
- **NVIDIA GPU** with NVENC support (for `h264_nvenc`). *(If you do not have an NVIDIA GPU, replace `h264_nvenc` with `libx264` in the code.)*

## Configuration

Before building, update the path to your FFmpeg executable in `VideoCompressorService.cs`:

```csharp
private static string FfmpegPath = @"C:\PATH\ffmpeg.exe"; // Replace with your FFmpeg executable path
