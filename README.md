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
```

You can also adjust the default retry settings or video extensions:

```csharp
private static readonly string[] VideoExtensions = { ".mp4", ".mkv", ".avi", ".mov", ".wmv" };
private static readonly int MaxRetries = 20;   // Max retries if a file is still in use
private static readonly int RetryDelay = 5000; // Delay in milliseconds between retries
```

### FFmpeg Arguments
By default, the service runs:
```text
-i "<inputFile>" -c:v h264_nvenc -preset slow -b:v 2M -c:a copy "<outputFile>"
```
You can adjust `-b:v 2M` (video bitrate) or `-preset slow` directly inside the `CompressVideo` method.

## Installation & Usage

1. **Build the Project**  
   Compile the solution in **Release** mode in Visual Studio (or via `msbuild`).

2. **Install the Windows Service**  
   Open **Command Prompt** or **PowerShell as Administrator** and register the service using `sc.exe` (or `InstallUtil.exe` if you have a `ProjectInstaller`):
   ```cmd
   sc create VideoCompressorService binPath= "C:\Path\To\Video Compressor Service.exe"
   ```

3. **Start the Service with the Target Directory**  
   Pass the directory you want to monitor using the `videopath=` startup argument:
   ```cmd
   sc start VideoCompressorService videopath="C:\Path\To\WatchFolder"
   ```
   > **Note:** Make sure to specify a valid `videopath=` argument when starting the service, as the default `WatchDirectory` is empty.

4. **Stop the Service**
   ```cmd
   sc stop VideoCompressorService
   ```

5. **Uninstall the Service** (if needed)
   ```cmd
   sc delete VideoCompressorService
   ```

## Caveats & Important Notes

- **Original File Deletion:** Once compression finishes successfully, the original video file is **permanently deleted** (`File.Delete(filePath)`). Test on sample files first.
- **Process Termination:** After compressing a file, the service currently terminates **all** running `ffmpeg` processes on the machine (`Process.GetProcessesByName("ffmpeg")`). Avoid running other FFmpeg tasks concurrently on the same system.
- **Entry Point:** The class defines `public static void Master()` rather than `Main()`. Ensure your project's `Program.cs` calls `VideoCompressorService.Master()` (or `ServiceBase.Run(new VideoCompressorService())`) as its entry point.
- **Logging:** Output is currently written via `Console.WriteLine`, which is not visible when running as a background Windows Service unless redirected or replaced with a file/Event Log logger.
