using UnityEngine;
using Random = UnityEngine.Random;

public static class Logic
{
    public const int WILDCARD_COLOR = -1;

    // ── Powerups ────────────────────────────────────────────────────────────
    // Names kept as Bumper/Wildcard/Bomb for UI and IAP compatibility.
    // Actual behavior: Instant Collect / Track Expand / Shuffle Stacks.

    /// <summary>
    /// Bumper (Instant Collect): the first actively collecting container
    /// instantly finishes — all its remaining dots are consumed at once.
    /// If no container is currently collecting, the first active container
    /// on the track has all its matching bottom dots collected instantly.
    /// Returns true if any dots were collected.
    /// </summary>
    public static bool UseBumper(GameData gd, Balance bal)
    {
        // First: try to find a container that is currently collecting
        for (int i = 0; i < bal.MaxContainersTotal; i++)
        {
            if (!gd.TrackContainerActive[i]) continue;
            if (!gd.TrackContainerCollecting[i]) continue;
            instantCollect(gd, bal, i);
            return true;
        }

        // Fallback: find the first active container and collect what it can
        for (int i = 0; i < bal.MaxContainersTotal; i++)
        {
            if (!gd.TrackContainerActive[i]) continue;
            if (gd.TrackContainerCount[i] <= 0) continue;
            instantCollect(gd, bal, i);
            return true;
        }
        return false;
    }

    static void instantCollect(GameData gd, Balance bal, int trackIdx)
    {
        int color = gd.TrackContainerColor[trackIdx];
        // Collect all matching bottom dots until count runs out
        bool anyCollected = true;
        while (gd.TrackContainerCount[trackIdx] > 0 && anyCollected)
        {
            anyCollected = false;
            for (int c = 0; c < bal.NumDotColumns; c++)
            {
                if (gd.DotColumnCount[c] <= 0) continue;
                if (gd.TrackContainerCount[trackIdx] <= 0) break;
                int bottomIdx = c * bal.MaxDotsPerColumn + gd.DotColumnCount[c] - 1;
                bool match = color == WILDCARD_COLOR || gd.DotColor[bottomIdx] == color;
                if (match)
                {
                    gd.DotColumnCount[c]--;
                    gd.TrackContainerCount[trackIdx]--;
                    anyCollected = true;
                }
            }
        }
        gd.TrackContainerCollecting[trackIdx] = false;
    }

    /// <summary>
    /// Wildcard (Track Expand): temporarily adds +1 track capacity and
    /// auto-plays the best matching container from the stacks.
    /// After that container finishes, capacity returns to normal
    /// (handled in removeCompletedContainers via the BonusCapacity flag).
    /// Returns true if a container was placed.
    /// </summary>
    public static bool UseWildcard(GameData gd, Balance bal)
    {
        // Increase track capacity by 1
        gd.TrackCapacity++;
        gd.BonusTrackSlots++;

        // Find best matching stack to auto-play
        int bestStack = -1;
        int bestScore = -1;
        for (int s = 0; s < bal.NumContainerStacks; s++)
        {
            if (gd.StackSize[s] <= 0) continue;
            int topIdx = s * bal.MaxContainersPerStack + gd.StackSize[s] - 1;
            int color = gd.StackContainerColor[topIdx];

            int matchCount = 0;
            for (int c = 0; c < bal.NumDotColumns; c++)
            {
                if (gd.DotColumnCount[c] <= 0) continue;
                int bottomIdx = c * bal.MaxDotsPerColumn + gd.DotColumnCount[c] - 1;
                if (gd.DotColor[bottomIdx] == color) matchCount++;
            }

            int score = matchCount > 0 ? 1000 + matchCount : gd.StackSize[s];
            if (score > bestScore)
            {
                bestScore = score;
                bestStack = s;
            }
        }

        if (bestStack < 0) return true; // capacity still increased even if no stack to play

        // Pop from stack and place on track
        int sTopIdx = bestStack * bal.MaxContainersPerStack + gd.StackSize[bestStack] - 1;
        int sColor = gd.StackContainerColor[sTopIdx];
        int sCount = gd.StackContainerCount[sTopIdx];
        gd.StackSize[bestStack]--;

        for (int i = 0; i < bal.MaxContainersTotal; i++)
        {
            if (gd.TrackContainerActive[i]) continue;
            gd.TrackContainerColor[i] = sColor;
            gd.TrackContainerCount[i] = sCount;
            gd.TrackContainerOriginalCount[i] = sCount;
            gd.TrackContainerProgress[i] = bal.ContainerEntryProgress;
            gd.TrackContainerPrevProgress[i] = bal.ContainerEntryProgress;
            gd.TrackContainerActive[i] = true;
            gd.TrackContainerCollecting[i] = false;
            gd.TrackContainerBlocked[i] = false;
            gd.TrackContainerSourceStack[i] = bestStack;
            gd.OnTrackCount++;
            break;
        }
        return true;
    }

