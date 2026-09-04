# Manual release test matrix

Stable release sign-off requires recording each result and the tested HoloMouse, Windows, GPU driver, display refresh, game patch, and Vanguard versions.

## Windows behavior

- Windows 10 22H2 x64 and supported Windows 11 x64
- Clean standard-user install, upgrade, repair, and uninstall
- Portable ZIP from a writable and read-only location
- Start with Windows on/off and executable relocation warning
- Close-to-tray, explicit exit, second-instance activation, session lock/unlock, sleep/resume, and display idle/wake
- 100%, 125%, 150%, and 200% DPI
- Mixed-DPI dual monitors, negative monitor coordinates, display disconnect/reconnect
- Pause hotkey success and collision with another app
- Corrupt primary configuration recovery from backup

## Overlay behavior

- No focus change and no mouse/keyboard interception
- Overlay hidden for unmatched, disabled, paused, minimized, locked, and exited states
- Profile transition within 250 ms
- Hotspot within one physical pixel at every tested DPI
- Replacement and Halo Assist on light, dark, and high-motion backgrounds
- Static, hue cycle, pulse, and maximum bounded trail effects
- CPU below 1% inactive; target below 3% moving; working set below 200 MB on the reference system

## League/Vanguard gate

- Signed stable candidate only after local alpha validation
- Practice Tool/PBE before other queues
- Windowed and borderless at 60/144/240 Hz where hardware permits
- NVIDIA, AMD, and Intel GPU coverage before claiming broad compatibility
- Menus, chat, shop, minimap, attack/move cursor states, Alt-Tab, and game exit
- No Vanguard warning, game instability, input change, or HoloMouse elevation
- Exclusive fullscreen is explicitly documented as unsupported

If Vanguard or League blocks the passive overlay, record the failure and stop. Do not add injection, hooks, memory access, input simulation, a driver, or an anti-cheat workaround.
