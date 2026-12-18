# AniGif · 莓果手帐

实时 GIF 录屏制作软件。适用于 64 位 Windows，支持选区录制、逐帧剪辑、添加字幕和贴纸，并在本机导出动画。

![AniGif 编辑器主窗口](设计审核/编辑器实拍/01-主窗口.png)

## 快速开始

1. 下载并完整解压仓库，或运行 `git clone https://github.com/meilawiet/anigif.git`。请放在有写入权限的目录中。
2. 双击 `AniGif.exe`。在「录制设置」中选择手动结束或定时录制，设置帧率，点击「选区录制」并拖出范围。松开鼠标即开始录制。
3. 点击悬浮窗的「结束录制」返回编辑器。也可以先最小化主窗口，点击草莓悬浮球发起录制。
4. 拖动时间线两端选择片段。按 `Ctrl+T` 仅保留选段，按 `Delete` 删除选段并拼接前后画面。编辑完成后导出文件，退出前请保存想保留的版本。

支持导入 GIF 和图片序列、倒放与往返循环、局部循环、分段字幕、裁剪、滤镜及一键表情特效。详见[使用说明](使用说明.txt)和[录制与剪辑截图](设计审核/录制与选段)。

## 可选的媒体功能

基础录屏和普通 GIF 导出可直接使用。视频导入、MP4、WebP、APNG 导出和 GIF 全局调色需要 FFmpeg。在项目根目录打开 PowerShell，运行以下命令一次。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\install-ffmpeg.ps1
```

脚本从 PyPI 下载指定版本的 Windows x64 包，校验安装包与程序的 SHA-256，将程序放入 `tools\ffmpeg\ffmpeg.exe`。无须安装 Python 或配置系统 PATH。离线安装可通过 `-WheelPath` 指定[对应的下载包](tools/ffmpeg/package.json)。详见[开源组件说明](开源组件说明.md)。

## 从源码构建

使用 64 位 Windows 自带的 .NET Framework 4.x 编译器。先关闭正在运行的 AniGif，再从项目根目录执行以下命令。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
Start-Process .\AniGif.exe -ArgumentList '--self-test' -Wait -PassThru | Select-Object ExitCode
```

退出码 0 表示自检通过。`tests` 中的界面测试需要交互式 Windows 桌面、Python 3、Tk 和 Pillow，会实际操作窗口。例如运行 `python -B .\tests\timeline-qa.py` 检查时间线。

`build-temp`、`capture-cache` 和 `exports` 分别用于构建及测试、录制缓存和个人导出，均不纳入版本控制。
