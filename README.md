# JoyOrder — Per-Application Joystick Order Manager

A Windows system tray application that ensures selected joysticks are recognized **only in your specified 0-based order (`#0`, `#1`, `#2`, ...)** when launching specific applications (`.exe`).

## Key Features

- **System Tray & Right-Click Management**
  - Registers a multi-resolution gamepad icon directly via Win32 `Shell_NotifyIconW` (with `TaskbarCreated` auto-recovery).
  - Right-click the tray icon to open the manager, add `.exe` profiles, enable/disable or launch configured apps, refresh devices, backup/restore settings, open the debug log viewer, switch languages, toggle Windows startup, or exit.
- **Per-Binary Selection & 0-Based Ordering (`#0`, `#1`, ...)**
  - Automatically detects `x64` vs `x86` (32-bit) PE architecture of each selected `.exe`.
  - Unifies **DirectInput8** (`EnumDevices`, `EnumDevicesBySemantics`, and `IDirectInputDevice8::GetProperty(DIPROP_JOYSTICKID)`), **WinMM**, and **XInput** (`xinput1_4`, `xinput1_3`, `xinput9_1_0`) devices.
  - Checkbox selection + `▲`/`▼` reordering with live `joyorder.ini` sync and safe `.joyorder.bak` backup/restore for any pre-existing non-JoyOrder DLLs.
- **Multi-Language Support (English Default)**
  - Built-in **English** (default), **한국어**, and **日本語**, switchable live from the UI or tray menu.
  - Extensible: drop any additional `<lang>.json` locale pack into `%AppData%\JoyOrder\locales\` and restart JoyOrder to pick it up automatically.
- **JSON / YAML Storage & Backup / Restore**
  - Switch primary storage format between **JSON** (`profiles.json`) and **YAML** (`profiles.yaml`) in `%AppData%\JoyOrder\`.
  - Automatic rolling backups saved to `%AppData%\JoyOrder\backups\` on changes (keeps the latest 20 snapshots).
  - Manual **Backup...** (export `.json` or `.yaml`) and **Restore...** (import `.json` / `.yaml` / `.yml`) from both the main window and tray menu.
- **Built-in Debug Log Viewer**
  - View `<TargetAppDir>\joyorder_debug.log` (DirectInput8 / WinMM / XInput proxy trace) and `%AppData%\JoyOrder\error.log` directly inside the app with 1-second auto-refresh, copy, clear, open folder, and a one-click **Enable Debug Log & Apply** button.

## Running

Run the standalone single-file executable (includes .NET runtime, WPF UI, locales, and all 10 x64/x86 proxy DLLs):
```powershell
.\dist\JoyOrder.exe
```
Pass `--minimized` to start quietly in the system tray.

## Rebuilding from Source

```powershell
powershell -ExecutionPolicy Bypass -File .\build-all.ps1
```
