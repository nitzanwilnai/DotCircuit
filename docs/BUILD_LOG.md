# Dots Collector — Build Log

A complete record of every decision, fix, and lesson learned while building this game.
Use this as a reference for building a similar Unity mobile game in a single prompt.

---

## Architecture

**DOD (Data-Oriented Design) five-component pattern:**
- **Balance** — static config data, never modified at runtime. `Init()` computes derived values (track perimeter, column progress thresholds). `InitLevel()` sets per-level values (active colors, dots per column).
- **GameData** — all mutable runtime state. Parallel arrays (not object arrays). Array+count instead of List<T>. Enums for game/menu state.
- **Logic** — static class, static functions only. The ONLY place GameData is modified. Never references MonoBehaviours. Pure data-in → transform → data-out.
- **Board** — MonoBehaviour. Handles input + visual rendering. Calls Logic functions. Does NOT own Balance/GameData (receives as parameters). Pre-allocates all GameObjects in Init, activates/deactivates in Show/Hide/syncVisuals.
- **Game** — Singleton MonoBehaviour. Owns Balance, GameData, MetaData. Drives Board via Update(). Manages menu state transitions, level progression, persistence.

**Supporting classes:**
- **Singleton<T>** — Generic MonoBehaviour base. Lazy getter (`FindAnyObjectByType` fallback) to handle execution order issues between singletons.
- **AssetManager** — Singleton with [SerializeField] prefab references. One getter per asset (`GetDotObject`, `GetContainerObject`). Assets assigned in Editor, not loaded dynamically.
- **MetaData** — Persistent cross-session data (gold, stars, highest unlocked level, powerup counts). Saved/loaded via PlayerPrefs.
- **GUIRef** — MonoBehaviour on UI prefabs. Named dictionary of UI element references (text, button, image, gameObject keys). Assigned at prefab build time, retrieved in Init().

---

## Game Mechanics

### Track System
- Rectangular loop defined by 4 corners (TrackLeft/Right/Top/Bottom)
- Container position = normalized progress [0,1] around perimeter
- Segments: Top (TR→TL) → Left (TL→BL) → Bottom (BL→BR) → Right (BR→TR)
- `getTrackPosition(progress, balance)` converts progress to world Vector3
- Container entry point at mid-bottom segment (`ContainerEntryProgress`)

### Collection
- Each dot column has a progress threshold on the top segment
- Detection: compare previous vs current progress per frame. If threshold crossed AND bottom dot color matches container color, enter collecting state.
- **Rapid collection**: container stops at column, collects one dot every `CollectInterval` (0.06s). Stops when container count=0, column empty, or bottom dot color changes.
- **Mixed colors**: container stops collecting when it hits a non-matching dot at the bottom. Must wait for another container to clear blocking dots.

### Container Blocking
- Containers cannot overlap. `minGap = (ContainerSize + ContainerPadding) / TrackPerimeter`
- After moving all containers, iterate until stable: any container closer than minGap behind ANY other gets snapped behind it and marked blocked.
- Blocked containers don't move and don't trigger collection.
- Check against ALL active containers (not just stopped ones) to prevent overlap at entry.

### Dot Columns
- Dots indexed d=0 (top, last collected) to d=DotsPerColumn-1 (bottom, first collected)
- Per-dot colors stored in flat array: `DotColor[column * MaxDotsPerColumn + d]`
- Columns slide down smoothly when dots collected (visual offset lerps to 0)
- Flying dot animation: ease-out quadratic from column bottom to collecting container

### Level Generation (backward solvable)
- **Layer-based**: each layer = one container = one color, interleaved `[0,1,2,0,1,2,...]`
- **Split dots across columns**: each container's 10 dots distributed across ALL 3 columns (min 1 per column). Shuffled pool guarantees exact column balance.
- **Stack assignment**: `stack = (layer/numColors + layer%numColors) % numCols`. Pushed in reverse order so bottom-run containers end up on top (played first).
- **Solution**: round-robin play order (stack 0,1,2,0,1,2,...) always works. Player must figure this out — playing greedily from one stack leads to deadlock.

### Win/Lose
- **Win**: all dots gone AND all track containers gone AND all stacks empty. 1-second delay before showing screen.
- **Lose (deadlock)**: track full AND no track container matches any column's BOTTOM dot. 1-second delay.
- **Auto-remove**: containers with no matching dots anywhere are automatically removed (prevents infinite loops, but capacity does NOT increase).

---

## Level Progression

- 30 levels, 6 colors unlocked progressively:
  - Level 1: 2 colors (Pink, Yellow)
  - Levels 2-5: 3 colors (+Blue)
  - Levels 6-10: 4 colors (+Green)
  - Levels 11-18: 5 colors (+Orange)
  - Levels 19-30: 6 colors (+Purple)
- Per level: `DotsPerColumn = numActiveColors * 10`, `ContainersPerStack = numActiveColors`
- Colors (hex): Pink #E05585, Yellow #F5C842, Blue #4FA3E0, Green #3DBF8A, Orange #D45A30, Purple #9B6BDE
- Track capacity fixed at 3 (does not increase on container completion)
- Container count: 10 dots each

