# JoySelector — Per-Application Joystick Selector (Windows Only)

> **Platform:** Windows only (Windows 10 / 11, x64 host; supports both 64-bit and 32-bit target applications).

**JoySelector** is a **Windows-only** system tray utility that helps you expose **only the selected joystick devices** to each application when multiple joysticks, throttles, rudder pedals, or controllers are connected to your PC.

![JoySelector Screenshot](docs/screenshot.png)

## Why JoySelector?

- **Bypass Device Count Limits (e.g., IL-2 8-Joystick Limit)**: Simulators such as **IL-2 Sturmovik** only recognize up to **8 joystick devices**. By hiding unnecessary devices and enabling only the ones you need, you can keep using your preferred flight/racing hardware without hitting the limit.
- **Stop Unplugging USB Cables or Flipping Hub Switches**: Disable conflicting devices or controllers that send unwanted/noisy inputs in software—no need to physically unplug USB cables or toggle powered USB hub switches every time you switch games.
- **Different Settings Per Executable (`.exe`)**: Each application executable can have its own independent joystick selection profile, even when multiple executables live in the same folder.
- **Automatic Detection & Application on Launch**: Once you specify a target binary (`.exe`), JoySelector automatically detects when that executable is launched and applies its saved joystick configuration—even if you start the app normally outside JoySelector.

## Key Features

- **System Tray & Right-Click Management**
  - Registers a multi-resolution gamepad icon directly via Win32 `Shell_NotifyIconW` (with `TaskbarCreated` auto-recovery).
  - Right-click the tray icon to open JoySelector, add `.exe` profiles, enable/disable or launch configured apps, refresh devices, backup/restore settings, open the debug log viewer, switch languages, toggle Windows startup, or exit.
- **Per-Binary Joystick Selection (Checkbox Enable / Disable)**
  - Automatically detects `x64` vs `x86` (32-bit) PE architecture of each selected `.exe`.
  - Unifies **DirectInput8**, **WinMM**, and **XInput** (`xinput1_4`, `xinput1_3`, `xinput9_1_0`) devices.
  - Toggle checkboxes to enable or hide individual joysticks with live `joyorder.ini` sync and safe `.joyorder.bak` backup/restore for any pre-existing non-JoySelector DLLs.
- **Multi-Language Support (English Default)**
  - Built-in **English** (default), **한국어**, **日本語**, and **简体中文** (`zh-CN`), switchable live from the UI or tray menu.
  - Extensible: drop any additional `<lang>.json` locale pack into `%AppData%\JoyOrder\locales\` and restart JoySelector to pick it up automatically.
- **JSON / YAML Storage & Backup / Restore**
  - Switch primary storage format between **JSON** (`profiles.json`) and **YAML** (`profiles.yaml`) in `%AppData%\JoyOrder\`.
  - Automatic rolling backups saved to `%AppData%\JoyOrder\backups\` on changes (keeps the latest 20 snapshots).
  - Manual **Backup...** (export `.json` or `.yaml`) and **Restore...** (import `.json` / `.yaml` / `.yml`) from both the main window and tray menu.
- **Built-in Debug Log Viewer**
  - View `<TargetAppDir>\joyorder_debug.log` and `%AppData%\JoyOrder\error.log` directly inside the app with 1-second auto-refresh, copy, clear, open folder, and a one-click **Enable Debug Log & Apply** button.
- **Window Position Persistence**
  - Remembers the main window's position, size, and maximized state across restarts with multi-monitor safety.

---

## 한국어 소개

> **지원 운영체제:** **Windows 전용** (Windows 10 / 11 64비트 환경 · 대상 앱은 64비트 및 32비트 모두 지원)

**JoySelector**는 **Windows 운영체제 전용** 소프트웨어로, 여러 개의 조이스틱이 연결되어 있을 경우 어플리케이션별로 **선택된 조이스틱 디바이스만 인식**되도록 도와주는 시스템 트레이 유틸리티입니다.

- **조이스틱 인식 개수 제한 해결 (예: IL-2 8개 제한)**: **IL-2**와 같이 최대 **8개의 조이스틱만 인식**하는 어플리케이션에서 불필요한 조이스틱을 감추고 필요한 조이스틱 디바이스만 활성화하여 원하는 장비를 사용할 수 있게 해줍니다.
- **USB 분리·허브 스위치 조작 불필요**: 조이스틱 디바이스 간 충돌이 발생하거나 불필요한 입력을 보내는 디바이스를 소프트웨어적으로 비활성화할 수 있어, 매번 USB 케이블을 뽑거나 USB 허브 스위치를 일일이 켜고 끄지 않아도 됩니다.
- **실행 파일(`.exe`)별 개별 설정**: 선택된 어플리케이션의 실행 파일별로 서로 다른 조이스틱 활성/비활성 설정을 저장하고 자동으로 적용할 수 있습니다(같은 폴더에 여러 `.exe`가 있어도 개별 적용).
- **바이너리 실행 자동 인식 및 설정 적용**: 대상 바이너리(`.exe`)를 지정해 두면, 해당 실행 파일이 실행될 때 자동으로 이를 인식하여 저장된 조이스틱 설정을 적용해 줍니다(평소처럼 직접 실행해도 자동 적용).

## Running

Run the standalone single-file executable (includes .NET runtime, WPF UI, locales, and all 10 x64/x86 proxy DLLs):
```powershell
.\dist\JoySelector.exe
```
Pass `--minimized` to start quietly in the system tray.

## Rebuilding from Source

```powershell
powershell -ExecutionPolicy Bypass -File .\build-all.ps1
```

## Changelog

See [CHANGELOG.md](CHANGELOG.md) for the full release history. Every binary release on [GitHub Releases](https://github.com/mangchiandjjoe/JoySelector/releases) includes a changelog section.
