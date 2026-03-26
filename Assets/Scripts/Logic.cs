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

        // Generate level and validate solvability — regenerate up to 50 times
        generateLevel(gd, bal);
        applyMixedStacks(gd, bal);
        int attempts = 0;
        while (!isSolvable(gd, bal) && attempts < 50)
        {
            attempts++;
            generateLevel(gd, bal);
            applyMixedStacks(gd, bal);
        }
    }

    static void generateLevel(GameData gd, Balance bal)
    {
        int numColors = bal.NumActiveColors;
        int numCols = bal.NumDotColumns;
        int count = bal.ContainerCount;
        int totalContainers = numCols * numColors;

        // 1. Layer colors — shuffle within each round of numColors
        int[] layerColor = new int[totalContainers];
        int[] roundColors = new int[numColors];
        for (int round = 0; round < numCols; round++)
        {
            for (int c = 0; c < numColors; c++)
                roundColors[c] = bal.ActiveColorMap[c];
            for (int i = numColors - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                int tmp = roundColors[i];
                roundColors[i] = roundColors[j];
                roundColors[j] = tmp;
            }
            for (int c = 0; c < numColors; c++)
                layerColor[round * numColors + c] = roundColors[c];
        }

        // 2. Randomized dot count per container
        int maxTotalDots = bal.MaxDotsPerColumn * numCols;
        int[] containerCounts = new int[totalContainers];
        int totalDots = 0;
        for (int layer = 0; layer < totalContainers; layer++)
        {
            int variance = Mathf.Max(1, count * 3 / 10);
            int cc = count + Random.Range(-variance, variance + 1);
            cc = Mathf.Max(numCols, cc);
            if (totalDots + cc > maxTotalDots)
                cc = Mathf.Max(numCols, maxTotalDots - totalDots);
            containerCounts[layer] = cc;
            totalDots += cc;
        }

        // 3. Distribute dots across columns
        int[] layerSplit = new int[totalContainers * numCols];
        int[] colTotal = new int[numCols];
        for (int layer = 0; layer < totalContainers; layer++)
        {
            int layerCount = containerCounts[layer];
            int assigned = 0;
            for (int c = 0; c < numCols; c++)
            {
                if (colTotal[c] < bal.MaxDotsPerColumn && assigned < layerCount)
                {
                    layerSplit[layer * numCols + c] = 1;
                    assigned++;
                }
            }
            int remaining = layerCount - assigned;
            while (remaining > 0)
            {
                int eligible = 0;
                for (int c = 0; c < numCols; c++)
                {
                    if (colTotal[c] + layerSplit[layer * numCols + c] < bal.MaxDotsPerColumn)
                        eligible++;
                }
                if (eligible == 0) break;
                int pick = Random.Range(0, eligible);
                int idx = 0;
                for (int c = 0; c < numCols; c++)
                {
                    if (colTotal[c] + layerSplit[layer * numCols + c] < bal.MaxDotsPerColumn)
                    {
                        if (idx == pick)
                        {
                            layerSplit[layer * numCols + c]++;
                            remaining--;
                            break;
                        }
                        idx++;
                    }
                }
            }
            for (int c = 0; c < numCols; c++)
                colTotal[c] += layerSplit[layer * numCols + c];
        }

        // 4. Build dot columns (d=0 is top/last collected, d=count-1 is bottom/first collected)
        int[] colPos = new int[numCols];
        for (int c = 0; c < numCols; c++)
        {
            gd.DotColumnColor[c] = 0;
            gd.DotColumnCount[c] = 0;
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
                    gd.DotColor[baseIdx + colPos[c]] = color;
                    colPos[c]++;
                }
            }
        }
        for (int c = 0; c < numCols; c++)
            gd.DotColumnCount[c] = colPos[c];

        // Clear track
        for (int i = 0; i < bal.MaxContainersTotal; i++)
        {
            gd.TrackContainerActive[i] = false;
            gd.TrackContainerCollecting[i] = false;
            gd.TrackContainerBlocked[i] = false;
        }

        // 5. Assign containers to stacks — randomized
        for (int s = 0; s < numCols; s++)
            gd.StackSize[s] = 0;
        int[] stackAssign = new int[totalContainers];
        for (int layer = 0; layer < totalContainers; layer++)
            stackAssign[layer] = layer % numCols;
        for (int round = 0; round < numColors; round++)
        {
            int start = round * numCols;
            for (int i = numCols - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                int tmp = stackAssign[start + i];
                stackAssign[start + i] = stackAssign[start + j];
                stackAssign[start + j] = tmp;
            }
        }

        // Push containers (lowest layer first so highest layers end on top)
        for (int layer = 0; layer < totalContainers; layer++)
        {
            int s = stackAssign[layer];
            int idx = s * bal.MaxContainersPerStack + gd.StackSize[s];
            gd.StackContainerColor[idx] = layerColor[layer];
            gd.StackContainerCount[idx] = containerCounts[layer];
            gd.StackSize[s]++;
        }
    }

    /// <summary>
    /// Solvability check. Simulates parallel play with recycling.
    /// Plays matching containers first, then non-matching to unblock stacks.
    /// </summary>
    static bool isSolvable(GameData gd, Balance bal)
    {
        int numCols = bal.NumDotColumns;
        int numStacks = bal.NumContainerStacks;
        int trackCap = bal.TrackStartCapacity;

        int[] dotCount = new int[numCols];
        Array.Copy(gd.DotColumnCount, dotCount, numCols);
        int dotLen = numCols * bal.MaxDotsPerColumn;
        int[] dotColor = new int[dotLen];
        Array.Copy(gd.DotColor, dotColor, dotLen);

        int stackLen = numStacks * bal.MaxContainersPerStack;
        int[] stackSize = new int[numStacks];
        int[] stackColor = new int[stackLen];
        int[] stackCount = new int[stackLen];
        Array.Copy(gd.StackSize, stackSize, numStacks);
        Array.Copy(gd.StackContainerColor, stackColor, stackLen);
        Array.Copy(gd.StackContainerCount, stackCount, stackLen);

        int[] trackColor = new int[trackCap];
        int[] trackCount = new int[trackCap];
        int[] trackSource = new int[trackCap];
        bool[] trackActive = new bool[trackCap];
        int onTrack = 0;

        int maxSteps = dotLen * 4;
        int noProgressCount = 0;

        for (int step = 0; step < maxSteps; step++)
        {
            bool anyDots = false;
            for (int c = 0; c < numCols; c++)
                if (dotCount[c] > 0) { anyDots = true; break; }
            if (!anyDots) return true;

            // Each track container collects one matching bottom dot
            bool anyProgress = false;
            for (int t = 0; t < trackCap; t++)
            {
                if (!trackActive[t]) continue;
                for (int c = 0; c < numCols; c++)
                {
                    if (dotCount[c] <= 0) continue;
                    int bottomIdx = c * bal.MaxDotsPerColumn + dotCount[c] - 1;
                    if (dotColor[bottomIdx] == trackColor[t])
                    {
                        dotCount[c]--;
                        trackCount[t]--;
                        anyProgress = true;
                        break;
                    }
                }

                if (trackCount[t] <= 0)
                {
                    trackActive[t] = false;
                    onTrack--;
                    anyProgress = true;
                }
            }

            // Fill track: prefer matching, then non-matching to unblock
            while (onTrack < trackCap)
            {
                int bestStack = -1;
                int bestScore = -1;
                for (int s = 0; s < numStacks; s++)
                {
                    if (stackSize[s] <= 0) continue;
                    int topIdx = s * bal.MaxContainersPerStack + stackSize[s] - 1;
                    int color = stackColor[topIdx];

                    bool dup = false;
                    for (int t = 0; t < trackCap; t++)
                    {
                        if (trackActive[t] && trackColor[t] == color) { dup = true; break; }
                    }
                    if (dup) continue;

                    int matchCount = 0;
                    for (int c = 0; c < numCols; c++)
                    {
                        if (dotCount[c] <= 0) continue;
                        int bottomIdx = c * bal.MaxDotsPerColumn + dotCount[c] - 1;
                        if (dotColor[bottomIdx] == color) matchCount++;
                    }
                    // Score: matching > non-matching, more matches > fewer
                    int score = matchCount > 0 ? 1000 + matchCount : stackSize[s];
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestStack = s;
                    }
                }

                if (bestStack < 0) break; // no matching stack

                // Add to track
                int sIdx = bestStack * bal.MaxContainersPerStack + stackSize[bestStack] - 1;
                stackSize[bestStack]--;
                for (int t = 0; t < trackCap; t++)
                {
                    if (!trackActive[t])
                    {
                        trackColor[t] = stackColor[sIdx];
                        trackCount[t] = stackCount[sIdx];
                        trackSource[t] = bestStack;
                        trackActive[t] = true;
                        onTrack++;
                        anyProgress = true;
                        break;
                    }
                }
            }

            if (anyProgress)
                noProgressCount = 0;
            else
                noProgressCount++;

            // If no progress for a while, level is stuck
            if (noProgressCount > 100) return false;
        }

        for (int c = 0; c < numCols; c++)
            if (dotCount[c] > 0) return false;
        return true;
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

        // Find stack top colors (top = last pushed = StackSize-1)
        Span<int> stackTopIdx = stackalloc int[numStacks];
        for (int s = 0; s < numStacks; s++)
            stackTopIdx[s] = s * bal.MaxContainersPerStack + gd.StackSize[s] - 1;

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

            // Container completed (count reached 0) — remove from track
            if (gd.TrackContainerCount[i] <= 0)
            {
                gd.TrackContainerActive[i] = false;
                gd.TrackContainerCollecting[i] = false;
                gd.TrackContainerBlocked[i] = false;
                gd.OnTrackCount--;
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

        if (!deadlocked && anyDots && gd.OnTrackCount >= gd.TrackCapacity)
        {
            // Track is full — check if any track container matches a bottom dot
            // Stacks are irrelevant here: if no container can collect, nothing leaves the track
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
