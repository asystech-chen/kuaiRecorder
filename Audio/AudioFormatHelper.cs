using System;
using NAudio.Wave;

namespace AsysMic
{
    /// <summary>
    /// NAudio 2.x 的 ToSampleProvider() 不认 WAVE_FORMAT_EXTENSIBLE（0xFFFE）。
    /// WASAPI 的设备混音格式常常是 Extensible，这里先规范化成标准 WaveFormat。
    /// </summary>
    internal static class AudioFormatHelper
    {
        private static readonly Guid SubtypePcm =
            new Guid("00000001-0000-0010-8000-00aa00389b71");

        private static readonly Guid SubtypeIeeeFloat =
            new Guid("00000003-0000-0010-8000-00aa00389b71");

        public static WaveFormat Normalize(WaveFormat format)
        {
            WaveFormatExtensible extensible = format as WaveFormatExtensible;
            if (extensible == null)
            {
                return format;
            }

            try
            {
                return extensible.ToStandardWaveFormat();
            }
            catch (InvalidOperationException)
            {
                // 多声道等无法用标准 WaveFormat 表示时手工构造。
            }

            if (extensible.SubFormat == SubtypeIeeeFloat)
            {
                return WaveFormat.CreateIeeeFloatWaveFormat(
                    extensible.SampleRate, extensible.Channels);
            }
            if (extensible.SubFormat == SubtypePcm)
            {
                return new WaveFormat(
                    extensible.SampleRate, extensible.BitsPerSample, extensible.Channels);
            }

            throw new NotSupportedException(Loc.T("不支持的音频子格式：") + extensible.SubFormat);
        }
    }
}
