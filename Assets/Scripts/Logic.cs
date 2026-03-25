using System;
using UnityEngine;
using Random = UnityEngine.Random;

public static class Logic
{
    public const int WILDCARD_COLOR = -1;

    // ── Powerups ────────────────────────────────────────────────────────────

    /// <summary>
    /// Bumper: eject the first active container from the track instantly.
    /// Returns true if a container was removed.
    /// </summary>
    public static bool UseBumper(GameData gd, Balance bal)
    {
        for (int i = 0; i < bal.MaxContainersTotal; i++)
        {
            if (!gd.TrackContainerActive[i]) continue;
            gd.TrackContainerActive[i] = false;
            gd.TrackContainerCollecting[i] = false;
            gd.TrackContainerBlocked[i] = false;
            gd.OnTrackCount--;
            return true;
        }
        return false;
    }

    /// <summary>
    /// Wildcard: deploy a special container that matches any color.
    /// Count = Balance.ContainerCount. Color = WILDCARD_COLOR (-1).
    /// Returns true if there was room on the track.
    /// </summary>
    public static bool UseWildcard(GameData gd, Balance bal)
    {
        if (gd.OnTrackCount >= gd.TrackCapacity) return false;

        for (int i = 0; i < bal.MaxContainersTotal; i++)
        {
            if (gd.TrackContainerActive[i]) continue;
            gd.TrackContainerColor[i] = WILDCARD_COLOR;
            gd.TrackContainerCount[i] = bal.ContainerCount;
            gd.TrackContainerProgress[i] = bal.ContainerEntryProgress;
            gd.TrackContainerPrevProgress[i] = bal.ContainerEntryProgress;
            gd.TrackContainerActive[i] = true;
            gd.TrackContainerCollecting[i] = false;
            gd.TrackContainerBlocked[i] = false;
            gd.OnTrackCount++;
            return true;
        }
        return false;
    }

    /// <summary>
    /// Bomb: destroy all bottom dots of a specific color across all columns.
    /// Automatically picks the most common bottom-dot color.
    /// Returns the number of dots destroyed.
    /// </summary>
    public static int UseBomb(GameData gd, Balance bal)
    {
        // Find the most common bottom-dot color
        int bestColor = -1;
        int bestCount = 0;
        for (int color = 0; color < 6; color++)
        {
            int count = 0;
            for (int c = 0; c < bal.NumDotColumns; c++)
            {
                if (gd.DotColumnCount[c] <= 0) continue;
                int bottomIdx = c * bal.MaxDotsPerColumn + gd.DotColumnCount[c] - 1;
                if (gd.DotColor[bottomIdx] == color) count++;
            }
            if (count > bestCount) { bestCount = count; bestColor = color; }
        }

        if (bestColor < 0) return 0;

        // Remove all bottom dots of that color
        int destroyed = 0;
        for (int c = 0; c < bal.NumDotColumns; c++)
        {
            if (gd.DotColumnCount[c] <= 0) continue;
            int bottomIdx = c * bal.MaxDotsPerColumn + gd.DotColumnCount[c] - 1;
            if (gd.DotColor[bottomIdx] == bestColor)
            {
                gd.DotColumnCount[c]--;
                destroyed++;
            }
        }
        return destroyed;
    }

    // ── Core ────────────────────────────────────────────────────────────────

    public static void AllocateGameData(GameData gd, Balance bal)
    {
        gd.DotColumnColor = new int[bal.NumDotColumns];
        gd.DotColumnCount = new int[bal.NumDotColumns];
        gd.DotColor = new int[bal.NumDotColumns * bal.MaxDotsPerColumn];

        int max = bal.MaxContainersTotal;
        gd.TrackContainerColor = new int[max];
        gd.TrackContainerCount = new int[max];
        gd.TrackContainerProgress = new float[max];
        gd.TrackContainerPrevProgress = new float[max];
        gd.TrackContainerActive = new bool[max];
        gd.TrackContainerCollecting = new bool[max];
        gd.TrackContainerCollectTimer = new float[max];
        gd.TrackContainerCollectColumn = new int[max];
        gd.TrackContainerBlocked = new bool[max];
        gd.TrackContainerSourceStack = new int[max];

        gd.StackContainerColor = new int[max];
        gd.StackContainerCount = new int[max];
        gd.StackSize = new int[bal.NumContainerStacks];
    }

