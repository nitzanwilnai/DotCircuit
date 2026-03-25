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

    public static void CaptureGameplayScreenshots()
    {
        WriteFlagAndEnter("gameplay");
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
    }
}
#endif
