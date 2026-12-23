using System;
using AsysCommon.FFmpeg;
using System.Diagnostics;
using System.IO;
using NAudio.MediaFoundation;
using NAudio.Wave;

namespace AsysMic
{
    /// <summary>
    /// 把 WAV 转成 M4A (AAC) / MP3：优先 FFmpeg，其次 Windows 自带的 Media Foundation。
    /// </summary>
    internal static class FormatConverter
    {
        private static bool _started;

        public static void Convert(string wavPath, string outputPath, AppSettings settings)
        {
            if (settings.Format == AppSettings.FormatWav)
            {
                File.Copy(wavPath, outputPath, true);
                return;
            }
            int bitRate = settings.BitRateKbps * 1000;
            string ffmpeg = FfmpegLocator.Find(settings.FfmpegPath);

            if (ffmpeg != null)
            {
                try
                {
                    EncodeWithFfmpeg(ffmpeg, wavPath, outputPath, settings.Format, settings.BitRateKbps);
                    return;
                }
                catch (Exception ffmpegError)
                {
                    // FFmpeg 失败时退回 Media Foundation 再试；都不可用才把错误抛给调用方。
                    try
                    {
                        ConvertWithMediaFoundation(wavPath, outputPath, settings.Format, bitRate);
                        return;
                    }
                    catch
                    {
                        throw new InvalidOperationException(
                            Loc.T("FFmpeg 转码失败：") + ffmpegError.Message, ffmpegError);
                    }
                }
            }

            ConvertWithMediaFoundation(wavPath, outputPath, settings.Format, bitRate);
        }

        private static void ConvertWithMediaFoundation(string wavPath, string outputPath, string format, int bitRate)
        {
            EnsureMediaFoundation();
            try
            {
                Encode(wavPath, outputPath, format, bitRate);
            }
            catch
            {
                if (bitRate == 192000)
                {
                    throw;
                }
                // 有些采样率/声道组合不支持所选码率，退回 192 kbps 再试一次。
                Encode(wavPath, outputPath, format, 192000);
            }
        }

        private static void EncodeWithFfmpeg(string ffmpeg, string wavPath, string outputPath, string format, int kbps)
        {
            string args;
            if (format == AppSettings.FormatM4a)
            {
                args = "-y -hide_banner -loglevel error -i " + Quote(wavPath) +
                       " -vn -c:a aac -b:a " + kbps + "k -movflags +faststart -f mp4 " + Quote(outputPath);
            }
            else
            {
                args = "-y -hide_banner -loglevel error -i " + Quote(wavPath) +
                       " -vn -c:a libmp3lame -b:a " + kbps + "k -f mp3 " + Quote(outputPath);
            }

            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = ffmpeg;
            psi.Arguments = args;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardError = true;
            psi.RedirectStandardOutput = true;
            using (Process p = Process.Start(psi))
            {
                string err = p.StandardError.ReadToEnd();
                p.StandardOutput.ReadToEnd();
                if (!p.WaitForExit(120000))
                {
                    try
                    {
                        p.Kill();
                    }
                    catch
                    {
                    }
                    throw new InvalidOperationException(Loc.T("FFmpeg 转码超时"));
                }
                if (p.ExitCode != 0 || !File.Exists(outputPath))
                {
                    throw new InvalidOperationException(
                        Loc.F(Loc.T("FFmpeg 退出码 {0}：{1}"), p.ExitCode, err.Trim()));
                }
            }
        }

        private static string Quote(string arg)
        {
            return "\"" + arg.Replace("\"", "\\\"") + "\"";
        }

        private static void Encode(string wavPath, string outputPath, string format, int bitRate)
        {
            if (format == AppSettings.FormatM4a)
            {
                // Media Foundation 的 AAC 编码用 .mp4 容器最稳妥，编完再把扩展名换成 .m4a。
                string temp = outputPath + ".tmp.mp4";
                try
                {
                    using (WaveFileReader reader = new WaveFileReader(wavPath))
                    {
                        MediaFoundationEncoder.EncodeToAac(reader, temp, bitRate);
                    }
                    if (File.Exists(outputPath))
                    {
                        File.Delete(outputPath);
                    }
                    File.Move(temp, outputPath);
                }
                finally
                {
                    try
                    {
                        if (File.Exists(temp))
                        {
                            File.Delete(temp);
                        }
                    }
                    catch
                    {
                    }
                }
            }
            else
            {
                using (WaveFileReader reader = new WaveFileReader(wavPath))
                {
                    MediaFoundationEncoder.EncodeToMp3(reader, outputPath, bitRate);
                }
            }
        }

        private static void EnsureMediaFoundation()
        {
            if (!_started)
            {
                MediaFoundationApi.Startup();
                _started = true;
            }
        }
    }
}