    /// <summary>
    /// Bomb (Shuffle Stacks): within each stack, reorders containers so
    /// the ones matching current bottom dots float to the top.
    /// Same containers, same stacks — just better ordering.
    /// Returns the number of containers that were moved up.
    /// </summary>
    public static int UseBomb(GameData gd, Balance bal)
    {
        int moved = 0;
        for (int s = 0; s < bal.NumContainerStacks; s++)
        {
            if (gd.StackSize[s] <= 1) continue;
            int baseIdx = s * bal.MaxContainersPerStack;
            int size = gd.StackSize[s];

            // Score each container: matching bottom dots = high priority
            // Stable sort: matching containers bubble to top, order preserved within groups
            for (int pass = 0; pass < size - 1; pass++)
            {
                for (int j = 0; j < size - 1 - pass; j++)
                {
                    int idxA = baseIdx + j;
                    int idxB = baseIdx + j + 1;
                    int scoreA = containerMatchScore(gd, bal, gd.StackContainerColor[idxA]);
                    int scoreB = containerMatchScore(gd, bal, gd.StackContainerColor[idxB]);

                    // Higher score should be on top (higher index)
                    if (scoreA > scoreB)
                    {
                        // Swap
                        int tmpColor = gd.StackContainerColor[idxA];
                        int tmpCount = gd.StackContainerCount[idxA];
                        gd.StackContainerColor[idxA] = gd.StackContainerColor[idxB];
                        gd.StackContainerCount[idxA] = gd.StackContainerCount[idxB];
                        gd.StackContainerColor[idxB] = tmpColor;
                        gd.StackContainerCount[idxB] = tmpCount;
                        moved++;
                    }
                }
            }
        }
        return moved;
    }

    static int containerMatchScore(GameData gd, Balance bal, int color)
    {
        int score = 0;
        for (int c = 0; c < bal.NumDotColumns; c++)
        {
            if (gd.DotColumnCount[c] <= 0) continue;
            int bottomIdx = c * bal.MaxDotsPerColumn + gd.DotColumnCount[c] - 1;
            if (gd.DotColor[bottomIdx] == color) score++;
        }
        return score;
    }

    // ── Core ────────────────────────────────────────────────────────────────

    public static void AllocateGameData(GameData gd, Balance bal)
    {
        gd.DotColumnColor = new int[Balance.MaxDotColumns];
        gd.DotColumnCount = new int[Balance.MaxDotColumns];
        gd.DotColor = new int[Balance.MaxDotColumns * bal.MaxDotsPerColumn];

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
        gd.TrackContainerOriginalCount = new int[max];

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
        gd.BonusTrackSlots = 0;
        gd.InputTapStackIndex = -1;
        gd.InputRestart = false;
        gd.WinTimer = 0f;
        gd.LoseTimer = 0f;
        gd.ContinuesUsedThisLevel = 0;

        // Generate and validate solvability — retry with seed offset if needed
        generateLevel(gd, bal);
        int attempts = 0;
        while (!IsSolvable(gd, bal) && attempts < 500)
        {
            attempts++;
            Random.InitState((int)((uint)(gd.CurrentLevel * 50 + attempts) * 2654435761u));
            generateLevel(gd, bal);
        }
    }

