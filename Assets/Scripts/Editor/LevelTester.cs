#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

/// <summary>
/// Automated level tester. Uses an abstract solver (no physics) to validate
/// that every level is solvable by construction.
/// </summary>
public static class LevelTester
{
    const int TRIALS_PER_LEVEL = 20;

    [MenuItem("DOD/Test/Run All Levels")]
    public static void RunAllLevels()
    {
        Balance bal = new Balance();
        Balance.Init(bal);

        GameData gd = new GameData();
        Logic.AllocateGameData(gd, bal);

        int totalLevels = bal.NumLevels;
        int levelsPassed = 0;
        int levelsFailed = 0;

        for (int level = 1; level <= totalLevels; level++)
        {
            int wins = 0;
            int fails = 0;

            for (int trial = 0; trial < TRIALS_PER_LEVEL; trial++)
            {
                try
                {
                    Balance.InitLevel(bal, level);
                    Logic.StartGame(gd, bal);
                    bool solved = abstractSolve(gd, bal);
                    if (solved) wins++;
                    else fails++;
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[LevelTester] Level {level} trial {trial}: EXCEPTION — {e.Message}\n{e.StackTrace}");
                    fails++;
                }
            }

            if (wins == 0)
            {
                Debug.LogError($"[LevelTester] Level {level}: NEVER SOLVED over {TRIALS_PER_LEVEL} trials");
                levelsFailed++;
            }
            else if (wins < TRIALS_PER_LEVEL)
            {
                Debug.LogWarning($"[LevelTester] Level {level}: {wins}W/{fails}F over {TRIALS_PER_LEVEL} trials");
                levelsPassed++;
            }
            else
            {
                Debug.Log($"[LevelTester] Level {level}: ALL SOLVED over {TRIALS_PER_LEVEL} trials");
                levelsPassed++;
            }
        }

        Debug.Log($"[LevelTester] === SUMMARY: {levelsPassed} passed, {levelsFailed} failed out of {totalLevels} levels ===");
    }

    /// <summary>
    /// Abstract solver: no physics, no timing. Each step:
    /// 1. All track containers collect one matching bottom dot
    /// 2. Remove finished containers
    /// 3. Fill track: prefer matching (no dup colors), fallback to any non-dup
    /// Returns true if all dots collected.
    /// </summary>
    static bool abstractSolve(GameData gd, Balance bal)
    {
        int numCols = bal.NumDotColumns;
        int numStacks = bal.NumContainerStacks;
        int trackCap = bal.TrackStartCapacity;

        // Copy state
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
        bool[] trackActive = new bool[trackCap];
        int onTrack = 0;

        int totalDots = 0;
        for (int c = 0; c < numCols; c++) totalDots += dotCount[c];

        int maxSteps = totalDots * 4 + 100;
        int noProgressCount = 0;

        for (int step = 0; step < maxSteps; step++)
        {
            // Check win
            bool anyDots = false;
            for (int c = 0; c < numCols; c++)
                if (dotCount[c] > 0) { anyDots = true; break; }
            if (!anyDots) return true;

            // Each track container collects one matching bottom dot
            bool anyProgress = false;
            for (int t = 0; t < trackCap; t++)
            {
                if (!trackActive[t]) continue;
                if (trackCount[t] <= 0) continue;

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

            // Remove finished containers
            for (int t = 0; t < trackCap; t++)
            {
                if (trackActive[t] && trackCount[t] <= 0)
                {
                    trackActive[t] = false;
                    onTrack--;
                    anyProgress = true;
                }
            }

            // Fill track: prefer matching (no dup color on track), fallback to non-matching
            while (onTrack < trackCap)
            {
                int bestStack = -1;
                int bestScore = -1;

                for (int s = 0; s < numStacks; s++)
                {
                    if (stackSize[s] <= 0) continue;
                    int topIdx = s * bal.MaxContainersPerStack + stackSize[s] - 1;
                    int color = stackColor[topIdx];

                    // Skip if color already on track (prevents dot-stealing)
                    bool dup = false;
                    for (int t = 0; t < trackCap; t++)
                    {
                        if (trackActive[t] && trackColor[t] == color)
                        { dup = true; break; }
                    }
                    if (dup) continue;

                    // Only play matching containers (no non-matching fallbacks)
                    int matchCount = 0;
                    for (int c = 0; c < numCols; c++)
                    {
                        if (dotCount[c] <= 0) continue;
                        int bottomIdx = c * bal.MaxDotsPerColumn + dotCount[c] - 1;
                        if (dotColor[bottomIdx] == color) matchCount++;
                    }
                    if (matchCount == 0) continue;

                    int score = 1000 + matchCount;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestStack = s;
                    }
                }

                if (bestStack < 0) break;

                // Pop from stack, add to track
                int sIdx = bestStack * bal.MaxContainersPerStack + stackSize[bestStack] - 1;
                stackSize[bestStack]--;
                for (int t = 0; t < trackCap; t++)
                {
                    if (!trackActive[t])
                    {
                        trackColor[t] = stackColor[sIdx];
                        trackCount[t] = stackCount[sIdx];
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

            if (noProgressCount > 200) return false;
        }

        for (int c = 0; c < numCols; c++)
            if (dotCount[c] > 0) return false;
        return true;
    }
}
#endif