    public static void StartGame(GameData gd, Balance bal)
    {
        gd.GameTime = 0f;
        gd.GameState = GAME_STATE.PLAYING;
        gd.OnTrackCount = 0;
        gd.TrackCapacity = bal.TrackStartCapacity;
        gd.InputTapStackIndex = -1;
        gd.InputRestart = false;
        gd.WinTimer = 0f;
        gd.LoseTimer = 0f;
        gd.ContinuesUsedThisLevel = 0;

        int numColors = bal.NumActiveColors;
        int numCols = bal.NumDotColumns;
        int count = bal.ContainerCount;
        int totalContainers = numCols * numColors;
        int extrasPerLayer = count - numCols;
        int extrasPerCol = bal.DotsPerColumn - totalContainers;

        // --- Backward-generated solvable level with split dots ---
        // Each container's dots are spread across ALL columns, not just one.
        // Layers (play order slots) are processed bottom-to-top.
        // Layer colors interleave: [0,1,2,0,1,2,...] to avoid consecutive same-color.

        // 1. Layer colors — mapped through ActiveColorMap for variety
        int[] layerColor = new int[totalContainers];
        for (int i = 0; i < totalContainers; i++)
            layerColor[i] = bal.ActiveColorMap[i % numColors];

        // 2. Distribute each layer's dots across columns
        //    Minimum 1 per column per layer, extras distributed randomly but balanced.
        //    Use a shuffled pool of column indices for the extras to guarantee exact balance.
        int totalExtras = totalContainers * extrasPerLayer;
        int[] extraPool = new int[totalExtras];
        int ei = 0;
        for (int c = 0; c < numCols; c++)
            for (int k = 0; k < extrasPerCol; k++)
                extraPool[ei++] = c;

        // Shuffle extra pool
        for (int i = totalExtras - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            int tmp = extraPool[i];
            extraPool[i] = extraPool[j];
            extraPool[j] = tmp;
        }

        // Build split matrix: layerSplit[layer * numCols + c] = dots for this layer in this column
        int[] layerSplit = new int[totalContainers * numCols];
        for (int layer = 0; layer < totalContainers; layer++)
        {
            for (int c = 0; c < numCols; c++)
                layerSplit[layer * numCols + c] = 1; // minimum 1 per column

            int start = layer * extrasPerLayer;
            for (int e = 0; e < extrasPerLayer; e++)
            {
                int c = extraPool[start + e];
                layerSplit[layer * numCols + c]++;
            }
        }

        // 3. Build dot columns from layers (bottom-up)
        //    d=0 is top (last collected), d=DotsPerColumn-1 is bottom (first collected)
        int[] colPos = new int[numCols];
        for (int c = 0; c < numCols; c++)
        {
            gd.DotColumnColor[c] = 0;
            gd.DotColumnCount[c] = bal.DotsPerColumn;
            colPos[c] = 0;
        }

        for (int layer = 0; layer < totalContainers; layer++)
        {
            int color = layerColor[layer];
            for (int c = 0; c < numCols; c++)
            {
                int n = layerSplit[layer * numCols + c];
                int baseIdx = c * bal.MaxDotsPerColumn;
                for (int k = 0; k < n; k++)
                {
                    int d = bal.DotsPerColumn - 1 - colPos[c];
                    gd.DotColor[baseIdx + d] = color;
                    colPos[c]++;
                }
            }
        }

        // Clear track
        for (int i = 0; i < bal.MaxContainersTotal; i++)
        {
            gd.TrackContainerActive[i] = false;
            gd.TrackContainerCollecting[i] = false;
            gd.TrackContainerBlocked[i] = false;
        }

        // 4. Assign containers to stacks
        //    Formula: stack = (layer/numColors + layer%numColors) % numCols
        //    Push from highest layer to lowest so lowest layers end up on top (played first)
        //    Solution play order: round-robin (s0, s1, s2, s0, s1, s2, ...)
        for (int s = 0; s < numCols; s++)
            gd.StackSize[s] = 0;

        // Push containers (no spares needed — containers recycle when full)
        for (int layer = totalContainers - 1; layer >= 0; layer--)
        {
            int s = (layer / numColors + layer % numColors) % numCols;
            int idx = s * bal.MaxContainersPerStack + gd.StackSize[s];
            gd.StackContainerColor[idx] = layerColor[layer];
            gd.StackContainerCount[idx] = count;
            gd.StackSize[s]++;
        }

        // Mixed stacks: make some stack tops NOT match any exposed bottom dot
        applyMixedStacks(gd, bal);
    }