    static void generateLevel(GameData gd, Balance bal)
    {
        int numColors = bal.NumActiveColors;
        int numCols = bal.NumDotColumns;
        int numStacks = bal.NumContainerStacks;
        int totalContainers = numStacks * numColors;

        // 1. Layer colors — shuffle within each round of numColors
        int[] layerColor = new int[totalContainers];
        int[] roundColors = new int[numColors];
        // Shuffle colors once, reuse for all rounds.
        // Same permutation per round ensures same-color containers stay
        // on the same stack, preventing dup-color conflicts on the track.
        for (int c = 0; c < numColors; c++)
            roundColors[c] = bal.ActiveColorMap[c];
        for (int i = numColors - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            int tmp = roundColors[i];
            roundColors[i] = roundColors[j];
            roundColors[j] = tmp;
        }
        for (int round = 0; round < numStacks; round++)
        {
            for (int c = 0; c < numColors; c++)
                layerColor[round * numColors + c] = roundColors[c];
        }

        // 2. Randomized dot count per layer (using per-level min/max range)
        int maxTotalDots = bal.MaxDotsPerColumn * numCols;
        int[] containerCounts = new int[totalContainers];
        int totalDots = 0;
        for (int layer = 0; layer < totalContainers; layer++)
        {
            int cc = Random.Range(bal.ContainerCountMin, bal.ContainerCountMax + 1);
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
            // Reconcile container count with actual dots placed
            int actualPlaced = 0;
            for (int c = 0; c < numCols; c++)
            {
                actualPlaced += layerSplit[layer * numCols + c];
                colTotal[c] += layerSplit[layer * numCols + c];
            }
            containerCounts[layer] = actualPlaced;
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

        // 5. Assign containers to stacks with optional splitting.
        //    Same color always goes to the same stack (prevents dup-color on track),
        //    but which stack each color gets is randomized per level.
        //    Containers may split into 2 smaller ones on the same stack.
        // Build color-to-stack mapping. When numColors >= numStacks, each stack
        // gets a unique set of colors. When numColors < numStacks (e.g., 2 colors,
        // 3 stacks), distribute layers round-robin across all stacks.
        int[] colorStack = new int[numColors];
        if (numColors >= numStacks)
        {
            for (int i = 0; i < numColors; i++)
                colorStack[i] = i % numStacks;
            for (int i = numColors - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                int tmp = colorStack[i];
                colorStack[i] = colorStack[j];
                colorStack[j] = tmp;
            }
        }

        for (int s = 0; s < numStacks; s++)
            gd.StackSize[s] = 0;

        for (int layer = 0; layer < totalContainers; layer++)
        {
            // When colors < stacks, use layer-based round-robin to fill all stacks
            int s = numColors >= numStacks
                ? colorStack[layer % numColors]
                : layer % numStacks;
            int layerCount = containerCounts[layer];
            if (layerCount <= 0) continue;

            // Maybe split into 2 containers
            bool split = layerCount >= 8 && Random.value < bal.ContainerSplitChance;
            if (split)
            {
                // Split into two random-sized pieces (each at least 3)
                int a = Random.Range(3, layerCount - 2);
                int b = layerCount - a;
                // Push smaller first (bottom), larger on top — or random order
                if (Random.value < 0.5f) { int t = a; a = b; b = t; }

                if (gd.StackSize[s] + 1 < bal.MaxContainersPerStack)
                {
                    int idx1 = s * bal.MaxContainersPerStack + gd.StackSize[s];
                    gd.StackContainerColor[idx1] = layerColor[layer];
                    gd.StackContainerCount[idx1] = a;
                    gd.StackSize[s]++;

                    int idx2 = s * bal.MaxContainersPerStack + gd.StackSize[s];
                    gd.StackContainerColor[idx2] = layerColor[layer];
                    gd.StackContainerCount[idx2] = b;
                    gd.StackSize[s]++;
                }
                else
                {
                    // Not enough room to split — push as one
                    int idx = s * bal.MaxContainersPerStack + gd.StackSize[s];
                    gd.StackContainerColor[idx] = layerColor[layer];
                    gd.StackContainerCount[idx] = layerCount;
                    gd.StackSize[s]++;
                }
            }
            else
            {
                int idx = s * bal.MaxContainersPerStack + gd.StackSize[s];
                gd.StackContainerColor[idx] = layerColor[layer];
                gd.StackContainerCount[idx] = layerCount;
                gd.StackSize[s]++;
            }
        }
    }

    public static void Tick(GameData gd, Balance bal, MetaData meta, float dt)
    {
        gd.GameTime += dt;
        handleInputTap(gd, bal);
        moveTrackContainers(gd, bal, dt);
        checkCollection(gd, bal);
        processCollecting(gd, bal, dt);
        removeCompletedContainers(gd, bal);
        gd.GameState = checkGameState(gd, bal, meta, dt);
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
            gd.TrackContainerOriginalCount[i] = count;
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
            if (gd.TrackContainerCount[i] > 0) continue;

            // Recycle: insert at bottom of source stack (skip wildcards/powerups)
            int s = gd.TrackContainerSourceStack[i];
            if (s >= 0 && gd.StackSize[s] < bal.MaxContainersPerStack)
            {
                int baseIdx = s * bal.MaxContainersPerStack;
                // Shift existing containers up by one to make room at bottom
                for (int k = gd.StackSize[s]; k > 0; k--)
                {
                    gd.StackContainerColor[baseIdx + k] = gd.StackContainerColor[baseIdx + k - 1];
                    gd.StackContainerCount[baseIdx + k] = gd.StackContainerCount[baseIdx + k - 1];
                }
                gd.StackContainerColor[baseIdx] = gd.TrackContainerColor[i];
                gd.StackContainerCount[baseIdx] = gd.TrackContainerOriginalCount[i];
                gd.StackSize[s]++;
            }

            // Remove from track
            gd.TrackContainerActive[i] = false;
            gd.TrackContainerCollecting[i] = false;
            gd.TrackContainerBlocked[i] = false;
            gd.OnTrackCount--;

            // If bonus track slots are active, shrink capacity back as containers finish
            if (gd.BonusTrackSlots > 0)
            {
                gd.TrackCapacity--;
                gd.BonusTrackSlots--;
            }
        }
    }

