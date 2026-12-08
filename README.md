# Windows Display Switch

<img src="docs/app-icon.png" width="88" alt="Windows Display Switch icon">

**单屏与扩展，一键切换** · Keep one specific monitor or restore your extended desktop from the Windows tray.

<img src="docs/app-screenshot.png" width="420" alt="Windows Display Switch running on Windows with anonymized device labels">

[下载 Windows 免安装版 / Download for Windows](../../releases/latest)

[简体中文](#简体中文) · [English](#english) · [Build / 构建](#build--构建) · [Releases](../../releases)

## 简体中文

**平时用两块屏做事，开会或专注时只想留一块？点一下就收回到单屏，再点一下恢复扩展桌面。**

比如平时左边放资料、右边写东西，需要专心时就只留一块。回到双屏时，Windows 会恢复保存的扩展布局。

**快速上手。** 先在 Windows 显示设置点「标识」，再在应用里点「识别屏幕」并选择要保留的屏幕。随后点「只在 1 上显示」或「扩展显示器」。

关闭窗口后，单击托盘图标可在两种模式之间切换。扩展模式使用 Windows 保存的布局。 需要 Windows 11。设备选择保存在本机，应用无需联网。反馈问题时请遮盖截图中的个人信息和设备 ID。

## English

**Use two screens for work, but want just one for a call or a focused stretch? Switch to one screen in a click, then extend your desktop again when you're ready.**

Keep reference material on one screen and your work on the other. When you return to two screens, Windows uses your saved extended layout.

**Quick start.** Use Identify in Windows Display Settings, then click Identify screens (识别屏幕) in the app and select the monitor to keep. Click Only on 1 (只在 1 上显示) or Extend (扩展显示器).

Close the window to keep the app in the tray. Click the tray icon to toggle between modes. Extend uses the layout saved by Windows. Requires Windows 11. Device selections stay on your PC, and the app works offline. Remove personal information and device IDs from screenshots when reporting an issue. The app interface is in Simplified Chinese.

## Build / 构建

Run in PowerShell from the repository root. 在仓库根目录打开 PowerShell。

```powershell
$compiler = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
New-Item -ItemType Directory -Force dist | Out-Null
& $compiler /nologo /target:winexe /win32icon:ScreenSwitch.ico /out:dist/WindowsDisplaySwitch.exe Program.cs Display.cs
```

## License / 许可证

[MIT](LICENSE)
