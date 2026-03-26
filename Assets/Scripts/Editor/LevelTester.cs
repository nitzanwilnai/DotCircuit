#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

/// <summary>
/// Automated level tester v6. Plays matching containers only.
/// Without recycling, levels should be solvable with this simple strategy.
/// </summary>
public static class LevelTester
{
    const int TRIALS_PER_LEVEL = 20;
    const int MAX_FRAMES = 15000;
    const float DT = 0.016f;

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
            int deadlocks = 0;
            int timeouts = 0;

            for (int trial = 0; trial < TRIALS_PER_LEVEL; trial++)
            {
                try
                {
                    Balance.InitLevel(bal, level);
                    Logic.StartGame(gd, bal);
                    var result = simulate(gd, bal);
                    switch (result)
                    {
                        case SimResult.Won: wins++; break;
                        case SimResult.Deadlock: deadlocks++; break;
                        case SimResult.Timeout: timeouts++; break;
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[LevelTester] Level {level} trial {trial}: EXCEPTION — {e.Message}\n{e.StackTrace}");
                }
            }

            string status = wins == TRIALS_PER_LEVEL ? "ALL WON" :
                            wins == 0 ? "ALL FAILED" :
                            $"{wins}W/{deadlocks}D/{timeouts}T";

            if (wins == 0)
            {
                Debug.LogError($"[LevelTester] Level {level}: NEVER WON ({deadlocks}D/{timeouts}T) over {TRIALS_PER_LEVEL} trials");
                levelsFailed++;
            }
            else if (wins < TRIALS_PER_LEVEL)
            {
                Debug.LogWarning($"[LevelTester] Level {level}: {status} over {TRIALS_PER_LEVEL} trials");
                levelsPassed++;
            }
            else
            {
                Debug.Log($"[LevelTester] Level {level}: ALL WON over {TRIALS_PER_LEVEL} trials");
                levelsPassed++;
            }
        }

        Debug.Log($"[LevelTester] === SUMMARY: {levelsPassed} passed, {levelsFailed} failed out of {totalLevels} levels ===");
    }

    enum SimResult { Won, Deadlock, Timeout }

    static SimResult simulate(GameData gd, Balance bal)
    {
        for (int frame = 0; frame < MAX_FRAMES; frame++)
        {
            // Fill track with matching containers
            if (gd.OnTrackCount < gd.TrackCapacity)
            {
                int bestStack = -1;
                int bestScore = 0;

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

                    if (matchCount > bestScore)
                    {
                        bestScore = matchCount;
                        bestStack = s;
                    }
                }

                if (bestStack >= 0)
                    gd.InputTapStackIndex = bestStack;
            }

            Logic.Tick(gd, bal, DT);

            if (gd.GameState == GAME_STATE.WON) return SimResult.Won;
            if (gd.GameState == GAME_STATE.LOST) return SimResult.Deadlock;
        }
        return SimResult.Timeout;
    }
}
#endif
 