    static GAME_STATE checkGameState(GameData gd, Balance bal, MetaData meta, float dt)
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
            // Don't lose if the player has powerups to break the deadlock
            bool hasPowerups = meta != null &&
                (meta.BumperCount + meta.WildcardCount + meta.BombCount) > 0;
            if (hasPowerups)
                return GAME_STATE.PLAYING;

            gd.LoseTimer += dt;
            if (gd.LoseTimer >= bal.WinDelay)
                return GAME_STATE.LOST;
            return GAME_STATE.PLAYING;
        }
        gd.LoseTimer = 0f;

        return GAME_STATE.PLAYING;
    }

    /// <summary>
    /// Abstract solvability check. No physics — each step all track containers
    /// collect one matching bottom dot. Matching-only, dup-color aware.
    /// </summary>
    public static bool IsSolvable(GameData gd, Balance bal)
    {
        int numCols = bal.NumDotColumns;
        int numStacks = bal.NumContainerStacks;
        int trackCap = bal.TrackStartCapacity;

        int[] dotCount = new int[numCols];
        System.Array.Copy(gd.DotColumnCount, dotCount, numCols);
        int dotLen = Balance.MaxDotColumns * bal.MaxDotsPerColumn;
        int[] dotColor = new int[dotLen];
        System.Array.Copy(gd.DotColor, dotColor, dotLen);

        int stackLen = numStacks * bal.MaxContainersPerStack;
        int[] stackSize = new int[numStacks];
        int[] stackColor = new int[stackLen];
        int[] stackCount = new int[stackLen];
        System.Array.Copy(gd.StackSize, stackSize, numStacks);
        System.Array.Copy(gd.StackContainerColor, stackColor, stackLen);
        System.Array.Copy(gd.StackContainerCount, stackCount, stackLen);

        int[] trackColor = new int[trackCap];
        int[] trackCount = new int[trackCap];
        int[] trackSource = new int[trackCap];
        bool[] trackActive = new bool[trackCap];
        int onTrack = 0;

        int totalDots = 0;
        for (int c = 0; c < numCols; c++) totalDots += dotCount[c];

        int maxSteps = totalDots * 4 + 100;
        int noProgressCount = 0;

        for (int step = 0; step < maxSteps; step++)
        {
            bool anyDots = false;
            for (int c = 0; c < numCols; c++)
                if (dotCount[c] > 0) { anyDots = true; break; }
            if (!anyDots) return true;

            bool anyProgress = false;
            for (int t = 0; t < trackCap; t++)
            {
                if (!trackActive[t] || trackCount[t] <= 0) continue;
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
            }

            for (int t = 0; t < trackCap; t++)
            {
                if (trackActive[t] && trackCount[t] <= 0)
                {
                    trackActive[t] = false;
                    onTrack--;
                    anyProgress = true;
                }
            }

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
                        if (trackActive[t] && trackColor[t] == color)
                        { dup = true; break; }
                    }
                    if (dup) continue;

                    int matchCount = 0;
                    for (int c = 0; c < numCols; c++)
                    {
                        if (dotCount[c] <= 0) continue;
                        int bottomIdx = c * bal.MaxDotsPerColumn + dotCount[c] - 1;
                        if (dotColor[bottomIdx] == color) matchCount++;
                    }

                    // Prefer matching (1000+), fallback to non-matching (stackSize)
                    int score = matchCount > 0 ? 1000 + matchCount : stackSize[s];
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestStack = s;
                    }
                }

                if (bestStack < 0) break;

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

            if (anyProgress) noProgressCount = 0;
            else noProgressCount++;
            if (noProgressCount > 200) return false;
        }

        for (int c = 0; c < numCols; c++)
            if (dotCount[c] > 0) return false;
        return true;
    }
}
