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

After modifying UI code, always take screenshots and visually verify:
```bash
unity-agent-cli exec "PlayModeScreenshot.CaptureAllScreens()"
# Wait ~30-45s, then read Screenshots/*.png
```

To validate all 1000 levels are solvable:
```bash
unity-agent-cli exec "LevelTester.RunAllLevels()"
# Check Unity log: grep "\[LevelTester\].*SUMMARY" ~/Library/Logs/Unity/Editor.log | tail -1
```

## Git

Always `git add` and `git commit` every change.

## Project Overview

Dot Circuit is a Unity 6 (6000.x) 2D mobile puzzle game using URP 2D renderer, Input System, and Unity Mathematics. The project follows the **Data-Oriented Design (DOD) architecture** from *Data-Oriented Design for Games* by Nitzan Wilnai (Manning).

**Game mechanics:** Colored dots sit in vertical columns at the top. Container stacks at the bottom hold colored containers. The player taps a stack to send a container onto an oval track. As it passes a column, it collects matching-color dots from the bottom up. Clear all dots to win.

## Architecture (DOD)

All game code must follow the five-component DOD pattern. Use the `unity-dod-architecture` skill for full details. Summary:

- **Balance** — static config data set by designers, never modified at runtime. Includes per-level difficulty curve (colors, columns, container ranges, split chance).
- **GameData** — all mutable runtime state; parallel arrays, not object arrays; array+count instead of `List<T>`
- **Logic** — `static class` with `static` functions; the ONLY place GameData is modified; never references MonoBehaviours. Contains level generation, solvability checker, tick logic, and powerup functions.
- **Board** — MonoBehaviour handling input + visuals; calls Logic functions; does NOT own Balance/GameData
- **Game** — Singleton MonoBehaviour owning Balance, GameData, MetaData; drives Board via `Update()`
- **MetaData** — persistent player data (gold, stars, level unlock state) via PlayerPrefs

Key rules: no allocations during gameplay, object pools instead of Instantiate/Destroy, `sqrMagnitude` over `magnitude`, no LINQ in hot paths, validate data at tool time not runtime.

## Level Generation & Solvability

Levels are generated deterministically from a hashed seed (`Balance.InitLevel` seeds `Random` before any generation). The generation algorithm:

1. Creates layers of colored dots, one color per layer, same color permutation each round
2. Distributes dots across columns (3, 4, or 5 columns depending on level)
3. Assigns containers to stacks with shuffled color-to-stack mapping (same color always on same stack to prevent dup-color track conflicts)
4. Optionally splits containers into smaller pieces for difficulty
5. Validates with `Logic.IsSolvable()` abstract solver; retries with seed offsets if unsolvable

**Container recycling:** When a container finishes collecting (count reaches 0), it's recycled to the bottom of its source stack with its original count. Players never run out of containers.

**Deadlock detection:** `checkGameState` takes MetaData. If deadlocked but player has powerups (bumper/wildcard/bomb), stays in PLAYING state — no interruption.

## Difficulty Curve (1000 Levels)

**Levels 1-30:** Hand-tuned. Colors scale 2→6 (by level 19). Levels 19-30 introduce 4-5 dot columns.

**Levels 31-1000:** Formula-based, repeating a 10-level engagement block (comfort → challenge → breather → spike → breather → challenge). Progression (0.0→1.0) rises from level 31 to ~500, controlling:
- Dot columns: 3 (easy) → 4 (challenge) → 5 (spike)
- Container count range: 15-30 (easy) → 4-12 (spike)
- Split chance: 0% (easy) → 60% (spike)
- Dot size auto-scales for 4+ columns: 0.85 / 0.65 / 0.50

Difficulty parameters live in `Balance.cs`: `GetNumDotColumns()`, `GetContainerRange()`, `GetNumActiveColors()`.

## Screen Architecture

UI screens are visual-only layers — they receive data and fire callbacks, never access GameData directly. Game.cs wires callbacks and calls Show()/Hide().

- Screens are built programmatically by `*ScreenBuilder.cs` files in Editor/
- Screen prefabs live in `Assets/Resources/UI/`
- `GUIRef` component stores named references to UI elements
- `LevelSelectScreen` uses scroll virtualization — only visible cells are active, manually positioned (no LayoutGroup), content height set explicitly for 1000 levels

## Game Design Workflow

Use the `game-design` skill when designing new features. Design before building: define the concept, write/update `GDD.md`, then implement. Code follows design, not the other way around.

## Build & Run

This is a Unity Editor project. Open in Unity 6 via Unity Hub. No command-line build configured.

- **Scene:** `Assets/Scenes/MainGameScene.unity` (only scene in build)
- **Render Pipeline:** URP 2D (`Assets/Settings/Renderer2D.asset`)
- **Input:** New Input System (`Assets/InputSystem_Actions.inputactions`)

## UI Builder Rules

When creating or modifying UI builder scripts, follow these rules to avoid stretched/distorted images:

- **Icons and badges**: Always set `preserveAspect = true` and `flexibleWidth = 0` on the LayoutElement. Without this, VerticalLayoutGroups with `childForceExpandWidth = true` will stretch them to full width.
- **9-slice backgrounds** (rounded rects, cards, buttons): Set `Image.Type = Image.Type.Sliced` so they scale without distortion.
- **VLG child expand**: When a VLG has `childForceExpandWidth = true`, every child will stretch horizontally unless its LayoutElement has `flexibleWidth = 0`. Fixed-size elements must always set this.
- **ContentSizeFitter + hidden children**: If a popup hides/shows children at runtime, call `LayoutRebuilder.ForceRebuildLayoutImmediate()` after activation.
- **Reference resolution**: Always use `1080x1920` for all canvases.
- **Scroll virtualization**: For large lists, position cells manually (no LayoutGroup). Use `RectMask2D` (not `Mask`) for clipping. Add a near-invisible `Image` on the ScrollRect for drag events between cells.
- **After any UI change**: Rebuild prefabs, reassign to AssetManager, take screenshots and visually verify.

## File Organization

Game scripts go in `Assets/Scripts/` following DOD naming: `Balance.cs`, `GameData.cs`, `Logic.cs`, `Board.cs`, `Game.cs`, `AssetManager.cs`, `GameDataIO.cs`, `MetaDataIO.cs`, `GUIRef.cs`, `Singleton.cs`. For larger games, split Logic by domain (e.g. `EnemyLogic.cs`, `PlayerLogic.cs`).

Comprehensive technical reference: `docs/BUILD_LOG.md`.
