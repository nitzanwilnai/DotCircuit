using UnityEngine;
using System.IO;
using System.Collections;

/// <summary>
/// Runtime screenshot helper. Auto-starts via RuntimeInitializeOnLoadMethod
/// when a screenshot flag exists. Captures after game initializes.
///
/// Reusable static utilities:
///   ScreenshotHelper.CaptureScreen(path)  — saves current frame to PNG
///   ScreenshotHelper.CaptureScreenAtResolution(path, w, h) — saves scaled to target resolution
///   ScreenshotHelper.GetGame() — finds the Game singleton
///   ScreenshotHelper.GetGameData(game) — reflection accessor
///   ScreenshotHelper.GetBalance(game) — reflection accessor
///   ScreenshotHelper.SetMenuState(game, state) — reflection accessor
///   ScreenshotHelper.StartLevel(game, level) — reflection accessor
///   ScreenshotHelper.DeployContainers(gd, bal, count) — pops from stacks onto track
///   ScreenshotHelper.ForceWin(game) — sets GameState to WON
///   ScreenshotHelper.WriteDoneFile(path) — signals editor to exit Play mode
/// </summary>
public class ScreenshotHelper : MonoBehaviour
{
    static string s_saveDir;
    static string s_doneFile;
    static string s_captureMode;
    static string[] s_extraLines;

