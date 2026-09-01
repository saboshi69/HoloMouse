# Alpha verification record — 0.2.0-alpha.2

Verified locally on Windows x64 on 2026-09-01.

## Passed

- Release build: 0 warnings and 0 errors.
- xUnit: 21 passed, 0 failed.
- Schema 2 → 3 migration adds both glow-only presets.
- NuGet vulnerability scan: no vulnerable direct or transitive packages.
- UI detector: no findings.
- Visual checks: profile dropdown text, concise mode guidance, color swatches, picker buttons, new presets, and preview mode labels.
- Self-contained `win-x64` publish.
- SPDX 2.3 SBOM: 15 packages and 252 files.
- WiX MSI validation: 0 warnings and 0 errors.
- SHA-256 checksums independently matched for ZIP and MSI.

## Unsigned artifacts

- `HoloMouse-0.2.0-alpha.2-win-x64.zip`
- `HoloMouse-0.2.0-alpha.2-win-x64.msi`
- `SHA256SUMS.txt`
- `publish/HoloMouse.spdx.json`

Stable release still requires Authenticode signing and the external checks in `manual-test-matrix.md`, including League/Vanguard, mixed-DPI monitors, GPUs, Windows versions, and high-refresh-rate systems.
