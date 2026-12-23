using System;
using System.Runtime.InteropServices;
using NAudio.Wave;

namespace AsysMic
{
    /// <summary>SpeexDSP 预处理器的 P/Invoke 封装（仅用到降噪部分）。</summary>
    internal sealed class SpeexNoiseReducer : IDisposable
    {
        private const int SpeexPreprocessSetDenoise = 0;
        private const int SpeexPreprocessSetNoiseSuppress = 20;

        [DllImport("speexdsp.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr speex_preprocess_state_init(int frameSize, int samplingRate);

        [DllImport("speexdsp.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void speex_preprocess_state_destroy(IntPtr state);

        [DllImport("speexdsp.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int speex_preprocess_ctl(IntPtr state, int request, ref int value);

        [DllImport("speexdsp.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int speex_preprocess_run(IntPtr state, short[] frame);

        private IntPtr _state;

        public SpeexNoiseReducer(int sampleRate, int frameSize, int suppressDb)
        {
            _state = speex_preprocess_state_init(frameSize, sampleRate);
            if (_state == IntPtr.Zero)
            {
                throw new InvalidOperationException(Loc.T("speexdsp 初始化失败"));
            }
            int enabled = 1;
            speex_preprocess_ctl(_state, SpeexPreprocessSetDenoise, ref enabled);
            int db = suppressDb;
            speex_preprocess_ctl(_state, SpeexPreprocessSetNoiseSuppress, ref db);
        }

        public void Process(short[] frame)
        {
            if (_state != IntPtr.Zero)
            {
                speex_preprocess_run(_state, frame);
            }
        }

        public void Dispose()
        {
            if (_state != IntPtr.Zero)
            {
                speex_preprocess_state_destroy(_state);
                _state = IntPtr.Zero;
            }
        }
    }

    /// <summary>
    /// 对单声道浮点采样做实时 SpeexDSP 降噪。
    /// 以 20ms 为一帧处理，输入输出均为同一采样率。
    /// </summary>
    internal sealed class NoiseSuppressionSampleProvider : ISampleProvider, IDisposable
    {
        private readonly ISampleProvider _source;
        private readonly SpeexNoiseReducer _reducer;
        private readonly int _frameSize;
        private readonly float[] _input;
        private readonly short[] _frame;
        private readonly float[] _frameOut;
        private int _inputCount;
        private int _outPos;
        private int _outCount;

        public NoiseSuppressionSampleProvider(ISampleProvider source, int suppressDb)
        {
            if (source == null)
            {
                throw new ArgumentNullException("source");
            }
            if (source.WaveFormat.Channels != 1)
            {
                throw new ArgumentException(Loc.T("降噪只支持单声道输入"), "source");
            }
            _source = source;
            _frameSize = Math.Max(1, source.WaveFormat.SampleRate / 50);
            _input = new float[_frameSize];
            _frame = new short[_frameSize];
            _frameOut = new float[_frameSize];
            _reducer = new SpeexNoiseReducer(source.WaveFormat.SampleRate, _frameSize, suppressDb);
        }

        public WaveFormat WaveFormat
        {
            get { return _source.WaveFormat; }
        }

        public static int SuppressDbForLevel(int levelIndex)
        {
            if (levelIndex <= 0)
            {
                return -10;
            }
            if (levelIndex >= 2)
            {
                return -28;
            }
            return -18;
        }

        public int Read(float[] buffer, int offset, int count)
        {
            int produced = 0;
            while (produced < count)
            {
                if (_outPos < _outCount)
                {
                    int n = Math.Min(count - produced, _outCount - _outPos);
                    Array.Copy(_frameOut, _outPos, buffer, offset + produced, n);
                    _outPos += n;
                    produced += n;
                    continue;
                }

                while (_inputCount < _frameSize)
                {
                    int got = _source.Read(_input, _inputCount, _frameSize - _inputCount);
                    if (got <= 0)
                    {
                        break;
                    }
                    _inputCount += got;
                }
                if (_inputCount < _frameSize)
                {
                    for (int i = _inputCount; i < _frameSize; i++)
                    {
                        _input[i] = 0f;
                    }
                    _inputCount = _frameSize;
                }

                for (int i = 0; i < _frameSize; i++)
                {
                    float v = _input[i];
                    if (v > 1f)
                    {
                        v = 1f;
                    }
                    else if (v < -1f)
                    {
                        v = -1f;
                    }
                    _frame[i] = (short)Math.Round(v * 32767f);
                }
                _inputCount = 0;

                _reducer.Process(_frame);

                for (int i = 0; i < _frameSize; i++)
                {
                    _frameOut[i] = _frame[i] / 32768f;
                }
                _outPos = 0;
                _outCount = _frameSize;
            }
            return produced;
        }

        public void Dispose()
        {
            _reducer.Dispose();
        }
    }
}
