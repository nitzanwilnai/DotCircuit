#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// Edit-mode screenshot capture. Renders the main camera to a PNG without entering Play mode.
/// Call via: unity-agent-cli exec "ScreenshotCapture.Capture()"
/// Output: Assets/../Screenshots/screenshot.png (outside Assets to avoid reimport)
/// </summary>
public static class ScreenshotCapture
{
    const int WIDTH = 1080;
    const int HEIGHT = 1920;

    [MenuItem("DOD/Capture Screenshot")]
    public static void Capture()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            // Try to find any camera in the scene
            cam = Object.FindAnyObjectByType<Camera>();
        }
        if (cam == null)
        {
            Debug.LogError("[ScreenshotCapture] No camera found in scene.");
            return;
        }

        // Create render texture
        RenderTexture rt = new RenderTexture(WIDTH, HEIGHT, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 2;
        rt.Create();

        // Save camera state
        RenderTexture prevTarget = cam.targetTexture;
        RenderTexture prevActive = RenderTexture.active;

        // Render
        cam.targetTexture = rt;
        cam.Render();

        // Read pixels
        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(WIDTH, HEIGHT, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, WIDTH, HEIGHT), 0, 0);
        tex.Apply();

        // Restore camera state
        cam.targetTexture = prevTarget;
        RenderTexture.active = prevActive;

        // Save to project root (not Assets, to avoid reimport triggers)
        string dir = Path.Combine(Application.dataPath, "..", "Screenshots");
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, "screenshot.png");
        File.WriteAllBytes(path, tex.EncodeToPNG());

        // Cleanup
        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(rt);

        Debug.Log($"[ScreenshotCapture] Saved to {Path.GetFullPath(path)}");
    }
}
#endif