    /// <summary>
    /// Swaps the top container of some stacks to a color that doesn't match
    /// any exposed bottom dot. The number of stacks forced to mismatch is
    /// determined by bal.GuaranteedMatchFraction.
    /// </summary>
    static void applyMixedStacks(GameData gd, Balance bal)
    {
        if (bal.GuaranteedMatchFraction >= 1.0f) return;

        int numStacks = bal.NumContainerStacks;
        int requiredMatches = Mathf.CeilToInt(numStacks * bal.GuaranteedMatchFraction);
        int mismatchCount = numStacks - requiredMatches;
        if (mismatchCount <= 0) return;

        // Find exposed bottom dot colors (bottom of each column = highest index)
        Span<int> exposedColors = stackalloc int[bal.NumDotColumns];
        for (int c = 0; c < bal.NumDotColumns; c++)
        {
            int bottomIdx = c * bal.MaxDotsPerColumn + gd.DotColumnCount[c] - 1;
            exposedColors[c] = gd.DotColor[bottomIdx];
        }

        // Find stack top colors
        Span<int> stackTopIdx = stackalloc int[numStacks];
        for (int s = 0; s < numStacks; s++)
            stackTopIdx[s] = s * bal.MaxContainersPerStack; // top = index 0

        // Collect colors NOT exposed at any bottom dot
        Span<int> mismatchColors = stackalloc int[bal.NumActiveColors];
        int mismatchColorCount = 0;
        for (int i = 0; i < bal.NumActiveColors; i++)
        {
            int color = bal.ActiveColorMap[i];
            bool exposed = false;
            for (int c = 0; c < bal.NumDotColumns; c++)
            {
                if (exposedColors[c] == color) { exposed = true; break; }
            }
            if (!exposed)
                mismatchColors[mismatchColorCount++] = color;
        }

        // If no mismatch colors available (all colors are exposed), nothing to do
        if (mismatchColorCount == 0) return;

        // Shuffle stack indices to randomize which stacks get mismatched
        Span<int> stackOrder = stackalloc int[numStacks];
        for (int i = 0; i < numStacks; i++) stackOrder[i] = i;
        for (int i = numStacks - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            int tmp = stackOrder[i];
            stackOrder[i] = stackOrder[j];
            stackOrder[j] = tmp;
        }

        // Apply mismatches to the first mismatchCount stacks in shuffled order
        int applied = 0;
        for (int si = 0; si < numStacks && applied < mismatchCount; si++)
        {
            int s = stackOrder[si];
            if (gd.StackSize[s] <= 0) continue;

            int idx = stackTopIdx[s];
            int currentColor = gd.StackContainerColor[idx];

            // Only mismatch if currently matching — preserve already-mismatched stacks
            bool currentlyMatches = false;
            for (int c = 0; c < bal.NumDotColumns; c++)
            {
                if (exposedColors[c] == currentColor) { currentlyMatches = true; break; }
            }
            if (!currentlyMatches) { applied++; continue; } // already mismatched

            // Swap to a random mismatch color
            gd.StackContainerColor[idx] = mismatchColors[Random.Range(0, mismatchColorCount)];
            applied++;
        }
    }

    public static void Tick(GameData gd, Balance bal, float dt)
    {
        gd.GameTime += dt;
        handleInputTap(gd, bal);
        moveTrackContainers(gd, bal, dt);
        checkCollection(gd, bal);
        processCollecting(gd, bal, dt);
        removeCompletedContainers(gd, bal);
        gd.GameState = checkGameState(gd, bal, dt);
    }

    static void handleInputTap(GameData gd, Balance bal)
    {
        int s = gd.InputTapStackIndex;
        gd.InputTapStackIndex = -1;

        if (s < 0) return;
        if (gd.StackSize[s] <= 0) return;
        if (gd.OnTrackCount >= gd.TrackCapacity) return;

        int topIdx = s * bal.MaxContainersPerStack + gd.StackSize[s] - 1;
        int color = gd.StackContainerColor[topIdx];
        int count = gd.StackContainerCount[topIdx];
        gd.StackSize[s]--;

        for (int i = 0; i < bal.MaxContainersTotal; i++)
        {
            if (gd.TrackContainerActive[i]) continue;
            gd.TrackContainerColor[i] = color;
            gd.TrackContainerCount[i] = count;
            gd.TrackContainerProgress[i] = bal.ContainerEntryProgress;
            gd.TrackContainerPrevProgress[i] = bal.ContainerEntryProgress;
            gd.TrackContainerActive[i] = true;
            gd.TrackContainerCollecting[i] = false;
            gd.TrackContainerBlocked[i] = false;
            gd.TrackContainerSourceStack[i] = s;
            gd.OnTrackCount++;
            break;
        }
    }

