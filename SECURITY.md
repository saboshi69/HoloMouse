# Security policy

## Supported versions

Only the newest signed stable release receives security updates. Unsigned alpha and local builds are for evaluation.

## Report a vulnerability

Do not publish exploit details in a public issue. Use GitHub's private vulnerability reporting for this repository. Include the affected version, reproduction steps, impact, and any proposed mitigation.

## Release trust

Stable release executables and installers must be Authenticode-signed. Every release also includes SHA-256 checksums and an SPDX SBOM. A build that lacks a valid signature must identify itself as an alpha/development build.

## Non-negotiable boundaries

Changes that introduce process injection, game-memory access, input synthesis, kernel drivers, game-file modification, hidden network traffic, elevation, or anti-cheat bypass behavior will not be accepted.
