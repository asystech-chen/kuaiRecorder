using System;
using System.Collections.Generic;
using System.IO;
using NAudio.MediaFoundation;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace AsysMic
{
    /// <summary>播放上一次录音（单文件，或分轨时的两个文件混合预览）。</summary>
    internal sealed class Playback : IDisposable
    {
        private readonly List<WaveStream> _readers = new List<WaveStream>();
        private WaveOutEvent _output;
        private string[] _paths = new string[0];
        private static bool _mediaFoundationStarted;

        public string[] Paths
        {
            get { return _paths; }
        }

        public bool HasSource
        {
            get { return _readers.Count > 0; }
        }

        public bool IsPlaying
        {
            get { return _output != null && _output.PlaybackState == PlaybackState.Playing; }
        }

        public bool IsPaused
        {
            get { return _output != null && _output.PlaybackState == PlaybackState.Paused; }
        }

        public TimeSpan Position
        {
            get
            {
                if (_readers.Count == 0)
                {
                    return TimeSpan.Zero;
                }
                try
                {
                    return _readers[0].CurrentTime;
                }
                catch
                {
                    return TimeSpan.Zero;
                }
            }
        }

        public TimeSpan Duration
        {
            get
            {
                TimeSpan max = TimeSpan.Zero;
                foreach (WaveStream reader in _readers)
                {
                    try
                    {
                        if (reader.TotalTime > max)
                        {
                            max = reader.TotalTime;
                        }
                    }
                    catch
                    {
                    }
                }
                return max;
            }
        }

        public void Open(IEnumerable<string> paths)
        {
            List<string> files = new List<string>();
            foreach (string path in paths)
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    files.Add(path);
                }
            }
            if (files.Count == 0)
            {
                throw new FileNotFoundException(Loc.T("找不到要播放的录音文件"));
            }

            CloseSource();
            if (!_mediaFoundationStarted)
            {
                MediaFoundationApi.Startup();
                _mediaFoundationStarted = true;
            }

            foreach (string path in files)
            {
                WaveStream reader;
                if (path.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
                {
                    reader = new WaveFileReader(path);
                }
                else
                {
                    reader = new MediaFoundationReader(path);
                }
                _readers.Add(reader);
            }
            _paths = files.ToArray();

            _output = new WaveOutEvent();
            _output.DesiredLatency = 100;
            if (_readers.Count == 1)
            {
                _output.Init(_readers[0]);
            }
            else
            {
                List<ISampleProvider> inputs = new List<ISampleProvider>();
                foreach (WaveStream reader in _readers)
                {
                    inputs.Add(reader.ToSampleProvider());
                }
                MixingSampleProvider mixer = new MixingSampleProvider(inputs);
                mixer.ReadFully = false;
                _output.Init(mixer);
            }
        }

        public void Play()
        {
            if (_paths.Length == 0)
            {
                return;
            }
            if (_output == null)
            {
                Open(_paths);
            }
            else if (_output.PlaybackState != PlaybackState.Playing)
            {
                TimeSpan duration = Duration;
                if (duration > TimeSpan.Zero &&
                    Position >= duration - TimeSpan.FromMilliseconds(80))
                {
                    string[] files = _paths;
                    Open(files);
                }
            }
            if (_output != null)
            {
                _output.Play();
            }
        }

        public void Pause()
        {
            if (_output != null)
            {
                _output.Pause();
            }
        }

        public void Stop()
        {
            if (_output != null)
            {
                try
                {
                    _output.Stop();
                }
                catch
                {
                }
            }
        }

        public void Seek(double fraction)
        {
            if (_readers.Count == 0)
            {
                return;
            }
            if (fraction < 0.0)
            {
                fraction = 0.0;
            }
            else if (fraction > 1.0)
            {
                fraction = 1.0;
            }

            try
            {
                TimeSpan duration = Duration;
                if (duration <= TimeSpan.Zero)
                {
                    return;
                }
                bool wasAtEnd = Position >= duration - TimeSpan.FromMilliseconds(80);
                if (wasAtEnd)
                {
                    string[] files = _paths;
                    Open(files);
                    duration = Duration;
                }
                long targetTicks = (long)(duration.Ticks * fraction);
                foreach (WaveStream reader in _readers)
                {
                    try
                    {
                        long ticks = Math.Min(targetTicks, Math.Max(0, (reader.TotalTime - TimeSpan.FromMilliseconds(10)).Ticks));
                        reader.CurrentTime = TimeSpan.FromTicks(ticks);
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }
        }

        public void CloseSource()
        {
            if (_output != null)
            {
                try
                {
                    _output.Stop();
                }
                catch
                {
                }
                try
                {
                    _output.Dispose();
                }
                catch
                {
                }
                _output = null;
            }
            foreach (WaveStream reader in _readers)
            {
                try
                {
                    reader.Dispose();
                }
                catch
                {
                }
            }
            _readers.Clear();
            _paths = new string[0];
        }

        public void Dispose()
        {
            CloseSource();
        }
    }
}