    static void moveTrackContainers(GameData gd, Balance bal, float dt)
    {
        float advance = bal.ContainerSpeed * dt;
        float minGap = (bal.ContainerSize + bal.ContainerPadding) / bal.TrackPerimeter;

        for (int i = 0; i < bal.MaxContainersTotal; i++)
            gd.TrackContainerBlocked[i] = false;

        for (int i = 0; i < bal.MaxContainersTotal; i++)
        {
            if (!gd.TrackContainerActive[i]) continue;
            if (gd.TrackContainerCollecting[i]) continue;
            gd.TrackContainerPrevProgress[i] = gd.TrackContainerProgress[i];
            gd.TrackContainerProgress[i] += advance;
            if (gd.TrackContainerProgress[i] >= 1f)
                gd.TrackContainerProgress[i] -= 1f;
        }

        bool changed = true;
        int safety = 0;
        while (changed && safety < 20)
        {
            changed = false;
            safety++;
            for (int i = 0; i < bal.MaxContainersTotal; i++)
            {
                if (!gd.TrackContainerActive[i]) continue;
                if (gd.TrackContainerCollecting[i]) continue;
                if (gd.TrackContainerBlocked[i]) continue;

                for (int j = 0; j < bal.MaxContainersTotal; j++)
                {
                    if (i == j) continue;
                    if (!gd.TrackContainerActive[j]) continue;

                    float dist = gd.TrackContainerProgress[j] - gd.TrackContainerProgress[i];
                    if (dist < 0f) dist += 1f;

                    if (dist < minGap)
                    {
                        float snapProgress = gd.TrackContainerProgress[j] - minGap;
                        if (snapProgress < 0f) snapProgress += 1f;
                        gd.TrackContainerProgress[i] = snapProgress;
                        gd.TrackContainerBlocked[i] = true;
                        changed = true;
                        break;
                    }
                }
            }
        }
    }

    static void checkCollection(GameData gd, Balance bal)
    {
        for (int i = 0; i < bal.MaxContainersTotal; i++)
        {
            if (!gd.TrackContainerActive[i]) continue;
            if (gd.TrackContainerCollecting[i]) continue;
            if (gd.TrackContainerBlocked[i]) continue;
            if (gd.TrackContainerCount[i] <= 0) continue;

            float prev = gd.TrackContainerPrevProgress[i];
            float curr = gd.TrackContainerProgress[i];
            int containerColor = gd.TrackContainerColor[i];

            for (int c = 0; c < bal.NumDotColumns; c++)
            {
                if (gd.DotColumnCount[c] <= 0) continue;

                int bottomDotIdx = c * bal.MaxDotsPerColumn + gd.DotColumnCount[c] - 1;
                bool colorMatch = containerColor == WILDCARD_COLOR
                    || gd.DotColor[bottomDotIdx] == containerColor;
                if (!colorMatch) continue;

                float threshold = bal.ColumnTrackProgress[c];
                bool crossed;
                if (prev <= curr)
                    crossed = prev < threshold && threshold <= curr;
                else
                    crossed = prev < threshold || threshold <= curr;

                if (crossed)
                {
                    gd.TrackContainerProgress[i] = threshold;
                    gd.TrackContainerCollecting[i] = true;
                    gd.TrackContainerCollectColumn[i] = c;
                    gd.TrackContainerCollectTimer[i] = 0f;
                    break;
                }
            }
        }
    }

    static void processCollecting(GameData gd, Balance bal, float dt)
    {
        for (int i = 0; i < bal.MaxContainersTotal; i++)
        {
            if (!gd.TrackContainerActive[i]) continue;
            if (!gd.TrackContainerCollecting[i]) continue;

            int col = gd.TrackContainerCollectColumn[i];

            if (gd.DotColumnCount[col] <= 0 || gd.TrackContainerCount[i] <= 0)
            {
                gd.TrackContainerCollecting[i] = false;
                continue;
            }

            int bottomIdx = col * bal.MaxDotsPerColumn + gd.DotColumnCount[col] - 1;
            bool colorMatch = gd.TrackContainerColor[i] == WILDCARD_COLOR
                || gd.DotColor[bottomIdx] == gd.TrackContainerColor[i];
            if (!colorMatch)
            {
                gd.TrackContainerCollecting[i] = false;
                continue;
            }

            gd.TrackContainerCollectTimer[i] -= dt;
            if (gd.TrackContainerCollectTimer[i] <= 0f)
            {
                gd.TrackContainerCollectTimer[i] += bal.CollectInterval;
                gd.DotColumnCount[col]--;
                gd.TrackContainerCount[i]--;

                if (gd.DotColumnCount[col] <= 0 || gd.TrackContainerCount[i] <= 0)
                {
                    gd.TrackContainerCollecting[i] = false;
                }
                else
                {
                    int newBottomIdx = col * bal.MaxDotsPerColumn + gd.DotColumnCount[col] - 1;
                    bool stillMatch = gd.TrackContainerColor[i] == WILDCARD_COLOR
                        || gd.DotColor[newBottomIdx] == gd.TrackContainerColor[i];
                    if (!stillMatch)
                        gd.TrackContainerCollecting[i] = false;
                }
            }
        }
    }

