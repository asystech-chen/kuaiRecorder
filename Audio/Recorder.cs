using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace AsysMic
{
    /// <summary>
    /// 常驻的音频会话：预览时也保持采集，实时提供麦克风 / 系统声音电平；
    /// BeginRecording/EndRecording 控制是否把混合结果写入文件。
    /// 有损格式先写临时 WAV，停止后由 FormatConverter 转码。
    /// </summary>
    internal sealed class Recorder : IDisposable
    {
        private readonly AppSettings _settings;
        private readonly bool _needsConversion;
        private readonly int _sampleRate;
        private readonly int _channels;
        private readonly int _wavBitDepth;
        private readonly int _bytesPerSecond;

        private WasapiCapture _micCapture;
        private WasapiCapture _loopbackCapture;
        private BufferedWaveProvider _micBuffer;
        private BufferedWaveProvider _loopbackBuffer;
        private MixingSampleProvider _mixer;
        private MeteringSampleProvider _micMeter;
        private MeteringSampleProvider _sysMeter;
        private MeteringSampleProvider _mixMeter;
        private NoiseSuppressionSampleProvider _noise;
        private GainSampleProvider _micGain;
        private GainSampleProvider _micGate;
        private GainSampleProvider _sysGate;
        private IWaveProvider _waveOut;
        private WaveFileWriter _writer;
        private Thread _thread;

        private volatile bool _shutdown;
        private volatile bool _recording;
        private volatile bool _paused;
        private bool _previewRunning;
        private bool _micAvailable;
        private bool _sysAvailable;
        private long _writtenBytes;
        private long _lastFlushBytes;
        private Exception _lastError;
        private readonly object _recordLock = new object();
        private readonly Stopwatch _recordWatch = new Stopwatch();

        public string OutputPath { get; private set; }
        public string WritePath { get; private set; }
        public bool NeedsConversion { get { return _needsConversion; } }
        public string LastWarning { get; private set; }
        public Exception Error { get { return _lastError; } }
        public bool IsPaused { get { return _paused; } }
        public bool IsRecording { get { return _recording; } }

        public TimeSpan Elapsed
        {
            get { return _recordWatch.Elapsed; }
        }

        /// <summary>波形用的峰值电平（0..1），来自启用录制的那几路混音。</summary>
        public float Level
        {
            get { return _mixMeter != null ? _mixMeter.Peak : 0f; }
        }

        /// <summary>麦克风实际信号（增益/降噪后）的 RMS 电平（线性 0..1），持续可用。</summary>
        public float MicRms
        {
            get { return _micMeter != null ? _micMeter.Rms : 0f; }
        }

        /// <summary>系统声音信号的 RMS 电平（线性 0..1），持续可用。</summary>
        public float SysRms
        {
            get { return _sysMeter != null ? _sysMeter.Rms : 0f; }
        }

        public Recorder(AppSettings settings)
        {
            _settings = settings.Clone();
            _needsConversion = _settings.Format != AppSettings.FormatWav;
            _sampleRate = _settings.SampleRate;
            _channels = _settings.Channels;
            _wavBitDepth = _needsConversion ? 16 : _settings.BitDepth;
            _bytesPerSecond = new WaveFormat(_sampleRate, _wavBitDepth, _channels).AverageBytesPerSecond;
        }

        /// <summary>启动常驻采集（用于实时音量显示；不写文件）。</summary>
        public void StartPreview()
        {
            if (_previewRunning)
            {
                return;
            }

            _shutdown = false;
            _recording = false;
            _paused = false;
            _lastError = null;
            LastWarning = null;

            _mixer = new MixingSampleProvider(WaveFormat.CreateIeeeFloatWaveFormat(_sampleRate, _channels));
            _mixer.ReadFully = true;

            TryStartMic();
            TryStartLoopback();

            _mixMeter = new MeteringSampleProvider(_mixer);
            if (_wavBitDepth == 24)
            {
                _waveOut = new SampleToWaveProvider24(_mixMeter);
            }
            else
            {
                _waveOut = new SampleToWaveProvider16(_mixMeter);
            }

            _thread = new Thread(RecordLoop);
            _thread.IsBackground = true;
            _thread.Name = "AsysMic.Live";
            _previewRunning = true;
            _thread.Start();
        }

        /// <summary>开始写入文件（采集与电平显示不中断）。</summary>
        public void BeginRecording()
        {
            if (!_previewRunning)
            {
                throw new InvalidOperationException(Loc.T("音频会话未启动"));
            }
            if (_recording)
            {
                throw new InvalidOperationException(Loc.T("已经在录音"));
            }
            if (!_settings.RecordMicrophone && !_settings.RecordSystemAudio)
            {
                throw new InvalidOperationException(Loc.T("未启用麦克风或系统声音录制"));
            }
            if (_settings.RecordMicrophone && !_micAvailable)
            {
                throw new InvalidOperationException(Loc.T("麦克风不可用"));
            }
            if (_settings.RecordSystemAudio && !_sysAvailable)
            {
                throw new InvalidOperationException(Loc.T("系统声音输出设备不可用"));
            }

            string outputPath = MakeOutputPath();
            string writePath;
            if (_needsConversion)
            {
                string tempDir = Path.Combine(Path.GetTempPath(), "AsysMic");
                Directory.CreateDirectory(tempDir);
                writePath = Path.Combine(tempDir, Guid.NewGuid().ToString("N") + ".wav");
            }
            else
            {
                writePath = outputPath;
            }

            WaveFileWriter writer = new WaveFileWriter(
                writePath, new WaveFormat(_sampleRate, _wavBitDepth, _channels));

            // 不清空采集缓冲：保留按下录制前已经在缓冲里的少量音频作为 pre-roll，
            // 否则一开头会有几百毫秒的空白。
            OutputPath = outputPath;
            WritePath = writePath;
            _lastError = null;
            Interlocked.Exchange(ref _writtenBytes, 0);
            _lastFlushBytes = 0;
            lock (_recordLock)
            {
                _paused = false;
                _writer = writer;
                _recordWatch.Reset();
                _recordWatch.Start();
                _recording = true;
            }
        }

        /// <summary>结束当前录音写入（采集继续，用于电平显示）。</summary>
        public void EndRecording()
        {
            lock (_recordLock)
            {
                _recordWatch.Stop();
                _recording = false;
                _paused = false;
                WaveFileWriter writer = _writer;
                _writer = null;
                if (writer != null)
                {
                    try
                    {
                        writer.Flush();
                    }
                    catch
                    {
                    }
                    try
                    {
                        writer.Dispose();
                    }
                    catch
                    {
                    }
                }
            }
        }

        /// <summary>实时调整麦克风音量（百分比 0-200）。</summary>
        public void SetInputGain(double percent)
        {
            GainSampleProvider gain = _micGain;
            if (gain != null)
            {
                if (percent < 0.0)
                {
                    percent = 0.0;
                }
                else if (percent > 200.0)
                {
                    percent = 200.0;
                }
                gain.Gain = (float)(percent / 100.0);
            }
        }

        public void Pause()
        {
            if (_recording)
            {
                _paused = true;
                _recordWatch.Stop();
            }
        }

        public void Resume()
        {
            if (_recording)
            {
                _paused = false;
                if (!_recordWatch.IsRunning)
                {
                    _recordWatch.Start();
                }
            }
        }

        /// <summary>放弃当前这段录音：结束并删除已写入的文件。</summary>
        public void DiscardCurrent()
        {
            EndRecording();
            try
            {
                if (!string.IsNullOrEmpty(WritePath) && File.Exists(WritePath))
                {
                    File.Delete(WritePath);
                }
                if (_needsConversion && !string.IsNullOrEmpty(OutputPath) && File.Exists(OutputPath))
                {
                    File.Delete(OutputPath);
                }
            }
            catch
            {
                // 删除失败不阻塞用户重新录制。
            }
        }

        public void Dispose()
        {
            _shutdown = true;
            StopCaptures();

            Thread thread = _thread;
            _thread = null;
            if (thread != null)
            {
                try
                {
                    thread.Join(4000);
                }
                catch
                {
                }
            }

            EndRecording();

            if (_micCapture != null)
            {
                try
                {
                    _micCapture.DataAvailable -= OnMicDataAvailable;
                    _micCapture.Dispose();
                }
                catch
                {
                }
                _micCapture = null;
            }
            if (_loopbackCapture != null)
            {
                try
                {
                    _loopbackCapture.DataAvailable -= OnLoopbackDataAvailable;
                    _loopbackCapture.Dispose();
                }
                catch
                {
                }
                _loopbackCapture = null;
            }
            if (_noise != null)
            {
                try
                {
                    _noise.Dispose();
                }
                catch
                {
                }
                _noise = null;
            }
            _waveOut = null;
            _mixer = null;
            _micMeter = null;
            _sysMeter = null;
            _mixMeter = null;
            _micGain = null;
            _micGate = null;
            _sysGate = null;
            _micBuffer = null;
            _loopbackBuffer = null;
            _previewRunning = false;
        }

        private void TryStartMic()
        {
            // 先尝试 event sync + 20ms 小缓冲（低延迟）；
            // 某些驱动不支持时退回 NAudio 默认参数。
            if (TryStartMicCore(true, 20))
            {
                return;
            }
            TryStartMicCore(false, 100);
        }

        private bool TryStartMicCore(bool useEventSync, int bufferMilliseconds)
        {
            WasapiCapture capture = null;
            try
            {
                MMDevice micDevice = AudioDevices.ResolveInput(_settings.InputDeviceId, _settings.InputDeviceName);
                capture = new WasapiCapture(micDevice, useEventSync, bufferMilliseconds);
                BufferedWaveProvider buffer = new BufferedWaveProvider(AudioFormatHelper.Normalize(capture.WaveFormat));
                buffer.BufferDuration = TimeSpan.FromSeconds(10);
                buffer.DiscardOnBufferOverflow = true;
                buffer.ReadFully = true;
                capture.DataAvailable += OnMicDataAvailable;
                _micBuffer = buffer;

                MeteringSampleProvider meter = new MeteringSampleProvider(BuildMicChain(buffer));
                GainSampleProvider gate = new GainSampleProvider(meter, _settings.RecordMicrophone ? 1f : 0f);
                capture.StartRecording();

                _micCapture = capture;
                _micMeter = meter;
                _micGate = gate;
                _mixer.AddMixerInput(gate);
                _micAvailable = true;
                return true;
            }
            catch
            {
                if (capture != null)
                {
                    try
                    {
                        capture.DataAvailable -= OnMicDataAvailable;
                        capture.Dispose();
                    }
                    catch
                    {
                    }
                }
                _micBuffer = null;
                _micMeter = null;
                _micGate = null;
                _micGain = null;
                if (_noise != null)
                {
                    try
                    {
                        _noise.Dispose();
                    }
                    catch
                    {
                    }
                    _noise = null;
                }
                _micAvailable = false;
                return false;
            }
        }

        private void TryStartLoopback()
        {
            if (TryStartLoopbackCore(true, 20))
            {
                return;
            }
            TryStartLoopbackCore(false, 100);
        }

        private bool TryStartLoopbackCore(bool useEventSync, int bufferMilliseconds)
        {
            WasapiCapture capture = null;
            try
            {
                MMDevice outputDevice = AudioDevices.ResolveOutput(
                    _settings.LoopbackDeviceId, _settings.LoopbackDeviceName);
                if (useEventSync)
                {
                    capture = new LowLatencyLoopbackCapture(outputDevice, true, bufferMilliseconds);
                }
                else
                {
                    capture = new LowLatencyLoopbackCapture(outputDevice, false, bufferMilliseconds);
                }
                BufferedWaveProvider buffer = new BufferedWaveProvider(AudioFormatHelper.Normalize(capture.WaveFormat));
                buffer.BufferDuration = TimeSpan.FromSeconds(10);
                buffer.DiscardOnBufferOverflow = true;
                buffer.ReadFully = true;
                capture.DataAvailable += OnLoopbackDataAvailable;
                _loopbackBuffer = buffer;

                MeteringSampleProvider meter = new MeteringSampleProvider(BuildSysChain(buffer));
                GainSampleProvider gate = new GainSampleProvider(meter, _settings.RecordSystemAudio ? 1f : 0f);
                capture.StartRecording();

                _loopbackCapture = capture;
                _sysMeter = meter;
                _sysGate = gate;
                _mixer.AddMixerInput(gate);
                _sysAvailable = true;
                return true;
            }
            catch
            {
                if (capture != null)
                {
                    try
                    {
                        capture.DataAvailable -= OnLoopbackDataAvailable;
                        capture.Dispose();
                    }
                    catch
                    {
                    }
                }
                _loopbackBuffer = null;
                _sysMeter = null;
                _sysGate = null;
                _sysAvailable = false;
                return false;
            }
        }

        private ISampleProvider BuildMicChain(BufferedWaveProvider buffer)
        {
            ISampleProvider sp = buffer.ToSampleProvider();
            if (_settings.NoiseReduction)
            {
                // 降噪只支持单声道：先转单声道。
                sp = new ChannelMixSampleProvider(sp, 1);
                if (sp.WaveFormat.SampleRate != _sampleRate)
                {
                    sp = new WdlResamplingSampleProvider(sp, _sampleRate);
                }
                int suppressDb = NoiseSuppressionSampleProvider.SuppressDbForLevel(_settings.NoiseLevelIndex);
                try
                {
                    _noise = new NoiseSuppressionSampleProvider(sp, suppressDb);
                    sp = _noise;
                }
                catch (Exception ex)
                {
                    _noise = null;
                    LastWarning = Loc.F(Loc.T("降噪模块不可用（{0}），本次未启用降噪。"), ex.Message);
                }
                if (_channels == 2)
                {
                    sp = new ChannelMixSampleProvider(sp, 2);
                }
            }
            else
            {
                // 不降噪时尽量保留麦克风的原始声道（立体声设备就录立体声）。
                sp = new ChannelMixSampleProvider(sp, _channels);
                if (sp.WaveFormat.SampleRate != _sampleRate)
                {
                    sp = new WdlResamplingSampleProvider(sp, _sampleRate);
                }
            }
            _micGain = new GainSampleProvider(sp, _settings.InputVolume / 100f);
            return _micGain;
        }

        private ISampleProvider BuildSysChain(BufferedWaveProvider buffer)
        {
            ISampleProvider sp = buffer.ToSampleProvider();
            sp = new ChannelMixSampleProvider(sp, _channels);
            if (sp.WaveFormat.SampleRate != _sampleRate)
            {
                sp = new WdlResamplingSampleProvider(sp, _sampleRate);
            }
            return sp;
        }

        private void OnMicDataAvailable(object sender, WaveInEventArgs e)
        {
            if (_micBuffer != null && e.BytesRecorded > 0)
            {
                try
                {
                    _micBuffer.AddSamples(e.Buffer, 0, e.BytesRecorded);
                }
                catch
                {
                }
            }
        }

        private void OnLoopbackDataAvailable(object sender, WaveInEventArgs e)
        {
            if (_loopbackBuffer != null && e.BytesRecorded > 0)
            {
                try
                {
                    _loopbackBuffer.AddSamples(e.Buffer, 0, e.BytesRecorded);
                }
                catch
                {
                }
            }
        }

        private void RecordLoop()
        {
            WaveFormat wf = _waveOut.WaveFormat;
            int block = Math.Max(wf.BlockAlign * 8, wf.AverageBytesPerSecond / 50); // 20ms
            block -= block % wf.BlockAlign;
            if (block <= 0)
            {
                block = wf.BlockAlign;
            }
            byte[] buffer = new byte[block];
            Stopwatch pacing = Stopwatch.StartNew();
            long totalReadBytes = 0;

            while (!_shutdown)
            {
                double dueBytes = pacing.Elapsed.TotalSeconds * _bytesPerSecond;
                if (totalReadBytes < dueBytes - 1.0)
                {
                    int read;
                    try
                    {
                        read = _waveOut.Read(buffer, 0, buffer.Length);
                    }
                    catch (Exception ex)
                    {
                        _lastError = ex;
                        Thread.Sleep(10);
                        continue;
                    }
                    if (read <= 0)
                    {
                        Thread.Sleep(5);
                        continue;
                    }
                    totalReadBytes += read;

                    if (_recording && !_paused)
                    {
                        lock (_recordLock)
                        {
                            if (_recording && !_paused && _writer != null)
                            {
                                try
                                {
                                    _writer.Write(buffer, 0, read);
                                    long total = Interlocked.Add(ref _writtenBytes, read);
                                    if (total - _lastFlushBytes >= _bytesPerSecond)
                                    {
                                        _writer.Flush();
                                        _lastFlushBytes = total;
                                    }
                                }
                                catch (Exception ex)
                                {
                                    _lastError = ex;
                                }
                            }
                        }
                    }
                }
                else
                {
                    Thread.Sleep(5);
                }
            }
        }

        private void StopCaptures()
        {
            if (_micCapture != null)
            {
                try
                {
                    _micCapture.StopRecording();
                }
                catch
                {
                }
            }
            if (_loopbackCapture != null)
            {
                try
                {
                    _loopbackCapture.StopRecording();
                }
                catch
                {
                }
            }
        }

        private string MakeOutputPath()
        {
            Directory.CreateDirectory(_settings.OutputDirectory);
            string extension = AppSettings.FormatExtension(_settings.Format);

            if (_settings.NamingMode == AppSettings.NamingTime)
            {
                string stem = "asysmic_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
                string path = Path.Combine(_settings.OutputDirectory, stem + extension);
                int n = 2;
                while (File.Exists(path))
                {
                    path = Path.Combine(_settings.OutputDirectory, stem + "_" + n + extension);
                    n++;
                }
                return path;
            }

            int number = FindNextNumber(_settings.OutputDirectory);
            string numbered = Path.Combine(_settings.OutputDirectory,
                string.Format("asysmic_{0:000}{1}", number, extension));
            while (File.Exists(numbered))
            {
                number++;
                numbered = Path.Combine(_settings.OutputDirectory,
                    string.Format("asysmic_{0:000}{1}", number, extension));
            }
            return numbered;
        }

        /// <summary>扫描输出目录里已有的“asysmic_数字”文件，取最大编号 + 1。</summary>
        private static int FindNextNumber(string directory)
        {
            int max = 0;
            try
            {
                foreach (string file in Directory.GetFiles(directory, "asysmic_*"))
                {
                    string name = Path.GetFileNameWithoutExtension(file);
                    if (name.Length <= 3)
                    {
                        continue;
                    }
                    string rest = name.Substring(3);
                    int len = 0;
                    while (len < rest.Length && char.IsDigit(rest[len]))
                    {
                        len++;
                    }
                    if (len == 0)
                    {
                        continue;
                    }
                    int n;
                    if (int.TryParse(rest.Substring(0, len), out n) && n > max)
                    {
                        max = n;
                    }
                }
            }
            catch
            {
                // 扫描失败就从 1 开始。
            }
            return max + 1;
        }
    }
}
