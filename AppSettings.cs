using System;
using System.IO;
using System.Text;

namespace AsysMic
{
    /// <summary>
    /// 应用设置。保存在 %APPDATA%\AsysMic\settings.ini。
    /// </summary>
    internal sealed class AppSettings
    {
        public const string FormatWav = "wav";
        public const string FormatM4a = "m4a";
        public const string FormatMp3 = "mp3";
        public const string NamingNumber = "number";
        public const string NamingTime = "time";

        public bool RecordMicrophone = true;
        public string InputDeviceId = "";
        public string InputDeviceName = "";
        public bool RecordSystemAudio = false;
        public string LoopbackDeviceId = "";
        public string LoopbackDeviceName = "";
        public bool NoiseReduction = false;
        public int NoiseLevelIndex = 1; // 0 弱 / 1 中 / 2 强
        public string OutputDirectory = "";
        public string Format = FormatWav;
        public string NamingMode = NamingNumber; // number 自动编号 / time 日期时间
        public int InputVolume = 100; // 麦克风音量（百分比，0-200）
        public int SampleRate = 48000;
        public int Channels = 2;
        public int BitDepth = 16;
        public int BitRateKbps = 192;
        public string FfmpegPath = "";
        public bool FfmpegPromptDismissed = false;
        public string LastRecording = "";
        public string Language = "auto"; // auto / zh-CN / zh-TW / en

