# Alpha verification record — 0.1.0-alpha.1

Recorded 2026-09-01 on Windows 10 Pro 22H2 (10.0.19045), NVIDIA GeForce RTX 5060 Ti, 20 logical processors, and .NET SDK 10.0.400.

## Automated checks

- Release solution build: passed with 0 warnings and 0 errors.
- Unit/import tests: 19 passed, 0 failed, 0 skipped.
- Import decode coverage: PNG, CUR, ANI, OSK, ZIP, and `.holocursor`.
- NuGet direct/transitive vulnerability scan: no known vulnerable packages from the configured NuGet source.
- WiX ICE validation: passed with 0 warnings and 0 errors. ICE91 is narrowly suppressed because the package is unconditionally per-user; its hypothetical per-machine case cannot occur.
- SPDX 2.3 output includes file IDs, SHA-1/SHA-256 file hashes, package verification code, deduplicated transitive packages, and relationships.

## Runtime and package checks

- Settings UI launched and was visually inspected at 125% DPI.
- Minimized launch stayed responsive and did not create a visible main window.
- Unmatched tray idle sample over five seconds: 114.61 MB working set, 0.0469 CPU seconds, 0.94% of one core (0.047% normalized across this machine).
- MSI lifecycle: install exit 0, 253 payload files installed, Start Menu shortcut created, installed tray app responsive, uninstall exit 0, install directory/shortcut/installer marker removed.
- Portable ZIP and MSI checksums are recorded in `artifacts/SHA256SUMS.txt` for the local build.

## Required external release gates

This workstation check does not replace League/Vanguard, mixed-monitor, AMD/Intel GPU, Windows 11, refresh-rate, hotkey conflict, session lock, or Authenticode validation. Complete `manual-test-matrix.md` with a signed candidate before a stable release.
