# Generate-With-Solution Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Make levels 20-30 always solvable by constructing levels with the solution baked into the stack ordering, eliminating the generate-retry loop.

**Architecture:** Replace random stack assignment + `applyMixedStacks` + `isSolvable` retry loop with deterministic round-robin stack assignment that guarantees a known play order. The play order is: pop all 3 stacks each round, starting from the top round (last layer = bottom dots = collected first). Difficulty comes from the natural color mixing across stacks, not from post-hoc mutations.

**Tech Stack:** Unity C# (Logic.cs, Balance.cs)

---

### Task 1: Replace random stack assignment with deterministic round-robin

**Files:**
- Modify: `Assets/Scripts/Logic.cs:260-286` (step 5 of `generateLevel`)

The current code shuffles `stackAssign` within each color round, producing random stack placement. Replace with deterministic round-robin: within each round, assign containers to stacks 0, 1, 2 in order. Since we push lowest layer first, the last round's containers end up on top — exactly the ones whose dots are at the bottom of columns (collected first).

- [ ] **Step 1: Replace stack assignment block in `generateLevel()`**

Replace lines 260-286 (the "Assign containers to stacks" section) with:

```csharp
        // 5. Assign containers to stacks — deterministic round-robin
        //    Each round has numCols containers (one per stack).
        //    Push lowest layer first so highest layers end on top.
        //    Play order: pop all 3 stacks each round, top round first.
        for (int s = 0; s < numCols; s++)
            gd.StackSize[s] = 0;

        for (int layer = 0; layer < totalContainers; layer++)
        {
            int s = layer % numCols;
            int idx = s * bal.MaxContainersPerStack + gd.StackSize[s];
            gd.StackContainerColor[idx] = layerColor[layer];
            gd.StackContainerCount[idx] = containerCounts[layer];
            gd.StackSize[s]++;
        }
```

- [ ] **Step 2: Run compilation check**

Run: `unity-agent-cli check`
Expected: Exit code 0

- [ ] **Step 3: Commit**

```bash
git add Assets/Scripts/Logic.cs
git commit -m "feat: deterministic round-robin stack assignment in generateLevel"
```

---

### Task 2: Remove `applyMixedStacks` and `isSolvable` retry loop

**Files:**
- Modify: `Assets/Scripts/Logic.cs:118-140` (`StartGame` method)

The level is now solvable by construction. Remove the `applyMixedStacks` call and the `isSolvable` retry loop. Keep the methods themselves for now (dead code removal is a separate concern).

- [ ] **Step 1: Simplify `StartGame()` to just call `generateLevel()`**

Replace lines 130-139 (from `generateLevel` call through the while loop) with:

```csharp
        // Level is solvable by construction — no retry needed
        generateLevel(gd, bal);
```

- [ ] **Step 2: Run compilation check**

Run: `unity-agent-cli check`
Expected: Exit code 0

- [ ] **Step 3: Commit**

```bash
git add Assets/Scripts/Logic.cs
git commit -m "feat: remove applyMixedStacks and isSolvable retry loop from StartGame"
```

---

### Task 3: Remove dead code (`isSolvable` and `applyMixedStacks`)

**Files:**
- Modify: `Assets/Scripts/Logic.cs:289-501` (both methods)
- Modify: `Assets/Scripts/Balance.cs:57-59,108,126-131` (`GuaranteedMatchFraction` field and method)

- [ ] **Step 1: Delete the `applyMixedStacks` method (lines 428-501)**

Remove the entire `applyMixedStacks` static method from Logic.cs.

- [ ] **Step 2: Delete the `isSolvable` method (lines 293-421)**

Remove the entire `isSolvable` static method from Logic.cs.

- [ ] **Step 3: Remove `GuaranteedMatchFraction` from Balance**

In `Balance.cs`:
- Delete the field `public float GuaranteedMatchFraction = 1.0f;` (line 59)
- Delete the assignment `bal.GuaranteedMatchFraction = GetGuaranteedMatchFraction(level);` in `InitLevel` (line 108)
- Delete the entire `GetGuaranteedMatchFraction` method (lines 126-131)

