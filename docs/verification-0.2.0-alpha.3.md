# Alpha verification record — 0.2.0-alpha.3

Date: 2026-09-01

Target: Windows x64, unsigned development build

## Automated checks

- Release build: passed with 0 warnings and 0 errors.
- Unit tests: 22 passed, 0 failed.
- NuGet vulnerability audit: no vulnerable direct or transitive packages reported.
- SPDX SBOM: 15 packages and 252 files.
- Packaged runtime smoke test: remained running without an unhandled exception.
- Unmatched/inactive five-second sample: 0.062% normalized CPU, 114.2 MB working set on the development PC.

## Low-latency tracking checks

- Configuration schema 3 migration enables the new setting and is unit tested.
- High-resolution timer creation has a documented standard-timer fallback.
- Tracking moves only the HoloMouse overlay window and skips `SetWindowPos` while the cursor is stationary.
- Paused, locked, hidden, unmatched, trail-active, and shutdown paths disable the native fast path.
- The WPF polling path remains available if native timer initialization fails.

Manual League/Vanguard, multi-monitor, mixed-DPI, 144/240 Hz, and GPU-vendor validation is still required before a stable release.

## Artifacts

- `HoloMouse-0.2.0-alpha.3-win-x64.msi`

  SHA-256: `f190cf6588c72cbe53602c3d685aac6f01e5da68eca028123917ed593ab3b1fb`

- `HoloMouse-0.2.0-alpha.3-win-x64.zip`

  SHA-256: `416e2c30a79dcc2688de14faa9e11d79e033c5a57cae76b8da4df858bca914fa`
