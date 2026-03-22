#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;

[InitializeOnLoad]
public static class PlayModeScreenshot
{
    const string PREF_KEY = "PlayModeScreenshot_Pending";
    const string DONE_FILE = "screenshot.done";
    static int frameCount;
    static string savePath;
    static string doneFilePath;
    static bool helperSpawned;

    static PlayModeScreenshot()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    public static void CaptureOnNextPlay()
    {
        string dir = Path.Combine(Application.dataPath, "..", "Screenshots");
        Directory.CreateDirectory(dir);

        string path = Path.GetFullPath(Path.Combine(dir, "screenshot.png"));
        string donePath = Path.GetFullPath(Path.Combine(dir, DONE_FILE));

        // Clean up old files
        if (File.Exists(donePath)) File.Delete(donePath);

        EditorPrefs.SetBool(PREF_KEY, true);
        EditorPrefs.SetString(PREF_KEY + "_Path", path);
        EditorPrefs.SetString(PREF_KEY + "_Done", donePath);
        EditorApplication.EnterPlaymode();
    }

    static void OnPlayModeChanged(PlayModeStateChange state)
    {
        Debug.Log($"[PlayModeScreenshot] PlayModeStateChanged: {state}, flag={EditorPrefs.GetBool(PREF_KEY, false)}");
        if (state == PlayModeStateChange.EnteredPlayMode && EditorPrefs.GetBool(PREF_KEY, false))
        {
            savePath = EditorPrefs.GetString(PREF_KEY + "_Path", "");
            doneFilePath = EditorPrefs.GetString(PREF_KEY + "_Done", "");
            EditorPrefs.DeleteKey(PREF_KEY);
            EditorPrefs.DeleteKey(PREF_KEY + "_Path");
            EditorPrefs.DeleteKey(PREF_KEY + "_Done");
            frameCount = 0;
            helperSpawned = false;
            EditorApplication.update += Tick;
        }
    }

    static void Tick()
    {
        frameCount++;

        // Wait for game to initialize
        if (frameCount < 120) return;

        // Spawn the runtime helper once
        if (!helperSpawned)
        {
            helperSpawned = true;
            var go = new GameObject("ScreenshotHelper");
            var helper = go.AddComponent<ScreenshotHelper>();
            helper.savePath = savePath;
            helper.doneFilePath = doneFilePath;
            Debug.Log("[PlayModeScreenshot] ScreenshotHelper spawned.");
            return;
        }

        // Poll for the done marker file
        if (!File.Exists(doneFilePath)) return;

        // Screenshot saved — clean up and exit
        EditorApplication.update -= Tick;
        File.Delete(doneFilePath);
        Debug.Log($"[PlayModeScreenshot] Screenshot saved. Exiting Play mode.");
        EditorApplication.ExitPlaymode();
    }
}
#endif
