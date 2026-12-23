# JoystickSelector — Application Joystick Selector (Windows Only)

> **Platform:** Windows only (Windows 10 / 11, x64 host; supports both 64-bit and 32-bit target applications).

**JoystickSelector** is a **Windows-only** system tray utility that helps you expose **only the selected joystick devices** to each application when multiple joysticks, throttles, rudder pedals, or controllers are connected to your PC.

![JoystickSelector Screenshot](docs/screenshot.png)

## Why JoystickSelector?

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

## How to Use

1. **Run JoystickSelector**: Launch `dist\JoystickSelector.exe` (no installation or .NET runtime required). Pass `--minimized` to start directly in the system tray.
2. **Add a Target Application (`.exe`)**: Click **`+ Add`** in the left sidebar or **drag & drop** the application's `.exe` file onto the window.
   - JoySelector automatically detects whether the binary is `x64` or `x86` (32-bit).
3. **Select & Order Joysticks**:
   - On the right panel, devices are **initially sorted alphabetically**.
   - **Check** the joysticks you want the application to see and **uncheck** the ones you want to hide.
   - Use **`▲` / `▼`** to reorder devices. **Once you change the order, your custom order is permanently saved and preserved** (it will not revert to alphabetical order on reload or refresh).
   - Enabled devices are assigned 0-based numbers from top to bottom (**`#0`**, **`#1`**, **`#2`**, ...) and exposed to the target application in that exact order (DirectInput `DIPROP_JOYSTICKID`, WinMM slot, and XInput slot).
   - Selections and order changes are **saved and applied automatically** on every toggle/move.
   - If the target app is inside a protected folder (e.g., `C:\Program Files\...`), click **`Save & Apply`** and approve the **Restart as Administrator** prompt to write the proxy files.
4. **Launch Normally**: Start the target application as usual (Steam, EA App, shortcut, etc.) or click **`▶ Launch App`**. The saved joystick selection is automatically applied to that specific `.exe`.
   - Status shows **`Active`** when applied, **`Needs Save`** if proxy files have not been written yet (e.g., missing folder write permission), and **`Disabled`** when turned off.
5. **Disable or Restore Anytime**: Uncheck **`Profile Enabled`** or click **`Disable & Remove Proxy`** to remove JoySelector's proxy files and restore any backed-up original DLLs (`.joyorder.bak`).
6. **System Tray & Extras**:
   - Closing the window minimizes it to the system tray (right-click the icon for quick toggles, launch, backup/restore, debug log viewer, and language switching).
   - Switch **Language** (`English` / `한국어` / `日本語` / `简体中文`) or **Storage Format** (`JSON` / `YAML`) from the bottom-left sidebar.
   - Use **`Debug Log`** to inspect `<TargetAppDir>\joyorder_debug.log` and `%AppData%\JoyOrder\error.log`.

---

## 한국어 소개

> **지원 운영체제:** **Windows 전용** (Windows 10 / 11 64비트 환경 · 대상 앱은 64비트 및 32비트 모두 지원)

**JoystickSelector**는 **Windows 운영체제 전용** 소프트웨어로, 여러 개의 조이스틱이 연결되어 있을 경우 어플리케이션별로 **선택된 조이스틱 디바이스만 인식**되도록 도와주는 시스템 트레이 유틸리티입니다.

- **조이스틱 인식 개수 제한 해결 (예: IL-2 8개 제한)**: **IL-2**와 같이 최대 **8개의 조이스틱만 인식**하는 어플리케이션에서 불필요한 조이스틱을 감추고 필요한 조이스틱 디바이스만 활성화하여 원하는 장비를 사용할 수 있게 해줍니다.
- **USB 분리·허브 스위치 조작 불필요**: 조이스틱 디바이스 간 충돌이 발생하거나 불필요한 입력을 보내는 디바이스를 소프트웨어적으로 비활성화할 수 있어, 매번 USB 케이블을 뽑거나 USB 허브 스위치를 일일이 켜고 끄지 않아도 됩니다.
- **실행 파일(`.exe`)별 개별 설정**: 선택된 어플리케이션의 실행 파일별로 서로 다른 조이스틱 활성/비활성 설정을 저장하고 자동으로 적용할 수 있습니다(같은 폴더에 여러 `.exe`가 있어도 개별 적용).
- **바이너리 실행 자동 인식 및 설정 적용**: 대상 바이너리(`.exe`)를 지정해 두면, 해당 실행 파일이 실행될 때 자동으로 이를 인식하여 저장된 조이스틱 설정을 적용해 줍니다(평소처럼 직접 실행해도 자동 적용).

## 사용법

1. **JoystickSelector 실행**: `dist\JoystickSelector.exe`를 실행합니다(별도 설치나 .NET 런타임 불필요). `--minimized` 옵션을 주면 시작 시 바로 시스템 트레이로 들어갑니다.
2. **대상 어플리케이션(`.exe`) 추가**: 좌측 상단의 **`+ Add`** 버튼을 누르거나 실행 파일(`.exe`)을 창으로 **드래그 앤 드롭**합니다.
   - 64비트(`x64`) / 32비트(`x86`) 아키텍처가 자동으로 판별됩니다.
