#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

/// <summary>
/// Automated level tester. Initializes each level and runs Logic.Tick
/// for up to 1000 frames to check for errors. Does NOT enter Play mode.
/// </summary>
public static class LevelTester
{
    [MenuItem("DOD/Test/Run All Levels")]
    public static void RunAllLevels()
    {
        Balance bal = new Balance();
        Balance.Init(bal);

        GameData gd = new GameData();
        Logic.AllocateGameData(gd, bal);

        int totalLevels = bal.NumLevels;
        int passed = 0;
        int failed = 0;

        for (int level = 1; level <= totalLevels; level++)
        {
            try
            {
                Balance.InitLevel(bal, level);
                Logic.StartGame(gd, bal);

                // Simulate: tap stacks to fill track, then tick
                int maxFrames = 2000;
                for (int frame = 0; frame < maxFrames; frame++)
                {
                    // Auto-tap: if track has room and stacks have containers, tap
                    if (gd.OnTrackCount < gd.TrackCapacity)
                    {
                        for (int s = 0; s < bal.NumContainerStacks; s++)
                        {
                            if (gd.StackSize[s] > 0 && gd.OnTrackCount < gd.TrackCapacity)
                            {
                                gd.InputTapStackIndex = s;
                                break;
                            }
                        }
                    }

                    Logic.Tick(gd, bal, 0.016f); // ~60fps

                    if (gd.GameState == GAME_STATE.WON)
                    {
                        Debug.Log($"[LevelTester] Level {level}: WON at frame {frame}");
                        break;
                    }
                    if (gd.GameState == GAME_STATE.LOST)
                    {
                        Debug.Log($"[LevelTester] Level {level}: DEADLOCK at frame {frame} " +
                            $"(track={gd.OnTrackCount}/{gd.TrackCapacity}, " +
                            $"stacks={gd.StackSize[0]}+{gd.StackSize[1]}+{gd.StackSize[2]})");
                        break;
                    }

                    if (frame == maxFrames - 1)
                    {
                        Debug.LogWarning($"[LevelTester] Level {level}: TIMEOUT after {maxFrames} frames " +
                            $"(track={gd.OnTrackCount}/{gd.TrackCapacity}, " +
                            $"stacks={gd.StackSize[0]}+{gd.StackSize[1]}+{gd.StackSize[2]})");
                    }
                }
                passed++;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[LevelTester] Level {level}: EXCEPTION — {e.Message}\n{e.StackTrace}");
                failed++;
            }
        }

        Debug.Log($"[LevelTester] Done: {passed} passed, {failed} failed out of {totalLevels} levels");
    }
}
#endif
