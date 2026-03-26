#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

/// <summary>
/// Automated level tester. Uses Logic.IsSolvable to validate
/// that every level is solvable after generation.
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
                    bool solved = Logic.IsSolvable(gd, bal);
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
}
#endif
