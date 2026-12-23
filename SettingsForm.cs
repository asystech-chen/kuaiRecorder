using AsysCommon.FFmpeg;
using AsysCommon.UI;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AsysMic
{
    internal sealed class ChoiceItem
    {
        public string Value;
        public string Label;

        public override string ToString()
        {
            return Label;
        }
    }

    internal sealed class SettingsForm : Form
    {
        private const int LabelX = 22;
        private const int ControlX = 158;
        private const int ControlW = 300;
        private const int DesignWidth = 560;
        private const int DesignHeight = 706;

        private readonly AppSettings _source;
        private List<DeviceChoice> _inputs = new List<DeviceChoice>();
        private List<DeviceChoice> _outputs = new List<DeviceChoice>();
        private bool _initializing;
        private bool _downloading;
        private int _y = 20;
        private TextBox _ffmpegBox;
        private ComboBox _languageCombo;
        private Button _ffmpegDownloadButton;
        private Label _ffmpegStatus;

        private ComboBox _inputCombo;
        private CheckBox _micCheck;
        private CheckBox _systemAudioCheck;
        private ComboBox _loopbackCombo;
        private CheckBox _noiseCheck;
        private ComboBox _noiseLevelCombo;
        private TextBox _outputDirBox;
        private Button _browseButton;
        private ComboBox _namingCombo;
        private ComboBox _formatCombo;
        private ComboBox _sampleRateCombo;
        private ComboBox _channelsCombo;
        private ComboBox _bitDepthCombo;
        private ComboBox _bitRateCombo;
        private Button _resetButton;
        private Button _cancelButton;
        private Button _saveButton;

        public AppSettings Result { get; private set; }

        public SettingsForm(AppSettings source)
        {
            _source = source.Clone();

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = Loc.T("设置");
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular);
            BackColor = Theme.FormBack;
            ForeColor = Theme.TextColor;
            Icon appIcon = AppIcon.Get();
            if (appIcon != null)
            {
                Icon = appIcon;
            }
            ClientSize = new Size(DesignWidth, DesignHeight);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScroll = true;

            LoadDeviceLists();
            BuildUi();
            LoadValues();

            Shown += delegate
            {
                DpiHelper.ScaleFormIfNeeded(this, new Size(DesignWidth, DesignHeight));
            };
        }

        private void LoadDeviceLists()
        {
            _inputs = AudioDevices.GetInputs();
            _outputs = AudioDevices.GetOutputs();
        }

        private void BuildUi()
        {
            _inputCombo = MakeCombo();
            foreach (DeviceChoice d in _inputs)
            {
                _inputCombo.Items.Add(d);
            }
            AddRow(Loc.T("录音设备"), _inputCombo, 36);

            _micCheck = MakeCheckBox(Loc.T("录制麦克风"));
            AddRow(Loc.T("麦克风"), _micCheck, 32);

            _systemAudioCheck = MakeCheckBox(Loc.T("同时录制系统声音"));
            _systemAudioCheck.CheckedChanged += OnAnyChanged;
            AddRow(Loc.T("系统声音"), _systemAudioCheck, 32);

            _loopbackCombo = MakeCombo();
            foreach (DeviceChoice d in _outputs)
            {
                _loopbackCombo.Items.Add(d);
            }
            AddRow(Loc.T("系统声音设备"), _loopbackCombo, 36);

            _noiseCheck = MakeCheckBox(Loc.T("启用降噪（仅麦克风）"));
            _noiseCheck.CheckedChanged += OnAnyChanged;
            AddRow(Loc.T("降噪"), _noiseCheck, 32);

            _noiseLevelCombo = MakeCombo();
            _noiseLevelCombo.Items.Add(new ChoiceItem { Value = "0", Label = Loc.T("弱（-10 dB）") });
            _noiseLevelCombo.Items.Add(new ChoiceItem { Value = "1", Label = Loc.T("中（-18 dB）") });
            _noiseLevelCombo.Items.Add(new ChoiceItem { Value = "2", Label = Loc.T("强（-28 dB）") });
            AddRow(Loc.T("降噪强度"), _noiseLevelCombo, 36);

            // 输出目录：文本框 + 浏览按钮
            Label dirLabel = MakeRowLabel(Loc.T("输出目录"));
            dirLabel.Location = new Point(LabelX, _y + 4);
            Controls.Add(dirLabel);

            _outputDirBox = new TextBox();
            UiStyle.TextBox(_outputDirBox);
            _outputDirBox.Location = new Point(ControlX, _y + 1);
            _outputDirBox.Size = new Size(232, 26);
            Controls.Add(_outputDirBox);

            _browseButton = MakeButton(Loc.T("浏览…"));
            _browseButton.Location = new Point(ControlX + 240, _y);
            _browseButton.Size = new Size(80, 30);
            _browseButton.Click += OnBrowseClick;
            Controls.Add(_browseButton);
            _y += 38;

            _namingCombo = MakeCombo();
            _namingCombo.Items.Add(new ChoiceItem
            {
                Value = AppSettings.NamingNumber,
                Label = Loc.T("自动编号（asysmic_001、asysmic_002…）")
            });
            _namingCombo.Items.Add(new ChoiceItem
            {
                Value = AppSettings.NamingTime,
                Label = Loc.T("日期时间（asysmic_2026-12-15_20-30-00）")
            });
            AddRow(Loc.T("文件命名"), _namingCombo, 36);

            _formatCombo = MakeCombo();
            _formatCombo.Items.Add(new ChoiceItem { Value = AppSettings.FormatWav, Label = Loc.T("WAV（无损）") });
            _formatCombo.Items.Add(new ChoiceItem { Value = AppSettings.FormatM4a, Label = "M4A（AAC）" });
            _formatCombo.Items.Add(new ChoiceItem { Value = AppSettings.FormatMp3, Label = "MP3" });
            _formatCombo.SelectedIndexChanged += OnAnyChanged;
            AddRow(Loc.T("输出格式"), _formatCombo, 36);

            _sampleRateCombo = MakeCombo();
            _sampleRateCombo.Items.Add(new ChoiceItem { Value = "48000", Label = "48000 Hz" });
            _sampleRateCombo.Items.Add(new ChoiceItem { Value = "44100", Label = "44100 Hz" });
            AddRow(Loc.T("采样率"), _sampleRateCombo, 36);

            _channelsCombo = MakeCombo();
            _channelsCombo.Items.Add(new ChoiceItem { Value = "2", Label = Loc.T("立体声（2 声道）") });
            _channelsCombo.Items.Add(new ChoiceItem { Value = "1", Label = Loc.T("单声道") });
            AddRow(Loc.T("声道"), _channelsCombo, 36);

            _bitDepthCombo = MakeCombo();
            _bitDepthCombo.Items.Add(new ChoiceItem { Value = "16", Label = Loc.T("16 位") });
            _bitDepthCombo.Items.Add(new ChoiceItem { Value = "24", Label = Loc.T("24 位") });
            AddRow(Loc.T("位深（WAV）"), _bitDepthCombo, 36);

            _bitRateCombo = MakeCombo();
            _bitRateCombo.Items.Add(new ChoiceItem { Value = "128", Label = "128 kbps" });
            _bitRateCombo.Items.Add(new ChoiceItem { Value = "192", Label = "192 kbps" });
            _bitRateCombo.Items.Add(new ChoiceItem { Value = "256", Label = "256 kbps" });
            _bitRateCombo.Items.Add(new ChoiceItem { Value = "320", Label = "320 kbps" });
            AddRow(Loc.T("码率（M4A/MP3）"), _bitRateCombo, 36);

            Label hint = new Label();
            hint.AutoSize = false;
            hint.Location = new Point(LabelX, _y);
            hint.Size = new Size(514, 40);
            hint.ForeColor = Theme.MutedText;
            hint.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular);
            hint.Text = Loc.T("WAV 为无损 PCM；M4A / MP3 在停止录音后转换：优先用 FFmpeg，\r\n") +
                        Loc.T("未配置时用 Windows 自带的 Media Foundation 编码器。");
            Controls.Add(hint);

            // FFmpeg 路径（可选）
            Label ffmpegLabel = new Label();
            ffmpegLabel.Text = "FFmpeg";
            ffmpegLabel.AutoSize = true;
            ffmpegLabel.Location = new Point(LabelX, 512);
            Controls.Add(ffmpegLabel);

            _ffmpegBox = new TextBox();
            UiStyle.TextBox(_ffmpegBox);
            _ffmpegBox.Location = new Point(ControlX, 509);
            _ffmpegBox.Size = new Size(190, 26);
            Controls.Add(_ffmpegBox);

            Button ffmpegPick = MakeButton(Loc.T("浏览…"));
            ffmpegPick.Location = new Point(ControlX + 196, 507);
            ffmpegPick.Size = new Size(72, 30);
            ffmpegPick.Click += OnFfmpegBrowseClick;
            Controls.Add(ffmpegPick);

            _ffmpegDownloadButton = MakeButton(Loc.T("下载 FFmpeg"));
            _ffmpegDownloadButton.Location = new Point(ControlX + 272, 507);
            _ffmpegDownloadButton.Size = new Size(104, 30);
            _ffmpegDownloadButton.Click += async delegate { await DownloadFfmpegAsync(); };
            Controls.Add(_ffmpegDownloadButton);

            _ffmpegStatus = new Label();
            _ffmpegStatus.AutoSize = false;
            _ffmpegStatus.Location = new Point(ControlX, 544);
            _ffmpegStatus.Size = new Size(480, 34);
            _ffmpegStatus.ForeColor = Theme.MutedText;
            _ffmpegStatus.AutoEllipsis = true;
            _ffmpegStatus.Text = Loc.T("未指定时自动查找程序目录和 PATH。");
            Controls.Add(_ffmpegStatus);

            Label languageLabel = MakeRowLabel(Loc.T("语言"));
            languageLabel.Location = new Point(LabelX, 608);
            Controls.Add(languageLabel);

            _languageCombo = MakeCombo();
            _languageCombo.Location = new Point(ControlX, 604);
            _languageCombo.Size = new Size(180, 27);
            foreach (string code in Loc.LanguageCodes)
            {
                _languageCombo.Items.Add(new ChoiceItem { Value = code, Label = Loc.LanguageDisplay(code) });
            }
            Controls.Add(_languageCombo);

            Label languageHint = new Label();
            languageHint.Text = Loc.T("重启后生效");
            languageHint.AutoSize = true;
            languageHint.ForeColor = Theme.MutedText;
            languageHint.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular);
            languageHint.Location = new Point(ControlX + 190, 610);
            Controls.Add(languageHint);

            _resetButton = MakeButton(Loc.T("恢复出厂设置"));
            _resetButton.Location = new Point(LabelX, 648);
            _resetButton.Size = new Size(128, 32);
            _resetButton.Click += OnResetClick;
            Controls.Add(_resetButton);

            _cancelButton = MakeButton(Loc.T("取消"));
            _cancelButton.Location = new Point(348, 648);
            _cancelButton.Size = new Size(86, 32);
            _cancelButton.Click += OnCancelClick;
            Controls.Add(_cancelButton);

            _saveButton = MakeButton(Loc.T("保存"));
            _saveButton.Location = new Point(442, 648);
            _saveButton.Size = new Size(92, 32);
            _saveButton.Click += OnSaveClick;
            Controls.Add(_saveButton);

            Label copyright = new Label();
            copyright.Text = "ASYSmic " + GetVersion() + Loc.T(" · © 2026 ASYS科技 版权所有");
            copyright.AutoSize = true;
            copyright.ForeColor = Theme.MutedText;
            copyright.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular);
            copyright.Location = new Point(LabelX, 686);
            Controls.Add(copyright);

            AcceptButton = _saveButton;
            CancelButton = _cancelButton;
        }

        private void LoadValues()
        {
            _initializing = true;
            try
            {
                if (_inputs.Count > 0)
                {
                    _inputCombo.SelectedIndex = FindDeviceIndex(_inputs,
                        _source.InputDeviceId, _source.InputDeviceName);
                }
                _micCheck.Checked = _source.RecordMicrophone;
                _systemAudioCheck.Checked = _source.RecordSystemAudio;
                if (_outputs.Count > 0)
                {
                    _loopbackCombo.SelectedIndex = FindDeviceIndex(_outputs,
                        _source.LoopbackDeviceId, _source.LoopbackDeviceName);
                }
                _noiseCheck.Checked = _source.NoiseReduction;
                _noiseLevelCombo.SelectedIndex = Math.Max(0, Math.Min(2, _source.NoiseLevelIndex));
                _outputDirBox.Text = _source.OutputDirectory;
                SelectByValue(_namingCombo, _source.NamingMode);
                SelectByValue(_formatCombo, _source.Format);
                SelectByValue(_sampleRateCombo, _source.SampleRate.ToString());
                SelectByValue(_channelsCombo, _source.Channels.ToString());
                SelectByValue(_bitDepthCombo, _source.BitDepth.ToString());
                SelectByValue(_bitRateCombo, _source.BitRateKbps.ToString());
                _ffmpegBox.Text = _source.FfmpegPath;
                SelectByValue(_languageCombo, _source.Language);
                UpdateFfmpegStatus();
            }
            finally
            {
                _initializing = false;
            }
            UpdateEnabledStates();
        }

        private void OnAnyChanged(object sender, EventArgs e)
        {
            UpdateEnabledStates();
        }

        private void UpdateEnabledStates()
        {
            if (_initializing)
            {
                return;
            }
            _loopbackCombo.Enabled = _systemAudioCheck.Checked;
            _noiseLevelCombo.Enabled = _noiseCheck.Checked;
            string format = GetSelectedValue(_formatCombo, AppSettings.FormatWav);
            _bitDepthCombo.Enabled = format == AppSettings.FormatWav;
            _bitRateCombo.Enabled = format != AppSettings.FormatWav;
        }

        private void OnBrowseClick(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = Loc.T("选择录音输出目录");
                dialog.ShowNewFolderButton = true;
                if (Directory.Exists(_outputDirBox.Text))
                {
                    dialog.SelectedPath = _outputDirBox.Text;
                }
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    _outputDirBox.Text = dialog.SelectedPath;
                }
            }
        }

        private void OnResetClick(object sender, EventArgs e)
        {
            DialogResult answer = MessageBox.Show(this,
                Loc.T("恢复出厂设置？\r\n将把本页所有设置重置为默认值（不会删除已有录音文件）。"),
                Loc.T("恢复出厂设置"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes)
            {
                return;
            }

            AppSettings defaults = AppSettings.CreateDefault();
            _initializing = true;
            try
            {
                if (_inputs.Count > 0)
                {
                    _inputCombo.SelectedIndex = FindDefaultIndex(_inputs);
                }
                _micCheck.Checked = true;
                _systemAudioCheck.Checked = false;
                if (_outputs.Count > 0)
                {
                    _loopbackCombo.SelectedIndex = FindDefaultIndex(_outputs);
                }
                _noiseCheck.Checked = false;
                _noiseLevelCombo.SelectedIndex = 1;
                _outputDirBox.Text = defaults.OutputDirectory;
                SelectByValue(_namingCombo, defaults.NamingMode);
                SelectByValue(_formatCombo, defaults.Format);
                SelectByValue(_sampleRateCombo, defaults.SampleRate.ToString());
                SelectByValue(_channelsCombo, defaults.Channels.ToString());
                SelectByValue(_bitDepthCombo, defaults.BitDepth.ToString());
                SelectByValue(_bitRateCombo, defaults.BitRateKbps.ToString());
                _ffmpegBox.Text = "";
                UpdateFfmpegStatus();
            }
            finally
            {
                _initializing = false;
            }
            UpdateEnabledStates();
        }

        private void OnFfmpegBrowseClick(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Filter = Loc.T("ffmpeg.exe|ffmpeg.exe|所有文件|*.*");
                dialog.Title = Loc.T("选择 ffmpeg.exe");
                string current = _ffmpegBox.Text.Trim();
                if (current.Length > 0 && File.Exists(current))
                {
                    dialog.FileName = current;
                }
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    _ffmpegBox.Text = dialog.FileName;
                    UpdateFfmpegStatus();
                }
            }
        }

        private void UpdateFfmpegStatus()
        {
            string ffmpeg = FfmpegLocator.Find(_ffmpegBox.Text.Trim());
            if (ffmpeg != null)
            {
                _ffmpegStatus.Text = Loc.T("已找到：") + ffmpeg;
            }
            else if (EncoderProbe.HasMediaFoundation())
            {
                _ffmpegStatus.Text = Loc.T("未找到 ffmpeg.exe；将使用 Windows 自带的 Media Foundation（Windows N 版需下载 FFmpeg）。");
            }
            else
            {
                _ffmpegStatus.Text = Loc.T("未找到 ffmpeg.exe，且系统 Media Foundation 不可用，M4A/MP3 将无法转码。");
            }
        }

        private async Task DownloadFfmpegAsync()
        {
            if (_downloading)
            {
                return;
            }
            DialogResult confirm = MessageBox.Show(this,
                Loc.T("将从网络下载 FFmpeg（LGPL，约 60MB）并解压到：\r\n") +
                FfmpegDownloader.InstallDirectory +
                Loc.T("\r\n\r\n是否继续？"),
                Loc.T("下载 FFmpeg"), MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes)
            {
                return;
            }

            _downloading = true;
            _ffmpegDownloadButton.Enabled = false;
            _ffmpegDownloadButton.Text = Loc.T("下载中…");
            _ffmpegStatus.Text = Loc.T("正在连接下载源…");
            try
            {
                Progress<DownloadProgressInfo> progress = new Progress<DownloadProgressInfo>(
                    delegate(DownloadProgressInfo info)
                    {
                        if (_downloading)
                        {
                            int percent = info.Total > 0
                                ? (int)Math.Max(0, Math.Min(100, info.Received * 100 / info.Total))
                                : 0;
                            _ffmpegStatus.Text = string.Format(
                                "{0}  {1:0.0} / {2:0.0} MB（{3}%）",
                                info.SourceName,
                                info.Received / 1048576.0,
                                info.Total / 1048576.0,
                                percent);
                        }
                    });
                string installed = await FfmpegDownloader.DownloadBestAsync(progress, CancellationToken.None);
                _ffmpegBox.Text = installed;
                UpdateFfmpegStatus();
                MessageBox.Show(this, Loc.T("FFmpeg 下载完成：\r\n") + installed, "ASYSmic",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _ffmpegStatus.Text = Loc.T("下载失败");
                MessageBox.Show(this, Loc.T("FFmpeg 下载失败：\r\n") + ex.Message, "ASYSmic",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _downloading = false;
                _ffmpegDownloadButton.Enabled = true;
                _ffmpegDownloadButton.Text = Loc.T("下载 FFmpeg");
            }
        }

        private static string GetVersion()
        {
            try { return System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString(3); }
            catch { return "0.1.0"; }
        }

        private void OnCancelClick(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void OnSaveClick(object sender, EventArgs e)
        {
            string dir = _outputDirBox.Text.Trim();
            if (dir.Length == 0)
            {
                MessageBox.Show(this, Loc.T("请填写输出目录。"), "ASYSmic",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _outputDirBox.Focus();
                return;
            }
            try
            {
                Directory.CreateDirectory(dir);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Loc.T("无法创建输出目录：\r\n") + ex.Message, "ASYSmic",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            AppSettings s = _source.Clone();
            DeviceChoice input = _inputCombo.SelectedItem as DeviceChoice;
            if (input != null)
            {
                s.InputDeviceId = input.Id;
                s.InputDeviceName = input.RawName;
            }
            s.RecordMicrophone = _micCheck.Checked;
            s.RecordSystemAudio = _systemAudioCheck.Checked;
            DeviceChoice loopback = _loopbackCombo.SelectedItem as DeviceChoice;
            if (loopback != null)
            {
                s.LoopbackDeviceId = loopback.Id;
                s.LoopbackDeviceName = loopback.RawName;
            }
            s.NoiseReduction = _noiseCheck.Checked;
            s.NoiseLevelIndex = Math.Max(0, _noiseLevelCombo.SelectedIndex);
            s.OutputDirectory = dir;
            s.Format = GetSelectedValue(_formatCombo, AppSettings.FormatWav);
            s.NamingMode = GetSelectedValue(_namingCombo, AppSettings.NamingNumber);
            s.SampleRate = ParseInt(GetSelectedValue(_sampleRateCombo, "48000"), 48000);
            s.Channels = ParseInt(GetSelectedValue(_channelsCombo, "2"), 2);
            s.BitDepth = ParseInt(GetSelectedValue(_bitDepthCombo, "16"), 16);
            s.BitRateKbps = ParseInt(GetSelectedValue(_bitRateCombo, "192"), 192);
            s.FfmpegPath = _ffmpegBox.Text.Trim();
            s.LastRecording = _source.LastRecording;
            s.Language = GetSelectedValue(_languageCombo, "auto");

            try
            {
                s.Save();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Loc.T("无法保存设置：\r\n") + ex.Message, "ASYSmic",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Result = s;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void AddRow(string labelText, Control control, int height)
        {
            Label label = MakeRowLabel(labelText);
            label.Location = new Point(LabelX, _y + 4);
            Controls.Add(label);

            control.Location = new Point(ControlX, _y);
            control.Width = ControlW;
            Controls.Add(control);
            _y += height;
        }

        private static Label MakeRowLabel(string text)
        {
            Label label = new Label();
            label.Text = text;
            label.AutoSize = false;
            label.Size = new Size(110, 22);
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.ForeColor = Theme.TextColor;
            return label;
        }

        private static ComboBox MakeCombo()
        {
            ComboBox combo = new ComboBox();
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.FlatStyle = FlatStyle.System;
            combo.IntegralHeight = false;
            combo.DropDownHeight = 260;
            UiStyle.Combo(combo);
            return combo;
        }

        private static CheckBox MakeCheckBox(string text)
        {
            CheckBox check = new CheckBox();
            check.Text = text;
            check.AutoSize = true;
            check.BackColor = Color.Transparent;
            UiStyle.Check(check, Theme.FormBack);
            return check;
        }

        private static Button MakeButton(string text)
        {
            Button button = new Button();
            button.Text = text;
            button.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular);
            UiStyle.Button(button);
            return button;
        }

        private static int FindDeviceIndex(List<DeviceChoice> devices, string id, string name)
        {
            for (int i = 0; i < devices.Count; i++)
            {
                if (!string.IsNullOrEmpty(id) && devices[i].Id == id)
                {
                    return i;
                }
            }
            if (!string.IsNullOrEmpty(name))
            {
                for (int i = 0; i < devices.Count; i++)
                {
                    if (devices[i].RawName == name)
                    {
                        return i;
                    }
                }
            }
            return FindDefaultIndex(devices);
        }

        private static int FindDefaultIndex(List<DeviceChoice> devices)
        {
            for (int i = 0; i < devices.Count; i++)
            {
                if (devices[i].IsDefault)
                {
                    return i;
                }
            }
            return 0;
        }

        private static void SelectByValue(ComboBox combo, string value)
        {
            for (int i = 0; i < combo.Items.Count; i++)
            {
                ChoiceItem item = combo.Items[i] as ChoiceItem;
                if (item != null && item.Value == value)
                {
                    combo.SelectedIndex = i;
                    return;
                }
            }
            if (combo.Items.Count > 0)
            {
                combo.SelectedIndex = 0;
            }
        }

        private static string GetSelectedValue(ComboBox combo, string fallback)
        {
            ChoiceItem item = combo.SelectedItem as ChoiceItem;
            return item != null ? item.Value : fallback;
        }

        private static int ParseInt(string value, int fallback)
        {
            int n;
            return int.TryParse(value, out n) ? n : fallback;
        }
    }
}
