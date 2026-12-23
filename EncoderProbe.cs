using System;
using AsysCommon.FFmpeg;
using NAudio.MediaFoundation;

namespace AsysMic
{
    /// <summary>探测可用的音频编码后端。</summary>
    internal static class EncoderProbe
    {
        public static bool HasFfmpeg(string configuredPath)
        {
            return FfmpegLocator.Find(configuredPath) != null;
        }

        public static bool HasMediaFoundation()
        {
            try
            {
                MediaFoundationApi.Startup();
                MediaFoundationApi.Shutdown();
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
