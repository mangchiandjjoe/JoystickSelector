# Changelog

All notable changes to **JoySelector** are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added
- Added open-source [`PRIVACY.md`](PRIVACY.md) Privacy Policy and linked it from `CODE_SIGNING.md` and `README.md`.
- Added MIT [`LICENSE`](LICENSE), SignPath Foundation [`CODE_SIGNING.md`](CODE_SIGNING.md) policy, and GitHub Actions build/signing/release workflow (`.github/workflows/release.yml`).

## [1.4.0] - 2026-12-23

### Changed
- Renamed application, standalone executable (`JoystickSelector.exe`), window titles, tray tooltip, startup registry key, locales (`en`, `ko`, `ja`, `zh-CN`), and GitHub repository from **JoySelector** to **JoystickSelector**.
- Updated version metadata and window title version display to `1.4.0`.

### Added
- Added **Open Source Used** section with project links and licenses to `README.md`.
- Embedded version metadata (`Version`, `AssemblyVersion`, `FileVersion`, `InformationalVersion`, `Product`, `Description`) into `JoystickSelector.exe` PE properties.
- Display the current version number dynamically in the main window title bar (e.g., `JoystickSelector v1.4.0 — Application Joystick Selector`).

## [1.3.0] - 2026-12-23

### Added
- Restored joystick reordering (`▲`/`▼` buttons and 0-based `#0`, `#1`, `#2`, ... badges) and native proxy ordering (`DirectInput8` `DIPROP_JOYSTICKID` & `EnumDevices`, `WinMM`, `XInput`).
- Added `HasCustomOrder` persistence (JSON & YAML): profiles **initially sort alphabetically**, and once reordered with `▲`/`▼`, the **custom order is preserved permanently** across refreshes and restarts.
- Added localized ordering explanation (`SectionOrderHint`) inside the UI (`en`, `ko`, `ja`, `zh-CN`) and in `README.md`.

### Changed
- Removed `Per-` from the English application title, tray tooltip, and README heading (`JoySelector — Application Joystick Selector`).

## [1.2.1] - 2026-12-23

### Added
- Smart bottom-left toggle button: switches from **`Disable & Remove Proxy`** (red) to **`Enable & Apply Proxy`** (green) when a profile is disabled, allowing one-click re-enabling.
- Toggling the **`Profile Enabled`** header checkbox now immediately enables/applies or disables/removes the proxy (including prompting for Administrator restart if needed).

## [1.2.0] - 2026-12-23

### Added
- Added **Simplified Chinese (`zh-CN` / 简体中文)** localization and `Microsoft YaHei` UI font fallback.

### Fixed
- Detect missing write permissions on protected folders (such as `C:\Program Files\...`), highlight the status bar warning in amber, and offer a one-click **Restart as Administrator** prompt when clicking **Save & Apply**.

### Changed
- Automatically save and apply (`joyorder.ini` + proxy DLLs) immediately whenever a joystick checkbox is toggled, even before pressing **Save & Apply** manually.
- Sorted the right-hand joystick device list alphabetically by name (case-insensitive, with stable key tie-breaker).

### Documentation
- Explicitly stated that **JoySelector** is **Windows only** (Windows 10/11 x64 host; supports x64 and x86 target apps).
- Added real-world usage scenarios (e.g., IL-2 8-joystick limit, avoiding physical USB unplugging/hub switching, per-executable profiles, automatic detection on launch).
- Added **How to Use** / **사용법** guides in `README.md`.
- Added application screenshot ([docs/screenshot.png](docs/screenshot.png)).
- Added `CHANGELOG.md` and linked it from `README.md`.

## [1.1.0] - 2026-12-22

### Changed
- Renamed application, standalone executable (`JoySelector.exe`), window titles, tray tooltip, startup registry key, locales (`en`, `ko`, `ja`), and GitHub repository from **JoyOrder** to **JoySelector** (*Per-Application Joystick Selector* / *어플리케이션별 조이스틱 선택기*).
- Simplified UI to **checkbox enable/disable only** with **Active / Hidden** badges (removed `▲`/`▼` reorder buttons and `#0`/`#1` order badges).
- Updated DirectInput8 and WinMM proxy DLLs to filter selected devices while preserving natural system enumeration order.

### Removed
- Removed joystick ordering controls (`MoveUp`, `MoveDown`, `MoveTop`, `MoveBottom`) and order-number badges.

### Verified
- Rebuilt native x64/x86 proxy DLLs and standalone single-file `JoySelector.exe`.
- All unit and integration tests in `tests/JoyOrder.Verify` passed.

## [1.0.0] - 2026-12-22

### Added
- **Native Proxy DLLs (x64 & x86)**:
  - `dinput8.dll`: `IDirectInput8A/W` device filtering (`EnumDevices`, `EnumDevicesBySemantics`, `CreateDevice`, `GetDeviceStatus`) while preserving keyboards and mice.
  - `winmm.dll`: Joystick API filtering (`joyGetDevCapsA/W`, `joyGetPos`, `joyGetPosEx`, etc.) with 170 lazy-forwarded system exports.
  - `xinput1_4.dll`, `xinput1_3.dll`, `xinput9_1_0.dll`: XInput slot filtering/remapping.
  - Per-executable `[profile:<exe>]` configuration isolation via `joyorder.ini` and safe `.joyorder.bak` backup/restore for pre-existing third-party DLLs.
- **Windows System Tray Manager (.NET 10 WPF)**:
  - Direct Win32 `Shell_NotifyIconW` tray icon host with `TaskbarCreated` auto-recovery and multi-resolution `.ico`.
  - Single-instance protection, right-click context menu, drag-and-drop `.exe` support, automatic PE x64/x86 detection, and optional Windows startup.
- **Multi-Language Support (i18n)**:
  - English (default), 한국어, and 日本語 built in, switchable live from the UI or tray menu; extensible via `%AppData%\JoyOrder\locales\*.json`.
- **Storage & Backups**:
  - Switchable **JSON** (`profiles.json`) and **YAML** (`profiles.yaml`) storage with automatic rolling backups (up to 20 snapshots) and manual Backup/Restore.
- **Built-in Debug Log Viewer**:
  - View `<TargetAppDir>\joyorder_debug.log` and `%AppData%\JoyOrder\error.log` with 1-second auto-refresh, copy, clear, open folder, and one-click enable.
- **Window Position Persistence**:
  - Remembers main window position, size, and maximized state across restarts with multi-monitor safety.
