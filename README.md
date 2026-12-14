# Trayify

**Manage Edge web apps from one Windows window.** · [简体中文](README.zh-CN.md)

[Download Trayify.exe](https://github.com/luckyxb77/trayify/releases/latest/download/Trayify.exe)

## Get started

1. Save the executable in a permanent folder on a 64-bit Windows 10 (1703 or later) or Windows 11 PC with Edge and .NET Framework 4.8. Double-click it.
2. Find your web app. Trayify checks Edge profiles for installed app icons. If an app is missing, click **Add shortcut** and select its original Edge app shortcut. Adding it also starts tray management.
3. Enable **Close to tray**. Click the window's **×** to hide it and double-click the tray icon to restore it. **Open** starts or restores the app.
4. Optionally enable **Start at login**. Disable duplicate startup entries for the same app. Edge can briefly appear before hiding.

Click **×** to hide the manager in the system tray. Double-click its icon or launch Trayify again to restore the same window. Right-click the manager icon and choose **Exit manager** to quit. Managed apps keep running independently. Turning off **Close to tray** restores the app, stops its worker and removes its Trayify startup entry. When auto-start is off, use **Open** in Trayify to start the worker again.

## Manage the list

Click **⋯** beside an app to edit its display name, stop managing it, or remove it from the list. Clearing a display name restores the original name. Removing an app stops Trayify management and its startup entry, but keeps the Edge app installed. Use **Hidden** at the top to restore it. Tray management and startup remain off until you enable them again.

## Compatibility

Trayify looks for an Edge window whose title exactly matches the app name. Use unique, stable names. Edge updates, changing titles and duplicate windows can prevent matching. The overlay covers the caption close button. Alt+F4 can still close the app. Use **Hide to tray** from the tray menu if needed. Notifications depend on the site, Edge and Windows.

## Build and remove

Run `.\build.ps1` in PowerShell to build `bin\Trayify.exe`. The optional legacy `setup.ps1` supports a custom title and separate per-app installation. Avoid managing the same app both ways.

To remove the GUI version, turn off all managed apps, choose **Exit manager** from the tray and remove the executable and `%LOCALAPPDATA%\Trayify\Apps`. This folder contains local app shortcuts and settings. Keep it private.

[MIT license](LICENSE)
