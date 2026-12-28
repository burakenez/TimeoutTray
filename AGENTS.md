# AGENTS.md

TimeoutTray is a Windows tray app that edits the screen and sleep timeouts of the active power plan, and the screen saver settings.

## Structure

- `src/Program.cs`: entry point and single-instance check
- `src/TrayApp.cs`: tray icon, menu, presets and startup option
- `src/PowerSettings.cs`: all power plan access, through `powrprof.dll`
- `src/ScreenSaver.cs`: all screen saver access, through `SystemParametersInfo` and the registry
- `src/DarkRenderer.cs`: menu drawing for the Windows dark theme
- `src/AssemblyInfo.cs`: version number, also used by the installer
- `src/app.ico`: icon for the exe and the tray (16 to 256 px; only the 256 px image may be PNG-compressed, or the tray icon is corrupted)
- `src/app.manifest`: DPI awareness and `asInvoker` privileges
- `setup/TimeoutTray.iss`: Inno Setup script for the per-user installer
- `tests/Tests.cs`: end-to-end tests that drive the real menu
- `build.ps1`: build and test script; output goes to `bin/` (not committed)

## Commands

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1        # build
powershell -ExecutionPolicy Bypass -File build.ps1 -Test  # build and test
```

Exit a running TimeoutTray before building, because it locks the exe. The tests change the real power settings, screen saver settings and the startup registry value, then restore them. Do not kill them midway. They also install and uninstall the app, unless it is already installed or set to start with Windows.

To release, update the version in `src/AssemblyInfo.cs`, build and test, then attach `bin/TimeoutTray.exe` and `bin/TimeoutTray-Setup.exe` to a GitHub release tagged `vX.Y.Z`.

## Coding rules

- The compiler is the one shipped with .NET Framework 4, so use **C# 5** only: no `$""` strings, `?.`, `out var`, `nameof` or expression-bodied members.
- No third-party packages (Inno Setup is used only to build the installer), and nothing that requires administrator rights.
- Timeouts are in seconds, and `0` means Never.
- Keep power plan calls in `PowerSettings`. Check every return code; failures throw `Win32Exception`.
- Always write both the plugged in and battery values.
- Never cache power or screen saver settings. Windows is the source of truth, so read them when needed.
- Create menu commands with `TrayApp.Item`, which reports errors and refreshes the status.
- Warnings are errors. Run the tests before committing, and update `README.md` when behavior changes.
