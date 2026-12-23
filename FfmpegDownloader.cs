using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AsysMic
{
    internal sealed class FfmpegSource
    {
        public string Name;
        public string Url;
        public string Sha256;
        public string Sha256Url;
        public string ArchiveKind; // tarxz / zip
        public long ApproxSize;
    }

    internal sealed class DownloadProgressInfo
    {
        public string SourceName;
        public long Received;
        public long Total;
    }

    /// <summary>下载并安装 FFmpeg 到 %LOCALAPPDATA%\asysmic\ffmpeg。</summary>
    internal static class FfmpegDownloader
    {
        public static readonly FfmpegSource[] Sources =
        {
            new FfmpegSource
            {
                Name = Loc.T("npmmirror（国内）"),
                Url = "https://registry.npmmirror.com/-/binary/ffmpeg-builds/v8.1.4/ffmpeg-8.1.4-win32-x64-lgpl-shared.tar.xz",
                Sha256 = "bb9e3cd62dcc8abe5a8f455fc4880dd099f911554ebc6131888da34829ca9825",
                ArchiveKind = "tarxz",
                ApproxSize = 59185556
            },
            new FfmpegSource
            {
                Name = "GitHub（BtbN）",
                Url = "https://github.com/FFmpeg-Builds/FFmpeg-Builds/releases/download/latest/ffmpeg-n8.1-latest-win64-lgpl-shared-8.1.zip",
                Sha256Url = "https://github.com/FFmpeg-Builds/FFmpeg-Builds/releases/download/latest/checksums.sha256",
                ArchiveKind = "zip",
                ApproxSize = 81369498
            },
            new FfmpegSource
            {
                Name = "gyan.dev",
                Url = "https://www.gyan.dev/ffmpeg/builds/ffmpeg-release-essentials.zip",
                Sha256Url = "https://www.gyan.dev/ffmpeg/builds/ffmpeg-release-essentials.zip.sha256",
                ArchiveKind = "zip",
                ApproxSize = 119467219
            }
        };

        public static string InstallDirectory
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "asysmic", "ffmpeg");
            }
        }

        /// <summary>按顺序尝试每个源，全部失败时抛出 AggregateException。</summary>
        public static async Task<string> DownloadBestAsync(
            IProgress<DownloadProgressInfo> progress,
            CancellationToken cancellationToken)
        {
            Exception last = null;
            StringBuilder errors = new StringBuilder();
            string tempRoot = Path.Combine(Path.GetTempPath(), "asysmic", "ffmpeg_dl_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempRoot);
            try
            {
                foreach (FfmpegSource source in Sources)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    string archive = Path.Combine(tempRoot, "ffmpeg-" + source.ArchiveKind + ".pkg");
                    string extractDir = Path.Combine(tempRoot, "extract_" + Guid.NewGuid().ToString("N"));
                    try
                    {
                        if (source.ArchiveKind == "tarxz" && FindTarExe() == null)
                        {
                            throw new NotSupportedException(Loc.T("系统没有 tar.exe，跳过 tar.xz 源"));
                        }

                        string expectedHash = source.Sha256;
                        if (string.IsNullOrEmpty(expectedHash) && !string.IsNullOrEmpty(source.Sha256Url))
                        {
                            expectedHash = await FetchExpectedHashWithTimeoutAsync(source, cancellationToken);
                        }
                        if (string.IsNullOrEmpty(expectedHash))
                        {
                            throw new InvalidOperationException(Loc.T("无法获取校验值"));
                        }

                        await DownloadFileAsync(source, archive, progress, cancellationToken);
                        string actual = ComputeSha256(archive);
                        if (!string.Equals(actual, expectedHash, StringComparison.OrdinalIgnoreCase))
                        {
                            throw new InvalidOperationException(
                                Loc.F(Loc.T("SHA-256 不匹配（期望 {0}，实际 {1}）"), expectedHash, actual));
                        }

                        Directory.CreateDirectory(extractDir);
                        Extract(source.ArchiveKind, archive, extractDir);
                        string installed = InstallFromExtracted(extractDir);
                        last = null;
                        return installed;
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        last = ex;
                        errors.AppendLine(source.Name + "：" + ex.Message);
                    }
                    finally
                    {
                        TryDeleteFile(archive);
                        TryDeleteDirectory(extractDir);
                    }
                }
            }
            finally
            {
                TryDeleteDirectory(tempRoot);
            }

            throw new InvalidOperationException(
                Loc.T("所有下载源都失败了：\r\n") + errors, last);
        }

        private static async Task<string> FetchExpectedHashWithTimeoutAsync(FfmpegSource source, CancellationToken ct)
        {
            using (CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                cts.CancelAfter(TimeSpan.FromSeconds(30));
                return await FetchExpectedHashAsync(source, cts.Token);
            }
        }

        private static async Task<string> FetchExpectedHashAsync(FfmpegSource source, CancellationToken ct)
        {
            using (HttpClient client = CreateClient())
            {
                string text = await client.GetStringAsync(source.Sha256Url).ConfigureAwait(false);
                string fileName = Path.GetFileName(new Uri(source.Url).AbsolutePath);
                text = text.Replace("\r\n", "\n");
                foreach (string line in text.Split('\n'))
                {
                    string[] parts = line.Trim().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 2)
                    {
                        string hash = parts[0];
                        string name = parts[1].TrimStart('*');
                        if (string.Equals(Path.GetFileName(name), fileName, StringComparison.OrdinalIgnoreCase))
                        {
                            return hash;
                        }
                    }
                    else if (parts.Length == 1 && parts[0].Length == 64)
                    {
                        // gyan.dev 只返回一行 hash。
                        return parts[0];
                    }
                }
                return null;
            }
        }

        private static HttpClient CreateClient()
        {
            HttpClient client = new HttpClient();
            client.Timeout = Timeout.InfiniteTimeSpan;
            client.DefaultRequestHeaders.UserAgent.ParseAdd("asysmic/0.1");
            return client;
        }

        private static async Task DownloadFileAsync(
            FfmpegSource source,
            string destPath,
            IProgress<DownloadProgressInfo> progress,
            CancellationToken ct)
        {
            using (CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(ct))
            using (HttpClient client = CreateClient())
            {
                timeout.CancelAfter(TimeSpan.FromMinutes(15));
                ct = timeout.Token;
                using (HttpResponseMessage response = await client.GetAsync(source.Url, HttpCompletionOption.ResponseHeadersRead, ct))
                {
                response.EnsureSuccessStatusCode();
                long total = response.Content.Headers.ContentLength ?? source.ApproxSize;
                    using (Stream input = await response.Content.ReadAsStreamAsync())
                    using (FileStream output = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None, 65536, true))
                    {
                        byte[] buffer = new byte[65536];
                        long received = 0;
                        int read;
                        while ((read = await input.ReadAsync(buffer, 0, buffer.Length, ct)) > 0)
                        {
                            await output.WriteAsync(buffer, 0, read, ct);
                            received += read;
                            if (progress != null)
                            {
                                progress.Report(new DownloadProgressInfo
                                {
                                    SourceName = source.Name,
                                    Received = received,
                                    Total = total
                                });
                            }
                        }
                    }
                }
            }
        }

        private static string ComputeSha256(string file)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream fs = File.OpenRead(file))
            {
                byte[] hash = sha.ComputeHash(fs);
                StringBuilder sb = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash)
                {
                    sb.Append(b.ToString("x2"));
                }
                return sb.ToString();
            }
        }

        private static void Extract(string kind, string archive, string extractDir)
        {
            if (kind == "zip")
            {
                ZipFile.ExtractToDirectory(archive, extractDir);
                return;
            }

            string tar = FindTarExe();
            if (tar == null)
            {
                throw new NotSupportedException(Loc.T("系统没有可用的 tar.exe，无法解压 tar.xz（需要 Windows 10 1803 及以上）"));
            }

            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = tar;
            psi.Arguments = "-xf " + Quote(archive) + " -C " + Quote(extractDir);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardError = true;
            psi.RedirectStandardOutput = true;
            using (System.Diagnostics.Process p = System.Diagnostics.Process.Start(psi))
            {
                string err = p.StandardError.ReadToEnd();
                p.WaitForExit(120000);
                if (p.ExitCode != 0)
                {
                    throw new InvalidOperationException(Loc.T("tar 解压失败：") + err.Trim());
                }
            }
        }

        private static string FindTarExe()
        {
            try
            {
                string sysTar = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "tar.exe");
                if (File.Exists(sysTar))
                {
                    return sysTar;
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
                    string candidate = Path.Combine(dir.Trim(), "tar.exe");
                    if (File.Exists(candidate))
                    {
                        return candidate;
                    }
                }
                catch
                {
                }
            }
            return null;
        }

        private static string InstallFromExtracted(string extractDir)
        {
            string[] ffmpegs = Directory.GetFiles(extractDir, "ffmpeg.exe", SearchOption.AllDirectories);
            if (ffmpegs.Length == 0)
            {
                throw new InvalidOperationException(Loc.T("压缩包里没找到 ffmpeg.exe"));
            }

            string binDir = Path.GetDirectoryName(ffmpegs[0]);
            string installDir = InstallDirectory;
            Directory.CreateDirectory(installDir);

            foreach (string file in Directory.GetFiles(binDir))
            {
                string name = Path.GetFileName(file);
                if (name.Equals("ffplay.exe", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                File.Copy(file, Path.Combine(installDir, name), true);
            }

            // 尽量带上 LICENSE 文件。
            try
            {
                string dir = Path.GetDirectoryName(binDir);
                string license = null;
                for (int i = 0; i < 3 && !string.IsNullOrEmpty(dir); i++)
                {
                    string candidate = Path.Combine(dir, "LICENSE.txt");
                    if (File.Exists(candidate))
                    {
                        license = candidate;
                        break;
                    }
                    dir = Path.GetDirectoryName(dir);
                }
                if (license != null)
                {
                    File.Copy(license, Path.Combine(installDir, "LICENSE.txt"), true);
                }
            }
            catch
            {
            }

            string result = Path.Combine(installDir, "ffmpeg.exe");
            if (!File.Exists(result))
            {
                throw new InvalidOperationException(Loc.T("安装 ffmpeg.exe 失败"));
            }
            return result;
        }

        private static string Quote(string arg)
        {
            return "\"" + arg.Replace("\"", "\\\"") + "\"";
        }

        private static void TryDeleteFile(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
            }
        }

        private static void TryDeleteDirectory(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && Directory.Exists(path))
                {
                    Directory.Delete(path, true);
                }
            }
            catch
            {
            }
        }
    }
}