---

## UI System

### Screen Architecture
All screens are prefab-based, loaded via `Resources.Load<GameObject>("UI/ScreenName")`.
Built programmatically by Editor scripts (`DOD/UI/Build All Menu Prefabs`).
Each screen is a pure visual layer — never touches GameData directly. All state changes happen via System.Action callbacks assigned by Game.

### Screens
1. **MainMenuScreen** — gold display, level badge with progress bar + stars, powerup shelf, Play/Continue buttons, bottom nav (Home/Levels/Leaderboard/Profile)
2. **LevelSelectScreen** — 30-level grid in 2 chapters, star ratings, lock icons, tap to start level
3. **LevelCompleteScreen** — stars, gold earned, ad-double-gold button, powerups earned, Next Level / Back to Menu
4. **GameHUD** — top bar (gold pill, level badge, pause), bottom powerup tray (bumper/wildcard/bomb/shop), centered deadlock modal

### Menu State Flow
```
MAIN_MENU → Play/Continue → IN_GAME
MAIN_MENU → Levels nav → LEVEL_SELECT → tap level → IN_GAME
IN_GAME → win → LevelCompleteScreen → Next Level → IN_GAME
IN_GAME → win → LevelCompleteScreen → Menu → MAIN_MENU
IN_GAME → deadlock → Board overlay → tap → retry same level
```

### Persistence
- PlayerPrefs keys: `LastLevel`, `HighestLevel`, `TotalGold`, `Stars_1` through `Stars_30`
- Saved on level win and level start
- MetaData loaded in Game.Awake

---

## Visual System

### Sprites
- **Dots**: circle sprite (32×32 programmatic texture with alpha cutout), tinted per-dot color at runtime
- **Containers**: square sprite (4×4 white texture), tinted per-container color at runtime
- Both created as prefabs via Editor script (`DOD/1 - Create Scene and Prefabs`)
- 1 dot prefab + 1 container prefab, tinted at runtime

### Object Pooling
- All GameObjects pre-allocated in Board.Init using max values (MaxDotsPerColumn × NumDotColumns for dots, MaxContainersTotal for containers)
- Activate/deactivate in Show/Hide/syncVisuals — never Instantiate/Destroy during gameplay
- Flying dots: pool of 30

### Animations (Board-level, not GameData)
- **Column slide**: `m_dotColumnSlideY[]` offset per column. On collection, adds `DotSpacingY` per dot. Lerps to 0 at speed 15/s.
- **Flying dots**: ease-out quadratic interpolation from column bottom to container position, 0.15s duration
- **Dot repositioning**: every frame, dots repositioned based on current count + slide offset. Bottom anchored at `DotStartY`, stacks upward.

### Text
- All in-game text uses `TextMeshPro` (world-space component)
- All UI text uses `TextMeshProUGUI` (canvas component)
- Deprecation: use `textWrappingMode = TextWrappingModes.NoWrap` instead of `enableWordWrapping = false`

---

## Editor Scripts

### Scene Setup (`DOD/1 - Create Scene and Prefabs`)
- Creates `Assets/Sprites/Circle.png` + `Square.png` (programmatic textures)
- Creates `Assets/Prefabs/Dot.prefab` (circle sprite) + `Container.prefab` (square sprite + TextMeshPro child)
- Adds Game, Board, AssetManager to scene, wires references
- Sets up camera (ortho size 10, dark background)

### UI Prefab Builders (`DOD/UI/Build All Menu Prefabs`)
Builds all 4 UI prefabs into `Assets/Resources/UI/`:
- MainMenuScreen, LevelSelectScreen, LevelCompleteScreen, GameHUD

### SVG → PNG Conversion
Unity doesn't import SVGs. Convert with ImageMagick:
```bash
for f in SVG/*.svg; do
  convert -background none -density 192 "$f" -resize "128x128" "Assets/Sprites/UI/Folder/$(basename ${f%.svg}).png"
done
```

---

## Common Bugs & Fixes

### 1. Singleton execution order
**Problem**: `AssetManager.Instance` is null when `Game.Awake` runs, because Unity doesn't guarantee Awake order.
**Fix**: Lazy getter in Singleton<T> — `FindAnyObjectByType<T>()` fallback when `s_instance` is null.

### 2. Layout elements with width 0
**Problem**: UI elements inside HorizontalLayoutGroups have zero width. Text and panels don't render.
**Root cause**: `HorizontalLayoutGroup.childControlWidth = false` means the layout group does NOT use LayoutElement properties. Instead it uses the child's RectTransform.sizeDelta — which is (0, height) for most elements.
**Fix**: Set `childControlWidth = true` on ALL HorizontalLayoutGroups. This makes the layout group use LayoutElement's `preferredWidth`, `minWidth`, `flexibleWidth` to determine child widths.

### 3. Canvas reference resolution mismatch
**Problem**: UI builders used 390×844 (iPhone) but game uses 1080×1920 portrait. All elements appear tiny or misaligned.
**Fix**: Change `CanvasScaler.referenceResolution` to `1080×1920` in ALL builders. Scale all hardcoded pixel values by ~2.77× (1080/390).

