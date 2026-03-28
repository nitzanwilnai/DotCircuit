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

        // ATT usage description — required for the tracking prompt to appear
        if (!plist.root.values.ContainsKey("NSUserTrackingUsageDescription"))
        {
            plist.root.SetString("NSUserTrackingUsageDescription",
                "This identifier will be used to deliver personalized ads to you.");
        }

        plist.WriteToFile(plistPath);

        // ── Xcode project — add AppTrackingTransparency framework ─────
        string projPath = PBXProject.GetPBXProjectPath(path);
        PBXProject proj = new PBXProject();
        proj.ReadFromFile(projPath);

        string mainTarget = proj.GetUnityMainTargetGuid();
        string frameworkTarget = proj.GetUnityFrameworkTargetGuid();

        proj.AddFrameworkToProject(mainTarget, "AppTrackingTransparency.framework", true);
        proj.AddFrameworkToProject(frameworkTarget, "AppTrackingTransparency.framework", true);

        proj.WriteToFile(projPath);
    }
}
#endif
