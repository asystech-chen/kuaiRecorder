using System;
using System.IO;

namespace AsysMic
{
    /// <summary>查找可用的 ffmpeg.exe：设置路径、程序目录、本地组件目录、PATH。</summary>
    internal static class FfmpegLocator
    {
        public static string Find(string configuredPath)
        {
            if (!string.IsNullOrEmpty(configuredPath) && File.Exists(configuredPath))
            {
                return configuredPath;
            }

            string exeDir = null;
            try
            {
                exeDir = AppDomain.CurrentDomain.BaseDirectory;
            }
            catch
            {
            }

            if (!string.IsNullOrEmpty(exeDir))
            {
                string[] candidates =
                {
                    Path.Combine(exeDir, "ffmpeg.exe"),
                    Path.Combine(exeDir, "ffmpeg", "ffmpeg.exe"),
                    Path.Combine(exeDir, "ffmpeg", "bin", "ffmpeg.exe")
                };
                foreach (string c in candidates)
                {
                    if (File.Exists(c))
                    {
                        return c;
                    }
                }
            }

            try
            {
                string local = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "asysmic", "ffmpeg");
                string[] localCandidates =
                {
                    Path.Combine(local, "ffmpeg.exe"),
                    Path.Combine(local, "bin", "ffmpeg.exe")
                };
                foreach (string c in localCandidates)
                {
                    if (File.Exists(c))
                    {
                        return c;
                    }
                }
            }
            catch
            {
            }

            string path = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (string dir in path.Split(Path.PathSeparator))
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(dir))
                    {
                        continue;
                    }
                    string c = Path.Combine(dir.Trim(), "ffmpeg.exe");
                    if (File.Exists(c))
                    {
                        return c;
                    }
                }
                catch
                {
                    // 忽略非法 PATH 项。
                }
            }

            return null;
        }
    }
}