### 4. Vertical containers inside horizontal groups collapse
**Problem**: `createVerticalContainer` sets stretch anchors (0,0)-(1,1) which overrides LayoutElement sizing inside a horizontal layout group. Children collapse to zero width.
**Fix**: Remove stretch anchors from `createVerticalContainer`. Only add stretch explicitly on top-level containers that need to fill the screen. Sub-containers rely on LayoutElement for sizing.

### 5. Deprecated TMP API
**Problem**: `TMP_Text.enableWordWrapping` is obsolete in Unity 6.
**Fix**: Use `tmp.textWrappingMode = TextWrappingModes.NoWrap` (or `.Normal` for wrapping).

### 6. Track capacity incrementing on container completion
**Problem**: Original design had track capacity increase when containers complete. This made later levels trivially easy.
**Fix**: Track capacity is fixed (set in Balance.TrackStartCapacity). `removeCompletedContainers` no longer calls `TrackCapacity++`.

### 7. Deadlock detection too lenient with mixed colors
**Problem**: Deadlock check scanned ALL dots in columns for matching colors. With mixed colors, a matching dot buried in the middle doesn't help if the bottom dot blocks it.
**Fix**: Check only the BOTTOM dot of each column against track container colors.

### 8. All container stacks identical (no strategy)
**Problem**: All 3 stacks had containers in the same color order. Player just spams any stack.
**Fix**: Backward generation algorithm. Each column gets a random color permutation. Containers distributed to stacks via `(layer/numColors + layer%numColors) % numCols`. Each stack has a unique color sequence. Player must coordinate deployment across stacks.

### 9. Single-column container dots (too easy)
**Problem**: Each container's 10 dots were all in one column. Container makes one stop per lap.
**Fix**: Split each container's dots across ALL 3 columns (min 1 per column, extras randomized via shuffled pool). Container now makes 3 stops per lap, collecting from each column.

### 10. GoldPill RectTransform width 0
**Problem**: `createRoundedPanel` sets `sizeDelta = new Vector2(0f, height)` even when `minWidth` is provided. Inside an HLG with `childControlWidth = false`, the panel has zero visual width.
**Fix**: Set `sizeDelta.x = minWidth` and `preferredWidth = minWidth` when minWidth is provided.

---

## File Structure

```
Assets/Scripts/
  Singleton.cs         — Generic Singleton<T> base
  Balance.cs           — Static config + Init/InitLevel
  GameData.cs          — GAME_STATE, MENU_STATE enums + all mutable state
  MetaData.cs          — Persistent cross-session data
  Logic.cs             — Static game logic (AllocateGameData, StartGame, Tick)
  Board.cs             — MonoBehaviour: visuals, input, animations
  Game.cs              — Singleton: owns data, drives loop, menu transitions
  AssetManager.cs      — Singleton: prefab references
  GUIRef.cs            — Named UI reference dictionary
  MainMenuScreen.cs    — Main menu visual layer
  LevelSelectScreen.cs — Level select visual layer
  LevelCompleteScreen.cs — Level complete visual layer
  GameHUD.cs           — In-game HUD visual layer

Assets/Scripts/Editor/
  DODSetup.cs                    — Scene + prefab setup
  MainMenuScreenBuilder.cs       — Builds MainMenu + LevelSelect + triggers others
  LevelCompleteScreenBuilder.cs  — Builds LevelComplete prefab
  GameHUDBuilder.cs              — Builds GameHUD prefab

Assets/Prefabs/
  Dot.prefab           — Circle sprite, tinted at runtime
  Container.prefab     — Square sprite + TextMeshPro child

Assets/Resources/UI/
  MainMenuScreen.prefab
  LevelSelectScreen.prefab
  LevelCompleteScreen.prefab
  GameHUD.prefab

Assets/Sprites/
  Circle.png, Square.png
  UI/MainMenu/*.png    — 18 menu sprites
  UI/LevelComplete/*.png — 9 level complete sprites
  UI/GameHUD/*.png     — 14 HUD sprites
```

---

## Key Design Decisions

1. **Programmatic prefab builders** over scene editing — all UI built by Editor scripts, no manual scene editing needed from CLI
2. **Max-based allocation** — arrays allocated for max values (60 dots, 6 containers/stack), only current level's portion used. Strides use Max values, loop bounds use current values.
3. **Per-dot colors** instead of per-column — enables mixed-color columns and strategic gameplay
4. **Backward generation** for solvability — guarantees a valid play order exists
5. **Split dots across columns** — forces containers to make multiple stops per lap, increasing strategic depth
6. **Fixed track capacity** — prevents trivial late-game scaling
7. **Resources.Load for UI prefabs** — runtime loading without scene references
8. **Board overlay for deadlock only** — LevelCompleteScreen handles win state with proper UI
9. **All UI uses 1080×1920 reference resolution** — consistent sizing across all builders
10. **All HorizontalLayoutGroups use childControlWidth=true** — prevents zero-width children
