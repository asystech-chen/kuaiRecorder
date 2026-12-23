using AsysCommon.UI;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AsysMic
{
    internal sealed class MainForm : Form
    {
        private enum RecState
        {
            Idle,
            Recording,
            Paused,
            Saving
        }

        private const int DesignWidth = 460;
        private const int DesignHeight = 444;

        private AppSettings _settings;
        private Recorder _recorder;
        private Playback _playback;
        private RecState _state = RecState.Idle;
        private bool _loadingDevices;
        private string _lastPath = "";
        private double _micMeterDb = -60.0;
        private double _sysMeterDb = -60.0;
        private bool _trackDragging;
        private bool _updatingTrack;

        private ComboBox _deviceCombo;
        private IconButton _openFolderButton;
        private IconButton _settingsButton;
        private Panel _wavePanel;
        private WaveformView _wave;
        private Label _timerLabel;
        private IconButton _recordButton;
        private IconButton _pauseButton;
        private IconButton _rerecordButton;
        private Panel _playPanel;
        private Panel _meterPanel;
        private Label _micLabel;
        private MeterBar _micMeter;
        private Label _micDbLabel;
        private Label _sysLabel;
        private MeterBar _sysMeter;
        private Label _sysDbLabel;
        private Label _volumeLabel;
        private TrackBar _volumeBar;
        private Label _volumeValueLabel;
        private IconButton _playButton;
        private Label _lastFileLabel;
        private TrackBar _trackBar;
        private Label _playTimeLabel;
        private Timer _uiTimer;
        private Timer _fastTimer;
        private ToolTip _toolTip;

        public MainForm()
        {
            _settings = AppSettings.Load();

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "ASYSmic";
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular);
            BackColor = Theme.FormBack;
            ForeColor = Theme.TextColor;
            Icon appIcon = AppIcon.Get();
            if (appIcon != null)
            {
                Icon = appIcon;
            }
            ClientSize = new Size(DesignWidth, DesignHeight);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            DoubleBuffered = true;

            BuildUi();

            _lastPath = _settings.LastRecording;
            if (!string.IsNullOrEmpty(_lastPath) && !File.Exists(_lastPath))
            {
                _lastPath = "";
            }
            LoadDevices();
            _uiTimer = new Timer();
            _uiTimer.Interval = 60;
            _uiTimer.Tick += OnUiTick;
            _uiTimer.Start();

            _fastTimer = new Timer();
            _fastTimer.Interval = 10;
            _fastTimer.Tick += OnFastTick;
            _fastTimer.Start();

            StartPreviewSession();
            UpdateMeterStates();
            ApplyState();
            UpdateLastRecordingUi();

            Shown += delegate
            {
                DpiHelper.ScaleFormIfNeeded(this, new Size(DesignWidth, DesignHeight));
                LayoutMeters();
                BeginInvoke((Action)CheckEncoderOnStartup);
            };
            FormClosing += OnFormClosingHandler;
        }

        private void BuildUi()
        {
            _toolTip = new ToolTip();

            Label deviceLabel = new Label();
            deviceLabel.Text = Loc.T("设备");
            deviceLabel.AutoSize = true;
            deviceLabel.ForeColor = Theme.TextColor;
            deviceLabel.Location = new Point(16, 18);
            Controls.Add(deviceLabel);

            _deviceCombo = new ComboBox();
            _deviceCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _deviceCombo.FlatStyle = FlatStyle.System;
            _deviceCombo.IntegralHeight = false;
            _deviceCombo.DropDownHeight = 240;
            _deviceCombo.Location = new Point(72, 14);
            _deviceCombo.Size = new Size(274, 25);
            _deviceCombo.SelectedIndexChanged += OnDeviceChanged;
            Controls.Add(_deviceCombo);

            _openFolderButton = new IconButton();
            _openFolderButton.Kind = IconKind.Folder;
            _openFolderButton.IconSize = 20;
            _openFolderButton.Location = new Point(352, 11);
            _openFolderButton.Size = new Size(40, 30);
            _openFolderButton.Click += OnOpenFolderClick;
            Controls.Add(_openFolderButton);
            _toolTip.SetToolTip(_openFolderButton, Loc.T("打开录音保存目录"));

            _settingsButton = new IconButton();
            _settingsButton.Kind = IconKind.Settings;
            _settingsButton.IconSize = 20;
            _settingsButton.Location = new Point(396, 11);
            _settingsButton.Size = new Size(40, 30);
            _settingsButton.Click += OnSettingsClick;
            Controls.Add(_settingsButton);
            _toolTip.SetToolTip(_settingsButton, Loc.T("设置"));

            _wavePanel = new Panel();
            _wavePanel.BorderStyle = BorderStyle.FixedSingle;
            _wavePanel.BackColor = Theme.InputBack;
            _wavePanel.Location = new Point(16, 50);
            _wavePanel.Size = new Size(428, 86);
            Controls.Add(_wavePanel);

            _wave = new WaveformView();
            _wave.Dock = DockStyle.Fill;
            _wave.BackColor = Theme.InputBack;
            _wavePanel.Controls.Add(_wave);

            _meterPanel = new Panel();
            _meterPanel.BorderStyle = BorderStyle.FixedSingle;
            _meterPanel.BackColor = Theme.InputBack;
            _meterPanel.Location = new Point(16, 142);
            _meterPanel.Size = new Size(428, 52);
            Controls.Add(_meterPanel);

            _micLabel = MakeMeterLabel(Loc.T("麦克风"));
            _micLabel.Location = new Point(8, 3);
            _meterPanel.Controls.Add(_micLabel);

            _micMeter = MakeMeterBar();
            _micMeter.Location = new Point(104, 5);
            _micMeter.Size = new Size(264, 14);
            _meterPanel.Controls.Add(_micMeter);

            _micDbLabel = MakeMeterValueLabel();
            _micDbLabel.Location = new Point(371, 3);
            _micDbLabel.Text = "—";
            _meterPanel.Controls.Add(_micDbLabel);

            _sysLabel = MakeMeterLabel(Loc.T("系统声音"));
            _sysLabel.Location = new Point(8, 27);
            _meterPanel.Controls.Add(_sysLabel);

            _sysMeter = MakeMeterBar();
            _sysMeter.Location = new Point(104, 29);
            _sysMeter.Size = new Size(264, 14);
            _meterPanel.Controls.Add(_sysMeter);

            _sysDbLabel = MakeMeterValueLabel();
            _sysDbLabel.Location = new Point(371, 27);
            _sysDbLabel.Text = "—";
            _meterPanel.Controls.Add(_sysDbLabel);

            _timerLabel = new Label();
            _timerLabel.AutoSize = false;
            _timerLabel.Location = new Point(16, 198);
            _timerLabel.Size = new Size(428, 36);
            _timerLabel.TextAlign = ContentAlignment.MiddleCenter;
            _timerLabel.Font = new Font("Microsoft YaHei UI", 20F, FontStyle.Regular);
            _timerLabel.ForeColor = Theme.TextColor;
            _timerLabel.Text = "00:00:00.000";
            Controls.Add(_timerLabel);

            _recordButton = new IconButton();
            _recordButton.Kind = IconKind.Record;
            _recordButton.IconSize = 40;
            _recordButton.IconColor = Theme.Accent;
            _recordButton.Location = new Point(136, 238);
            _recordButton.Size = new Size(56, 56);
            _recordButton.Click += OnRecordClick;
            Controls.Add(_recordButton);

            _pauseButton = new IconButton();
            _pauseButton.Kind = IconKind.Pause;
            _pauseButton.IconSize = 32;
            _pauseButton.Location = new Point(202, 238);
            _pauseButton.Size = new Size(56, 56);
            _pauseButton.Click += OnPauseClick;
            Controls.Add(_pauseButton);

            _rerecordButton = new IconButton();
            _rerecordButton.Kind = IconKind.Rerecord;
            _rerecordButton.IconSize = 32;
            _rerecordButton.Location = new Point(268, 238);
            _rerecordButton.Size = new Size(56, 56);
            _rerecordButton.Click += OnRerecordClick;
            Controls.Add(_rerecordButton);

            _volumeLabel = new Label();
            _volumeLabel.Text = Loc.T("音量");
            _volumeLabel.AutoSize = true;
            _volumeLabel.ForeColor = Theme.TextColor;
            _volumeLabel.Location = new Point(16, 306);
            Controls.Add(_volumeLabel);

            _volumeBar = new TrackBar();
            _volumeBar.Minimum = 0;
            _volumeBar.Maximum = 200;
            _volumeBar.TickFrequency = 20;
            _volumeBar.SmallChange = 5;
            _volumeBar.LargeChange = 20;
            _volumeBar.TickStyle = TickStyle.None;
            _volumeBar.AutoSize = false;
            _volumeBar.Location = new Point(68, 300);
            _volumeBar.Size = new Size(318, 26);
            _volumeBar.Value = Math.Max(0, Math.Min(200, _settings.InputVolume));
            _volumeBar.Scroll += OnVolumeChanged;
            _volumeBar.MouseUp += OnVolumeCommitted;
            _volumeBar.KeyUp += OnVolumeKeyUp;
            Controls.Add(_volumeBar);

            _volumeValueLabel = new Label();
            _volumeValueLabel.AutoSize = false;
            _volumeValueLabel.Location = new Point(392, 306);
            _volumeValueLabel.Size = new Size(52, 20);
            _volumeValueLabel.TextAlign = ContentAlignment.MiddleRight;
            _volumeValueLabel.ForeColor = Theme.TextColor;
            _volumeValueLabel.Text = _volumeBar.Value + "%";
            Controls.Add(_volumeValueLabel);

            _playPanel = new Panel();
            _playPanel.BorderStyle = BorderStyle.FixedSingle;
            _playPanel.BackColor = Theme.InputBack;
            _playPanel.Location = new Point(16, 338);
            _playPanel.Size = new Size(428, 90);
            Controls.Add(_playPanel);

            _playButton = new IconButton();
            _playButton.Kind = IconKind.Play;
            _playButton.IconSize = 22;
            _playButton.BackColor = Theme.InputBack;
            _playButton.Location = new Point(10, 25);
            _playButton.Size = new Size(40, 40);
            _playButton.Click += OnPlayClick;
            _playPanel.Controls.Add(_playButton);
            _toolTip.SetToolTip(_playButton, Loc.T("播放上一次录音"));

            _lastFileLabel = new Label();
            _lastFileLabel.AutoSize = false;
            _lastFileLabel.AutoEllipsis = true;
            _lastFileLabel.BackColor = Theme.InputBack;
            _lastFileLabel.Location = new Point(58, 12);
            _lastFileLabel.Size = new Size(356, 20);
            _lastFileLabel.ForeColor = Theme.TextColor;
            _lastFileLabel.Text = Loc.T("还没有录音");
            _playPanel.Controls.Add(_lastFileLabel);

            _trackBar = new TrackBar();
            _trackBar.Minimum = 0;
            _trackBar.Maximum = 1000;
            _trackBar.TickFrequency = 100;
            _trackBar.SmallChange = 10;
            _trackBar.LargeChange = 100;
            _trackBar.TickStyle = TickStyle.None;
            _trackBar.AutoSize = false;
            _trackBar.BackColor = Theme.InputBack;
            _trackBar.Location = new Point(52, 42);
            _trackBar.Size = new Size(250, 26);
            _trackBar.Enabled = false;
            _trackBar.MouseDown += OnSeekMouseDown;
            _trackBar.MouseUp += OnSeekMouseUp;
            _trackBar.Scroll += OnSeekScroll;
            _trackBar.KeyUp += OnSeekKeyUp;
            _playPanel.Controls.Add(_trackBar);

            _playTimeLabel = new Label();
            _playTimeLabel.AutoSize = false;
            _playTimeLabel.BackColor = Theme.InputBack;
            _playTimeLabel.Location = new Point(306, 44);
            _playTimeLabel.Size = new Size(112, 20);
            _playTimeLabel.TextAlign = ContentAlignment.MiddleRight;
            _playTimeLabel.ForeColor = Theme.MutedText;
            _playTimeLabel.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular);
            _playTimeLabel.Text = "00:00 / 00:00";
            _playPanel.Controls.Add(_playTimeLabel);
        }

        private static MeterBar MakeMeterBar()
        {
            MeterBar bar = new MeterBar();
            bar.BackColor = Theme.InputBack;
            return bar;
        }

        private static Label MakeMeterLabel(string text)
        {
            Label label = new Label();
            label.Text = text;
            label.AutoSize = false;
            label.Size = new Size(96, 18);
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular);
            label.ForeColor = Theme.TextColor;
            label.BackColor = Theme.InputBack;
            return label;
        }

        private static Label MakeMeterValueLabel()
        {
            Label label = new Label();
            label.AutoSize = false;
            label.Size = new Size(49, 18);
            label.TextAlign = ContentAlignment.MiddleRight;
            label.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular);
            label.ForeColor = Theme.MutedText;
            label.BackColor = Theme.InputBack;
            return label;
        }

        private void LayoutMeters()
        {
            float scale = Math.Max(1f, DeviceDpi / 96f);
            int top1 = (int)Math.Round(3f * scale);
            int top2 = (int)Math.Round(27f * scale);
            _micLabel.Visible = true;
            _micMeter.Visible = true;
            _micDbLabel.Visible = true;
            _sysLabel.Visible = true;
            _sysMeter.Visible = true;
            _sysDbLabel.Visible = true;
            _micLabel.Top = top1;
            _micDbLabel.Top = top1;
            _micMeter.Top = top1 + (int)Math.Round(2f * scale);
            _sysLabel.Top = top2;
            _sysDbLabel.Top = top2;
            _sysMeter.Top = top2 + (int)Math.Round(2f * scale);
        }

        private void StartPreviewSession()
        {
            StopSession();
            try
            {
                Recorder rec = new Recorder(_settings);
                rec.StartPreview();
                _recorder = rec;
            }
            catch
            {
                _recorder = null;
            }
        }

        private void StopSession()
        {
            if (_recorder != null)
            {
                try
                {
                    _recorder.Dispose();
                }
                catch
                {
                }
                _recorder = null;
            }
        }

        private void UpdateMeterStates()
        {
            bool micOn = _settings.RecordMicrophone;
            bool sysOn = _settings.RecordSystemAudio;
            _micLabel.ForeColor = micOn ? Theme.TextColor : Theme.MutedText;
            _micDbLabel.ForeColor = micOn ? Theme.TextColor : Theme.MutedText;
            _micMeter.Dimmed = !micOn;
            _sysLabel.ForeColor = sysOn ? Theme.TextColor : Theme.MutedText;
            _sysDbLabel.ForeColor = sysOn ? Theme.TextColor : Theme.MutedText;
            _sysMeter.Dimmed = !sysOn;
        }

        private void LoadDevices()
        {
            _loadingDevices = true;
            try
            {
                _deviceCombo.Items.Clear();
                List<DeviceChoice> devices = AudioDevices.GetInputs();
                foreach (DeviceChoice d in devices)
                {
                    _deviceCombo.Items.Add(d);
                }
                if (devices.Count == 0)
                {
                    return;
                }

                int selected = 0;
                for (int i = 0; i < devices.Count; i++)
                {
                    bool matchId = !string.IsNullOrEmpty(_settings.InputDeviceId) &&
                                   devices[i].Id == _settings.InputDeviceId;
                    bool matchName = string.IsNullOrEmpty(_settings.InputDeviceId) &&
                                     devices[i].RawName == _settings.InputDeviceName;
                    if (matchId || matchName)
                    {
                        selected = i;
                        break;
                    }
                }
                _deviceCombo.SelectedIndex = selected;
                DeviceChoice current = devices[selected];
                if (_settings.InputDeviceId != current.Id || _settings.InputDeviceName != current.RawName)
                {
                    _settings.InputDeviceId = current.Id;
                    _settings.InputDeviceName = current.RawName;
                    TrySaveSettings();
                }
            }
            finally
            {
                _loadingDevices = false;
            }
        }

        private void OnDeviceChanged(object sender, EventArgs e)
        {
            if (_loadingDevices)
            {
                return;
            }
            DeviceChoice device = _deviceCombo.SelectedItem as DeviceChoice;
            if (device == null)
            {
                return;
            }
            _settings.InputDeviceId = device.Id;
            _settings.InputDeviceName = device.RawName;
            TrySaveSettings();
            StartPreviewSession();
        }

        private void TrySaveSettings()
        {
            try
            {
                _settings.Save();
            }
            catch
            {
                // 保存失败不打断录音流程。
            }
        }

        private void ApplyState()
        {
            bool idle = _state == RecState.Idle;
            bool recording = _state == RecState.Recording;
            bool paused = _state == RecState.Paused;
            bool saving = _state == RecState.Saving;
            bool active = recording || paused;

            _deviceCombo.Enabled = idle;
            _settingsButton.Enabled = idle;

            bool anySource = _settings.RecordMicrophone || _settings.RecordSystemAudio;
            _recordButton.Kind = active ? IconKind.Stop : IconKind.Record;
            _recordButton.Enabled = !saving && (active || anySource);
            _toolTip.SetToolTip(_recordButton,
                saving ? Loc.T("正在保存…")
                    : (!active && !anySource
                        ? Loc.T("请先在设置中开启麦克风或系统声音录制")
                        : (active ? Loc.T("结束录音") : Loc.T("开始录音"))));

            _pauseButton.Kind = paused ? IconKind.Play : IconKind.Pause;
            _pauseButton.Enabled = active;
            _toolTip.SetToolTip(_pauseButton, paused ? Loc.T("继续录音") : Loc.T("暂停录音"));

            _rerecordButton.Enabled = active;
            _toolTip.SetToolTip(_rerecordButton, Loc.T("放弃本段并重新录制"));

            _wave.SetBarColor(recording ? Theme.Accent : Theme.InputBorder);

            bool canPlay = idle && !string.IsNullOrEmpty(_lastPath) && File.Exists(_lastPath);
            _playButton.Enabled = canPlay;
            _trackBar.Enabled = canPlay;
            if (!canPlay)
            {
                _playButton.Kind = IconKind.Play;
                _toolTip.SetToolTip(_playButton, Loc.T("播放上一次录音"));
            }
            LayoutMeters();
        }

        private void UpdateLastRecordingUi()
        {
            bool exists = !string.IsNullOrEmpty(_lastPath) && File.Exists(_lastPath);
            if (!exists)
            {
                _lastPath = "";
                _lastFileLabel.Text = Loc.T("还没有录音");
                _lastFileLabel.ForeColor = Theme.MutedText;
                _playTimeLabel.Text = "00:00 / 00:00";
                _updatingTrack = true;
                try
                {
                    _trackBar.Value = 0;
                }
                finally
                {
                    _updatingTrack = false;
                }
                _playButton.Kind = IconKind.Play;
            }
            else
            {
                _lastFileLabel.Text = Path.GetFileName(_lastPath);
                _lastFileLabel.ForeColor = Theme.TextColor;
                EnsurePlaybackOpen();
            }
        }

        private string[] GetLastPaths()
        {
            if (string.IsNullOrEmpty(_lastPath))
            {
                return new string[0];
            }
            return new[] { _lastPath };
        }

        private bool PlaybackMatchesLast()
        {
            if (_playback == null || !_playback.HasSource)
            {
                return false;
            }
            string[] current = GetLastPaths();
            if (current.Length == 0 || _playback.Paths.Length != current.Length)
            {
                return false;
            }
            return _playback.Paths[0] == current[0];
        }

        private void EnsurePlaybackOpen()
        {
            string[] paths = GetLastPaths();
            if (paths.Length == 0)
            {
                return;
            }
            try
            {
                if (_playback == null)
                {
                    _playback = new Playback();
                }
                if (!PlaybackMatchesLast())
                {
                    _playback.Open(paths);
                }
            }
            catch
            {
                // 打不开时保留现状，点击播放时会再次提示。
            }
        }

        private void OnFastTick(object sender, EventArgs e)
        {
            if (_state == RecState.Recording || _state == RecState.Paused)
            {
                Recorder rec = _recorder;
                if (rec != null)
                {
                    _timerLabel.Text = FormatTimer(rec.Elapsed);
                }
            }
        }

        private void OnOpenFolderClick(object sender, EventArgs e)
        {
            try
            {
                string directory = _settings.OutputDirectory;
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }
                Process.Start("explorer.exe", "\"" + directory + "\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Loc.T("无法打开录音目录：\r\n") + ex.Message, "ASYSmic",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnUiTick(object sender, EventArgs e)
        {
            bool recording = _state == RecState.Recording;
            if (_state == RecState.Recording || _state == RecState.Paused)
            {
                Recorder rec = _recorder;
                if (rec != null)
                {
                    _timerLabel.Text = FormatTimer(rec.Elapsed);
                    if (recording)
                    {
                        _wave.PushLevel(rec.Level);
                    }
                }
            }
            UpdateMeters();
            UpdatePlaybackUi();
        }

        private void UpdateMeters()
        {
            Recorder rec = _recorder;
            double micTarget = rec != null ? RmsToDb(rec.MicRms) : -60.0;
            double sysTarget = rec != null ? RmsToDb(rec.SysRms) : -60.0;
            _micMeterDb = SmoothDb(_micMeterDb, micTarget);
            _micMeter.Value = DbToMeterValue(_micMeterDb);
            _micDbLabel.Text = FormatDb(_micMeterDb);
            _sysMeterDb = SmoothDb(_sysMeterDb, sysTarget);
            _sysMeter.Value = DbToMeterValue(_sysMeterDb);
            _sysDbLabel.Text = FormatDb(_sysMeterDb);
        }

        private static double RmsToDb(float rms)
        {
            if (rms <= 0.0005f)
            {
                return -60.0;
            }
            double db = 20.0 * Math.Log10(rms);
            if (db < -60.0)
            {
                db = -60.0;
            }
            else if (db > 0.0)
            {
                db = 0.0;
            }
            return db;
        }

        private static double SmoothDb(double current, double target)
        {
            if (target >= current)
            {
                return target;
            }
            double next = current - 1.5; // 每 60ms 衰减 1.5 dB（约 25 dB/s）
            return next < target ? target : next;
        }

        private static int DbToMeterValue(double db)
        {
            double v = (db + 60.0) / 60.0 * 600.0;
            if (v < 0.0)
            {
                v = 0.0;
            }
            else if (v > 600.0)
            {
                v = 600.0;
            }
            return (int)Math.Round(v);
        }

        private static string FormatDb(double db)
        {
            if (db <= -59.5)
            {
                return "—";
            }
            int value = (int)Math.Round(db);
            if (value > -1 && value < 0)
            {
                value = 0;
            }
            return value.ToString() + " dB";
        }

        private void UpdatePlaybackUi()
        {
            bool canPlay = _state == RecState.Idle && PlaybackMatchesLast();
            if (!canPlay)
            {
                if (_state == RecState.Idle)
                {
                    _playButton.Kind = IconKind.Play;
                }
                return;
            }

            TimeSpan duration = _playback.Duration;
            TimeSpan position = _playback.Position;
            _playButton.Kind = _playback.IsPlaying ? IconKind.Pause : IconKind.Play;
            _toolTip.SetToolTip(_playButton, _playback.IsPlaying ? Loc.T("暂停播放") : Loc.T("播放上一次录音"));

            if (_trackDragging)
            {
                return;
            }

            double fraction = duration.TotalMilliseconds > 0
                ? position.TotalMilliseconds / duration.TotalMilliseconds
                : 0.0;
            if (fraction < 0.0)
            {
                fraction = 0.0;
            }
            else if (fraction > 1.0)
            {
                fraction = 1.0;
            }
            int value = (int)Math.Round(fraction * 1000.0);
            if (_trackBar.Value != value)
            {
                _updatingTrack = true;
                try
                {
                    _trackBar.Value = value;
                }
                finally
                {
                    _updatingTrack = false;
                }
            }
            _playTimeLabel.Text = FormatShort(position) + " / " + FormatShort(duration);
        }

        private void OnRecordClick(object sender, EventArgs e)
        {
            if (_state == RecState.Idle)
            {
                StartRecording();
            }
            else if (_state == RecState.Recording || _state == RecState.Paused)
            {
                FinishRecording();
            }
        }

        private void StartRecording()
        {
            if (_playback != null && (_playback.IsPlaying || _playback.IsPaused))
            {
                _playback.Stop();
            }

            if (_recorder == null)
            {
                StartPreviewSession();
            }
            Recorder rec = _recorder;
            if (rec == null)
            {
                MessageBox.Show(this, Loc.T("无法开始录音：\r\n音频设备初始化失败。"), "ASYSmic",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                rec.BeginRecording();
                _state = RecState.Recording;
                _wave.Clear();
                _timerLabel.Text = "00:00:00.000";
                ApplyState();
                if (!string.IsNullOrEmpty(rec.LastWarning))
                {
                    MessageBox.Show(this, rec.LastWarning, "ASYSmic",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                _state = RecState.Idle;
                ApplyState();
                MessageBox.Show(this, Loc.T("无法开始录音：\r\n") + ex.Message, "ASYSmic",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnPauseClick(object sender, EventArgs e)
        {
            if (_recorder == null)
            {
                return;
            }
            if (_state == RecState.Recording)
            {
                _recorder.Pause();
                _state = RecState.Paused;
                _timerLabel.Text = FormatTimer(_recorder.Elapsed);
            }
            else if (_state == RecState.Paused)
            {
                _recorder.Resume();
                _state = RecState.Recording;
            }
            ApplyState();
        }

        private void OnRerecordClick(object sender, EventArgs e)
        {
            if (_recorder == null)
            {
                return;
            }
            DialogResult answer = MessageBox.Show(this,
                Loc.T("放弃当前这段录音并重新录制？\r\n已录制的内容将被删除。"),
                "ASYSmic", MessageBoxButtons.YesNo, MessageBoxIcon.None,
                MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes)
            {
                return;
            }

            try
            {
                _recorder.DiscardCurrent();
            }
            catch
            {
            }
            _state = RecState.Idle;
            ApplyState();
            StartRecording();
        }

        private async void FinishRecording()
        {
            Recorder rec = _recorder;
            if (rec == null)
            {
                return;
            }

            string outputPath = rec.OutputPath;
            string writePath = rec.WritePath;
            bool needsConversion = rec.NeedsConversion;
            Exception recError = null;
            try
            {
                rec.EndRecording();
                recError = rec.Error;
            }
            catch (Exception ex)
            {
                recError = ex;
            }
            _timerLabel.Text = FormatTimer(rec.Elapsed);

            if (!needsConversion)
            {
                if (File.Exists(outputPath))
                {
                    SetLastRecording(outputPath);
                }
                _state = RecState.Idle;
                ApplyState();
                if (recError != null)
                {
                    MessageBox.Show(this, Loc.T("录音过程中出现错误：\r\n") + recError.Message, "ASYSmic",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                return;
            }

            _state = RecState.Saving;
            ApplyState();
            AppSettings snapshot = _settings.Clone();
            Exception convertError = null;
            await Task.Run(delegate
            {
                try
                {
                    FormatConverter.Convert(writePath, outputPath, snapshot);
                }
                catch (Exception ex)
                {
                    convertError = ex;
                }
            });

            if (convertError == null && File.Exists(outputPath))
            {
                try
                {
                    if (File.Exists(writePath))
                    {
                        File.Delete(writePath);
                    }
                }
                catch
                {
                }
                SetLastRecording(outputPath);
            }
            else
            {
                // 转码失败：保留 WAV，避免丢录音。
                string fallback = Path.Combine(
                    snapshot.OutputDirectory,
                    Path.GetFileNameWithoutExtension(outputPath) + ".wav");
                try
                {
                    File.Copy(writePath, fallback, true);
                    if (File.Exists(writePath))
                    {
                        File.Delete(writePath);
                    }
                    SetLastRecording(fallback);
                }
                catch
                {
                }
                MessageBox.Show(this,
                    Loc.F(Loc.T("转码失败，已保留 WAV 文件：\r\n{0}\r\n\r\n{1}"), fallback,
                        convertError != null ? convertError.Message : Loc.T("未知错误")),
                    "ASYSmic", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            _state = RecState.Idle;
            ApplyState();
        }

        private void SetLastRecording(string path)
        {
            if (_playback != null)
            {
                _playback.CloseSource();
            }
            _lastPath = path;
            _settings.LastRecording = path;
            TrySaveSettings();
            UpdateLastRecordingUi();
        }

        private void OnPlayClick(object sender, EventArgs e)
        {
            string[] paths = GetLastPaths();
            if (paths.Length == 0)
            {
                return;
            }
            try
            {
                if (_playback == null)
                {
                    _playback = new Playback();
                }
                if (!PlaybackMatchesLast())
                {
                    _playback.Open(paths);
                }
                if (_playback.IsPlaying)
                {
                    _playback.Pause();
                }
                else
                {
                    _playback.Play();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Loc.T("无法播放录音：\r\n") + ex.Message, "ASYSmic",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            UpdatePlaybackUi();
        }

        private void OnVolumeChanged(object sender, EventArgs e)
        {
            int value = _volumeBar.Value;
            _volumeValueLabel.Text = value + "%";
            _settings.InputVolume = value;
            if (_recorder != null)
            {
                _recorder.SetInputGain(value);
            }
        }

        private void OnVolumeCommitted(object sender, MouseEventArgs e)
        {
            TrySaveSettings();
        }

        private void OnVolumeKeyUp(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Right ||
                e.KeyCode == Keys.PageUp || e.KeyCode == Keys.PageDown ||
                e.KeyCode == Keys.Home || e.KeyCode == Keys.End)
            {
                TrySaveSettings();
            }
        }

        private void OnSeekMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && _trackBar.Enabled)
            {
                _trackDragging = true;
            }
        }

        private void OnSeekMouseUp(object sender, MouseEventArgs e)
        {
            if (!_trackDragging)
            {
                return;
            }
            _trackDragging = false;
            ApplySeekFromTrackBar();
        }

        private void OnSeekKeyUp(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Right ||
                e.KeyCode == Keys.PageUp || e.KeyCode == Keys.PageDown ||
                e.KeyCode == Keys.Home || e.KeyCode == Keys.End)
            {
                ApplySeekFromTrackBar();
            }
        }

        private void OnSeekScroll(object sender, EventArgs e)
        {
            if (_updatingTrack || _playback == null || !_playback.HasSource)
            {
                return;
            }
            TimeSpan duration = _playback.Duration;
            TimeSpan preview = TimeSpan.FromTicks((long)(duration.Ticks * (_trackBar.Value / 1000.0)));
            _playTimeLabel.Text = FormatShort(preview) + " / " + FormatShort(duration);
        }

        private void ApplySeekFromTrackBar()
        {
            if (_playback != null && _playback.HasSource)
            {
                _playback.Seek(_trackBar.Value / 1000.0);
                UpdatePlaybackUi();
            }
        }

        private void CheckEncoderOnStartup()
        {
            if (_settings.FfmpegPromptDismissed)
            {
                return;
            }
            if (_settings.Format != AppSettings.FormatM4a && _settings.Format != AppSettings.FormatMp3)
            {
                return;
            }
            if (EncoderProbe.HasFfmpeg(_settings.FfmpegPath) || EncoderProbe.HasMediaFoundation())
            {
                return;
            }
            _settings.FfmpegPromptDismissed = true;
            TrySaveSettings();
            DialogResult answer = MessageBox.Show(this,
                Loc.T("当前系统没有可用的音频编码器（未找到 FFmpeg，Windows 自带的 Media Foundation 也不可用）。\r\n\r\n") +
                Loc.T("是否现在下载 FFmpeg（约 60MB）？也可在设置页手动指定 ffmpeg.exe 路径。"),
                "ASYSmic", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer == DialogResult.Yes)
            {
                OnSettingsClick(this, EventArgs.Empty);
            }
        }

        private void OnSettingsClick(object sender, EventArgs e)
        {
            if (_state != RecState.Idle)
            {
                return;
            }
            using (SettingsForm dialog = new SettingsForm(_settings))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK && dialog.Result != null)
                {
                    _settings = dialog.Result;
                    LoadDevices();
                    StartPreviewSession();
                    UpdateMeterStates();
                    bool hasLast = !string.IsNullOrEmpty(_settings.LastRecording) &&
                                   File.Exists(_settings.LastRecording);
                    _lastPath = hasLast ? _settings.LastRecording : "";
                    if (!hasLast && _playback != null)
                    {
                        _playback.CloseSource();
                    }
                    UpdateLastRecordingUi();
                    ApplyState();
                }
            }
        }

        private void OnFormClosingHandler(object sender, FormClosingEventArgs e)
        {
            if (_state == RecState.Saving)
            {
                e.Cancel = true;
                MessageBox.Show(this, Loc.T("正在保存录音，请稍候。"), "ASYSmic",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (_state == RecState.Recording || _state == RecState.Paused)
            {
                DialogResult answer = MessageBox.Show(this,
                    Loc.T("正在录音，退出前将结束并保存当前录音。\r\n确定退出吗？"),
                    "ASYSmic", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2);
                if (answer != DialogResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }

                Recorder rec = _recorder;
                if (rec != null)
                {
                    try
                    {
                        rec.EndRecording();
                    }
                    catch
                    {
                    }
                    string outPath = rec.OutputPath;
                    string writePath = rec.WritePath;
                    bool convert = rec.NeedsConversion;
                    if (!convert)
                    {
                        _lastPath = outPath;
                    }
                    else
                    {
                        try
                        {
                            FormatConverter.Convert(writePath, outPath, _settings);
                            _lastPath = outPath;
                            if (File.Exists(writePath))
                            {
                                File.Delete(writePath);
                            }
                        }
                        catch
                        {
                            _lastPath = writePath;
                        }
                    }
                    _settings.LastRecording = _lastPath;
                    TrySaveSettings();
                }
                _state = RecState.Idle;
            }

            if (_uiTimer != null)
            {
                _uiTimer.Stop();
            }
            if (_fastTimer != null)
            {
                _fastTimer.Stop();
            }
            if (_playback != null)
            {
                try
                {
                    _playback.Dispose();
                }
                catch
                {
                }
                _playback = null;
            }
            if (_recorder != null)
            {
                try
                {
                    _recorder.Dispose();
                }
                catch
                {
                }
                _recorder = null;
            }
        }

        private static string FormatTimer(TimeSpan t)
        {
            int hours = (int)t.TotalHours;
            return string.Format("{0:00}:{1:00}:{2:00}.{3:000}",
                hours, t.Minutes, t.Seconds, t.Milliseconds);
        }

        private static string FormatShort(TimeSpan t)
        {
            if (t.TotalHours >= 1.0)
            {
                return string.Format("{0:00}:{1:00}:{2:00}",
                    (int)t.TotalHours, t.Minutes, t.Seconds);
            }
            return string.Format("{0:00}:{1:00}", t.Minutes, t.Seconds);
        }
    }
}
