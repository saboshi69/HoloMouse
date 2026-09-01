# Alpha verification record — 0.2.0-alpha.1

Verified locally on Windows x64 on 2026-09-01.

## Automated checks

- Release solution build: passed with 0 warnings and 0 errors.
- xUnit suite: 20 passed, 0 failed.
- NuGet direct and transitive vulnerability scan: no vulnerable packages reported.
- UI quality detector for `App.xaml` and `MainWindow.xaml`: no findings.
- Configuration schema 1 → 2 migration test: passed, including new presets and trail defaults.
- Self-contained `win-x64` publish: passed.
- SPDX 2.3 SBOM: generated with 15 packages, 252 files, and 267 relationships.
- WiX MSI validation: passed with 0 warnings and 0 errors.
- Silent per-user MSI install, packaged-app launch, and clean uninstall: passed.
- SHA-256 checksums: generated and independently matched for the ZIP and MSI.

## Runtime checks

- Warm inactive sample after a 5 second startup period: 0.0156 CPU seconds over 10 seconds (0.16% of one core; 0.008% of this 20-logical-processor machine).
- Warm inactive working set: 114.33 MB.
- Settings-window inspection caught and corrected heading contrast and excessive default height.
- Windows accessibility inspection confirmed the explicit **Save profile** action and designer controls.

## Local unsigned artifacts

- `HoloMouse-0.2.0-alpha.1-win-x64.zip`
- `HoloMouse-0.2.0-alpha.1-win-x64.msi`
- `SHA256SUMS.txt`
- `publish/HoloMouse.spdx.json`

These are unsigned development artifacts. They are not a stable release.

## Required external release gates

This workstation check does not replace League/Vanguard, mixed-monitor, AMD/Intel GPU, Windows 10/11 clean-account, high-refresh-rate, hotkey-conflict, session-lock, or Authenticode validation. Complete `manual-test-matrix.md` with a signed candidate before a stable release.
