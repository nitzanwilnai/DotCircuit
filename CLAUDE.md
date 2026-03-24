# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Compilation Check

Whenever you create or modify a `.cs` file, you MUST verify that your code compiles by running the command: `unity-agent-cli check`.

- If it returns exit code `0`, your code is good and compilation succeeded.
- If it returns exit code `1`, read the compiler errors in the console output, fix the C# files, and run `unity-agent-cli check` again autonomously. Do this in a loop until the compile succeeds.

If you're having trouble connecting, run `unity-agent-cli doctor` for diagnostics.

## Unity CLI Commands

After modifying `.cs` files, always run `unity-agent-cli check` to verify compilation.

After modifying UI builders or sprites, run:
```bash
unity-agent-cli exec "MainMenuScreenBuilder.BuildAll()"   # rebuild all UI prefabs
unity-agent-cli exec "DODSetup.AssignPrefabsMenu()"        # reassign sprites to AssetManager
```

To take screenshots of all screens:
```bash
unity-agent-cli exec "PlayModeScreenshot.CaptureAllScreens()"
# Wait ~30-45s, then read Screenshots/*.png
```

## Git

Always `git add` and `git commit` every change.

## Project Overview

DotsCollector is a Unity 6 (6000.x) 2D game using URP (Universal Render Pipeline) 2D renderer, Input System, and Unity Mathematics. The project follows the **Data-Oriented Design (DOD) architecture** from *Data-Oriented Design for Games* by Nitzan Wilnai (Manning).

## Architecture (DOD)

All game code must follow the five-component DOD pattern. Use the `unity-dod-architecture` skill for full details. Summary:

- **Balance** — static config data set by designers, never modified at runtime
- **GameData** — all mutable runtime state; parallel arrays, not object arrays; array+count instead of `List<T>`
- **Logic** — `static class` with `static` functions; the ONLY place GameData is modified; never references MonoBehaviours
- **Board** — MonoBehaviour handling input + visuals; calls Logic functions; does NOT own Balance/GameData
- **Game** — Singleton MonoBehaviour owning Balance, GameData, MetaData; drives Board via `Update()`

Key rules: no allocations during gameplay, object pools instead of Instantiate/Destroy, `sqrMagnitude` over `magnitude`, no LINQ in hot paths, validate data at tool time not runtime.

## Game Design Workflow

Use the `game-design` skill when designing new features. Design before building: define the concept, write/update `GDD.md`, then implement. Code follows design, not the other way around.

## Build & Run

This is a Unity Editor project. Open in Unity 6 via Unity Hub. There is no command-line build configured. The solution file `DotsCollector.slnx` is empty — it will populate once C# scripts are added.

- **Scenes:** `Assets/Scenes/SampleScene.unity` (only scene in build)
- **Render Pipeline:** URP 2D (`Assets/Settings/Renderer2D.asset`, `Assets/Settings/UniversalRP.asset`)
- **Input:** New Input System (`Assets/InputSystem_Actions.inputactions`)

## UI Builder Rules

When creating or modifying UI builder scripts, follow these rules to avoid stretched/distorted images:

- **Icons and badges**: Always set `preserveAspect = true` and `flexibleWidth = 0` on the LayoutElement. Without this, VerticalLayoutGroups with `childForceExpandWidth = true` will stretch them to full width.
- **9-slice backgrounds** (rounded rects, cards, buttons): Set `Image.Type = Image.Type.Sliced` so they scale without distortion. This applies to panel backgrounds, reward row cards, buttons, and any sprite used as a stretchable container.
- **VLG child expand**: When a VLG has `childForceExpandWidth = true`, every child will stretch horizontally unless its LayoutElement has `flexibleWidth = 0`. Fixed-size elements (badges, icons, square buttons) must always set this.
- **ContentSizeFitter + hidden children**: If a popup hides/shows children at runtime, call `LayoutRebuilder.ForceRebuildLayoutImmediate()` after activation so the ContentSizeFitter recalculates.
- **Reference resolution**: Always use `1080×1920` for all canvases.

## File Organization

Game scripts go in `Assets/` following DOD naming: `Balance.cs`, `GameData.cs`, `Logic.cs`, `Board.cs`, `Game.cs`, `AssetManager.cs`, `GameDataIO.cs`, `MetaDataIO.cs`, `GUIRef.cs`, `Singleton.cs`. For larger games, split Logic by domain (e.g. `EnemyLogic.cs`, `PlayerLogic.cs`).
