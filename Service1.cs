using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.ServiceProcess;
using System.IO;
using System.Threading;

namespace Video_Compressor_Service
{
    public partial class VideoCompressorService : ServiceBase
    {
        private static readonly string[] VideoExtensions = { ".mp4", ".mkv", ".avi", ".mov", ".wmv" };
        private static string FfmpegPath = @"C:\PATH\ffmpeg.exe"; // Replace with your FFmpeg executable path
         // Replace with your directory to watch
        private static readonly int MaxRetries = 20; // Max number of retries before giving up
        private static readonly int RetryDelay = 5000; // Delay in milliseconds between retries

        // HashSet to track files currently being processed
        private static HashSet<string> processingFiles = new HashSet<string>();
        private FileSystemWatcher watcher;

        public VideoCompressorService()
        {
            this.ServiceName = "VideoCompressorService";
        }

        // OnStart will be triggered when the service is started
        protected override void OnStart(string[] args)
        {
            string WatchDirectory = @"";

            foreach (string arg in args)
            {
                if (arg.StartsWith("videopath="))
                {
                    WatchDirectory = arg.Replace("videopath=", "");
                }
            }

            
            // This starts watching the directory for new video files
            Console.WriteLine($"Service started. Monitoring directory: {WatchDirectory}");
    
            // Initialize FileSystemWatcher
            watcher = new FileSystemWatcher
            {
                Path = WatchDirectory,
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.CreationTime | NotifyFilters.Size
            };

            watcher.Created += OnNewFileDetected; // Attach event handler for new file detection
            watcher.EnableRaisingEvents = true; // Enable event triggering

            // You can add additional startup logic here if needed
        }

        // OnStop will be triggered when the service is stopped
        protected override void OnStop()
        {
            // Cleanup when service is stopped
            Console.WriteLine("Service stopped.");
            watcher?.Dispose();
        }

        // This is called when a new file is created in the watched directory
        private static void OnNewFileDetected(object sender, FileSystemEventArgs e)
        {
            string filePath = e.FullPath;
            if (!File.Exists(filePath)) return;

            // Check if the file has a supported video extension
            string extension = Path.GetExtension(filePath).ToLower();
            if (Array.Exists(VideoExtensions, ext => ext == extension))
            {
                // Skip files that are already being processed
                if (processingFiles.Contains(filePath)) { processingFiles.Remove(filePath); return; };

                // Add the file to the HashSet to mark it as being processed
                try
                {
                    // Wait for the file to be available (not in use)
                    WaitForFileAvailability(filePath);

                    // Compress the video
                    string compressedFilePath = Path.Combine(
                        Path.GetDirectoryName(filePath),
                        Path.GetFileNameWithoutExtension(filePath) + "c" + extension
                    );

                    Console.WriteLine($"Processing new video: {Path.GetFileName(filePath)}");

                    CompressVideo(filePath, compressedFilePath);

                    // Log completion details to the console
                    long originalSize = new FileInfo(filePath).Length;
                    long compressedSize = new FileInfo(compressedFilePath).Length;

                    Console.WriteLine($"Compressed video: {Path.GetFileName(compressedFilePath)}");
                    Console.WriteLine($"Original size: {originalSize / 1024 / 1024} MB");
                    Console.WriteLine($"Final size: {compressedSize / 1024 / 1024} MB");

                    // Remove the file from the HashSet after processing is complete
                    processingFiles.Add(compressedFilePath);
                    foreach (var process in Process.GetProcessesByName("ffmpeg"))
                    {
                        process.Kill();
                    }

                    File.Delete(filePath);

                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error processing video {filePath}: {ex.Message}");
                    // Remove from HashSet to allow retrying if error occurs
                    processingFiles.Remove(filePath);
                }
            }
        }

        // Wait for the file to become available for processing (not in use)
        private static void WaitForFileAvailability(string filePath)
        {
            int retryCount = 0;
            while (true)
            {
                try
                {
                    // Try to open the file in read-write mode to check if it's available
                    using (var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                    {
                        // File is available, break out of the loop
                        break;
                    }
                }
                catch (IOException)
                {
                    // File is being used, wait and try again
                    retryCount++;
                    if (retryCount > MaxRetries)
                    {
                        throw new Exception("Max retries reached. The file is still in use.");
                    }
                    Console.WriteLine("File is in use, waiting for it to become available...");
                    Thread.Sleep(RetryDelay); // Wait before retrying
                }
            }
        }

        // Compress the video using FFmpeg
        private static void CompressVideo(string inputFile, string outputFile)
        {
            // Adjust FFmpeg arguments for GPU acceleration (e.g., NVENC)
            string ffmpegArgs = $"-i \"{inputFile}\" -c:v h264_nvenc -preset slow -b:v 2M -c:a copy \"{outputFile}\"";

            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = FfmpegPath,
                    Arguments = ffmpegArgs,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };

            process.OutputDataReceived += (sender, args) => Console.WriteLine(args.Data);
            process.ErrorDataReceived += (sender, args) => Console.WriteLine(args.Data);

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            process.WaitForExit();

            if (process.ExitCode != 0)
            {
                throw new Exception("FFmpeg compression failed. Check the error messages above.");
            }
        }

        // Main method to run the service
        public static void Master()
        {
            ServiceBase.Run(new VideoCompressorService());
        }
    }

}
