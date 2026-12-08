# Windows Display Switch

**单屏与扩展，一键切换** · Keep one specific monitor or restore your extended desktop from the Windows tray.

![Windows Display Switch cover illustration](docs/overview.png)

[简体中文](#简体中文) · [English](#english) · [Build / 构建](#build--构建) · [Releases](../../releases)

## 简体中文

**快速上手。** 先在 Windows 显示设置点「标识」，再在应用里点「识别屏幕」并选择要保留的屏幕。随后点「只在 1 上显示」或「扩展显示器」。

关闭窗口后，单击托盘图标可在两种模式之间切换。扩展模式使用 Windows 保存的布局。 需要 Windows 11。设备选择保存在本机，应用无需联网。反馈问题时请遮盖截图中的个人信息和设备 ID。

## English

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
