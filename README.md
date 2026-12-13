# Trayify

**Keep an Edge web app in the Windows system tray.** · [简体中文](README.zh-CN.md)

Click the window's **×** to hide it. Double-click the tray icon to bring it back. Trayify was built for Teams on the web and can also manage installed Edge apps with a stable, unique window title.

## Get started

Use Windows 10 (1703 or newer) or Windows 11, 64-bit, with Microsoft Edge and .NET Framework 4.8. Install the site as an app in Edge and create a desktop shortcut. Open the app once and check the exact window title.

From the repository folder in PowerShell, replace the example shortcut and title with yours.

```powershell
$desktop = [Environment]::GetFolderPath('Desktop')
.\setup.ps1 -Shortcut "$desktop\My App.lnk" -Title "My App"
```

Open **Trayify - My App** on the desktop. The original shortcut stays intact. For a quiet start at sign-in, add `-StartAtLogin` during setup and turn off any separate startup entry for the same app. A window may briefly appear while Edge launches.

Use `-CheckOnly` to validate the shortcut and destination without installing. Run `.\build.ps1` to compile only. The scripts use the local .NET Framework compiler.

## How it works

Trayify matches a single Edge window by its exact title. It uses Windows UI Automation to locate the caption close button and temporarily covers it with a hide button. **Alt+F4** and other close commands can still close the app. If the button cannot be located, use **Hide to tray** from the tray menu.

Choose **Stop Trayify** to leave the app open or **Quit app and Trayify** to request that the app close as well. Notifications depend on Edge, Windows and the website.

## Limits and removal

Use a unique, stable title for each app. Changing titles, multiple matching windows, or changes to Edge's title bar can prevent reliable matching. The installer copies your original shortcut and saves the title locally under `%LOCALAPPDATA%\Trayify\<shortcut name>`. Keep those files private.

To remove Trayify, stop it, delete the Trayify shortcuts from the desktop and `shell:startup`, and delete the corresponding app folder. To reinstall with a different title, remove the old configuration first.

[MIT license](LICENSE)
