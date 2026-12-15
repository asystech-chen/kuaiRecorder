using System;
using NAudio.Wave;

namespace KuaiRecorder
{
    /// <summary>读取采样并记录本块的峰值与 RMS，供波形和音量条使用。</summary>
    internal sealed class MeteringSampleProvider : ISampleProvider
    {
        private readonly ISampleProvider _source;
        private volatile float _peak;
        private volatile float _rms;

        public MeteringSampleProvider(ISampleProvider source)
        {
            _source = source;
        }

        public WaveFormat WaveFormat
        {
            get { return _source.WaveFormat; }
        }

        public float Peak
        {
            get { return _peak; }
        }

        public float Rms
        {
            get { return _rms; }
        }

        public int Read(float[] buffer, int offset, int count)
        {
            int read = _source.Read(buffer, offset, count);
            float peak = 0f;
            double sumSquares = 0.0;
            for (int i = 0; i < read; i++)
            {
                float v = buffer[offset + i];
                sumSquares += (double)v * v;
                if (v < 0f)
                {
                    v = -v;
                }
                if (v > peak)
                {
                    peak = v;
                }
            }
            _peak = peak;
            _rms = read > 0 ? (float)Math.Sqrt(sumSquares / read) : 0f;
            return read;
        }
    }
}
