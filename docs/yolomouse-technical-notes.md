# YoloMouse technical research

HoloMouse is independent from YoloMouse. This note records the public sources reviewed while improving overlay latency and the safety boundary that resulted.

## Preserved source

The removed `PandaTeemo/YoloMouse` repository survives in public forks. The most complete one found preserves [YoloMouse 0.11.3](https://github.com/danielkraw/YoloMouse/tree/982ad68a65f17f3926d713283f73ac858b6820e0) from August 2019 and declares the [Unlicense](https://github.com/danielkraw/YoloMouse/blob/982ad68a65f17f3926d713283f73ac858b6820e0/LICENSE.md).

That historical version used two broad approaches:

- Direct replacement injected a DLL into the target and hooked `SetCursor`, `SetClassLong`, and `ShowCursor`.
- Restricted mode drew a D3D11 topmost overlay. Its original-cursor hiding helper installed a target-thread Windows hook and generated tiny `SendInput` movements to trigger cursor visibility changes.

The YoloMouse developer has also publicly described modern behavior as injection when possible and a separate overlay otherwise: [developer explanation](https://www.reddit.com/r/yolomouse/comments/1j9ncl4/cursor_stutter_lagging_behind_actual_position/).

## HoloMouse decision

HoloMouse does not reuse the injection, target-process hooks, cursor-visibility hack, elevation, or input simulation. Those techniques conflict with the project's passive design and add avoidable anti-cheat and input-safety risk.

The safe performance lesson is to separate cursor movement from UI rendering. HoloMouse alpha.3 therefore moves its own already-rendered click-through window from a dedicated high-resolution loop at no more than 240 Hz. It uses only `GetCursorPos`, `SetWindowPos`, and a Windows waitable timer, remains inactive for unmatched profiles, and falls back to the standard renderer when trails are active or timer creation fails.

Riot states that overlays should continue to function with Vanguard, memory-reading tools will not, and there is no allow-list: [Vanguard FAQ](https://www.riotgames.com/en/DevRel/vanguard-faq). This is not a guarantee for any specific build, so League validation remains required.
