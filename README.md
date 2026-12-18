# 网易云播客助手

**从单期播客中选择要保存的音频，或将本地音乐拆分成四条独立音轨。**

有些网易云音乐播客同时提供节目主音频和关联歌曲。想保留主持人的讲解和整期内容，可以选择「主音频」。只想整理节目里的音乐，可以选择平台列出的「关联歌曲」。完整版还支持导入本地音频，在电脑上分离人声、鼓、贝斯和其他乐器，方便练习和编曲参考。

[版本说明与校验值](https://github.com/RIM37458/netease-podcast-helper/releases/latest) · [操作手册](使用说明.txt) · [问题反馈](https://github.com/RIM37458/netease-podcast-helper/issues)

## 选择版本

| Windows 下载 | 适用场景 | 需要自行准备 |
| --- | --- | --- |
| [极简版](https://github.com/RIM37458/netease-podcast-helper/releases/latest/download/podcast-lite-win-x64.zip) | 解析分享链接，下载节目或歌曲 | yt-dlp |
| [完整版](https://github.com/RIM37458/netease-podcast-helper/releases/latest/download/podcast-full-win-x64.zip) | 批量整理、调整队列、校验音频，按需进行四轨分离 | yt-dlp、FFmpeg、FFprobe，分轨环境可选 |

两个版本均适用于 Windows 10 / 11 x64 和 .NET Framework 4.8。请将下载的压缩包分别解压到可写目录。**发布包不含第三方运行组件**，请先按照下文配置再启动。仓库提供完整版源码，极简版仅提供编译好的启动器。程序未经数字签名。

## 首次使用

1. 在 `启动器.exe` 旁边找到或新建 `程序` 文件夹。将 [yt-dlp 的 Windows x64 版本](https://github.com/yt-dlp/yt-dlp/releases/download/2026.08.19/yt-dlp.exe) 保存为 `程序\yt-dlp.exe`。
2. 完整版还需要从 [FFmpeg 构建包](https://github.com/yt-dlp/FFmpeg-Builds/releases) 中取出 `ffmpeg.exe` 和 `ffprobe.exe`，一起放入 `程序` 文件夹。
3. 双击 `启动器.exe`，粘贴分享链接，点击「解析链接」。选择有权下载的音频后加入队列并开始下载。

请只处理获得授权且平台允许下载的内容。登录、付费或地区限制可能导致下载失败。队列文件可能包含本机路径和任务记录，分享程序时请使用干净的发布包。

## 完整版操作示例

### 保存整期节目或其中的歌曲

1. 粘贴一条或多条分享链接，按 `Ctrl + Enter`。纯数字会按节目编号解析。
2. 在「选择音频」窗口核对勾选项。有关联歌曲时程序会优先勾选歌曲，想下载整期时请勾选「主音频」，并取消不需要的歌曲。关联歌曲取决于节目提供的信息。
3. 点击「加入队列」和「开始队列」。暂停在当前任务结束后生效。失败时可以查看错误信息并单独重试。
4. 下载完成后双击任务定位文件。新音频保存在 `原音频` 文件夹，移除队列项目会保留文件。

### 将本地录音或音乐分成四轨

配置好分轨环境后，点击「本地音频分轨」，选择 MP3、WAV、FLAC、OGG 或 AIFF 文件，再开始队列。程序保留本地原件，并在 `四轨` 下生成 `vocals.wav`、`drums.wav`、`bass.wav` 和 `other.wav`。每分钟音频约需 85 MB 输出空间。模型分离的音轨可能出现串音或失真。

## 配置分轨环境（可选）

只下载音频时无需配置 Python。要分轨，请将独立的 Python 3.12 x64 环境放在 `程序\CPU`，确保解释器为 `程序\CPU\python.exe`。在该环境中安装 Demucs 4.0.1、PyTorch 和 torchaudio 2.6.0 CPU 版、NumPy 及 SoundFile。组件来源见 [组件说明](组件说明.txt)。

仅使用可信来源的官方 `htdemucs` 模型。模型文件应位于 `程序\CPU\models\hub\checkpoints\955717e8-8726e21a.th`。在界面中选择「本地音频分轨」或勾选队列中的「分轨」。结果保存在 `四轨` 文件夹。详细操作见 [使用说明](使用说明.txt)。

## 从源码构建完整版

在仓库根目录运行以下 PowerShell 命令。

```powershell
.\build.ps1
```

构建脚本使用 .NET Framework 自带的 C# 编译器生成 `Release\启动器.exe`，并复制说明文件及分轨脚本。按上面的步骤把所需组件放入 `Release\程序` 后即可启动。