    // ── Auto-start from flag file ────────────────────────────────────────

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoStart()
    {
        string flagPath = Path.Combine(Application.dataPath, "..", "Screenshots", "capture.flag");
        if (!File.Exists(flagPath)) return;

        string[] lines = File.ReadAllLines(flagPath);
        File.Delete(flagPath);
        if (lines.Length < 3) return;

        s_saveDir = lines[0];
        s_doneFile = lines[1];
        s_captureMode = lines[2];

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

    // ── Reusable: Screenshot Capture ─────────────────────────────────────

    /// <summary>
    /// Captures the current screen buffer and saves as PNG.
    /// Must be called after WaitForEndOfFrame in a coroutine.
    /// </summary>
    public static void CaptureScreen(string path)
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
            Debug.LogError($"[ScreenshotHelper] CaptureScreen failed: {e}");
        }
    }

    /// <summary>
    /// Captures the current screen and scales to a target resolution.
    /// Must be called after WaitForEndOfFrame in a coroutine.
    /// </summary>
    public static void CaptureScreenAtResolution(string path, int width, int height)
    {
        try
        {
            int w = Screen.width;
            int h = Screen.height;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();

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
            Debug.LogError($"[ScreenshotHelper] CaptureScreenAtResolution failed: {e}");
        }
    }

    // ── Reusable: Game Access (reflection) ───────────────────────────────

    /// <summary>Finds the Game singleton in the scene.</summary>
    public static Game GetGame()
    {
        var all = FindObjectsByType<Game>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        return all.Length > 0 ? all[0] : null;
    }

    /// <summary>Gets the private m_gameData field from Game via reflection.</summary>
    public static GameData GetGameData(Game game)
    {
        var field = typeof(Game).GetField("m_gameData",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        return field?.GetValue(game) as GameData;
    }

    /// <summary>Gets the private m_balance field from Game via reflection.</summary>
    public static Balance GetBalance(Game game)
    {
        var field = typeof(Game).GetField("m_balance",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        return field?.GetValue(game) as Balance;
    }

    /// <summary>Calls the private setMenuState method on Game via reflection.</summary>
    public static void SetMenuState(Game game, MENU_STATE state)
    {
        var method = typeof(Game).GetMethod("setMenuState",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        method?.Invoke(game, new object[] { state });
    }

    /// <summary>Calls the private startLevel method on Game via reflection.</summary>
    public static void StartLevel(Game game, int level)
    {
        var method = typeof(Game).GetMethod("startLevel",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        method?.Invoke(game, new object[] { level });
        SetMenuState(game, MENU_STATE.IN_GAME);
    }

    /// <summary>Forces the game into WON state.</summary>
    public static void ForceWin(Game game)
    {
        var gd = GetGameData(game);
        if (gd != null) gd.GameState = GAME_STATE.WON;
    }

    /// <summary>
    /// Pops containers from stacks and places them on the track.
    /// Returns the number of containers deployed.
    /// </summary>
    public static int DeployContainers(GameData gd, Balance bal, int maxToDeploy)
    {
        int deployed = 0;
        for (int s = 0; s < bal.NumContainerStacks && deployed < maxToDeploy; s++)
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
                gd.TrackContainerOriginalCount[i] = count;
                gd.TrackContainerProgress[i] = bal.ContainerEntryProgress;
                gd.TrackContainerPrevProgress[i] = bal.ContainerEntryProgress;
                gd.TrackContainerActive[i] = true;
                gd.TrackContainerCollecting[i] = false;
                gd.TrackContainerBlocked[i] = false;
                gd.TrackContainerSourceStack[i] = s;
                gd.OnTrackCount++;
                deployed++;
                break;
            }
        }
        return deployed;
    }

    /// <summary>Writes the .done file to signal the editor to exit Play mode.</summary>
    public static void WriteDoneFile(string path)
    {
        if (!string.IsNullOrEmpty(path))
            File.WriteAllText(path, "done");
    }

    // ── Capture Coroutines ───────────────────────────────────────────────

    IEnumerator CaptureSingle()
    {
        yield return new WaitForSeconds(2f);
        yield return new WaitForEndOfFrame();
        CaptureScreen(Path.Combine(s_saveDir, "screenshot.png"));
        WriteDoneFile(s_doneFile);
        Destroy(gameObject);
    }

    IEnumerator CaptureAllScreens()
    {
        yield return new WaitForSeconds(2f);

        // 1. Main Menu
        yield return new WaitForEndOfFrame();
        CaptureScreen(Path.Combine(s_saveDir, "01_main_menu.png"));
        Debug.Log("[ScreenshotHelper] Captured 01_main_menu");

        // 2. Level Select
        var allMMS = FindObjectsByType<MainMenuScreen>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (allMMS.Length > 0 && allMMS[0].OnContinue != null)
            allMMS[0].OnContinue.Invoke();
        yield return new WaitForSeconds(1f);
        yield return new WaitForEndOfFrame();
        CaptureScreen(Path.Combine(s_saveDir, "02_level_select.png"));
        Debug.Log("[ScreenshotHelper] Captured 02_level_select");

        // 3. Gameplay — start level and deploy containers
        var allLSS = FindObjectsByType<LevelSelectScreen>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (allLSS.Length > 0 && allLSS[0].OnLevelSelected != null)
            allLSS[0].OnLevelSelected.Invoke(1);
        yield return new WaitForSeconds(1f);

        Game game = GetGame();
        if (game != null)
        {
            var gd = GetGameData(game);
            var bal = GetBalance(game);
            if (gd != null && bal != null)
            {
                DeployContainers(gd, bal, bal.NumContainerStacks);
                yield return new WaitForSeconds(0.9f);
            }
        }

        yield return new WaitForSeconds(2f);
        yield return new WaitForEndOfFrame();
        CaptureScreen(Path.Combine(s_saveDir, "03_gameplay.png"));
        Debug.Log("[ScreenshotHelper] Captured 03_gameplay");

        // 4. Level Complete — force win
        if (game != null) ForceWin(game);
        yield return new WaitForSeconds(2f);
        yield return new WaitForEndOfFrame();
        CaptureScreen(Path.Combine(s_saveDir, "04_level_complete.png"));
        Debug.Log("[ScreenshotHelper] Captured 04_level_complete");

        // 5. Shop
        if (game != null) SetMenuState(game, MENU_STATE.SHOP);
        yield return new WaitForSeconds(1f);
        yield return new WaitForEndOfFrame();
        CaptureScreen(Path.Combine(s_saveDir, "05_shop.png"));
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
        CaptureScreen(Path.Combine(s_saveDir, "06_purchase_popup.png"));
        Debug.Log("[ScreenshotHelper] Captured 06_purchase_popup");

        // Hide popup, then show gold variant
        if (allPopups.Length > 0)
        {
            allPopups[0].Hide();
            yield return null;
            allPopups[0].ShowGoldPurchase(600, 940);
        }
        yield return new WaitForSeconds(1f);
        yield return new WaitForEndOfFrame();
        CaptureScreen(Path.Combine(s_saveDir, "06b_purchase_gold.png"));
        Debug.Log("[ScreenshotHelper] Captured 06b_purchase_gold");

        if (allPopups.Length > 0) allPopups[0].Hide();

        // 7. Settings
        if (game != null) SetMenuState(game, MENU_STATE.SETTINGS);
        yield return new WaitForSeconds(1f);
        yield return new WaitForEndOfFrame();
        CaptureScreen(Path.Combine(s_saveDir, "07_settings.png"));
        Debug.Log("[ScreenshotHelper] Captured 07_settings");

        WriteDoneFile(s_doneFile);
        Destroy(gameObject);
    }

    IEnumerator CaptureGameplayScreenshots()
    {
        yield return new WaitForSeconds(2f);

        Game game = GetGame();
        if (game == null) { WriteDoneFile(s_doneFile); yield break; }

        int[] levels = { 1, 5, 10, 15, 20 };
        for (int i = 0; i < levels.Length; i++)
        {
            StartLevel(game, levels[i]);
            yield return new WaitForSeconds(0.5f);

            var gd = GetGameData(game);
            var bal = GetBalance(game);
            if (gd != null && bal != null)
            {
                DeployContainers(gd, bal, bal.NumContainerStacks);
                yield return new WaitForSeconds(0.9f);
            }

            yield return new WaitForSeconds(2f);
            yield return new WaitForEndOfFrame();
            string filename = $"appstore_gameplay_{i + 1}_level{levels[i]}.png";
            CaptureScreen(Path.Combine(s_saveDir, filename));
            Debug.Log($"[ScreenshotHelper] Captured {filename}");
        }

        WriteDoneFile(s_doneFile);
        Destroy(gameObject);
    }

    IEnumerator CaptureAppStoreMultiRez()
    {
        yield return new WaitForSeconds(2f);

        Game game = GetGame();
        if (game == null || s_extraLines == null) { WriteDoneFile(s_doneFile); yield break; }

        int[] levels = { 1, 5, 10, 15, 20 };

        foreach (string rezLine in s_extraLines)
        {
            string[] parts = rezLine.Split(',');
            if (parts.Length < 3) continue;
            string rezName = parts[0].Trim();
            int width = int.Parse(parts[1].Trim());
            int height = int.Parse(parts[2].Trim());

            string rezDir = Path.Combine(s_saveDir, rezName);
            Directory.CreateDirectory(rezDir);

            Debug.Log($"[ScreenshotHelper] Capturing {rezName} ({width}x{height})");

            for (int i = 0; i < levels.Length; i++)
            {
                StartLevel(game, levels[i]);
                yield return new WaitForSeconds(0.5f);

                var gd = GetGameData(game);
                var bal = GetBalance(game);
                if (gd != null && bal != null)
                {
                    DeployContainers(gd, bal, bal.NumContainerStacks);
                    yield return new WaitForSeconds(0.9f);
                }

                yield return new WaitForSeconds(2f);
                yield return new WaitForEndOfFrame();
                CaptureScreenAtResolution(
                    Path.Combine(rezDir, $"gameplay_{i + 1}_level{levels[i]}.png"),
                    width, height);
                Debug.Log($"[ScreenshotHelper] Captured {rezName}/gameplay_{i + 1}_level{levels[i]}");
            }
        }

        WriteDoneFile(s_doneFile);
        Destroy(gameObject);
    }
}
