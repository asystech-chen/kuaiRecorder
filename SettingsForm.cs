using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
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
        private const int ControlX = 138;
        private const int ControlW = 320;
        private const int DesignWidth = 560;
        private const int DesignHeight = 588;

        private readonly AppSettings _source;
        private List<DeviceChoice> _inputs = new List<DeviceChoice>();
        private List<DeviceChoice> _outputs = new List<DeviceChoice>();
        private bool _initializing;
        private int _y = 20;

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
            Text = "设置";
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular);
            BackColor = SystemColors.Control;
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
            AddRow("录音设备", _inputCombo, 36);

            _micCheck = MakeCheckBox("录制麦克风");
            AddRow("麦克风", _micCheck, 32);

            _systemAudioCheck = MakeCheckBox("同时录制系统声音");
            _systemAudioCheck.CheckedChanged += OnAnyChanged;
            AddRow("系统声音", _systemAudioCheck, 32);

            _loopbackCombo = MakeCombo();
            foreach (DeviceChoice d in _outputs)
            {
                _loopbackCombo.Items.Add(d);
            }
            AddRow("系统声音设备", _loopbackCombo, 36);

            _noiseCheck = MakeCheckBox("启用降噪（仅麦克风）");
            _noiseCheck.CheckedChanged += OnAnyChanged;
            AddRow("降噪", _noiseCheck, 32);

            _noiseLevelCombo = MakeCombo();
            _noiseLevelCombo.Items.Add(new ChoiceItem { Value = "0", Label = "弱（-10 dB）" });
            _noiseLevelCombo.Items.Add(new ChoiceItem { Value = "1", Label = "中（-18 dB）" });
            _noiseLevelCombo.Items.Add(new ChoiceItem { Value = "2", Label = "强（-28 dB）" });
            AddRow("降噪强度", _noiseLevelCombo, 36);

            // 输出目录：文本框 + 浏览按钮
            Label dirLabel = MakeRowLabel("输出目录");
            dirLabel.Location = new Point(LabelX, _y + 4);
            Controls.Add(dirLabel);

            _outputDirBox = new TextBox();
            _outputDirBox.Location = new Point(ControlX, _y + 1);
            _outputDirBox.Size = new Size(232, 26);
            Controls.Add(_outputDirBox);

            _browseButton = MakeButton("浏览…");
            _browseButton.Location = new Point(ControlX + 240, _y);
            _browseButton.Size = new Size(80, 30);
            _browseButton.Click += OnBrowseClick;
            Controls.Add(_browseButton);
            _y += 38;

            _namingCombo = MakeCombo();
            _namingCombo.Items.Add(new ChoiceItem
            {
                Value = AppSettings.NamingNumber,
                Label = "自动编号（asysmic_001、asysmic_002…）"
            });
            _namingCombo.Items.Add(new ChoiceItem
            {
                Value = AppSettings.NamingTime,
                Label = "日期时间（asysmic_2026-12-15_20-30-00）"
            });
            AddRow("文件命名", _namingCombo, 36);

            _formatCombo = MakeCombo();
            _formatCombo.Items.Add(new ChoiceItem { Value = AppSettings.FormatWav, Label = "WAV（无损）" });
            _formatCombo.Items.Add(new ChoiceItem { Value = AppSettings.FormatM4a, Label = "M4A（AAC）" });
            _formatCombo.Items.Add(new ChoiceItem { Value = AppSettings.FormatMp3, Label = "MP3" });
            _formatCombo.SelectedIndexChanged += OnAnyChanged;
            AddRow("输出格式", _formatCombo, 36);

            _sampleRateCombo = MakeCombo();
            _sampleRateCombo.Items.Add(new ChoiceItem { Value = "48000", Label = "48000 Hz" });
            _sampleRateCombo.Items.Add(new ChoiceItem { Value = "44100", Label = "44100 Hz" });
            AddRow("采样率", _sampleRateCombo, 36);

            _channelsCombo = MakeCombo();
            _channelsCombo.Items.Add(new ChoiceItem { Value = "2", Label = "立体声（2 声道）" });
            _channelsCombo.Items.Add(new ChoiceItem { Value = "1", Label = "单声道" });
            AddRow("声道", _channelsCombo, 36);

            _bitDepthCombo = MakeCombo();
            _bitDepthCombo.Items.Add(new ChoiceItem { Value = "16", Label = "16 位" });
            _bitDepthCombo.Items.Add(new ChoiceItem { Value = "24", Label = "24 位" });
            AddRow("位深（WAV）", _bitDepthCombo, 36);

            _bitRateCombo = MakeCombo();
            _bitRateCombo.Items.Add(new ChoiceItem { Value = "128", Label = "128 kbps" });
            _bitRateCombo.Items.Add(new ChoiceItem { Value = "192", Label = "192 kbps" });
            _bitRateCombo.Items.Add(new ChoiceItem { Value = "256", Label = "256 kbps" });
            _bitRateCombo.Items.Add(new ChoiceItem { Value = "320", Label = "320 kbps" });
            AddRow("码率（M4A/MP3）", _bitRateCombo, 36);

            Label hint = new Label();
            hint.AutoSize = false;
            hint.Location = new Point(LabelX, _y);
            hint.Size = new Size(514, 40);
            hint.ForeColor = SystemColors.GrayText;
            hint.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular);
            hint.Text = "WAV 为无损 PCM；M4A / MP3 在停止录音后用 Windows 自带的编码器转换。\r\n" +
                        "设置保存在 %APPDATA%\\AsysMic\\settings.ini。";
            Controls.Add(hint);

            _resetButton = MakeButton("恢复出厂设置");
            _resetButton.Location = new Point(LabelX, 532);
            _resetButton.Size = new Size(128, 32);
            _resetButton.Click += OnResetClick;
            Controls.Add(_resetButton);

            _cancelButton = MakeButton("取消");
            _cancelButton.Location = new Point(348, 532);
            _cancelButton.Size = new Size(86, 32);
            _cancelButton.Click += OnCancelClick;
            Controls.Add(_cancelButton);

            _saveButton = MakeButton("保存");
            _saveButton.Location = new Point(442, 532);
            _saveButton.Size = new Size(92, 32);
            _saveButton.Click += OnSaveClick;
            Controls.Add(_saveButton);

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
                dialog.Description = "选择录音输出目录";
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
                "恢复出厂设置？\r\n将把本页所有设置重置为默认值（不会删除已有录音文件）。",
                "恢复出厂设置", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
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
            }
            finally
            {
                _initializing = false;
            }
            UpdateEnabledStates();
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
                MessageBox.Show(this, "请填写输出目录。", "设置",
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
                MessageBox.Show(this, "无法创建输出目录：\r\n" + ex.Message, "设置",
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
            s.LastRecording = _source.LastRecording;

            try
            {
                s.Save();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "无法保存设置：\r\n" + ex.Message, "设置",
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
            label.ForeColor = SystemColors.ControlText;
            return label;
        }

        private static ComboBox MakeCombo()
        {
            ComboBox combo = new ComboBox();
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.FlatStyle = FlatStyle.System;
            combo.IntegralHeight = false;
            combo.DropDownHeight = 260;
            return combo;
        }

        private static CheckBox MakeCheckBox(string text)
        {
            CheckBox check = new CheckBox();
            check.Text = text;
            check.AutoSize = true;
            check.BackColor = Color.Transparent;
            return check;
        }

        private static Button MakeButton(string text)
        {
            Button button = new Button();
            button.Text = text;
            button.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular);
            button.UseVisualStyleBackColor = true;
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
