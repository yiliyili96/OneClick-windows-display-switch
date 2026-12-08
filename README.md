# Windows Display Switch

Windows 通知区域小工具，可一键在指定单屏和扩展模式之间切换。

## 使用

1. 在 Windows「设置 → 系统 → 屏幕」点「标识」。
2. 打开 WindowsDisplaySwitch.exe，点「识别屏幕」，对照同一台物理显示器选中要保留的屏幕。
3. 点「只在 1 上显示」或「扩展显示器」。关闭窗口可收起到通知区域，左键单击通知区域图标可在两种模式间切换。

## 构建

在此目录运行 PowerShell。

```powershell
$compiler = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
New-Item -ItemType Directory -Force dist | Out-Null
& $compiler /nologo /target:winexe /win32icon:ScreenSwitch.ico /out:dist/WindowsDisplaySwitch.exe Program.cs Display.cs
```

## 兼容性与数据

在 Windows 11 上构建，依赖 Windows 显示配置接口。扩展模式使用 Windows 保存的扩展布局。应用在当前用户的本地应用数据目录记住所选屏幕。程序无需联网。

反馈问题时，请提供 Windows 版本、连接方式和复现步骤。分享日志或截图前，请遮盖用户名和显示设备标识。

## 许可证

[MIT](LICENSE)