- [ ] **Step 4: Run compilation check**

Run: `unity-agent-cli check`
Expected: Exit code 0

- [ ] **Step 5: Commit**

```bash
git add Assets/Scripts/Logic.cs Assets/Scripts/Balance.cs
git commit -m "refactor: remove dead isSolvable, applyMixedStacks, GuaranteedMatchFraction"
```

---

### Task 4: Update LevelTester simulation to use round-robin play order

**Files:**
- Modify: `Assets/Scripts/Editor/LevelTester.cs:80-121` (`simulate` method)

The current tester uses a greedy "best matching" strategy. Update it to play the known solution: round-robin across stacks (0, 1, 2, 0, 1, 2, ...), which matches the deterministic generation order. This validates that the by-construction solvability actually works.

- [ ] **Step 1: Replace the `simulate` method's stack selection logic**

Replace the stack selection block (lines 85-113, inside the `if (gd.OnTrackCount < gd.TrackCapacity)`) with round-robin play order:

```csharp
            // Play containers round-robin: stack 0, 1, 2, 0, 1, 2, ...
            // This matches the deterministic generation order.
            if (gd.OnTrackCount < gd.TrackCapacity)
            {
                for (int s = 0; s < bal.NumContainerStacks; s++)
                {
                    if (gd.StackSize[s] <= 0) continue;
                    if (gd.OnTrackCount >= gd.TrackCapacity) break;
                    gd.InputTapStackIndex = s;
                    Logic.Tick(gd, bal, DT);
                    if (gd.GameState == GAME_STATE.WON) return SimResult.Won;
                    if (gd.GameState == GAME_STATE.LOST) return SimResult.Deadlock;
                }
            }
```

Wait — this changes the simulation loop structure. The existing loop does one tick per frame with one stack tap. We need to keep it simple. Better approach: use a `nextStack` counter that cycles through stacks.

Replace the entire `simulate` method with:

```csharp
    static SimResult simulate(GameData gd, Balance bal)
    {
        int nextStack = 0;

        for (int frame = 0; frame < MAX_FRAMES; frame++)
        {
            // Round-robin: try stacks starting from nextStack
            if (gd.OnTrackCount < gd.TrackCapacity)
            {
                for (int attempt = 0; attempt < bal.NumContainerStacks; attempt++)
                {
                    int s = (nextStack + attempt) % bal.NumContainerStacks;
                    if (gd.StackSize[s] <= 0) continue;
                    gd.InputTapStackIndex = s;
                    nextStack = (s + 1) % bal.NumContainerStacks;
                    break;
                }
            }

            Logic.Tick(gd, bal, DT);

            if (gd.GameState == GAME_STATE.WON) return SimResult.Won;
            if (gd.GameState == GAME_STATE.LOST) return SimResult.Deadlock;
        }
        return SimResult.Timeout;
    }
```

- [ ] **Step 2: Run compilation check**

Run: `unity-agent-cli check`
Expected: Exit code 0

- [ ] **Step 3: Commit**

```bash
git add Assets/Scripts/Editor/LevelTester.cs
git commit -m "feat: update LevelTester to use round-robin play order matching generation"
```

---

### Task 5: Run LevelTester and verify all 30 levels pass

**Files:**
- None (test-only)

- [ ] **Step 1: Run the level tester**

Run:
```bash
unity-agent-cli exec "LevelTester.RunAllLevels()"
```

Expected: All 30 levels report "ALL WON" over 20 trials each. Summary line: "30 passed, 0 failed out of 30 levels"

- [ ] **Step 2: If any levels fail, diagnose**

If failures occur, check the Unity console output for which levels failed and whether they were deadlocks or timeouts. The round-robin play order should match the generation order exactly, so failures indicate a bug in the stack assignment logic.

Common issues to check:
- Container counts exceeding what a column can provide (count variance too high)
- Same-color containers from different rounds blocking each other on the track
- Track capacity not sufficient to hold all containers from one round

- [ ] **Step 3: Commit test results confirmation (tag in commit message)**

```bash
git add -A
git commit -m "test: verify all 30 levels pass with generate-with-solution"
```
