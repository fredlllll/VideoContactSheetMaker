using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;

namespace VideoContactSheetMaker
{
    static class Utils
    {
        public const string FFprobeExecutableName = "ffprobe";
        public const string FFmpegExecutableName = "ffmpeg";
        public static string FfmpegPath { get; }
        public static string FfprobePath { get; }
        public static readonly string CurrentDirectory;
        private static readonly string[] suf = { " B", " KB", " MB", " GB", " TB", " PB", " EB" };

        public static bool FfFilesExist =>
            !string.IsNullOrEmpty(FfmpegPath) && File.Exists(FfmpegPath) &&
            !string.IsNullOrEmpty(FfprobePath) && File.Exists(FfprobePath);

        static Utils()
        {
            CurrentDirectory = Path.GetDirectoryName(typeof(FFmpegWrapper.FFmpegWrapper).Assembly.Location);
            FfmpegPath = FindExecutable(GetExecutableName(FFmpegExecutableName));
            FfprobePath = FindExecutable(GetExecutableName(FFprobeExecutableName));
        }

        private static string GetExecutableName(string name) =>
            RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? name + ".exe" : name;

        private static string FindExecutable(string executableName)
        {
            var localDirectories = new[] {
                CurrentDirectory,
                Path.Combine(CurrentDirectory, "bin")
            };
            foreach (var directory in localDirectories)
            {
                var candidate = Path.Combine(directory, executableName);
                if (File.Exists(candidate))
                    return candidate;
            }

            var pathsEnv = Environment.GetEnvironmentVariable("PATH")?.Split(Path.PathSeparator);
            if (pathsEnv == null)
                return null;

            foreach (var rawPath in pathsEnv)
            {
                var path = rawPath.Trim().Trim('"');
                if (string.IsNullOrEmpty(path) || !Directory.Exists(path))
                    continue;
                try
                {
                    var candidate = Path.Combine(path, executableName);
                    if (File.Exists(candidate))
                        return candidate;
                }
                catch (Exception e)
                {
                    Console.WriteLine(e);
                }
            }
            return null;
        }


        /// <summary>
        /// Trims milliseconds from a timespan making it better compare-able against another timespan
        /// </summary>
        /// <param name="ts"></param>
        /// <returns></returns>
        public static TimeSpan TrimMiliseconds(this TimeSpan ts) => new TimeSpan(ts.Days, ts.Hours, ts.Minutes, ts.Seconds);
        /// <summary>
        /// Formats byte length to a human readable format
        /// </summary>
        /// <param name="byteCount"></param>
        /// <returns></returns>
        public static string BytesToString(long byteCount)
        {
            if (byteCount == 0)
                return "0" + suf[0];
            var bytes = Math.Abs(byteCount);
            var place = Convert.ToInt32(Math.Floor(Math.Log(bytes, 1024)));
            var num = Math.Round(bytes / Math.Pow(1024, place), 1);
            return (Math.Sign(byteCount) * num).ToString(CultureInfo.InvariantCulture) + suf[place];
        }


        /// <summary>
        /// Get safe path on all systems ignoring slashes
        /// </summary>
        /// <param name="path1"></param>
        /// <param name="path2"></param>
        /// <returns></returns>
        public static string SafePathCombine(string path1, string path2)
        {
            if (!Path.IsPathRooted(path2))
                Path.Combine(path1, path2);

            path2 = path2.TrimStart(Path.DirectorySeparatorChar);
            path2 = path2.TrimStart(Path.AltDirectorySeparatorChar);

            return Path.Combine(path1, path2);
        }
    }
}
