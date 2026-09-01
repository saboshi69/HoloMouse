# Alpha verification record — 0.2.0-alpha.4

Date: 2026-09-01

Target: Windows 10 22H2 x64, unsigned development build

## Automated checks

- Release build: passed with 0 warnings and 0 errors.
- Unit tests: 32 passed, 0 failed, including hotspot positioning coverage for all center-drawn cursor shapes.
- NuGet vulnerability audit: no vulnerable direct or transitive packages reported.
- Impeccable UI detector: no findings in the changed WPF views.
- SPDX SBOM: 15 packages and 252 files.
- Packaged runtime smoke test: remained running without an unhandled exception.
- Unmatched/inactive ten-second sample after warm-up: 0.156% normalized CPU and 117.7 MB working set on the development PC.
- Executable icon: embedded icon extracted successfully; ICO contains 16, 20, 24, 32, 40, 48, 64, 128, and 256 px sizes.

## Default and migration checks

- New installations assign the League profile to Aurora Glow Circle in Halo Assist mode.
- New profiles start with Aurora Glow Circle in Halo Assist mode.
- Schema 4 migration moves only the untouched built-in League/Focus Halo assignment; customized profiles remain unchanged.
- The migrated local configuration was verified at schema 5 with the requested white fill, red 24.47768395657422 px glow, zero outline, and zero trail.

## Packaging notes

- The portable ZIP and MSI were generated from the self-contained win-x64 publish output.
- This local Windows session could not access the Windows Installer service for ICE validation, so the local MSI was built with WiX validation suppressed. GitHub Actions retains the normal validated WiX build.
- Windows Graphics Capture was unavailable in the desktop verification helper (`SetIsBorderRequired` returned `0x80004002`), so no new automated WPF screenshot was recorded. The window launched successfully, and XAML compilation plus the UI detector passed.

Manual League/Vanguard, installer install/uninstall, mixed-DPI, multi-monitor, 144/240 Hz, and GPU-vendor validation is still required before a stable release.

## Artifacts

- `HoloMouse-0.2.0-alpha.4-win-x64.msi`

  SHA-256: `e9de22ef69c12937f9ad0029b2c8b70da796694eadde038a98e3bf3be0dc7ecd`

- `HoloMouse-0.2.0-alpha.4-win-x64.zip`

  SHA-256: `21f7bb688821a26997da3eb19193d6f26c82072eec4a58abe920c44aac4da2c8`
