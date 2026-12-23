using System;
using System.Collections.Generic;
using System.Globalization;

namespace AsysMic
{
    /// <summary>
    /// 界面文本本地化。支持简体中文 / 繁體中文 / English，默认跟随系统语言；
    /// 设置项 Language 可覆盖（auto / zh-CN / zh-TW / en）。
    /// 以简体中文原文为键，缺失译文时回退到原文。
    /// </summary>
    internal static class Loc
    {
        private static string _lang = "zh-CN";

        /// <summary>当前生效的语言代码：zh-CN / zh-TW / en。</summary>
        public static string Language
        {
            get { return _lang; }
        }

        public static bool IsEnglish
        {
            get { return _lang == "en"; }
        }

        public static bool IsTraditional
        {
            get { return _lang == "zh-TW"; }
        }

        public static string[] LanguageCodes = { "auto", "zh-CN", "zh-TW", "en" };

        public static void Init(string preference)
        {
            string pref = (preference ?? "").Trim();
            if (pref == "zh-CN" || pref == "zh-TW" || pref == "en")
            {
                _lang = pref;
                return;
            }
            CultureInfo culture = CultureInfo.CurrentUICulture;
            string name = culture != null ? culture.Name.ToLowerInvariant() : "";
            if (name.StartsWith("zh"))
            {
                // 台湾 / 香港 / 澳门用繁体，其余中文区域用简体。
                _lang = (name == "zh-tw" || name == "zh-hk" || name == "zh-mo" || name == "zh-hant") ? "zh-TW" : "zh-CN";
            }
            else
            {
                _lang = "en";
            }
        }

        /// <summary>取译文；参数为简体中文原文。无译文时返回原文。</summary>
        public static string T(string zh)
        {
            if (_lang == "zh-CN" || string.IsNullOrEmpty(zh))
            {
                return zh;
            }
            string[] pair;
            if (!Table.TryGetValue(zh, out pair))
            {
                return zh;
            }
            string value = _lang == "zh-TW" ? pair[0] : pair[1];
            return string.IsNullOrEmpty(value) ? zh : value;
        }

        /// <summary>格式化译文；参数为简体中文原文格式串。</summary>
        public static string F(string zh, params object[] args)
        {
            return string.Format(T(zh), args);
        }

        /// <summary>语言下拉选项的显示名称。</summary>
        public static string LanguageDisplay(string code)
        {
            switch (code)
            {
                case "zh-CN": return "简体中文";
                case "zh-TW": return "繁體中文";
                case "en": return "English";
                default: return T("跟随系统");
            }
        }

