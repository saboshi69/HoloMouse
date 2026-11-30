# HoloMouse

HoloMouse is an independent, open-source Windows alternative to YoloMouse. It makes game cursors easier to see with custom pointer overlays, contrast rings, glow, and color effects.

The default profile supports `League of Legends.exe` with **Aurora Glow Circle** in **Halo Assist** mode. Any Windows application can be added to a profile.

> HoloMouse is currently an unsigned alpha for Windows 10/11 x64.

## Quick start

1. Download the [Windows x64 MSI installer](https://github.com/saboshi69/HoloMouse/releases/download/0.2.0-alpha.5/HoloMouse-0.2.0-alpha.5-win-x64.msi) or the [portable ZIP](https://github.com/saboshi69/HoloMouse/releases/download/0.2.0-alpha.5/HoloMouse-0.2.0-alpha.5-win-x64.zip). Checksums and the SBOM are available on the [alpha release page](https://github.com/saboshi69/HoloMouse/releases/tag/0.2.0-alpha.5).
2. Install the MSI, or extract the ZIP and run `HoloMouse.exe`.
3. Run League in borderless or windowed mode. The default Aurora halo activates automatically.
4. To customize it, select the League profile, choose a cursor design, and select **Save profile**.
5. Closing the window sends HoloMouse to the notification area.

## Display modes

| Mode | Behavior |
| --- | --- |
| **Custom pointer overlay** | Draws the complete selected design at the cursor position. League's original hardware cursor may remain visible above it. |
| **Halo Assist** | Keeps the game cursor and adds a high-contrast ring. Recommended for League. |

Seeing League's original cursor in Custom pointer overlay mode is normal. HoloMouse stays passive and does not use injection or game hooks to hide it.

## Features

- Automatic profiles for groups of games and applications
- Sixteen original cursor designs, including two glow-only presets
- Native Windows color pickers for fill, outline, and glow
- Optional outline with true zero-width support
- Size, hotspot, opacity, glow, pulse, hue cycling, and trail controls
- Trails disabled by default
- Dedicated high-resolution cursor tracking up to 240 Hz when trails are off
- Automatic overlay recovery after sleep, display idle, and session unlock
- Custom pointer overlay and Halo Assist modes
- Tray controls, start with Windows, and global pause hotkey
- Local configuration with automatic backup recovery
- No telemetry, accounts, updater, or background network traffic

## Import cursors

Supported formats:

- PNG, CUR, and ANI
- osu! `.osk` and ZIP skins
- HoloMouse `.holocursor` packs

osu! imports recognize `cursor.png`, `cursor@2x.png`, `cursormiddle*`, and `cursortrail*`. Imported artwork stays on the computer.

Only import artwork you are entitled to use. HoloMouse does not scrape or redistribute content from osuskinner or other cursor sites. See the [cursor pack format](docs/cursor-pack-format.md).

## Safety

HoloMouse uses a transparent, non-activating, click-through Windows overlay. It does not inject DLLs, read game memory, install drivers, hook input, simulate input, edit game files, request administrator privileges, or use Riot APIs.

[Riot says overlays should continue to work with Vanguard](https://www.riotgames.com/en/DevRel/vanguard-faq), but Riot provides no third-party allow-list. No cursor utility can guarantee immunity from anti-cheat action. Test alpha builds in Practice Tool/PBE. Exclusive fullscreen is unsupported.

See the [YoloMouse technical research](docs/yolomouse-technical-notes.md) for the public source reviewed and why HoloMouse does not copy its invasive replacement methods.

<details>
<summary>Windows APIs used</summary>

`GetForegroundWindow`, `GetWindowThreadProcessId`, `IsIconic`, `OpenProcess` with `PROCESS_QUERY_LIMITED_INFORMATION`, `QueryFullProcessImageName`, `CloseHandle`, `GetCursorPos`, `GetCursorInfo`, `GetWindowLongPtr`, `SetWindowLongPtr`, `SetWindowPos`, `GetDpiForWindow`, `CreateWaitableTimerEx`, `SetWaitableTimerEx`, `WaitForSingleObject`, `CancelWaitableTimer`, `RegisterHotKey`, and `UnregisterHotKey`.

</details>

## Build from source

Requirements:

- Windows 10 22H2 or Windows 11 x64
- .NET 10 SDK

```powershell
dotnet restore HoloMouse.sln --runtime win-x64
dotnet build HoloMouse.sln -c Release --no-restore
dotnet test tests/HoloMouse.Core.Tests/HoloMouse.Core.Tests.csproj -c Release --no-build
dotnet publish src/HoloMouse.App/HoloMouse.App.csproj -c Release -r win-x64 --self-contained true -o artifacts/publish
```

Build the MSI after publishing:

```powershell
dotnet build installer/HoloMouse.Installer.wixproj -c Release -p:PublishDir="$PWD\artifacts\publish" -p:ProductVersion=0.2.0
```

Configuration and imported assets are stored under `%LOCALAPPDATA%\HoloMouse`.

## Release trust

`0.2.0-alpha.5` is an unsigned development build. Stable releases require Authenticode signing and League/Vanguard validation. Release artifacts include an SPDX SBOM and SHA-256 checksums.

## Legal

HoloMouse is not affiliated with or endorsed by YoloMouse.

HoloMouse isn't endorsed by Riot Games and doesn't reflect the views or opinions of Riot Games or anyone officially involved in producing or managing Riot Games properties. Riot Games, and all associated properties are trademarks or registered trademarks of Riot Games, Inc.

HoloMouse source and original built-in shapes are available under the [MIT License](LICENSE). Imported assets retain their own licenses.
