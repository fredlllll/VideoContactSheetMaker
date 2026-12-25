using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;

namespace VideoContactSheetMaker.FFmpegWrapper
{
    sealed class FFmpegWrapper
    {
        private Process FFMpegProcess;
        private readonly TimeSpan ExecutionTimeout = new TimeSpan(0, 0, 15);
        private string InputFile;
        public byte[] GetVideoThumbnail(string inputFile, float frameTime, int width = -1, int height = -1)
        {
            InputFile = inputFile;
            var attemptTime = frameTime;
            byte[] data = null;
            for (var attempt = 0; attempt < 5; attempt++) {
                var settings = new FFmpegSettings
                {
                    Seek = attemptTime,
                    OutputFormat = "mjpeg",
                    VideoFrameSize = $"-vf scale={width}:{height}:force_original_aspect_ratio=decrease",
                };
                data = RunFFmpeg(inputFile, settings);
                if (data.Length > 0)
                    return data;
                if (attemptTime <= 0f)
                    break;
                // Some containers report a duration longer than their video stream (e.g. audio tail).
                // Fall back to earlier timestamps, then to the first frame.
                attemptTime = attemptTime > 0.1f ? attemptTime * 0.5f : 0f;
            }
            throw new InvalidOperationException($"FFMpeg produced no image for '{inputFile}' at {frameTime.ToString("0.###", CultureInfo.InvariantCulture)}s.");
        }

        void WaitFFMpegProcessForExit()
        {
            if (FFMpegProcess.HasExited)
            {
                return;
            }
            var milliseconds = (int)ExecutionTimeout.TotalMilliseconds;
            if (FFMpegProcess.WaitForExit(milliseconds)) return;
            EnsureFFMpegProcessStopped();
            throw new FFMpegException(-2,
                string.Format(Properties.Resources.FFMpegTimeoutFile, InputFile));
        }
        void EnsureFFMpegProcessStopped()
        {
            if (FFMpegProcess == null || FFMpegProcess.HasExited) return;
            try
            {
                FFMpegProcess.Kill();
                FFMpegProcess = null;
            }
            catch (Exception)
            {
            }
        }

        internal byte[] RunFFmpeg(string input, FFmpegSettings settings)
        {
            byte[] data;
            try
            {
                var arguments = $" -hide_banner -loglevel panic -y -ss {settings.Seek.ToString(CultureInfo.InvariantCulture)} -i \"{input}\" -t 1 -f {settings.OutputFormat} -vframes 1 {settings.VideoFrameSize} \"-\"";
                var processStartInfo =
                    new ProcessStartInfo(Utils.FfmpegPath, arguments)
                    {
                        WindowStyle = ProcessWindowStyle.Hidden,
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        WorkingDirectory = Path.GetDirectoryName(Utils.FfmpegPath) ?? string.Empty,
                        RedirectStandardInput = true, //required to avoid ffmpeg printing to console
                        RedirectStandardOutput = true,
                    };

                if (FFMpegProcess != null)
                {
                    throw new InvalidOperationException();
                }
                FFMpegProcess = Process.Start(processStartInfo);
                if (FFMpegProcess == null)
                {
                    throw new FFMpegException(-1, "FFMpeg process was aborted");
                }
                var process = FFMpegProcess;

                var ms = new MemoryStream();
                var timedOut = 0;
                using (new Timer(_ => {
                    if (Interlocked.Exchange(ref timedOut, 1) == 0) {
                        try {
                            if (!process.HasExited)
                                process.Kill();
                        }
                        catch (Exception) {
                        }
                    }
                }, null, ExecutionTimeout, Timeout.InfiniteTimeSpan)) {
                    // Read synchronously until ffmpeg closes stdout. Waiting on an async copy with a short
                    // timeout raced under parallel load and could yield an empty or partial buffer.
                    process.StandardOutput.BaseStream.CopyTo(ms);
                    if (!process.WaitForExit((int)ExecutionTimeout.TotalMilliseconds)) {
                        try { if (!process.HasExited) process.Kill(); } catch (Exception) { }
                        throw new FFMpegException(-2,
                            string.Format(Properties.Resources.FFMpegTimeoutFile, InputFile));
                    }
                }
                if (timedOut != 0) {
                    throw new FFMpegException(-2,
                        string.Format(Properties.Resources.FFMpegTimeoutFile, InputFile));
                }
                data = ms.ToArray();

                FFMpegProcess?.Close();
                FFMpegProcess = null;

            }
            catch (Exception)
            {
                EnsureFFMpegProcessStopped();
                throw;
            }
            return data;
        }

    }
}
