# TimeoutTray

A small Windows tray app for viewing and changing the **Screen Off** and **System Sleep** timeouts and the **screen saver**. It edits the active Windows power plan and your Windows screen saver settings, so changes also show up in Windows Settings.

## Features

- Left-click or right-click the tray icon to open the menu. There is no console window.
- The current timeouts are at the top of the menu and in the icon's tooltip. They are re-read each time, so changes made elsewhere show up too.
- **Screen timeout:** 1, 2, 3, 5, 10, 15, 30 or 60 minutes, or Never.
- **Sleep timeout:** 5, 10, 15, 20, 30, 45, 60 or 120 minutes, or Never.
- **Presets** set both at once:

  | Preset | Screen | Sleep |
  |---|---|---|
  | Work | 15 minutes | 60 minutes |
  | Quick Off | 1 minute | 5 minutes |
  | Never Off | Never | Never |

- **Use screen saver** turns the screen saver on or off. If none was selected, it uses Blank; if no timeout was set, it uses 10 minutes.
- **Select screen saver** lists the screen savers installed in Windows. Selecting one also turns the screen saver on.
- **Screen saver timeout:** 1, 2, 3, 5, 10, 15, 30 or 60 minutes. Choose less than the screen timeout, or the screen turns off first. Presets do not change the screen saver.
- The menu follows the Windows light or dark theme.
- **Start with Windows**, **Open Windows Power Settings** and **Exit**.

Every screen or sleep timeout change applies to both plugged in and battery modes. If the two differ (because they were set elsewhere), the menu shows both on devices with a battery. The checkmark and tooltip follow the power source in use.

## Install

Requires 64-bit Windows 10 or 11, and no administrator rights. Download one of these from the [latest release](https://github.com/burakenez/timeout-tray/releases/latest):

- **`TimeoutTray-Setup.exe`** (installer): installs for your user account and adds a Start menu shortcut. You can choose the folder, a desktop shortcut and **Start with Windows**. Uninstall it from Windows Settings > Apps. To update, run the newer installer.
- **`TimeoutTray.exe`** (portable): a single file that runs from any folder.

The files are not code-signed, so Windows SmartScreen may warn you. Choose **More info > Run anyway** if you trust the download.

## Build

The script uses the .NET Framework compiler included with Windows, so the app needs no other tools. The installer needs [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`winget install JRSoftware.InnoSetup`); without it, only the portable exe is built.

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

This creates the portable `bin\TimeoutTray.exe` and the installer `bin\TimeoutTray-Setup.exe`. Exit the app before rebuilding.

To run the tests as well, add `-Test`. They change your real power and screen saver settings for a few seconds, then restore them. They also install and uninstall the app, unless it is already installed or set to start with Windows.

## Run

Start TimeoutTray from the Start menu, or run the portable `TimeoutTray.exe`. Windows may place the icon in the overflow area (the `^` on the taskbar); drag it onto the taskbar to keep it visible.

### Run on Windows startup

1. If you use the portable version, put `TimeoutTray.exe` where you want to keep it.
2. Run it, open the menu and click **Start with Windows**.

Click it again to turn it off. The option is stored for your user account under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. If you move the exe, run it from its new location and click the option again.