        public static string SettingsDirectory
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "AsysMic");
            }
        }

        public static string SettingsPath
        {
            get { return Path.Combine(SettingsDirectory, "settings.ini"); }
        }

        public static AppSettings CreateDefault()
        {
            AppSettings s = new AppSettings();
            string music = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
            if (string.IsNullOrEmpty(music))
            {
                music = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            }
            s.OutputDirectory = Path.Combine(music, "asysmic");
            return s;
        }

        public AppSettings Clone()
        {
            return (AppSettings)MemberwiseClone();
        }

        public static AppSettings Load()
        {
            AppSettings s = CreateDefault();
            try
            {
                if (!File.Exists(SettingsPath))
                {
                    return s;
                }

                string[] lines = File.ReadAllLines(SettingsPath, Encoding.UTF8);
                foreach (string raw in lines)
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#") || line.StartsWith("["))
                    {
                        continue;
                    }
                    int eq = line.IndexOf('=');
                    if (eq <= 0)
                    {
                        continue;
                    }
                    string key = line.Substring(0, eq).Trim();
                    string value = line.Substring(eq + 1).Trim();
                    switch (key)
                    {
                        case "record_microphone": s.RecordMicrophone = ParseBool(value); break;
                        case "input_device_id": s.InputDeviceId = value; break;
                        case "input_device_name": s.InputDeviceName = value; break;
                        case "record_system_audio": s.RecordSystemAudio = ParseBool(value); break;
                        case "loopback_device_id": s.LoopbackDeviceId = value; break;
                        case "loopback_device_name": s.LoopbackDeviceName = value; break;
                        case "noise_reduction": s.NoiseReduction = ParseBool(value); break;
                        case "noise_level": s.NoiseLevelIndex = ParseInt(value, 1); break;
                        case "output_directory": s.OutputDirectory = value; break;
                        case "format": s.Format = value.ToLowerInvariant(); break;
                        case "naming_mode": s.NamingMode = value.ToLowerInvariant(); break;
                        case "input_volume": s.InputVolume = ParseInt(value, 100); break;
                        case "sample_rate": s.SampleRate = ParseInt(value, 48000); break;
                        case "channels": s.Channels = ParseInt(value, 2); break;
                        case "bit_depth": s.BitDepth = ParseInt(value, 16); break;
                        case "bit_rate_kbps": s.BitRateKbps = ParseInt(value, 192); break;
                        case "ffmpeg_path": s.FfmpegPath = value; break;
                        case "ffmpeg_prompt_dismissed": s.FfmpegPromptDismissed = ParseBool(value); break;
                        case "last_recording": s.LastRecording = value; break;
                        case "language": s.Language = value; break;
                    }
                }
            }
            catch
            {
                // 配置损坏时退回默认值。
            }
            s.Normalize();
            return s;
        }

        public void Save()
        {
            Directory.CreateDirectory(SettingsDirectory);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# AsysMic 设置");
            sb.AppendLine("[quickrec]");
            Append(sb, "record_microphone", RecordMicrophone ? "1" : "0");
            Append(sb, "input_device_id", InputDeviceId);
            Append(sb, "input_device_name", InputDeviceName);
            Append(sb, "record_system_audio", RecordSystemAudio ? "1" : "0");
            Append(sb, "loopback_device_id", LoopbackDeviceId);
            Append(sb, "loopback_device_name", LoopbackDeviceName);
            Append(sb, "noise_reduction", NoiseReduction ? "1" : "0");
            Append(sb, "noise_level", NoiseLevelIndex.ToString());
            Append(sb, "output_directory", OutputDirectory);
            Append(sb, "format", Format);
            Append(sb, "naming_mode", NamingMode);
            Append(sb, "input_volume", InputVolume.ToString());
            Append(sb, "sample_rate", SampleRate.ToString());
            Append(sb, "channels", Channels.ToString());
            Append(sb, "bit_depth", BitDepth.ToString());
            Append(sb, "bit_rate_kbps", BitRateKbps.ToString());
            Append(sb, "ffmpeg_path", FfmpegPath);
            Append(sb, "ffmpeg_prompt_dismissed", FfmpegPromptDismissed ? "1" : "0");
            Append(sb, "last_recording", LastRecording);
            Append(sb, "language", Language);

            string tmp = SettingsPath + ".tmp";
            File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
            File.Copy(tmp, SettingsPath, true);
            File.Delete(tmp);
        }

        public static string FormatLabel(string format)
        {
            switch (format)
            {
                case FormatM4a: return "M4A (AAC)";
                case FormatMp3: return "MP3";
                default: return "WAV";
            }
        }

        public static string FormatExtension(string format)
        {
            switch (format)
            {
                case FormatM4a: return ".m4a";
                case FormatMp3: return ".mp3";
                default: return ".wav";
            }
        }

        private void Normalize()
        {
            if (Format != FormatM4a && Format != FormatMp3)
            {
                Format = FormatWav;
            }
            if (NamingMode != NamingTime)
            {
                NamingMode = NamingNumber;
            }
            if (InputVolume < 0)
            {
                InputVolume = 0;
            }
            else if (InputVolume > 200)
            {
                InputVolume = 200;
            }
            if (SampleRate != 44100 && SampleRate != 48000)
            {
                SampleRate = 48000;
            }
            if (Channels != 1 && Channels != 2)
            {
                Channels = 2;
            }
            if (BitDepth != 16 && BitDepth != 24)
            {
                BitDepth = 16;
            }
            if (BitRateKbps != 128 && BitRateKbps != 192 &&
                BitRateKbps != 256 && BitRateKbps != 320)
            {
                BitRateKbps = 192;
            }
            if (NoiseLevelIndex < 0 || NoiseLevelIndex > 2)
            {
                NoiseLevelIndex = 1;
            }
            if (string.IsNullOrWhiteSpace(OutputDirectory))
            {
                OutputDirectory = CreateDefault().OutputDirectory;
            }
            if (Language != "zh-CN" && Language != "zh-TW" && Language != "en")
            {
                Language = "auto";
            }
        }

        private static void Append(StringBuilder sb, string key, string value)
        {
            sb.Append(key).Append('=').AppendLine(value ?? "");
        }

        private static bool ParseBool(string value)
        {
            return value == "1" || string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
        }

        private static int ParseInt(string value, int fallback)
        {
            int n;
            return int.TryParse(value, out n) ? n : fallback;
        }
    }
}
