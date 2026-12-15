using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace KuaiRecorder
{
    /// <summary>
    /// 与 NAudio.Wave.WasapiLoopbackCapture 相同，但允许指定 event sync 与较小的缓冲，
    /// 用于降低系统声音回环录制的起始延迟。
    /// </summary>
    internal sealed class LowLatencyLoopbackCapture : WasapiCapture
    {
        public LowLatencyLoopbackCapture(MMDevice captureDevice, bool useEventSync, int audioBufferMillisecondsLength)
            : base(captureDevice, useEventSync, audioBufferMillisecondsLength)
        {
        }

        protected override AudioClientStreamFlags GetAudioClientStreamFlags()
        {
            return AudioClientStreamFlags.Loopback;
        }
    }
}
