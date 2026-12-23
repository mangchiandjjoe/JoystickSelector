# Privacy Policy

*Effective date: December 23, 2026*

**JoystickSelector** ("the Software") is an open-source, Windows-only desktop utility published at [`mangchiandjjoe/JoystickSelector`](https://github.com/mangchiandjjoe/JoystickSelector).

## 1. No Data Collection or Telemetry

- JoystickSelector **does not collect, store on external servers, sell, or transmit** any personal information, usage analytics, crash reports, device identifiers, or telemetry data.
- JoystickSelector **does not contain** advertisements, trackers, or third-party analytics SDKs.
- JoystickSelector **does not connect to the Internet** during normal operation.

## 2. Local Data Stored on Your Computer

All configuration and diagnostic files are stored **exclusively on your local machine**:

- **Profiles & Settings**: `%AppData%\JoyOrder\profiles.json` or `%AppData%\JoyOrder\profiles.yaml` (selected target executable paths, joystick identifiers/names/GUIDs, selection and order settings, language, storage format, and main window position/size).
- **Automatic Backups**: `%AppData%\JoyOrder\backups\` (rolling local snapshots of your settings; up to 20 most recent files).
- **Target Application Files**: When a profile is enabled for a target `.exe`, JoystickSelector places `joyorder.ini` and the required proxy DLLs (`dinput8.dll`, `winmm.dll`, `xinput1_4.dll`, `xinput1_3.dll`, `xinput9_1_0.dll`) in the target application's folder. Pre-existing non-JoystickSelector DLLs are backed up locally with the `.joyorder.bak` suffix.
- **Optional Local Logs**:
  - `%AppData%\JoyOrder\error.log` (written only if an unexpected application error occurs).
  - `<TargetAppDir>\joyorder_debug.log` (written only when **Debug Log** is explicitly enabled for a profile).

None of these files are uploaded or transmitted anywhere unless **you** manually share them (for example, when attaching a log to a GitHub issue).

## 3. Deleting Your Data

You can remove all local data at any time:

- Disable or remove profiles in JoystickSelector (or click **Disable & Remove Proxy**) to delete deployed proxy DLLs and `joyorder.ini` and restore any `.joyorder.bak` backups.
- Delete the `%AppData%\JoyOrder\` folder to permanently erase all saved profiles, backups, and error logs.
- Uninstall by deleting `JoystickSelector.exe` (and optionally disabling the `JoystickSelector` entry under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` if Windows startup was enabled).

## 4. Third-Party Services

- If you download JoystickSelector from **GitHub** or submit an issue/pull request, GitHub's own [Privacy Statement](https://docs.github.com/en/site-policy/privacy-policies/github-general-privacy-statement) applies to your interaction with GitHub.
- Official release binaries may be code-signed through [SignPath.io](https://signpath.io/) / [SignPath Foundation](https://signpath.org/); see [`CODE_SIGNING.md`](CODE_SIGNING.md).

## 5. Changes to This Policy

Any changes to this Privacy Policy will be published in this file in the repository and noted in [`CHANGELOG.md`](CHANGELOG.md).

## 6. Contact

If you have questions about this Privacy Policy, please open an issue at:
https://github.com/mangchiandjjoe/JoystickSelector/issues
