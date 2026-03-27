using UnityEngine;
using System.IO;
using System.Collections;

/// <summary>
/// Runtime screenshot helper. Auto-starts via RuntimeInitializeOnLoadMethod
/// when a screenshot flag exists. Captures after game initializes.
/// </summary>
public class ScreenshotHelper : MonoBehaviour
{
    static string s_saveDir;
    static string s_doneFile;
    static string s_captureMode;
    static string[] s_extraLines; // resolution specs for multi-rez mode

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoStart()
    {
        // Check for screenshot flag file
        string flagPath = Path.Combine(Application.dataPath, "..", "Screenshots", "capture.flag");
        if (!File.Exists(flagPath)) return;

        string[] lines = File.ReadAllLines(flagPath);
        File.Delete(flagPath);

        if (lines.Length < 3) return;

        s_saveDir = lines[0];
        s_doneFile = lines[1];
        s_captureMode = lines[2];

        // Extra lines (e.g. resolution specs)
        if (lines.Length > 3)
        {
            s_extraLines = new string[lines.Length - 3];
            System.Array.Copy(lines, 3, s_extraLines, 0, s_extraLines.Length);
        }

        Debug.Log($"[ScreenshotHelper] AutoStart: dir={s_saveDir} mode={s_captureMode}");

        var go = new GameObject("ScreenshotHelper");
        DontDestroyOnLoad(go);
        go.AddComponent<ScreenshotHelper>();
    }

    void Start()
    {
        Debug.Log("[ScreenshotHelper] Start — beginning capture coroutine");
        if (s_captureMode == "appstore_multirez")
            StartCoroutine(CaptureAppStoreMultiRez());
        else if (s_captureMode == "gameplay")
            StartCoroutine(CaptureGameplayScreenshots());
        else if (s_captureMode == "all")
            StartCoroutine(CaptureAllScreens());
        else
            StartCoroutine(CaptureSingle());
    }

    IEnumerator CaptureSingle()
    {
        // Wait for game to fully initialize
        yield return new WaitForSeconds(2f);
        yield return new WaitForEndOfFrame();

        SaveScreenshot(Path.Combine(s_saveDir, "screenshot.png"));
        WriteDone();
        Destroy(gameObject);
    }

    IEnumerator CaptureAllScreens()
    {
        // Wait for game to fully initialize
        yield return new WaitForSeconds(2f);

        // 1. Main Menu
        yield return new WaitForEndOfFrame();
        SaveScreenshot(Path.Combine(s_saveDir, "01_main_menu.png"));
        Debug.Log("[ScreenshotHelper] Captured 01_main_menu");

        // 2. Level Select
        var allMMS = FindObjectsByType<MainMenuScreen>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (allMMS.Length > 0 && allMMS[0].OnContinue != null)
            allMMS[0].OnContinue.Invoke();
        yield return new WaitForSeconds(1f);
        yield return new WaitForEndOfFrame();
        SaveScreenshot(Path.Combine(s_saveDir, "02_level_select.png"));
        Debug.Log("[ScreenshotHelper] Captured 02_level_select");

        // 3. Gameplay — start level and tap stacks to get containers on track
        var allLSS = FindObjectsByType<LevelSelectScreen>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (allLSS.Length > 0 && allLSS[0].OnLevelSelected != null)
            allLSS[0].OnLevelSelected.Invoke(1);
        yield return new WaitForSeconds(1f);

        // Deploy containers onto the track by directly manipulating GameData
        var allGames = FindObjectsByType<Game>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (allGames.Length > 0)
        {
            var gd = getGameData(allGames[0]);
            var bal = getBalance(allGames[0]);
            if (gd != null && bal != null)
            {
                // Tap each stack with a frame gap between each
                for (int s = 0; s < 3; s++)
                {
                    if (gd.StackSize[s] <= 0) continue;
                    if (gd.OnTrackCount >= gd.TrackCapacity) break;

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
                    yield return new WaitForSeconds(0.3f);
                }
            }
        }

        yield return new WaitForSeconds(2f);
        yield return new WaitForEndOfFrame();
        SaveScreenshot(Path.Combine(s_saveDir, "03_gameplay.png"));
        Debug.Log("[ScreenshotHelper] Captured 03_gameplay");

        // 4. Level Complete — force win state
        if (allGames.Length > 0)
        {
            var gd = getGameData(allGames[0]);
            if (gd != null)
                gd.GameState = GAME_STATE.WON;
        }
        yield return new WaitForSeconds(2f);
        yield return new WaitForEndOfFrame();
        SaveScreenshot(Path.Combine(s_saveDir, "04_level_complete.png"));
        Debug.Log("[ScreenshotHelper] Captured 04_level_complete");

        // 5. Shop
        if (allGames.Length > 0)
        {
            invokeSetMenuState(allGames[0], MENU_STATE.SHOP);
        }
        yield return new WaitForSeconds(1f);
        yield return new WaitForEndOfFrame();
        SaveScreenshot(Path.Combine(s_saveDir, "05_shop.png"));
        Debug.Log("[ScreenshotHelper] Captured 05_shop");

        // 6. Purchase success popup (powerup)
        var allPopups = FindObjectsByType<PurchaseSuccessPopup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (allPopups.Length > 0)
        {
            var rewards = new System.Collections.Generic.List<PurchaseSuccessPopup.RewardItem>
            {
                new PurchaseSuccessPopup.RewardItem(PurchaseSuccessPopup.RewardItem.RewardType.Bumper, 5),
                new PurchaseSuccessPopup.RewardItem(PurchaseSuccessPopup.RewardItem.RewardType.Wildcard, 3),
                new PurchaseSuccessPopup.RewardItem(PurchaseSuccessPopup.RewardItem.RewardType.Bomb, 3),
            };
            allPopups[0].ShowPowerupPurchase("Powerup Bundle", rewards);
        }
        yield return new WaitForSeconds(1f);
        yield return new WaitForEndOfFrame();
        SaveScreenshot(Path.Combine(s_saveDir, "06_purchase_popup.png"));
        Debug.Log("[ScreenshotHelper] Captured 06_purchase_popup");

        // Hide popup, then show gold variant
        if (allPopups.Length > 0)
        {
            allPopups[0].Hide();
            yield return null; // let layout clear
            allPopups[0].ShowGoldPurchase(600, 940);
        }
        yield return new WaitForSeconds(1f);
        yield return new WaitForEndOfFrame();
        SaveScreenshot(Path.Combine(s_saveDir, "06b_purchase_gold.png"));
        Debug.Log("[ScreenshotHelper] Captured 06b_purchase_gold");

        if (allPopups.Length > 0)
            allPopups[0].Hide();

        // 7. Settings
        if (allGames.Length > 0)
        {
            invokeSetMenuState(allGames[0], MENU_STATE.SETTINGS);
        }
        yield return new WaitForSeconds(1f);
        yield return new WaitForEndOfFrame();
        SaveScreenshot(Path.Combine(s_saveDir, "07_settings.png"));
        Debug.Log("[ScreenshotHelper] Captured 07_settings");

        WriteDone();
        Destroy(gameObject);
    }