3. **조이스틱 선택 및 순서 지정**:
   - 오른쪽 목록은 **최초에는 이름순(사전순)**으로 정렬됩니다.
   - 해당 앱이 인식할 조이스틱은 **체크**, 숨길 조이스틱은 **체크 해제(`Hidden`)**합니다.
   - **`▲` / `▼`** 버튼으로 순서를 조정할 수 있으며, **한 번 순서를 변경하면 변경된 순서가 그대로 유지·저장**됩니다(재시작하거나 새로고침해도 사전순으로 되돌아가지 않습니다).
   - 체크된 장치는 위에서 아래로 **`#0`**, **`#1`**, **`#2`** ... 순서로 번호가 부여되어 DirectInput(`DIPROP_JOYSTICKID`), WinMM, XInput 모두 지정한 순서대로 인식됩니다.
   - 체크박스와 순서 변경은 **변경할 때마다 자동 저장·적용**됩니다.
   - `C:\Program Files\...`처럼 쓰기 권한이 제한된 폴더의 앱은 **`Save & Apply`**를 누른 뒤 **관리자 권한으로 다시 시작** 안내에서 **예(Yes)**를 선택하면 바로 **`Active`**로 적용됩니다.
4. **어플리케이션 실행**: Steam, EA App, 바로가기 등 평소대로 대상 앱을 실행하거나 **`▶ Launch App`** 버튼을 누르면 해당 `.exe` 전용 조이스틱 설정이 자동으로 적용됩니다.
   - 목록 상태: **`Active`**(정상 적용됨) / **`Needs Save`**(대상 폴더에 아직 미적용 또는 권한 부족) / **`Disabled`**(비활성화됨)
5. **해제 및 원복**: **`Profile Enabled`**를 끄거나 **`Disable & Remove Proxy`**를 누르면 프록시 파일과 `joyorder.ini`가 제거되고, 기존에 백업된 원본 DLL(`.joyorder.bak`)이 자동 복원됩니다.
6. **트레이 및 부가 기능**:
   - 창을 닫으면(`X`) 시스템 트레이로 최소화되며, 아이콘을 **우클릭**해 빠른 활성/비활성, 실행, 백업/복원, 디버그 로그 보기, 언어 변경을 할 수 있습니다.
   - 좌측 하단에서 **언어**(`English` / `한국어` / `日本語` / `简体中文`) 및 **저장 형식**(`JSON` / `YAML`)을 실시간으로 바꿀 수 있습니다.
   - **`Debug Log`** 버튼으로 대상 앱 프록시 로그(`joyorder_debug.log`)와 앱 오류 로그(`error.log`)를 바로 확인할 수 있습니다.

## Running

Run the standalone single-file executable (includes .NET runtime, WPF UI, locales, and all 10 x64/x86 proxy DLLs):
```powershell
.\dist\JoystickSelector.exe
```
Pass `--minimized` to start quietly in the system tray.

## Rebuilding from Source

```powershell
powershell -ExecutionPolicy Bypass -File .\build-all.ps1
```

## Changelog

See [CHANGELOG.md](CHANGELOG.md) for the full release history. Every binary release on [GitHub Releases](https://github.com/mangchiandjjoe/JoystickSelector/releases) includes a changelog section.

## Open Source Used

**JoystickSelector** uses zero third-party NuGet packages (its tray host, YAML codec, localization loader, and proxy DLLs are all built in-house). The following open-source projects and standards are used to build and document this project:

- **[.NET Runtime](https://github.com/dotnet/runtime)** (MIT License) — Application runtime and base class libraries (`.NET 10`).
- **[WPF (Windows Presentation Foundation)](https://github.com/dotnet/wpf)** (MIT License) — Main desktop UI and Debug Log Viewer.
- **[Windows Forms](https://github.com/dotnet/winforms)** (MIT License) — System tray context menu (`ContextMenuStrip`) and file dialogs.
- **[LLVM-MinGW](https://github.com/mstorsjo/llvm-mingw)** (ISC License / Apache-2.0 with LLVM Exception) — C++17/assembly toolchain used to build the x64 and x86 native proxy DLLs (`dinput8.dll`, `winmm.dll`, `xinput*.dll`).
- **[mingw-w64](https://github.com/mingw-w64/mingw-w64)** (ZPL-2.1 / Public Domain) — Windows API, DirectInput8, WinMM, and XInput headers bundled with LLVM-MinGW.
- **[Keep a Changelog](https://github.com/olivierlacan/keep-a-changelog)** (MIT License) — Changelog format used in [`CHANGELOG.md`](CHANGELOG.md).
- **[Semantic Versioning](https://github.com/semver/semver)** (CC-BY-3.0) — Versioning scheme used for releases.

## Code Signing Policy, Privacy & License

- **Code Signing**: Free open-source code signing setup for [SignPath Foundation](https://signpath.org/) — see [CODE_SIGNING.md](CODE_SIGNING.md).
- **Privacy Policy**: Zero telemetry / local-only operation — see [PRIVACY.md](PRIVACY.md).
- **License**: [MIT License](LICENSE).
