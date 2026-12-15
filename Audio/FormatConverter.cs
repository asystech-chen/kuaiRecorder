using System;
using System.IO;
using NAudio.MediaFoundation;
using NAudio.Wave;

namespace KuaiRecorder
{
    /// <summary>
    /// 使用 Windows 自带的 Media Foundation 编码器把 WAV 转成 M4A (AAC) / MP3。
    /// 不需要 FFmpeg。
    /// </summary>
    internal static class FormatConverter
    {
        private static bool _started;

        public static void Convert(string wavPath, string outputPath, AppSettings settings)
        {
            EnsureMediaFoundation();
            int bitRate = settings.BitRateKbps * 1000;
            if (settings.Format == AppSettings.FormatWav)
            {
                File.Copy(wavPath, outputPath, true);
                return;
            }
            try
            {
                Encode(wavPath, outputPath, settings.Format, bitRate);
            }
            catch
            {
                if (bitRate == 192000)
                {
                    throw;
                }
                // 有些采样率/声道组合不支持所选码率，退回 192 kbps 再试一次。
                Encode(wavPath, outputPath, settings.Format, 192000);
            }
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