    void SaveScreenshot(string path)
    {
        try
        {
            int w = Screen.width;
            int h = Screen.height;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Debug.Log($"[ScreenshotHelper] Saved {w}x{h} to {path}");
            Destroy(tex);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[ScreenshotHelper] SaveScreenshot failed: {e}");
        }
    }

    IEnumerator CaptureGameplayScreenshots()
    {
        yield return new WaitForSeconds(2f);

        var allGames = FindObjectsByType<Game>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (allGames.Length == 0) { WriteDone(); yield break; }

        Game game = allGames[0];
        int[] levels = { 1, 5, 10, 15, 20 };

        for (int i = 0; i < levels.Length; i++)
        {
            int level = levels[i];

            // Start the level via reflection
            var startLevel = typeof(Game).GetMethod("startLevel",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            startLevel?.Invoke(game, new object[] { level });
            invokeSetMenuState(game, MENU_STATE.IN_GAME);

            yield return new WaitForSeconds(0.5f);

            // Deploy containers onto the track
            var gd = getGameData(game);
            var bal = getBalance(game);
            if (gd != null && bal != null)
            {
                int toPlace = Mathf.Min(bal.NumContainerStacks, gd.TrackCapacity);
                for (int s = 0; s < toPlace; s++)
                {
                    if (gd.StackSize[s] <= 0) continue;
                    if (gd.OnTrackCount >= gd.TrackCapacity) break;

                    int topIdx = s * bal.MaxContainersPerStack + gd.StackSize[s] - 1;
                    int color = gd.StackContainerColor[topIdx];
                    int count = gd.StackContainerCount[topIdx];
                    gd.StackSize[s]--;

                    for (int ci = 0; ci < bal.MaxContainersTotal; ci++)
                    {
                        if (gd.TrackContainerActive[ci]) continue;
                        gd.TrackContainerColor[ci] = color;
                        gd.TrackContainerCount[ci] = count;
                        gd.TrackContainerProgress[ci] = bal.ContainerEntryProgress;
                        gd.TrackContainerPrevProgress[ci] = bal.ContainerEntryProgress;
                        gd.TrackContainerActive[ci] = true;
                        gd.TrackContainerCollecting[ci] = false;
                        gd.TrackContainerBlocked[ci] = false;
                        gd.TrackContainerSourceStack[ci] = s;
                        gd.TrackContainerOriginalCount[ci] = count;
                        gd.OnTrackCount++;
                        break;
                    }
                    yield return new WaitForSeconds(0.3f);
                }
            }

            // Let the game run for a bit so containers spread out on the track
            yield return new WaitForSeconds(2f);

            yield return new WaitForEndOfFrame();
            string filename = $"appstore_gameplay_{i + 1}_level{level}.png";
            SaveScreenshot(Path.Combine(s_saveDir, filename));
            Debug.Log($"[ScreenshotHelper] Captured {filename}");
        }

        WriteDone();
        Destroy(gameObject);
    }

    IEnumerator CaptureAppStoreMultiRez()
    {
        yield return new WaitForSeconds(2f);

        var allGames = FindObjectsByType<Game>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (allGames.Length == 0 || s_extraLines == null) { WriteDone(); yield break; }

        Game game = allGames[0];
        int[] levels = { 1, 5, 10, 15, 20 };

        foreach (string rezLine in s_extraLines)
        {
            string[] parts = rezLine.Split(',');
            if (parts.Length < 3) continue;
            string rezName = parts[0].Trim();
            int width = int.Parse(parts[1].Trim());
            int height = int.Parse(parts[2].Trim());

            // Create output subfolder per resolution
            string rezDir = Path.Combine(s_saveDir, rezName);
            Directory.CreateDirectory(rezDir);

            Debug.Log($"[ScreenshotHelper] Capturing {rezName} ({width}x{height})");

            for (int i = 0; i < levels.Length; i++)
            {
                int level = levels[i];

                var startLevel = typeof(Game).GetMethod("startLevel",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                startLevel?.Invoke(game, new object[] { level });
                invokeSetMenuState(game, MENU_STATE.IN_GAME);

                yield return new WaitForSeconds(0.5f);

                // Deploy containers
                var gd = getGameData(game);
                var bal = getBalance(game);
                if (gd != null && bal != null)
                {
                    for (int s = 0; s < bal.NumContainerStacks; s++)
                    {
                        if (gd.StackSize[s] <= 0) continue;
                        if (gd.OnTrackCount >= gd.TrackCapacity) break;

                        int topIdx = s * bal.MaxContainersPerStack + gd.StackSize[s] - 1;
                        gd.StackSize[s]--;

                        for (int ci = 0; ci < bal.MaxContainersTotal; ci++)
                        {
                            if (gd.TrackContainerActive[ci]) continue;
                            gd.TrackContainerColor[ci] = gd.StackContainerColor[topIdx + 1]; // color of popped container
                            gd.TrackContainerCount[ci] = gd.StackContainerCount[topIdx + 1];
                            gd.TrackContainerProgress[ci] = bal.ContainerEntryProgress;
                            gd.TrackContainerPrevProgress[ci] = bal.ContainerEntryProgress;
                            gd.TrackContainerActive[ci] = true;
                            gd.TrackContainerCollecting[ci] = false;
                            gd.TrackContainerBlocked[ci] = false;
                            gd.TrackContainerSourceStack[ci] = s;
                            gd.TrackContainerOriginalCount[ci] = gd.StackContainerCount[topIdx + 1];
                            gd.OnTrackCount++;
                            break;
                        }
                        yield return new WaitForSeconds(0.3f);
                    }
                }

                yield return new WaitForSeconds(2f);
                yield return new WaitForEndOfFrame();

                // Capture at the target resolution using RenderTexture
                SaveScreenshotAtResolution(
                    Path.Combine(rezDir, $"gameplay_{i + 1}_level{level}.png"),
                    width, height);
                Debug.Log($"[ScreenshotHelper] Captured {rezName}/gameplay_{i + 1}_level{level}");
            }
        }

        WriteDone();
        Destroy(gameObject);
    }

    void SaveScreenshotAtResolution(string path, int width, int height)
    {
        // ScreenCapture.CaptureScreenshot captures everything including Canvas UI
        // at the current screen resolution. We use Screen.SetResolution before
        // capturing and the Game view adapts.
        try
        {
            int w = Screen.width;
            int h = Screen.height;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();

            // Scale to target resolution
            if (w != width || h != height)
            {
                RenderTexture rt = RenderTexture.GetTemporary(width, height);
                Graphics.Blit(tex, rt);
                RenderTexture.active = rt;
                Texture2D scaled = new Texture2D(width, height, TextureFormat.RGB24, false);
                scaled.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                scaled.Apply();
                RenderTexture.active = null;
                RenderTexture.ReleaseTemporary(rt);
                Destroy(tex);
                tex = scaled;
            }

            File.WriteAllBytes(path, tex.EncodeToPNG());
            Debug.Log($"[ScreenshotHelper] Saved {width}x{height} to {path}");
            Destroy(tex);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[ScreenshotHelper] SaveScreenshotAtResolution failed: {e}");
        }
    }

    GameData getGameData(Game game)
    {
        var field = typeof(Game).GetField("m_gameData",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        return field?.GetValue(game) as GameData;
    }

    void invokeSetMenuState(Game game, MENU_STATE state)
    {
        var method = typeof(Game).GetMethod("setMenuState",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        method?.Invoke(game, new object[] { state });
    }

    Balance getBalance(Game game)
    {
        var field = typeof(Game).GetField("m_balance",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        return field?.GetValue(game) as Balance;
    }

    void WriteDone()
    {
        if (!string.IsNullOrEmpty(s_doneFile))
            File.WriteAllText(s_doneFile, "done");
    }
}
