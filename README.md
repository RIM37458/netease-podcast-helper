# 网易云播客助手

Windows 桌面工具，用于解析网易云音乐单期播客或歌曲链接、选择节目主音频和关联歌曲、管理下载队列。完整版还支持在本机把音频分成人声、鼓、贝斯和其他乐器四轨。

## 选一个版本

从 [Releases](https://github.com/RIM37458/netease-podcast-helper/releases/latest) 下载对应的启动器压缩包，解压到可写目录。两个版本请分开存放。运行环境为 Windows 10 / 11 x64 和 .NET Framework 4.8。

| 发布包 | 包含内容 | 需要自行准备 |
| --- | --- | --- |
| `podcast-lite-win-x64.zip` | 极简版启动器，适合只下载音频 | yt-dlp |
| `podcast-full-win-x64.zip` | 完整版启动器、分轨脚本、使用说明 | yt-dlp、FFmpeg、FFprobe，分轨环境可选 |

本仓库提供完整版 C# 源码和 Python 分轨脚本。极简版仅提供编译好的启动器。发布包未经数字签名。

## 首次使用

1. 在 `启动器.exe` 旁边找到或新建 `程序` 文件夹。将 [yt-dlp 的 Windows x64 版本](https://github.com/yt-dlp/yt-dlp/releases/download/2026.08.19/yt-dlp.exe) 保存为 `程序\yt-dlp.exe`。
2. 完整版还需要从 [FFmpeg 构建包](https://github.com/yt-dlp/FFmpeg-Builds/releases) 中取出 `ffmpeg.exe` 和 `ffprobe.exe`，一起放入 `程序` 文件夹。
3. 双击 `启动器.exe`，粘贴分享链接，点击「解析链接」。选择有权下载的音频后加入队列并开始下载。

请只处理获得授权且平台允许下载的内容。登录、付费或地区限制可能导致下载失败。队列文件可能包含本机路径和任务记录，分享程序时请使用干净的发布包。

## 完整版分轨（可选）

只下载音频时无需配置 Python。要分轨，请将独立的 Python 3.12 x64 环境放在 `程序\CPU`，确保解释器为 `程序\CPU\python.exe`。在该环境中安装 Demucs 4.0.1、PyTorch 和 torchaudio 2.6.0 CPU 版、NumPy 及 SoundFile。组件来源见 [组件说明](组件说明.txt)。

仅使用可信来源的官方 `htdemucs` 模型。模型文件应位于 `程序\CPU\models\hub\checkpoints\955717e8-8726e21a.th`。在界面中选择「本地音频分轨」或勾选队列中的「分轨」。结果保存在 `四轨` 文件夹。详细操作见 [使用说明](使用说明.txt)。

## 从源码构建完整版

在仓库根目录运行以下 PowerShell 命令。

```powershell
.\build.ps1
```

构建脚本使用 .NET Framework 自带的 C# 编译器生成 `Release\启动器.exe`，并复制说明文件及分轨脚本。按上面的步骤把所需组件放入 `Release\程序` 后即可启动。
