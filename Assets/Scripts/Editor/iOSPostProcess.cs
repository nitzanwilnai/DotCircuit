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

        // ── Entitlements (In-App Purchase) ──────────────────────────────
        string entitlementsFileName = "Unity-iPhone.entitlements";
        string entitlementsPath = Path.Combine(path, entitlementsFileName);

        PlistDocument entitlements;
        if (File.Exists(entitlementsPath))
        {
            entitlements = new PlistDocument();
            entitlements.ReadFromFile(entitlementsPath);
        }
        else
        {
            entitlements = new PlistDocument();
        }

        // Add In-App Purchase entitlement
        entitlements.root.SetBoolean("com.apple.developer.in-app-payments", true);

        entitlements.WriteToFile(entitlementsPath);

        // Tell Xcode project to use the entitlements file
        string projPath = PBXProject.GetPBXProjectPath(path);
        PBXProject proj = new PBXProject();
        proj.ReadFromFile(projPath);

        string mainTarget = proj.GetUnityMainTargetGuid();
        proj.SetBuildProperty(mainTarget, "CODE_SIGN_ENTITLEMENTS", entitlementsFileName);

        proj.WriteToFile(projPath);
    }
}
#endif
