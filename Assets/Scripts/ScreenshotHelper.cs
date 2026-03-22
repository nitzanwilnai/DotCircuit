using UnityEngine;
using System.IO;
using System.Collections;

/// <summary>
/// Runtime helper that captures a screenshot at end of frame.
/// Writes a .done marker file when complete so the editor script can detect it.
/// </summary>
public class ScreenshotHelper : MonoBehaviour
{
    public string savePath;
    public string doneFilePath;

    void Start()
    {
        Debug.Log("[ScreenshotHelper] Starting capture coroutine...");
        StartCoroutine(CaptureEndOfFrame());
    }

    IEnumerator CaptureEndOfFrame()
    {
        // Wait several frames to ensure full render including UI overlays
        for (int i = 0; i < 5; i++)
            yield return new WaitForEndOfFrame();

        int w = Screen.width;
        int h = Screen.height;
        Debug.Log($"[ScreenshotHelper] Capturing {w}x{h}...");

        Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();

        byte[] bytes = tex.EncodeToPNG();
        File.WriteAllBytes(savePath, bytes);
        Debug.Log($"[ScreenshotHelper] Saved {bytes.Length} bytes to {savePath}");

        // Write marker file
        if (!string.IsNullOrEmpty(doneFilePath))
            File.WriteAllText(doneFilePath, "done");

        Destroy(tex);
        Destroy(gameObject);
    }
}
