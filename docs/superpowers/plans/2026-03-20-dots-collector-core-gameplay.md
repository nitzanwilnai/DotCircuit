# Dots Collector Core Gameplay Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build the core gameplay loop for Dots Collector — a portrait mobile puzzle game with dot columns, a looping conveyor track, and container stacks.

**Architecture:** DOD five-component architecture (Balance, GameData, Logic, Board, Game). Logic is a static class with pure data transformations. Board handles visuals + input. Game singleton drives the loop. All visuals created programmatically (no scene editing required).

**Tech Stack:** Unity 6, URP 2D, C#, New Input System (Pointer API), TextMesh for world-space text, SpriteRenderer with programmatic white square sprite.

---

## File Structure

| File | Responsibility |
|------|---------------|
| `Assets/Scripts/Singleton.cs` | Generic `Singleton<T>` MonoBehaviour base class |
| `Assets/Scripts/Balance.cs` | Static config data: layout positions, counts, speeds. `Init()` computes derived values (perimeter, column progress thresholds) |
| `Assets/Scripts/GameData.cs` | `GAME_STATE` enum + mutable runtime state: dot counts, track container parallel arrays, stack arrays, input flags |
| `Assets/Scripts/Logic.cs` | Static class: `AllocateGameData`, `StartGame`, `Tick`. Private helpers: `handleInputTap`, `moveTrackContainers`, `checkCollection`, `removeCompletedContainers`, `checkGameState` |
| `Assets/Scripts/Board.cs` | MonoBehaviour: creates all GameObjects in `Init`, positions in `Show`, syncs every frame in `Tick`. Handles input via `Pointer.current`. Track rendered with `LineRenderer`, text via `TextMesh` |
| `Assets/Scripts/Game.cs` | Singleton MonoBehaviour: owns Balance + GameData, sets up camera, creates Board, drives `Update` loop, handles restart |

## Key Design Decisions

**Track Model:** Rectangular loop defined by 4 corners. Container position = normalized progress [0,1] around perimeter. Segments: Top (TR→TL) → Left (TL→BL) → Bottom (BL→BR) → Right (BR→TR). Collection happens when a container's progress crosses a dot column's threshold on the top segment.

**Collection Detection:** Each frame, compare previous vs current progress for each container. If a column threshold was crossed AND colors match AND dots remain, collect (decrement both dot count and container count).

**Level Data:** Hardcoded solvable test level in `Logic.StartGame`:
- 3 columns × 6 dots (Pink, Yellow, Blue)
- Stack 0: [Blue(4), Pink(2)], Stack 1: [Pink(4), Yellow(2)], Stack 2: [Yellow(4), Blue(2)]
- Each color totals exactly 6 capacity = 6 dots. Fully solvable.

**Auto-cleanup:** Containers with no remaining matching dots are auto-removed to prevent infinite loops.

**Bootstrap:** `[RuntimeInitializeOnLoadMethod]` on Game — no scene editing needed. Hit Play in any scene.

---

### Task 1: Singleton Base Class

**Files:**
- Create: `Assets/Scripts/Singleton.cs`

- [ ] **Step 1: Write Singleton<T>**

```csharp
using UnityEngine;

public class Singleton<T> : MonoBehaviour where T : MonoBehaviour
{
    static T s_instance;
    public static T Instance => s_instance;

    protected virtual void Awake()
    {
        if (s_instance != null && s_instance != this)
        {
            Destroy(gameObject);
            return;
        }
        s_instance = this as T;
    }
}
```

- [ ] **Step 2: Commit**

```bash
git add Assets/Scripts/Singleton.cs
git commit -m "feat: add Singleton<T> base class"
```

---

### Task 2: Balance Data

**Files:**
- Create: `Assets/Scripts/Balance.cs`

- [ ] **Step 1: Write Balance class with Init**

Layout constants for the three zones (dots Y=3.5–8.5, track Y=-1.5–2.5, stacks Y=-3.5 down). `Init()` computes: `TrackPerimeter`, `DotColumnX[]`, `StackX[]`, `ColumnTrackProgress[]`, `ContainerEntryProgress`, `MaxContainersTotal`.

Key derived values:
- `DotColumnX` = evenly spaced within track width: `TrackLeft + spacing * (i+1)` where spacing = trackWidth / (NumDotColumns+1)
- `ColumnTrackProgress[i]` = `(TrackRight - DotColumnX[i]) / TrackPerimeter` (distance from TR along top segment)
- `ContainerEntryProgress` = midpoint of bottom segment

- [ ] **Step 2: Commit**

