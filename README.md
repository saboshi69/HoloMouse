# HoloMouse

HoloMouse is a Windows 10/11 cursor-contrast utility for games and desktop apps. It watches only the foreground executable and Windows cursor position, then draws a passive, click-through overlay with a custom pointer or visibility halo.

The first built-in profile targets `League of Legends.exe`, but profiles can group any number of executables under one cursor design.

## Open HoloMouse

1. Download the Windows x64 MSI or portable ZIP from the repository's Releases page.
2. For the MSI, run the installer and open **HoloMouse** from the Start menu. For the portable build, extract the ZIP and run `HoloMouse.exe`.
3. Leave the League profile enabled, choose a design, select **Save profile**, and start League in borderless or windowed mode.
4. Closing the settings window keeps HoloMouse in the notification area. Right-click its tray icon to pause, resume, open, start with Windows, or exit.

Current alpha artifacts are unsigned. Verify `SHA256SUMS.txt` and expect Windows to identify the publisher as unknown until stable releases are Authenticode-signed.

## Safety model

HoloMouse deliberately does **not** inject DLLs, hook game processes, read process memory, install drivers, simulate input, create macros, edit game files, request administrator rights, use Riot APIs, send telemetry, or make background network requests.

Its complete set of direct native calls is `GetForegroundWindow`, `GetWindowThreadProcessId`, `IsIconic`, `OpenProcess` with `PROCESS_QUERY_LIMITED_INFORMATION` only, `QueryFullProcessImageName`, `CloseHandle`, `GetCursorPos`, `GetCursorInfo`, `GetWindowLongPtr`, `SetWindowLongPtr`, `SetWindowPos`, `GetDpiForWindow`, `RegisterHotKey`, and `UnregisterHotKey`. It never requests process-memory permissions. The overlay window is transparent, non-activating, and click-through.

[Riot says overlays should continue to work with Vanguard](https://www.riotgames.com/en/DevRel/vanguard-faq) while external memory-reading tools are prohibited, but there is no allow-list and no third-party utility can promise immunity from anti-cheat action. Test development builds in Practice Tool/PBE. Use borderless or windowed mode; exclusive fullscreen is unsupported.

## Features

- Many-to-one executable profiles with automatic foreground switching
- Explicit profile save action (profile fields also remain safely auto-saved)
- Replacement and Halo Assist modes
- Fourteen original high-contrast presets, including arrows, halos, crosshairs, diamonds, brackets, stars, and split rings
- Native Windows color pickers for fill, outline, and glow colors
- Fill, optional outline (including zero width), glow, pulse, hue cycling, hotspot, size, and bounded trail controls
- Trails are off by default for built-in and imported designs
- Position sampling up to 240 Hz, with static overlays moved independently from 60 Hz visual effects
- PNG, CUR, ANI, `.osk`, ZIP, and `.holocursor` import
- osu! `cursor@2x.png` and `cursortrail@2x.png` discovery
- Local versioned configuration with atomic saves and backup recovery
- Notification-area icon, close-to-tray, current-user startup, and a configurable global pause hotkey
- No accounts, cloud sync, updater, telemetry, or background network traffic

## Build

Requirements:

- Windows 10 22H2 or Windows 11 x64
- .NET 10 SDK

```powershell
dotnet restore HoloMouse.sln
dotnet build HoloMouse.sln -c Release --no-restore
dotnet test tests/HoloMouse.Core.Tests/HoloMouse.Core.Tests.csproj -c Release --no-build
dotnet publish src/HoloMouse.App/HoloMouse.App.csproj -c Release -r win-x64 --self-contained true -o artifacts/publish
```

To build the MSI after publishing:

```powershell
dotnet build installer/HoloMouse.Installer.wixproj -c Release -p:PublishDir="$PWD\artifacts\publish" -p:ProductVersion=0.2.0
```

Developers need the .NET 10 SDK; end users use the self-contained release and do not need .NET installed.

## Configuration and imported assets

HoloMouse stores configuration and copied imports under `%LOCALAPPDATA%\HoloMouse`. See [cursor-pack-format.md](docs/cursor-pack-format.md) for the portable pack contract.

[osuskinner states that generated skins are for personal use only](https://osuskinner.com/interface/cursor?sortby=downloads). HoloMouse never scrapes, downloads, uploads, or redistributes that content. Import only artwork you are entitled to use. osu! filename handling follows its [interface skinning conventions](https://osu.ppy.sh/wiki/en/Skinning/Interface).

## Build trust

The current `0.2.0-alpha.1` output is an unsigned development build. Stable tags intentionally fail in CI unless Authenticode certificate secrets are configured; signed release output includes an SPDX SBOM and SHA-256 checksums.

## League legal notice

HoloMouse isn't endorsed by Riot Games and doesn't reflect the views or opinions of Riot Games or anyone officially involved in producing or managing Riot Games properties. Riot Games, and all associated properties are trademarks or registered trademarks of Riot Games, Inc.

## License

HoloMouse source and original built-in shapes are available under the [MIT License](LICENSE). Imported assets retain their own licenses.
