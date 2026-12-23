# Code Signing Policy

This project intends to use free code signing provided by [SignPath.io](https://signpath.io/), and a certificate by [SignPath Foundation](https://signpath.org/).

## Team Roles

- **Committers and reviewers**: [mangchiandjjoe](https://github.com/mangchiandjjoe)
- **Approvers**: [mangchiandjjoe](https://github.com/mangchiandjjoe)

## Build & Signing Process

- All official binaries (`JoystickSelector.exe`) are built reproducibly on **GitHub Actions** (`windows-latest`) directly from tagged commits in the public repository [`mangchiandjjoe/JoystickSelector`](https://github.com/mangchiandjjoe/JoystickSelector) via [`.github/workflows/release.yml`](.github/workflows/release.yml).
- Native x64 and x86 proxy DLLs (`dinput8.dll`, `winmm.dll`, `xinput1_4.dll`, `xinput1_3.dll`, `xinput9_1_0.dll`) are compiled from source in the same workflow using LLVM-MinGW before being embedded into `JoystickSelector.exe`.
- Signing requests are submitted only from verified GitHub Actions release builds through the official `signpath/github-action-submit-signing-request` action.

## Privacy Policy

This program will **not** transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it. See [`PRIVACY.md`](PRIVACY.md) for the full Privacy Policy.
