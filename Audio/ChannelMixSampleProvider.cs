using System;
using NAudio.Wave;

namespace KuaiRecorder
{
    /// <summary>
    /// 任意声道数转 1 或 2 声道（音量为浮点采样）。
    /// 转单声道时对各声道取平均；转立体声时取前两路，缺的第二路用第一路。
    /// </summary>
    internal sealed class ChannelMixSampleProvider : ISampleProvider
    {
        private readonly ISampleProvider _source;
        private readonly int _outChannels;
        private readonly WaveFormat _format;
        private float[] _scratch = new float[0];

        public ChannelMixSampleProvider(ISampleProvider source, int outChannels)
        {
            if (source == null)
            {
                throw new ArgumentNullException("source");
            }
            if (outChannels != 1 && outChannels != 2)
            {
                throw new ArgumentOutOfRangeException("outChannels");
            }
            _source = source;
            _outChannels = outChannels;
            _format = WaveFormat.CreateIeeeFloatWaveFormat(source.WaveFormat.SampleRate, outChannels);
        }

        public WaveFormat WaveFormat
        {
            get { return _format; }
        }

        public int Read(float[] buffer, int offset, int count)
        {
            int inChannels = _source.WaveFormat.Channels;
            if (inChannels == _outChannels)
            {
                return _source.Read(buffer, offset, count);
            }

            int framesWanted = count / _outChannels;
            if (framesWanted <= 0)
            {
                return 0;
            }
            int needed = framesWanted * inChannels;
            if (_scratch.Length < needed)
            {
                _scratch = new float[needed];
            }

            int got = _source.Read(_scratch, 0, needed);
            int frames = got / inChannels;
            if (frames <= 0)
            {
                return 0;
            }

            if (_outChannels == 1)
            {
                for (int f = 0; f < frames; f++)
                {
                    float sum = 0f;
                    int baseIndex = f * inChannels;
                    for (int c = 0; c < inChannels; c++)
                    {
                        sum += _scratch[baseIndex + c];
                    }
                    buffer[offset + f] = sum / inChannels;
                }
            }
            else
            {
                for (int f = 0; f < frames; f++)
                {
                    int baseIndex = f * inChannels;
                    float left = _scratch[baseIndex];
                    float right = inChannels > 1 ? _scratch[baseIndex + 1] : left;
                    buffer[offset + f * 2] = left;
                    buffer[offset + f * 2 + 1] = right;
                }
            }
            return frames * _outChannels;
        }
    }
}
