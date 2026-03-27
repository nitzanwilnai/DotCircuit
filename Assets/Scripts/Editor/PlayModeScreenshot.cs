#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// Writes a flag file, enters Play mode. ScreenshotHelper reads the flag
/// via RuntimeInitializeOnLoadMethod and captures screenshots.
/// Polls for .done file, then exits Play mode.
/// </summary>
[InitializeOnLoad]
public static class PlayModeScreenshot
{
    const string DONE_FILE = "screenshot.done";
    const string FLAG_FILE = "capture.flag";
    const string PREF_WAITING = "PlayModeScreenshot_Waiting";

    static int frameCount;
    static string doneFilePath;

    static PlayModeScreenshot()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    public static void CaptureOnNextPlay()
    {
        WriteFlagAndEnter("single");
    }

    public static void CaptureAllScreens()
    {
        WriteFlagAndEnter("all");
    }

    [MenuItem("DOD/Screenshots/All Screens — iPhone 6.5 inch")]
    public static void CaptureAllScreens65()
    {
        GameViewResolution.SetResolution(1284, 2778);
        WriteFlagAndEnter("all");
    }

    public static void CaptureGameplayScreenshots()
    {
        WriteFlagAndEnter("gameplay");
    }

    /// <summary>
    /// Captures gameplay screenshots at all App Store resolutions.
    /// Sets the Game view resolution before entering Play mode for each.
    /// Call from DOD/Screenshots menu or via exec.
    /// </summary>
    [MenuItem("DOD/Screenshots/App Store — All Resolutions")]
    public static void CaptureAppStoreAllResolutions()
    {
        // Queue all resolutions — process one at a time via polling
        var resolutions = GameViewResolution.AppStoreResolutions;
        string rezList = "";
        foreach (var (name, w, h) in resolutions)
            rezList += $"{name},{w},{h}\n";

        EditorPrefs.SetString("AppStore_RezQueue", rezList.TrimEnd('\n'));
        EditorPrefs.SetInt("AppStore_RezIndex", 0);
        processNextAppStoreResolution();
    }

    static void processNextAppStoreResolution()
    {
        string queue = EditorPrefs.GetString("AppStore_RezQueue", "");
        int index = EditorPrefs.GetInt("AppStore_RezIndex", 0);
        string[] entries = queue.Split('\n');

        if (index >= entries.Length || string.IsNullOrEmpty(queue))
        {
            EditorPrefs.DeleteKey("AppStore_RezQueue");
            EditorPrefs.DeleteKey("AppStore_RezIndex");
            Debug.Log("[PlayModeScreenshot] All App Store resolutions captured!");
            return;
        }

        string[] parts = entries[index].Split(',');
        if (parts.Length < 3) return;

        string rezName = parts[0].Trim();
        int width = int.Parse(parts[1].Trim());
        int height = int.Parse(parts[2].Trim());

        Debug.Log($"[PlayModeScreenshot] Setting resolution: {rezName} ({width}x{height})");
        GameViewResolution.SetResolution(width, height);

        // Write flag with subfolder info
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots", rezName));
        Directory.CreateDirectory(dir);

        string donePath = Path.Combine(dir, DONE_FILE);
        if (File.Exists(donePath)) File.Delete(donePath);

        string flagPath = Path.Combine(Application.dataPath, "..", "Screenshots", FLAG_FILE);
        File.WriteAllText(flagPath, $"{dir}\n{donePath}\ngameplay");

        Application.runInBackground = true;
        PlayerSettings.runInBackground = true;

        // Set up completion callback — when this capture finishes, move to next resolution
        EditorPrefs.SetBool(PREF_WAITING, true);
        EditorPrefs.SetString(PREF_WAITING + "_Done", donePath);
        EditorPrefs.SetBool("AppStore_MultiRez", true);

        EditorApplication.EnterPlaymode();
    }

    static void checkMultiRezContinuation()
    {
        if (!EditorPrefs.GetBool("AppStore_MultiRez", false)) return;
        EditorPrefs.DeleteKey("AppStore_MultiRez");

        int index = EditorPrefs.GetInt("AppStore_RezIndex", 0);
        EditorPrefs.SetInt("AppStore_RezIndex", index + 1);

        // Delay to let editor settle after exiting play mode
        EditorApplication.delayCall += processNextAppStoreResolution;
    }

    static void WriteFlagAndEnter(string mode)
    {
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots"));
        Directory.CreateDirectory(dir);

        string donePath = Path.Combine(dir, DONE_FILE);
        if (File.Exists(donePath)) File.Delete(donePath);

        // Write flag file that ScreenshotHelper reads at runtime
        string flagPath = Path.Combine(dir, FLAG_FILE);
        File.WriteAllText(flagPath, $"{dir}\n{donePath}\n{mode}");

        // Ensure Unity runs in background so screenshots work without focus
        Application.runInBackground = true;
        PlayerSettings.runInBackground = true;

        EditorPrefs.SetBool(PREF_WAITING, true);
        EditorPrefs.SetString(PREF_WAITING + "_Done", donePath);
        EditorApplication.EnterPlaymode();
    }

    static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && EditorPrefs.GetBool(PREF_WAITING, false))
        {
            doneFilePath = EditorPrefs.GetString(PREF_WAITING + "_Done", "");
            EditorPrefs.DeleteKey(PREF_WAITING);
            EditorPrefs.DeleteKey(PREF_WAITING + "_Done");
            frameCount = 0;
            EditorApplication.update += PollForDone;
        }
    }

    static void PollForDone()
    {
        frameCount++;

        // Don't check too early
        if (frameCount < 30) return;

        // Check every ~0.5 seconds
        if (frameCount % 30 != 0) return;

        if (!File.Exists(doneFilePath)) return;

        EditorApplication.update -= PollForDone;
        File.Delete(doneFilePath);
        Debug.Log("[PlayModeScreenshot] Done. Exiting Play mode.");
        EditorApplication.ExitPlaymode();

        // If multi-rez capture is in progress, queue the next resolution
        EditorApplication.delayCall += checkMultiRezContinuation;
    }
}
#endif
