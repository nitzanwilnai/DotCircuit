#if UNITY_EDITOR && UNITY_IOS
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
using System.IO;

public static class iOSPostProcess
{
    [PostProcessBuild(100)]
    public static void OnPostProcessBuild(BuildTarget target, string path)
    {
        if (target != BuildTarget.iOS) return;

        // ── Info.plist ──────────────────────────────────────────────────
        string plistPath = Path.Combine(path, "Info.plist");
        PlistDocument plist = new PlistDocument();
        plist.ReadFromFile(plistPath);

        // No encryption — skip the export compliance prompt on App Store Connect
        plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);

        plist.WriteToFile(plistPath);

        // Note: In-App Purchase does NOT need an entitlements file entry.
        // It requires the capability enabled on the App ID in Apple Developer portal.
        // Xcode with automatic signing will handle provisioning if the App ID is set up.
    }
}
#endif
