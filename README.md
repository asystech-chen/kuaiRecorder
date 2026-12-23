# ASYSmic

简单轻快的 Windows 录音工具（.NET Framework 4.8 + WinForms + NAudio 2.2.1）。

## 功能

- 录音 / 结束、暂停 / 继续、放弃本段并重新录制（主界面为纯图标按钮，带悬停提示）
- 播放上一次录音（原生 TrackBar 进度条可拖动）
- 主界面使用 Windows 原生控件（ComboBox、Button、Panel、TrackBar、Label）；仅波形为自绘
- 主界面选择麦克风；可同时录制系统声音（WASAPI 回环）
- 实时波形 + 计时
- 实时音量条（响度表）：原生 ProgressBar，按实际写入录音的音频计算 RMS（dBFS）；空闲时也持续显示「麦克风」「系统声音」两条实时电平；未开启录制的音源变暗但仍显示电平
- 降噪：SpeexDSP（可选择弱 / 中 / 强，仅作用于麦克风）
- 输出：WAV（16/24 位）、M4A (AAC)、MP3；可选 44.1/48 kHz、单声道/立体声、码率
  - 有损格式使用 Windows 自带的 Media Foundation 编码器，停止录音后转码，不需要 FFmpeg
- 设置页：设备、录制麦克风、系统声音、降噪、输出目录、文件命名、格式相关选项、恢复出厂设置
- 文件命名：默认自动编号（`asysmic_001.wav`、`asysmic_002.wav`…，扫描输出目录取最大编号 +1，不会覆盖），可在设置里改为日期时间命名
- 设置保存在 `%APPDATA%\AsysMic\settings.ini`
- 多语言：界面与安装包支持简体中文 / 繁體中文 / English，默认跟随系统语言，可在设置页切换（重启后生效）

## 构建

首次克隆需带子模块（公共代码在 `third_party/asys-common`）：

```bash
git clone --recursive <仓库地址>
# 已克隆但未初始化子模块时：
git submodule update --init --recursive
```

```bash
./build.sh             # 编译到 build/
./package.sh --ffmpeg both   # 打便携 zip + NSIS 安装包（none / bundled / both）
```

产物在 `build/`：`asysmic.exe` + NAudio DLL + `speexdsp.dll`，约 1 MB 以内，目标机器不需要安装 .NET；安装包/便携包在 `dist/`。
需要 .NET SDK（可用 `~/.dotnet/dotnet`，脚本会优先用它）。

## 目录

- `MainForm.cs` — 主界面与录音状态机
- `SettingsForm.cs` — 设置页
- `Controls/` — 图标按钮（原生 Button + 运行时绘制的图标）、波形控件（图标全部用 GDI+ 矢量绘制）
- `Audio/Recorder.cs` — 采集 / 混音 / 降噪 / 写 WAV
- `Audio/NoiseSuppression.cs` — SpeexDSP P/Invoke 与 20ms 帧处理器
- `Audio/FormatConverter.cs` — WAV → M4A / MP3
- `Audio/Playback.cs` — 上次录音播放
- `DpiHelper.cs` — DPI 缩放（做法同 OfficeGO）
- 注：`Controls/CardPanel.cs`、`Controls/SeekBar.cs`、`Controls/LevelMeter.cs` 是旧版自绘 UI 的遗留文件，当前未使用

## 第三方组件

- NAudio 2.2.1（MIT）
- SpeexDSP 1.2.1（BSD-3-Clause）：`lib/speexdsp.dll` 取自 tryAGI.SpeexDspSharp 1.0.0 NuGet 包的 win-x64 原生运行时

© 2026 ASYS科技 版权所有