---

### Task 3: GameData + Enum

**Files:**
- Create: `Assets/Scripts/GameData.cs`

- [ ] **Step 1: Write GAME_STATE enum and GameData class**

Parallel arrays for track containers (Color, Count, Progress, PrevProgress, Active — all `[MaxContainersTotal]`). Stack arrays (Color, Count per container, Size per stack). Input fields (`InputTapStackIndex`, `InputRestart`). State fields (`GameState`, `TrackCapacity`, `OnTrackCount`).

- [ ] **Step 2: Commit**

---

### Task 4: Logic (Core Game Rules)

**Files:**
- Create: `Assets/Scripts/Logic.cs`

- [ ] **Step 1: Write AllocateGameData and StartGame**

`AllocateGameData` allocates all arrays once. `StartGame` sets up the test level: column colors [0,1,2], 6 dots each, stack containers with mixed colors summing to 6 per color, track capacity = 2.

- [ ] **Step 2: Write Tick and private helpers**

`Tick` calls in order:
1. `handleInputTap` — pop from stack, find empty track slot, place container at entry progress
2. `moveTrackContainers` — advance progress by speed×dt, wrap at 1.0
3. `checkCollection` — for each active container, for each column: if color matches, dots remain, and threshold was crossed (handling wrap-around), decrement both counts
4. `removeCompletedContainers` — remove if count≤0 OR no matching dots remain (auto-cleanup)
5. `checkGameState` — WIN if no dots + no containers + no stacks. LOST if no containers anywhere but dots remain, or track full with no matching track containers.

- [ ] **Step 3: Commit**

---

### Task 5: Board (Visuals + Input)

**Files:**
- Create: `Assets/Scripts/Board.cs`

- [ ] **Step 1: Write Init — create all visual objects**

Create programmatic white square sprite (4×4 Texture2D). Pre-create:
- 18 dot GameObjects (3 columns × 6, colored by column)
- Track LineRenderer (5-point closed rectangle)
- Capacity TextMesh (center of track, semi-transparent)
- 6 track container GameObjects (SpriteRenderer + child TextMesh), all inactive
- 6 stack container GameObjects (same structure), all inactive
- Overlay: large dark semi-transparent sprite + TextMesh for win/lose message

- [ ] **Step 2: Write Show, Hide, syncVisuals**

`Show`: activate dots based on counts, position stack containers (top of stack = highest Y), update capacity text, hide overlay. `Hide`: deactivate everything. `syncVisuals`: each frame update dot visibility, track container positions (via `getTrackPosition` converting progress→world coords), stack container positions (slide up as containers are removed), capacity text, overlay if game over.

- [ ] **Step 3: Write handleInput and CheckRestartInput**

`handleInput`: use `UnityEngine.InputSystem.Pointer.current`, convert screen→world via camera, check distance to each stack's top container position. Write tapped stack index to `gd.InputTapStackIndex`. `CheckRestartInput`: return true if pointer pressed this frame (used by Game when game is over).

- [ ] **Step 4: Write getTrackPosition helper**

Convert normalized progress [0,1] to world Vector3 by determining which segment the progress falls on and lerping between corner positions.

- [ ] **Step 5: Commit**

---

### Task 6: Game (Entry Point + Loop)

**Files:**
- Create: `Assets/Scripts/Game.cs`

- [ ] **Step 1: Write Game singleton with auto-bootstrap**

`[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]` creates Game GO if none exists. `Awake`: set camera (ortho size=10, dark background), init Balance, allocate+start GameData, create Board GO, call Board.Init and Board.Show. `Update`: if PLAYING call Board.Tick, else check restart input and re-init.

- [ ] **Step 2: Commit**

---

### Task 7: Integration Test (Manual Play)

- [ ] **Step 1: Open Unity, enter Play mode**
- [ ] **Step 2: Verify:** 3 colored dot columns visible at top, track rectangle in middle with capacity "2", 3 stacks of 2 containers at bottom
- [ ] **Step 3: Tap a stack** — container appears on track and moves around the loop
- [ ] **Step 4: Watch collection** — when container passes under matching dot column on top segment, dot disappears and container count decrements
- [ ] **Step 5: Fill track** — tap second stack, verify capacity shows 0 available
- [ ] **Step 6: Container completion** — when count reaches 0, container disappears, capacity increases
- [ ] **Step 7: Win condition** — clear all dots and containers, verify "YOU WIN!" overlay
- [ ] **Step 8: Restart** — tap overlay, verify game resets
- [ ] **Step 9: Fix any issues found, commit**
