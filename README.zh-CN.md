# Trayify

**让 Edge 网页应用收进 Windows 系统托盘。** · [English](README.md)

点击窗口右上角的 **×** 收起应用，双击托盘图标恢复。Trayify 最初用于 Teams 网页版，也适用于窗口标题固定且唯一的其他 Edge 网页应用。

## 安装

需要 64 位 Windows 10（1703 或更新版本）或 Windows 11、Microsoft Edge 和 .NET Framework 4.8。先在 Edge 中把网站安装为应用并创建桌面快捷方式。打开应用，记下完整窗口标题。

在项目目录打开 PowerShell，把示例中的快捷方式和窗口标题替换成实际名称。

```powershell
$desktop = [Environment]::GetFolderPath('Desktop')
.\setup.ps1 -Shortcut "$desktop\我的应用.lnk" -Title "我的应用"
```

双击桌面的 **Trayify - 我的应用** 启动。原快捷方式会保留。安装时添加 `-StartAtLogin` 可在登录后自动收起应用，Edge 启动时窗口可能短暂出现。请避免同一应用重复自启。

添加 `-CheckOnly` 只检查快捷方式和安装位置。单独运行 `.\build.ps1` 可用本机 .NET Framework 编译器构建程序。

## 操作与限制

Trayify 根据完整标题匹配一个 Edge 窗口，通过 Windows UI 自动化定位关闭按钮，再覆盖一个收起按钮。**Alt+F4** 等关闭命令仍可直接关闭网页应用。如果标题栏布局发生变化，可右键托盘图标选择 **Hide to tray**。

选择 **Stop Trayify** 可退出助手并保留应用窗口，选择 **Quit app and Trayify** 会同时请求关闭应用。消息通知取决于 Windows、Edge 和网站设置。

标题频繁变化或多个窗口同名时可能匹配失败。配置保存在 `%LOCALAPPDATA%\Trayify\<快捷方式名称>`，其中的快捷方式和标题请勿公开。

卸载或重新配置前，先退出助手，再删除桌面及 `shell:startup` 中对应的 Trayify 快捷方式和该应用的配置文件夹。

[MIT 开源许可证](LICENSE)
