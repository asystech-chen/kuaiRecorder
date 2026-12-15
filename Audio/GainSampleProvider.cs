using System;
using NAudio.Wave;

namespace KuaiRecorder
{
    /// <summary>麦克风录音增益（音量），可运行时实时调整。</summary>
    internal sealed class GainSampleProvider : ISampleProvider
    {
        private readonly ISampleProvider _source;
        private volatile float _gain = 1f;

        public GainSampleProvider(ISampleProvider source, float gain)
        {
            if (source == null)
            {
                throw new ArgumentNullException("source");
            }
            _source = source;
            _gain = gain < 0f ? 0f : gain;
        }

        public WaveFormat WaveFormat
        {
            get { return _source.WaveFormat; }
        }

        public float Gain
        {
            get { return _gain; }
            set { _gain = value < 0f ? 0f : value; }
        }

        public int Read(float[] buffer, int offset, int count)
        {
            int read = _source.Read(buffer, offset, count);
            float gain = _gain;
            if (Math.Abs(gain - 1f) > 0.0001f)
            {
                for (int i = 0; i < read; i++)
                {
                    float v = buffer[offset + i] * gain;
                    if (v > 1f)
                    {
                        v = 1f;
                    }
                    else if (v < -1f)
                    {
                        v = -1f;
                    }
                    buffer[offset + i] = v;
                }
            }
            return read;
        }
    }
}