        private static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {

            { "无法获取校验值", new[] { "無法獲取校驗值", "Cannot get checksum" } },
            { "SHA-256 不匹配（期望 {0}，实际 {1}）", new[] { "SHA-256 不匹配（期望 {0}，實際 {1}）", "SHA-256 mismatch (expected {0}, actual {1})" } },
            { "所有下载源都失败了：\r\n", new[] { "所有下載源都失敗了：\r\n", "All download sources failed:\r\n" } },
            { "系统没有可用的 tar.exe，无法解压 tar.xz（需要 Windows 10 1803 及以上）", new[] { "系統沒有可用的 tar.exe，無法解壓 tar.xz（需要 Windows 10 1803 及以上）", "tar.exe is not available; cannot extract tar.xz (requires Windows 10 1803 or later)" } },
            { "tar 解压失败：", new[] { "tar 解壓失敗：", "tar extraction failed: " } },
            { "压缩包里没找到 ffmpeg.exe", new[] { "壓縮包裡沒找到 ffmpeg.exe", "ffmpeg.exe not found in the archive" } },
            { "安装 ffmpeg.exe 失败", new[] { "安裝 ffmpeg.exe 失敗", "Failed to install ffmpeg.exe" } },
            { "npmmirror（国内）", new[] { "npmmirror（國內）", "npmmirror (China)" } },
            { "系统没有 tar.exe，跳过 tar.xz 源", new[] { "系統沒有 tar.exe，跳過 tar.xz 源", "tar.exe not found; skipping tar.xz source" } },
            { "下载 FFmpeg", new[] { "下載 FFmpeg", "Download FFmpeg" } },
            { "ffmpeg.exe|ffmpeg.exe|所有文件|*.*", new[] { "ffmpeg.exe|ffmpeg.exe|所有檔案|*.*", "ffmpeg.exe|ffmpeg.exe|All files|*.*" } },
            { "选择 ffmpeg.exe", new[] { "選擇 ffmpeg.exe", "Select ffmpeg.exe" } },
            { "\r\n\r\n是否继续？", new[] { "\r\n\r\n是否繼續？", "\r\n\r\nContinue?" } },
            { "下载失败", new[] { "下載失敗", "Download failed" } },
            { "FFmpeg 下载完成：\r\n", new[] { "FFmpeg 下載完成：\r\n", "FFmpeg download complete:\r\n" } },
            { "FFmpeg 下载失败：\r\n", new[] { "FFmpeg 下載失敗：\r\n", "FFmpeg download failed:\r\n" } },
            { "将从网络下载 FFmpeg（LGPL，约 60MB）并解压到：\r\n", new[] { "將從網路下載 FFmpeg（LGPL，約 60MB）並解壓到：\r\n", "FFmpeg (LGPL, about 60 MB) will be downloaded and extracted to:\r\n" } },
            { "程序出现异常：\r\n", new[] { "程式出現異常：\r\n", "An unexpected error occurred:\r\n" } },
            { "未知错误", new[] { "未知錯誤", "Unknown error" } },
            { "降噪", new[] { "降噪", "Noise reduction" } },
            { "输出目录", new[] { "輸出目錄", "Output folder" } },
            { "输出格式", new[] { "輸出格式", "Output format" } },
            { "声道", new[] { "聲道", "Channels" } },
            { "单声道", new[] { "單聲道", "Mono" } },
            { "录制麦克风", new[] { "錄製麥克風", "Record microphone" } },
            { "麦克风", new[] { "麥克風", "Microphone" } },
            { "系统声音", new[] { "系統聲音", "System sound" } },
            { "浏览…", new[] { "瀏覽…", "Browse…" } },
            { "取消", new[] { "取消", "Cancel" } },
            { "保存", new[] { "儲存", "Save" } },
            { "已找到：", new[] { "已找到：", "Found: " } },
            { "下载中…", new[] { "下載中…", "Downloading…" } },
            { "正在连接下载源…", new[] { "正在連線下載源…", "Connecting to download source…" } },
            { "（默认）", new[] { "（預設）", " (Default)" } },
            { "没有找到可用的麦克风设备", new[] { "沒有找到可用的麥克風裝置", "No microphone device found" } },
            { "没有找到可用的系统声音输出设备", new[] { "沒有找到可用的系統聲音輸出裝置", "No system sound output device found" } },
            { "不支持的音频子格式：", new[] { "不支援的音訊子格式：", "Unsupported audio subformat: " } },
            { "FFmpeg 转码失败：", new[] { "FFmpeg 轉碼失敗：", "FFmpeg transcoding failed: " } },
            { "FFmpeg 转码超时", new[] { "FFmpeg 轉碼超時", "FFmpeg transcoding timed out" } },
            { "FFmpeg 退出码 {0}：{1}", new[] { "FFmpeg 退出碼 {0}：{1}", "FFmpeg exit code {0}: {1}" } },
            { "speexdsp 初始化失败", new[] { "speexdsp 初始化失敗", "speexdsp initialization failed" } },
            { "降噪只支持单声道输入", new[] { "降噪只支援單聲道輸入", "Noise reduction only supports mono input" } },
            { "找不到要播放的录音文件", new[] { "找不到要播放的錄音檔案", "Recording file to play not found" } },
            { "音频会话未启动", new[] { "音訊會話未啟動", "Audio session not started" } },
            { "已经在录音", new[] { "已經在錄音", "Already recording" } },
            { "未启用麦克风或系统声音录制", new[] { "未啟用麥克風或系統聲音錄製", "Neither microphone nor system sound recording is enabled" } },
            { "麦克风不可用", new[] { "麥克風不可用", "Microphone unavailable" } },
            { "系统声音输出设备不可用", new[] { "系統聲音輸出裝置不可用", "System sound output device unavailable" } },
            { "降噪模块不可用（", new[] { "降噪模組不可用（", "Noise reduction module unavailable (" } },
            { "），本次未启用降噪。", new[] { "），本次未啟用降噪。", "); noise reduction disabled for this recording." } },
            { "降噪模块不可用（{0}），本次未启用降噪。", new[] { "降噪模組不可用（{0}），本次未啟用降噪。", "Noise reduction module unavailable ({0}); noise reduction disabled for this recording." } },
            { "无法播放录音：\r\n", new[] { "無法播放錄音：\r\n", "Unable to play recording:\r\n" } },
            { "当前系统没有可用的音频编码器（未找到 FFmpeg，Windows 自带的 Media Foundation 也不可用）。\r\n\r\n", new[] { "當前系統沒有可用的音訊編碼器（未找到 FFmpeg，Windows 自帶的 Media Foundation 也不可用）。\r\n\r\n", "No audio encoder is available on this system (FFmpeg was not found, and Windows Media Foundation is unavailable).\r\n\r\n" } },
            { "是否现在下载 FFmpeg（约 60MB）？也可在设置页手动指定 ffmpeg.exe 路径。", new[] { "是否現在下載 FFmpeg（約 60MB）？也可在設定頁手動指定 ffmpeg.exe 路徑。", "Download FFmpeg now (about 60 MB)? You can also specify the ffmpeg.exe path in Settings." } },
            { "正在保存录音，请稍候。", new[] { "正在保存錄音，請稍候。", "Saving the recording, please wait." } },
            { "正在录音，退出前将结束并保存当前录音。\r\n确定退出吗？", new[] { "正在錄音，退出前將結束並儲存當前錄音。\r\n確定退出嗎？", "Recording is in progress. The current recording will be stopped and saved before exiting.\r\nAre you sure you want to exit?" } },
            { "设备", new[] { "裝置", "Device" } },
            { "打开录音保存目录", new[] { "開啟錄音儲存目錄", "Open recordings folder" } },
            { "设置", new[] { "設定", "Settings" } },
            { "音量", new[] { "音量", "Volume" } },
            { "播放上一次录音", new[] { "播放上一次錄音", "Play last recording" } },
            { "还没有录音", new[] { "還沒有錄音", "No recordings yet" } },
            { "正在保存…", new[] { "正在儲存…", "Saving…" } },
            { "请先在设置中开启麦克风或系统声音录制", new[] { "請先在設定中開啟麥克風或系統聲音錄製", "Enable microphone or system sound recording in Settings first" } },
            { "结束录音", new[] { "結束錄音", "Stop recording" } },
            { "开始录音", new[] { "開始錄音", "Start recording" } },
            { "继续录音", new[] { "繼續錄音", "Resume recording" } },
            { "暂停录音", new[] { "暫停錄音", "Pause recording" } },
            { "放弃本段并重新录制", new[] { "放棄本段並重新錄製", "Discard and re-record" } },
            { "无法打开录音目录：\r\n", new[] { "無法開啟錄音目錄：\r\n", "Unable to open recordings folder:\r\n" } },
            { "暂停播放", new[] { "暫停播放", "Pause playback" } },
            { "无法开始录音：\r\n音频设备初始化失败。", new[] { "無法開始錄音：\r\n音訊裝置初始化失敗。", "Unable to start recording:\r\nThe audio device failed to initialize." } },
            { "无法开始录音：\r\n", new[] { "無法開始錄音：\r\n", "Unable to start recording:\r\n" } },
            { "放弃当前这段录音并重新录制？\r\n已录制的内容将被删除。", new[] { "放棄當前這段錄音並重新錄製？\r\n已錄製的內容將被刪除。", "Discard this recording and start over?\r\nThe recorded content will be deleted." } },
            { "录音过程中出现错误：\r\n", new[] { "錄音過程中出現錯誤：\r\n", "An error occurred during recording:\r\n" } },
            { "转码失败，已保留 WAV 文件：\r\n", new[] { "轉碼失敗，已保留 WAV 檔案：\r\n", "Transcoding failed. The WAV file has been kept:\r\n" } },
            { "转码失败，已保留 WAV 文件：\r\n{0}\r\n\r\n{1}", new[] { "轉碼失敗，已保留 WAV 檔案：\r\n{0}\r\n\r\n{1}", "Transcoding failed. The WAV file has been kept:\r\n{0}\r\n\r\n{1}" } },
            { "录音设备", new[] { "錄音裝置", "Recording device" } },
            { "同时录制系统声音", new[] { "同時錄製系統聲音", "Record system sound as well" } },
            { "系统声音设备", new[] { "系統聲音裝置", "System sound device" } },
            { "启用降噪（仅麦克风）", new[] { "啟用降噪（僅麥克風）", "Enable noise reduction (microphone only)" } },
            { "弱（-10 dB）", new[] { "弱（-10 dB）", "Low (-10 dB)" } },
            { "中（-18 dB）", new[] { "中（-18 dB）", "Medium (-18 dB)" } },
            { "强（-28 dB）", new[] { "強（-28 dB）", "High (-28 dB)" } },
            { "降噪强度", new[] { "降噪強度", "Noise reduction level" } },
            { "自动编号（asysmic_001、asysmic_002…）", new[] { "自動編號（asysmic_001、asysmic_002…）", "Auto number (asysmic_001, asysmic_002…)" } },
            { "日期时间（asysmic_2026-12-15_20-30-00）", new[] { "日期時間（asysmic_2026-12-15_20-30-00）", "Date and time (asysmic_2026-12-15_20-30-00)" } },
            { "文件命名", new[] { "檔案命名", "File naming" } },
            { "WAV（无损）", new[] { "WAV（無損）", "WAV (lossless)" } },
            { "采样率", new[] { "取樣率", "Sample rate" } },
            { "立体声（2 声道）", new[] { "立體聲（2 聲道）", "Stereo (2 channels)" } },
            { "16 位", new[] { "16 位", "16-bit" } },
            { "24 位", new[] { "24 位", "24-bit" } },
            { "位深（WAV）", new[] { "位深（WAV）", "Bit depth (WAV)" } },
            { "码率（M4A/MP3）", new[] { "位元速率（M4A/MP3）", "Bitrate (M4A/MP3)" } },
            { "WAV 为无损 PCM；M4A / MP3 在停止录音后转换：优先用 FFmpeg，\r\n", new[] { "WAV 為無損 PCM；M4A / MP3 在停止錄音後轉換：優先用 FFmpeg，\r\n", "WAV is lossless PCM. M4A / MP3 are converted after recording stops: FFmpeg first,\r\n" } },
            { "未配置时用 Windows 自带的 Media Foundation 编码器。", new[] { "未配置時用 Windows 自帶的 Media Foundation 編碼器。", "then the built-in Windows Media Foundation encoder if FFmpeg is not configured." } },
            { "未指定时自动查找程序目录和 PATH。", new[] { "未指定時自動查詢程式目錄和 PATH。", "If left blank, the app folder and PATH are searched automatically." } },
            { "恢复出厂设置", new[] { "恢復出廠設定", "Reset to defaults" } },
            { " · © 2026 ASYS科技 版权所有", new[] { " · © 2026 ASYS科技 版權所有", " · © 2026 ASYS Technology. All rights reserved." } },
            { "选择录音输出目录", new[] { "選擇錄音輸出目錄", "Select recording output folder" } },
            { "恢复出厂设置？\r\n将把本页所有设置重置为默认值（不会删除已有录音文件）。", new[] { "恢復出廠設定？\r\n將把本頁所有設定重置為預設值（不會刪除已有錄音檔案）。", "Reset to defaults?\r\nAll settings on this page will be restored to their default values (existing recordings are not deleted)." } },
            { "未找到 ffmpeg.exe；将使用 Windows 自带的 Media Foundation（Windows N 版需下载 FFmpeg）。", new[] { "未找到 ffmpeg.exe；將使用 Windows 自帶的 Media Foundation（Windows N 版需下載 FFmpeg）。", "ffmpeg.exe not found; the built-in Windows Media Foundation will be used (Windows N editions need FFmpeg)." } },
            { "未找到 ffmpeg.exe，且系统 Media Foundation 不可用，M4A/MP3 将无法转码。", new[] { "未找到 ffmpeg.exe，且系統 Media Foundation 不可用，M4A/MP3 將無法轉碼。", "ffmpeg.exe not found and system Media Foundation is unavailable; M4A/MP3 cannot be converted." } },
            { "请填写输出目录。", new[] { "請填寫輸出目錄。", "Please enter an output folder." } },
            { "无法创建输出目录：\r\n", new[] { "無法建立輸出目錄：\r\n", "Unable to create output folder:\r\n" } },
            { "无法保存设置：\r\n", new[] { "無法儲存設定：\r\n", "Unable to save settings:\r\n" } },
            { "最高（16 Mbps）", new[] { "最高（16 Mbps）", "Highest (16 Mbps)" } },
            { "高（8 Mbps）", new[] { "高（8 Mbps）", "High (8 Mbps)" } },
            { "低（2.5 Mbps）", new[] { "低（2.5 Mbps）", "Low (2.5 Mbps)" } },
            { "中（5 Mbps）", new[] { "中（5 Mbps）", "Medium (5 Mbps)" } },
            { "截取屏幕", new[] { "擷取螢幕", "Screen area" } },
            { "追随鼠标", new[] { "追隨滑鼠", "Follow mouse" } },
            { "选择窗口", new[] { "選擇視窗", "Select window" } },
            { "设备录制", new[] { "裝置錄製", "Device capture" } },
            { "游戏录制", new[] { "遊戲錄製", "Game capture" } },
            { "全屏幕", new[] { "全螢幕", "Full screen" } },
            { "弱", new[] { "弱", "Low" } },
            { "中", new[] { "中", "Medium" } },
            { "强", new[] { "強", "High" } },
            { "关闭", new[] { "關閉", "Off" } },
            { "录制文件大小", new[] { "錄製檔案大小", "File size" } },
            { "静默时间", new[] { "靜默時間", "Silence time" } },
            { "录制时长", new[] { "錄製時長", "Duration" } },
            { "开始新的录制", new[] { "開始新的錄製", "Start a new recording" } },
            { "退出软件", new[] { "退出軟體", "Exit application" } },
            { "电脑关机", new[] { "電腦關機", "Shut down computer" } },
            { "电脑休眠", new[] { "電腦休眠", "Sleep computer" } },
            { "不做任何操作", new[] { "不做任何操作", "Do nothing" } },
            { "请按快捷键...", new[] { "請按快捷鍵...", "Press shortcut..." } },
            { "无", new[] { "無", "None" } },
            { "编码器：FFmpeg", new[] { "編碼器：FFmpeg", "Encoder: FFmpeg" } },
            { "编码器：Media Foundation（Windows 自带）", new[] { "編碼器：Media Foundation（Windows 自帶）", "Encoder: Media Foundation (built-in Windows)" } },
            { "没有可用编码器，需下载 FFmpeg", new[] { "沒有可用編碼器，需下載 FFmpeg", "No encoder available; download FFmpeg" } },
            { "选择...", new[] { "選擇...", "Select..." } },
            { "游戏录制时在游戏窗口显示帧率", new[] { "遊戲錄製時在遊戲視窗顯示幀率", "Show FPS in game window during game capture" } },
            { "把帧率覆盖录进视频", new[] { "把幀率覆蓋錄進影片", "Include FPS overlay in the video" } },
            { "编码器自动选择：找到 FFmpeg 用 FFmpeg，否则用 Windows 自带 Media Foundation；两者都不可用时会提示下载 FFmpeg。\r\n", new[] { "編碼器自動選擇：找到 FFmpeg 用 FFmpeg，否則用 Windows 自帶 Media Foundation；兩者都不可用時會提示下載 FFmpeg。\r\n", "Encoder selection is automatic: FFmpeg if found, otherwise the built-in Windows Media Foundation; if neither is available, you will be prompted to download FFmpeg.\r\n" } },
            { "Windows 自带 Media Foundation 只支持 MP4 + AAC + H.264/H.265（Windows N 版通常不带）；MKV / AVI / MP3 需要 FFmpeg。\r\n", new[] { "Windows 自帶 Media Foundation 只支援 MP4 + AAC + H.264/H.265（Windows N 版通常不帶）；MKV / AVI / MP3 需要 FFmpeg。\r\n", "The built-in Windows Media Foundation supports only MP4 + AAC + H.264/H.265 (usually not included in Windows N editions); MKV / AVI / MP3 require FFmpeg.\r\n" } },
            { "游戏录制：点击工具栏游戏按钮自动查找游戏窗口并显示帧率，再点击录制开始。", new[] { "遊戲錄製：點選工具欄遊戲按鈕自動查詢遊戲視窗並顯示幀率，再點選錄製開始。", "Game capture: click the game button on the toolbar to find the game window and show FPS, then click Record to start." } },
            { "录制系统声音", new[] { "錄製系統聲音", "Record system sound" } },
            { "音频格式", new[] { "音訊格式", "Audio format" } },
            { "比特率 (kbps)", new[] { "位元率 (kbps)", "Bitrate (kbps)" } },
            { "双声道", new[] { "雙聲道", "Stereo" } },
            { "采样频率", new[] { "取樣頻率", "Sample rate" } },
            { "降噪为轻量噪声门（仅麦克风，弱/中/强对应不同阈值）；音频比特率/声道/采样频率对 AAC 与 MP3 有效。\r\n", new[] { "降噪為輕量噪聲門（僅麥克風，弱/中/強對應不同閾值）；音訊位元率/聲道/取樣頻率對 AAC 與 MP3 有效。\r\n", "Noise reduction is a lightweight noise gate (microphone only; Low/Medium/High use different thresholds); bitrate, channels and sample rate apply to both AAC and MP3.\r\n" } },
            { "麦克风不可用时本次录制会自动跳过麦克风并提示。", new[] { "麥克風不可用時本次錄製會自動跳過麥克風並提示。", "If the microphone is unavailable, it will be skipped for this recording with a notice." } },
            { "轻量录屏工具（.NET Framework 4.8 + WinForms）\r\n\r\n", new[] { "輕量錄屏工具（.NET Framework 4.8 + WinForms）\r\n\r\n", "Lightweight screen recorder (.NET Framework 4.8 + WinForms)\r\n\r\n" } },
            { "录制模式：全屏幕 / 截取屏幕 / 追随鼠标 / 选择窗口\r\n", new[] { "錄製模式：全螢幕 / 擷取螢幕 / 追隨滑鼠 / 選擇視窗\r\n", "Capture modes: Full screen / Screen area / Follow mouse / Select window\r\n" } },
            { "编码后端：自动（优先 FFmpeg，其次 Windows 自带 Media Foundation）\r\n", new[] { "編碼後端：自動（優先 FFmpeg，其次 Windows 自帶 Media Foundation）\r\n", "Encoder backend: Automatic (FFmpeg first, then built-in Windows Media Foundation)\r\n" } },
            { "输出格式：MP4 / MKV / AVI，视频 H.264 / H.265，音频 AAC / MP3\r\n", new[] { "輸出格式：MP4 / MKV / AVI，影片 H.264 / H.265，音訊 AAC / MP3\r\n", "Output formats: MP4 / MKV / AVI, video H.264 / H.265, audio AAC / MP3\r\n" } },
            { "FFmpeg 组件来源：npmmirror / BtbN FFmpeg-Builds / gyan.dev", new[] { "FFmpeg 元件來源：npmmirror / BtbN FFmpeg-Builds / gyan.dev", "FFmpeg builds from: npmmirror / BtbN FFmpeg-Builds / gyan.dev" } },
            { "© 2026 ASYS科技 版权所有", new[] { "© 2026 ASYS科技 版權所有", "© 2026 ASYS Technology. All rights reserved." } },
            { "默认麦克风", new[] { "預設麥克風", "Default microphone" } },
            { "（未检测到摄像头）", new[] { "（未檢測到攝像頭）", "(No camera detected)" } },
            { "（未检测到设备）", new[] { "（未檢測到裝置）", "(No device detected)" } },
            { "未检测到录制设备", new[] { "未檢測到錄製裝置", "No capture device detected" } },
            { "设备录制：", new[] { "裝置錄製：", "Device capture: " } },
            { "刷新设备列表", new[] { "重新整理裝置列表", "Refresh device list" } },
            { "已找到游戏窗口，点击录制开始（可先在视频页设置帧率覆盖）", new[] { "已找到遊戲視窗，點選錄製開始（可先在影片頁設定幀率覆蓋）", "Game window found. Click Record to start." } },
            { "点击工具栏游戏按钮自动查找游戏窗口", new[] { "點選工具欄遊戲按鈕自動查詢遊戲視窗", "Click the Game button to find a game window" } },
            { "当前选区：", new[] { "當前選區：", "Current selection: " } },
            { "当前选区：未选择", new[] { "當前選區：未選擇", "Current selection: none" } },
            { "（当前区域 {0}×{1}）", new[] { "（當前區域 {0}×{1}）", " (area {0}×{1})" } },
            { "录制屏幕：当前 {0}", new[] { "錄製螢幕：當前 {0}", "Screen capture: {0}" } },
            { "切换录制屏幕模式（当前 {0}）", new[] { "切換錄製螢幕模式（當前 {0}）", "Switch screen capture mode (current: {0})" } },
            { "Media Foundation：{0}　　FFmpeg：{1}", new[] { "Media Foundation：{0}　　FFmpeg：{1}", "Media Foundation: {0}    FFmpeg: {1}" } },
            { "可用", new[] { "可用", "Available" } },
            { "不可用", new[] { "不可用", "Unavailable" } },
            { "已找到", new[] { "已找到", "Found" } },
            { "未找到", new[] { "未找到", "Not found" } },
            { "未找到 ffmpeg.exe（Windows N 版需要下载）", new[] { "未找到 ffmpeg.exe（Windows N 版需要下載）", "ffmpeg.exe not found (Windows N editions need FFmpeg)" } },
            { "自动（优先 Media Foundation）", new[] { "自動（優先 Media Foundation）", "Auto (prefer Media Foundation)" } },
            { "已选择区域：", new[] { "已選擇區域：", "Selected area: " } },
            { "请先选择录制设备", new[] { "請先選擇錄製裝置", "Select a capture device first" } },
            { "还没有选择录制设备，请在工具栏「设备」按钮或常规页中选择设备。", new[] { "還沒有選擇錄製裝置，請在工具欄「裝置」按鈕或常規頁中選擇裝置。", "No capture device selected yet. Choose one from the Device button on the toolbar or on the General tab." } },
            { "未发现游戏窗口，无法开始游戏录制", new[] { "未發現遊戲視窗，無法開始遊戲錄製", "No game window found; cannot start game capture" } },
            { "未发现游戏窗口，无法开始游戏录制。\r\n请先启动游戏并保持游戏窗口运行。", new[] { "未發現遊戲視窗，無法開始遊戲錄製。\r\n請先啟動遊戲並保持遊戲視窗執行。", "No game window found; cannot start game capture.\r\nStart the game first and keep its window running." } },
            { "游戏窗口不可用", new[] { "遊戲視窗不可用", "Game window unavailable" } },
            { "选区框已关闭，请重新选择录制区域后再开始录制。", new[] { "選區框已關閉，請重新選擇錄製區域後再開始錄製。", "The selection frame is closed. Select a capture area again before recording." } },
            { "点击窗口或框选区域，然后点击框上的 REC 或再次点击录制按钮", new[] { "點選視窗或框選區域，然後點選框上的 REC 或再次點選錄製按鈕", "Click a window or drag to select an area, then click REC on the frame or click Record again" } },
            { "无效的录制区域", new[] { "無效的錄製區域", "Invalid capture area" } },
            { "1 分钟", new[] { "1 分鐘", "1 min" } },
            { "5 分钟", new[] { "5 分鐘", "5 min" } },
            { "10 分钟", new[] { "10 分鐘", "10 min" } },
            { "30 分钟", new[] { "30 分鐘", "30 min" } },
            { "60 分钟", new[] { "60 分鐘", "60 min" } },
            { "没有可用的编码器", new[] { "沒有可用的編碼器", "No encoder available" } },
            { "当前系统缺少 Media Foundation 的 H.264 编码器（Windows N 版常见），且未找到 FFmpeg。\r\n\r\n", new[] { "當前系統缺少 Media Foundation 的 H.264 編碼器（Windows N 版常見），且未找到 FFmpeg。\r\n\r\n", "This system lacks the Media Foundation H.264 encoder (common on Windows N editions), and FFmpeg was not found.\r\n\r\n" } },
            { "是否现在下载 FFmpeg（约 60MB）？", new[] { "是否現在下載 FFmpeg（約 60MB）？", "Download FFmpeg now (about 60 MB)?" } },
            { "5 秒", new[] { "5 秒", "5 s" } },
            { "10 秒", new[] { "10 秒", "10 s" } },
            { "30 秒", new[] { "30 秒", "30 s" } },
            { "60 秒", new[] { "60 秒", "60 s" } },
            { "录制中", new[] { "錄製中", "Recording" } },
            { "无法开始录制", new[] { "無法開始錄製", "Unable to start recording" } },
            { "无法开始录制：\r\n", new[] { "無法開始錄製：\r\n", "Unable to start recording:\r\n" } },
            { "已暂停", new[] { "已暫停", "Paused" } },
            { "正在结束录制并保存...", new[] { "正在結束錄製並儲存...", "Finishing recording and saving..." } },
            { "已暂停 ", new[] { "已暫停 ", "Paused " } },
            { "录制中 ", new[] { "錄製中 ", "Recording " } },
            { "录制失败", new[] { "錄製失敗", "Recording failed" } },
            { "录制出错：\r\n", new[] { "錄製出錯：\r\n", "Recording error:\r\n" } },
            { "已保存：", new[] { "已儲存：", "Saved: " } },
            { "达到自动结束条件，正在停止录制...", new[] { "達到自動結束條件，正在停止錄製...", "Auto-stop condition reached; stopping recording..." } },
            { "显示主窗口", new[] { "顯示主視窗", "Show main window" } },
            { "退出", new[] { "退出", "Exit" } },
            { "系统声音：开启录制", new[] { "系統聲音：開啟錄製", "System sound: enable recording" } },
            { "系统声音：关闭录制", new[] { "系統聲音：關閉錄製", "System sound: disable recording" } },
            { "麦克风：开启录制", new[] { "麥克風：開啟錄製", "Microphone: enable recording" } },
            { "麦克风：关闭录制", new[] { "麥克風：關閉錄製", "Microphone: disable recording" } },
            { "当前系统没有可用的视频编码器（未找到 FFmpeg，Windows 自带的 Media Foundation 也不可用）。\r\n\r\n", new[] { "當前系統沒有可用的影片編碼器（未找到 FFmpeg，Windows 自帶的 Media Foundation 也不可用）。\r\n\r\n", "No video encoder is available on this system (FFmpeg was not found, and the built-in Windows Media Foundation is unavailable).\r\n\r\n" } },
            { "是否现在下载 FFmpeg（约 60MB）？也可在「视频」页手动指定 ffmpeg.exe 路径。", new[] { "是否現在下載 FFmpeg（約 60MB）？也可在「影片」頁手動指定 ffmpeg.exe 路徑。", "Download FFmpeg now (about 60 MB)? You can also specify the ffmpeg.exe path on the Video tab." } },
            { "未发现游戏窗口，已取消本次游戏录制", new[] { "未發現遊戲視窗，已取消本次遊戲錄製", "No game window found; game capture cancelled" } },
            { "游戏窗口不可用，已取消本次游戏录制", new[] { "遊戲視窗不可用，已取消本次遊戲錄製", "Game window unavailable; game capture cancelled" } },
            { "未选择录制设备，已取消本次录制", new[] { "未選擇錄製裝置，已取消本次錄製", "No capture device selected; capture cancelled" } },
            { "定时时间必须晚于当前时间。", new[] { "定時時間必須晚於當前時間。", "The scheduled time must be later than the current time." } },
            { "延时时间必须大于 0 秒。", new[] { "延時時間必須大於 0 秒。", "The delay must be greater than 0 seconds." } },
            { "定时录制已设置：将在 {0} 开始录制。\r\n请保持 ASYSrec 程序运行（可最小化到托盘），关闭程序将不会触发这次录制。", new[] { "定時錄製已設定：將在 {0} 開始錄製。\r\n請保持 ASYSrec 程式執行（可最小化到托盤），關閉程式將不會觸發這次錄製。", "Scheduled recording set: starts at {0}.\r\nKeep ASYSrec running (you can minimize to the tray); closing the app will not trigger it." } },
            { "未启用定时录制；勾选后到点自动开始（请保持程序运行）", new[] { "未啟用定時錄製；勾選後到點自動開始（請保持程式執行）", "Scheduled recording is off; check to start automatically at the set time (keep the app running)" } },
            { "定时时间无效", new[] { "定時時間無效", "Invalid scheduled time" } },
            { "将在 {0} 开始录制（还剩 {1}）；请保持程序运行，关闭程序不会触发", new[] { "將在 {0} 開始錄製（還剩 {1}）；請保持程式執行，關閉程式不會觸發", "Starts recording at {0} ({1} left); keep the app running, closing it will not trigger" } },
            { "定时时间到，但正在录制中，本次定时已取消", new[] { "定時時間到，但正在錄製中，本次定時已取消", "Scheduled time reached, but recording is already in progress; this schedule has been cancelled" } },
            { "定时时间到，开始录制", new[] { "定時時間到，開始錄製", "Scheduled time reached; starting recording" } },
            { "无法打开输出目录：\r\n", new[] { "無法開啟輸出目錄：\r\n", "Unable to open output folder:\r\n" } },
            { "截图已保存：", new[] { "截圖已儲存：", "Screenshot saved: " } },
            { "截图失败：\r\n", new[] { "截圖失敗：\r\n", "Screenshot failed:\r\n" } },
            { "下载中...", new[] { "下載中...", "Downloading..." } },
            { "正在连接下载源...", new[] { "正在連線下載源...", "Connecting to download source..." } },
            { "就绪", new[] { "就緒", "Ready" } },
            { "下载完成：", new[] { "下載完成：", "Download complete: " } },
            { "正在录制，停止并退出吗？", new[] { "正在錄製，停止並退出嗎？", "Recording is in progress. Stop and exit?" } },
            { "游戏录制：{0} {1}×{2}，点击录制开始", new[] { "遊戲錄製：{0} {1}×{2}，點選錄製開始", "Game capture: {0} {1}×{2}, click Record to start" } },
            { "选择要录制的游戏窗口", new[] { "選擇要錄製的遊戲視窗", "Select a game window to capture" } },
            { "录制屏幕（点击选择模式）", new[] { "錄製螢幕（點選選擇模式）", "Screen capture (click to choose mode)" } },
            { "切换录制屏幕模式", new[] { "切換錄製螢幕模式", "Switch screen capture mode" } },
            { "设备录制（选择摄像头 / 采集设备）", new[] { "裝置錄製（選擇攝像頭 / 採集裝置）", "Device capture (choose camera / capture device)" } },
            { "游戏录制（查找游戏窗口并显示帧率）", new[] { "遊戲錄製（查詢遊戲視窗並顯示幀率）", "Game capture (find game window and show FPS)" } },
            { "系统声音（点击开启 / 关闭录制系统声音）", new[] { "系統聲音（點選開啟 / 關閉錄製系統聲音）", "System sound (click to toggle recording)" } },
            { "系统声音电平", new[] { "系統聲音電平", "System sound level" } },
            { "麦克风（点击开启 / 关闭录制麦克风）", new[] { "麥克風（點選開啟 / 關閉錄製麥克風）", "Microphone (click to toggle recording)" } },
            { "麦克风电平", new[] { "麥克風電平", "Microphone level" } },
            { "暂停 / 继续录制", new[] { "暫停 / 繼續錄製", "Pause / resume recording" } },
            { "开始录制 / 停止录制", new[] { "開始錄製 / 停止錄製", "Start / stop recording" } },
            { "截图", new[] { "截圖", "Screenshot" } },
            { "编码器", new[] { "編碼器", "Encoder" } },
            { "常规", new[] { "常規", "General" } },
            { "热键", new[] { "熱鍵", "Hotkeys" } },
            { "视频", new[] { "影片", "Video" } },
            { "音频", new[] { "音訊", "Audio" } },
            { "关于", new[] { "關於", "About" } },
            { "当前录制模式", new[] { "當前錄製模式", "Capture mode" } },
            { "重新选择", new[] { "重新選擇", "Select again" } },
            { "跟随区域大小", new[] { "跟隨區域大小", "Follow area size" } },
            { "点击右侧按钮选择要录制的窗口", new[] { "點選右側按鈕選擇要錄製的視窗", "Click the button to select a window" } },
            { "录制设备", new[] { "錄製裝置", "Capture device" } },
            { "刷新设备", new[] { "重新整理裝置", "Refresh devices" } },
            { "设备列表已刷新，共 {0} 个设备", new[] { "裝置列表已重新整理，共 {0} 個裝置", "Device list refreshed: {0} device(s)" } },
            { "浏览...", new[] { "瀏覽...", "Browse..." } },
            { "窗口置顶", new[] { "視窗置頂", "Always on top" } },
            { "启动后最小化到托盘", new[] { "啟動後最小化到托盤", "Minimize to tray on startup" } },
            { "启用定时录制", new[] { "啟用定時錄製", "Scheduled recording" } },
            { "延时后录制", new[] { "延時後錄製", "Record after delay" } },
            { "指定日期时间录制", new[] { "指定日期時間錄製", "Record at a specific time" } },
            { "小时", new[] { "小時", "h" } },
            { "分钟", new[] { "分鐘", "min" } },
            { "秒后开始录制", new[] { "秒後開始錄製", "s" } },
            { "开始录制", new[] { "開始錄製", "Start recording" } },
            { "自动结束录制", new[] { "自動結束錄製", "Auto-stop" } },
            { "完成后", new[] { "完成後", "When done" } },
            { "打开输出目录", new[] { "開啟輸出目錄", "Open output folder" } },
            { "定时录制由本程序在运行期间计时触发：到点自动开始录制，请保持 ASYSrec 开启（可最小化到托盘），退出程序不会触发。", new[] { "定時錄製由本程式在執行期間計時觸發：到點自動開始錄製，請保持 ASYSrec 開啟（可最小化到托盤），退出程式不會觸發。", "Scheduled recording is timed by this app while it is running: recording starts automatically at the set time. Keep ASYSrec open (you can minimize it to the tray); exiting the app will not trigger it." } },
            { "启用全局热键", new[] { "啟用全域性熱鍵", "Enable global hotkeys" } },
            { "录制与停止使用同一个键（按一次开始 / 再按停止）", new[] { "錄製與停止使用同一個鍵（按一次開始 / 再按停止）", "Use the same key for record and stop (press once to start, again to stop)" } },
            { "录制键", new[] { "錄製鍵", "Record key" } },
            { "停止键", new[] { "停止鍵", "Stop key" } },
            { "暂停 / 继续键", new[] { "暫停 / 繼續鍵", "Pause / resume key" } },
            { "鼠标点击效果（录制画面显示点击圈）", new[] { "滑鼠點選效果（錄製畫面顯示點選圈）", "Mouse click effect (show click rings in recording)" } },
            { "摄像头叠加（录制画面中显示摄像头画面）", new[] { "攝像頭疊加（錄製畫面中顯示攝像頭畫面）", "Webcam overlay (show camera in recording)" } },
            { "摄像头", new[] { "攝像頭", "Camera" } },
            { "镜像画面", new[] { "映象畫面", "Mirror image" } },
            { "位置", new[] { "位置", "Position" } },
            { "全局热键不需要窗口处于前台；录制/停止可绑定同一个键（切换）或两个键。\r\n", new[] { "全域性熱鍵不需要視窗處於前臺；錄製/停止可繫結同一個鍵（切換）或兩個鍵。\r\n", "Global hotkeys work even when the window is in the background; record/stop can share one key (toggle) or use two keys.\r\n" } },
            { "鼠标点击效果通过低级鼠标钩子在录制画面中绘制点击圈（仅 Windows 生效）。\r\n", new[] { "滑鼠點選效果透過低階滑鼠鉤子在錄製畫面中繪製點選圈（僅 Windows 生效）。\r\n", "The mouse click effect draws click rings using a low-level mouse hook (Windows only).\r\n" } },
            { "摄像头叠加在录制画面中显示摄像头画面，点九宫格选择停靠位置（固定 16:9 取景框）。", new[] { "攝像頭疊加在錄製畫面中顯示攝像頭畫面，點九宮格選擇停靠位置（固定 16:9 取景框）。", "Webcam overlay shows the camera in the recording; click the 3×3 grid to choose its dock position (fixed 16:9 frame)." } },
            { "帧率", new[] { "幀率", "Frame rate" } },
            { "编码格式", new[] { "編碼格式", "Video codec" } },
            { "品质", new[] { "品質", "Quality" } },
            { "编码后端", new[] { "編碼後端", "Encoder backend" } },
            { "自动（找到 FFmpeg 用 FFmpeg，否则用 Windows 自带）", new[] { "自動（找到 FFmpeg 用 FFmpeg，否則用 Windows 自帶）", "Auto (FFmpeg if available)" } },
            { "自动（优先 FFmpeg）", new[] { "自動（優先 FFmpeg）", "Auto (FFmpeg first)" } },
            { "录制鼠标指针", new[] { "錄製滑鼠指標", "Record mouse cursor" } },
            { "FFmpeg 路径", new[] { "FFmpeg 路徑", "FFmpeg path" } },
            { "麦克风不可用，本次未录制麦克风。", new[] { "麥克風不可用，本次未錄製麥克風。", "Microphone unavailable; microphone was not recorded." } },
            { "系统声音不可用，本次未录制系统声音。", new[] { "系統聲音不可用，本次未錄製系統聲音。", "System sound unavailable; system sound was not recorded." } },
            { "不支持的桌面帧格式", new[] { "不支援的桌面幀格式", "Unsupported desktop frame format" } },
            { "FFmpeg 尚未启动", new[] { "FFmpeg 尚未啟動", "FFmpeg has not started" } },
            { "FFmpeg 合并音视频失败：", new[] { "FFmpeg 合併音影片失敗：", "FFmpeg failed to merge audio and video: " } },
            { "FFmpeg 停止超时", new[] { "FFmpeg 停止超時", "FFmpeg stop timed out" } },
            { "FFmpeg 编码失败（{0}）：{1}", new[] { "FFmpeg 編碼失敗（{0}）：{1}", "FFmpeg encoding failed ({0}): {1}" } },
            { "找不到 ffmpeg.exe", new[] { "找不到 ffmpeg.exe", "ffmpeg.exe not found" } },
            { "当前 FFmpeg 不支持所选的编码格式（{0}）", new[] { "當前 FFmpeg 不支援所選的編碼格式（{0}）", "The current FFmpeg does not support the selected codec ({0})" } },
            { "编码器尚未启动", new[] { "編碼器尚未啟動", "Encoder has not started" } },
            { "{0} 失败，HRESULT=0x{1}（{2}）", new[] { "{0} 失敗，HRESULT=0x{1}（{2}）", "{0} failed, HRESULT=0x{1} ({2})" } },
            { "{0} 失败：{1}", new[] { "{0} 失敗：{1}", "{0} failed: {1}" } },
            { "Media Foundation 只支持 MP4 输出", new[] { "Media Foundation 只支援 MP4 輸出", "Media Foundation supports MP4 output only" } },
            { "Media Foundation 只支持 AAC 音频", new[] { "Media Foundation 只支援 AAC 音訊", "Media Foundation supports AAC audio only" } },
            { "没有可用的音频输入，本次不录制音频。", new[] { "沒有可用的音訊輸入，本次不錄製音訊。", "No audio input available; audio will not be recorded." } },
            { "音频初始化失败：", new[] { "音訊初始化失敗：", "Audio initialization failed: " } },
            { "设备没有返回有效画面", new[] { "裝置沒有返回有效畫面", "Device returned no valid frames" } },
            { "Media Foundation 启动失败（{0}），已改用 FFmpeg。", new[] { "Media Foundation 啟動失敗（{0}），已改用 FFmpeg。", "Media Foundation failed to start ({0}); switched to FFmpeg." } },
            { "未找到 ffmpeg.exe", new[] { "未找到 ffmpeg.exe", "ffmpeg.exe not found" } },
            { "所选的输出格式 / 音频编码需要 FFmpeg", new[] { "所選的輸出格式 / 音訊編碼需要 FFmpeg", "The selected output format / audio codec requires FFmpeg" } },
            { "摄像头叠加启动失败：", new[] { "攝像頭疊加啟動失敗：", "Webcam overlay failed to start: " } },
            { "摄像头采集中断：", new[] { "攝像頭採集中斷：", "Camera capture interrupted: " } },
            { "设备采集中断：", new[] { "裝置採集中斷：", "Device capture interrupted: " } },
            { "录制已经启动", new[] { "錄製已經啟動", "Recording has already started" } },
            { "没有可用的编码器：Media Foundation 不可用，且未找到 FFmpeg。", new[] { "沒有可用的編碼器：Media Foundation 不可用，且未找到 FFmpeg。", "No encoder available: Media Foundation is unavailable and FFmpeg was not found." } },
            { "摄像头 {0}", new[] { "攝像頭 {0}", "Camera {0}" } },
            { "摄像头已经启动", new[] { "攝像頭已經啟動", "Camera has already started" } },
            { "摄像头启动超时", new[] { "攝像頭啟動超時", "Camera start timed out" } },
            { "摄像头不可用：", new[] { "攝像頭不可用：", "Camera unavailable: " } },
            { "没有检测到摄像头", new[] { "沒有檢測到攝像頭", "No camera detected" } },
            { "打开摄像头", new[] { "開啟攝像頭", "Open camera" } },
            { "Media Foundation 初始化", new[] { "Media Foundation 初始化", "Media Foundation initialization" } },
            { "创建摄像头读取器", new[] { "建立攝像頭讀取器", "Create camera reader" } },
            { "设置输出格式", new[] { "設定輸出格式", "Set output format" } },
            { "读取摄像头帧失败：", new[] { "讀取攝像頭幀失敗：", "Failed to read camera frame: " } },
            { "摄像头初始化被中止", new[] { "攝像頭初始化被中止", "Camera initialization aborted" } },
            { "摄像头返回了无效的分辨率", new[] { "攝像頭返回了無效的解析度", "Camera returned an invalid resolution" } },
            { "选择录制区域", new[] { "選擇錄製區域", "Select capture area" } },
            { "主显示器 ", new[] { "主顯示器 ", "Primary display " } },
            { "显示器 ", new[] { "顯示器 ", "Display " } },
            { "显示器", new[] { "顯示器", "Display" } },
            { "点击自动识别的窗口，或按住鼠标左键拖动框选区域；Esc 取消", new[] { "點選自動識別的視窗，或按住滑鼠左鍵拖動框選區域；Esc 取消", "Click a highlighted window, or drag with the left mouse button to select an area; Esc to cancel" } },
            { "空字形", new[] { "空字形", "Empty glyph" } },
            { "跟随系统", new[] { "跟隨系統", "Follow system" } },
            { "语言", new[] { "語言", "Language" } },
            { "更改语言后需重启软件生效", new[] { "變更語言後需重新啟動軟體才會生效", "Language changes take effect after restart" } },
            { "重启后生效", new[] { "重新啟動後生效", "Takes effect after restart" } },
        };
    }
}