    static void removeCompletedContainers(GameData gd, Balance bal)
    {
        for (int i = 0; i < bal.MaxContainersTotal; i++)
        {
            if (!gd.TrackContainerActive[i]) continue;

            bool shouldRemove = false;
            bool shouldRecycle = false;

            // Container completed (count reached 0) — recycle back to stack
            if (gd.TrackContainerCount[i] <= 0)
            {
                shouldRemove = true;
                shouldRecycle = true;
            }

            // No matching dots remain — remove but still recycle
            if (!shouldRemove)
            {
                int color = gd.TrackContainerColor[i];
                bool hasMatchingDots = false;
                for (int c = 0; c < bal.NumDotColumns && !hasMatchingDots; c++)
                {
                    for (int d = 0; d < gd.DotColumnCount[c]; d++)
                    {
                        if (gd.DotColor[c * bal.MaxDotsPerColumn + d] == color)
                        {
                            hasMatchingDots = true;
                            break;
                        }
                    }
                }
                if (!hasMatchingDots)
                {
                    shouldRemove = true;
                    shouldRecycle = true;
                }
            }

            if (shouldRemove)
            {
                gd.TrackContainerActive[i] = false;
                gd.TrackContainerCollecting[i] = false;
                gd.TrackContainerBlocked[i] = false;
                gd.OnTrackCount--;

                // Recycle: push back onto source stack with fresh count
                if (shouldRecycle && gd.TrackContainerColor[i] != WILDCARD_COLOR)
                {
                    int s = gd.TrackContainerSourceStack[i];
                    if (gd.StackSize[s] < bal.MaxContainersPerStack)
                    {
                        int idx = s * bal.MaxContainersPerStack + gd.StackSize[s];
                        gd.StackContainerColor[idx] = gd.TrackContainerColor[i];
                        gd.StackContainerCount[idx] = bal.ContainerCount;
                        gd.StackSize[s]++;
                    }
                }
            }
        }
    }

    static GAME_STATE checkGameState(GameData gd, Balance bal, float dt)
    {
        bool anyDots = false;
        for (int c = 0; c < bal.NumDotColumns; c++)
        {
            if (gd.DotColumnCount[c] > 0) { anyDots = true; break; }
        }

        bool anyStacks = false;
        for (int s = 0; s < bal.NumContainerStacks; s++)
        {
            if (gd.StackSize[s] > 0) { anyStacks = true; break; }
        }

        if (!anyDots)
        {
            gd.WinTimer += dt;
            if (gd.WinTimer >= bal.WinDelay)
                return GAME_STATE.WON;
            return GAME_STATE.PLAYING;
        }
        gd.WinTimer = 0f;

        // Check for deadlock conditions
        bool deadlocked = false;

        if (gd.OnTrackCount == 0 && !anyStacks && anyDots)
            deadlocked = true;

        if (!deadlocked && anyDots && gd.OnTrackCount >= gd.TrackCapacity && !anyStacks)
        {
            // Track is full, no stacks left — check if any track container matches a bottom dot
            bool trackMatch = false;
            for (int i = 0; i < bal.MaxContainersTotal && !trackMatch; i++)
            {
                if (!gd.TrackContainerActive[i]) continue;
                int color = gd.TrackContainerColor[i];
                for (int c = 0; c < bal.NumDotColumns; c++)
                {
                    if (gd.DotColumnCount[c] <= 0) continue;
                    int bottomIdx = c * bal.MaxDotsPerColumn + gd.DotColumnCount[c] - 1;
                    if (gd.DotColor[bottomIdx] == color)
                    {
                        trackMatch = true;
                        break;
                    }
                }
            }
            if (!trackMatch) deadlocked = true;
        }

        if (deadlocked)
        {
            gd.LoseTimer += dt;
            if (gd.LoseTimer >= bal.WinDelay)
                return GAME_STATE.LOST;
            return GAME_STATE.PLAYING;
        }
        gd.LoseTimer = 0f;

        return GAME_STATE.PLAYING;
    }
}
