#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using System.Diagnostics;
using System.IO;

public static class BuildScript
{
    static readonly string[] scenes = new string[]
    {
        "Assets/Scenes/SampleScene.unity"
    };

    const string IOS_BUILD_PATH     = "Builds/iOS";
    const string ANDROID_BUILD_PATH = "Builds/Android/DotCircuit.apk";
    const string BUNDLE_ID          = "com.nitzan.games.Dot-Circuit";
    const string PRODUCT_NAME       = "Dot Circuit";
    const string SCHEME             = "Unity-iPhone";

    [MenuItem("DOD/Build/iOS")]
    public static void BuildIOS()
    {
        PlayerSettings.productName = PRODUCT_NAME;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BUNDLE_ID);

        BuildReport report = BuildPipeline.BuildPlayer(scenes,
            IOS_BUILD_PATH, BuildTarget.iOS, BuildOptions.None);

        if (report.summary.result == BuildResult.Succeeded)
            UnityEngine.Debug.Log("[BuildScript] iOS build succeeded: " + report.summary.outputPath);
        else
            UnityEngine.Debug.LogError("[BuildScript] iOS build failed: " + report.summary.result);
    }

    [MenuItem("DOD/Build/iOS — Build, Archive & Upload to App Store")]
    public static void BuildArchiveUploadIOS()
    {
        // Step 1: Build Xcode project
        PlayerSettings.productName = PRODUCT_NAME;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BUNDLE_ID);

        UnityEngine.Debug.Log("[BuildScript] Step 1/3 — Building Xcode project...");
        BuildReport report = BuildPipeline.BuildPlayer(scenes,
            IOS_BUILD_PATH, BuildTarget.iOS, BuildOptions.None);

        if (report.summary.result != BuildResult.Succeeded)
        {
            UnityEngine.Debug.LogError("[BuildScript] iOS build failed — aborting.");
            return;
        }
        UnityEngine.Debug.Log("[BuildScript] Xcode project built at: " + IOS_BUILD_PATH);

        ArchiveAndUploadIOS();
    }

    [MenuItem("DOD/Build/iOS — Archive & Upload (skip Unity build)")]
    public static void ArchiveAndUploadIOS()
    {

        string projectPath = Path.GetFullPath(IOS_BUILD_PATH);
        string archivePath = Path.GetFullPath("Builds/DotCircuit.xcarchive");

        // Step 2: Archive via xcodebuild (use workspace if it exists for CocoaPods/AdMob)
        UnityEngine.Debug.Log("[BuildScript] Step 2/3 — Archiving...");
        bool hasWorkspace = File.Exists(Path.Combine(projectPath, "Unity-iPhone.xcworkspace", "contents.xcworkspacedata"));
        string projectArg = hasWorkspace
            ? $"-workspace \"{projectPath}/Unity-iPhone.xcworkspace\""
            : $"-project \"{projectPath}/Unity-iPhone.xcodeproj\"";

        int archiveResult = runShell("xcodebuild",
            $"{projectArg} " +
            $"-scheme \"{SCHEME}\" " +
            "-configuration Release " +
            "-destination \"generic/platform=iOS\" " +
            $"-archivePath \"{archivePath}\" " +
            "-allowProvisioningUpdates " +
            "archive");

        if (archiveResult != 0)
        {
            UnityEngine.Debug.LogError("[BuildScript] xcodebuild archive failed (exit " + archiveResult + ")");
            return;
        }
        UnityEngine.Debug.Log("[BuildScript] Archive created: " + archivePath);

        // Step 3: Upload to App Store Connect via xcodebuild
        UnityEngine.Debug.Log("[BuildScript] Step 3/3 — Uploading to App Store Connect...");
        string exportPlist = Path.GetFullPath("Builds/ExportOptions.plist");
        writeExportOptionsPlist(exportPlist);

        int uploadResult = runShell("xcodebuild",
            $"-exportArchive " +
            $"-archivePath \"{archivePath}\" " +
            $"-exportOptionsPlist \"{exportPlist}\" " +
            $"-exportPath \"{Path.GetFullPath("Builds/Export")}\" " +
            "-allowProvisioningUpdates");

        if (uploadResult != 0)
        {
            UnityEngine.Debug.LogError("[BuildScript] Upload failed (exit " + uploadResult + "). " +
                "Check Xcode signing & App Store Connect credentials.");
            return;
        }
        UnityEngine.Debug.Log("[BuildScript] Successfully uploaded to App Store Connect!");
    }

    [MenuItem("DOD/Build/Android (APK)")]
    public static void BuildAndroidAPK()
    {
        PlayerSettings.productName = PRODUCT_NAME;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BUNDLE_ID);

        BuildReport report = BuildPipeline.BuildPlayer(scenes,
            ANDROID_BUILD_PATH, BuildTarget.Android, BuildOptions.None);

        if (report.summary.result == BuildResult.Succeeded)
            UnityEngine.Debug.Log("[BuildScript] Android APK build succeeded: " + report.summary.outputPath);
        else
            UnityEngine.Debug.LogError("[BuildScript] Android APK build failed: " + report.summary.result);
    }

    [MenuItem("DOD/Build/Android (AAB — Release)")]
    public static void BuildAndroidAAB()
    {
        PlayerSettings.productName = PRODUCT_NAME;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BUNDLE_ID);

        // AAB requires Android build system set to Gradle and buildAppBundle enabled
        EditorUserBuildSettings.buildAppBundle = true;
        EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;

        string timestamp = System.DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
        string buildDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../build"));
        if (!Directory.Exists(buildDir)) Directory.CreateDirectory(buildDir);
        string aabPath = Path.Combine(buildDir, $"DotCircuit_{timestamp}.aab");

        UnityEngine.Debug.Log($"[BuildScript] Building Android AAB to: {aabPath}");

        BuildReport report = BuildPipeline.BuildPlayer(scenes,
            aabPath, BuildTarget.Android, BuildOptions.None);

        if (report.summary.result == BuildResult.Succeeded)
            UnityEngine.Debug.Log($"[BuildScript] Android AAB build succeeded: {report.summary.outputPath}");
        else
            UnityEngine.Debug.LogError($"[BuildScript] Android AAB build failed: {report.summary.result}");
    }

    // ── Helpers ─────────────────────────────────────────────────────────

    static int runShell(string command, string arguments)
    {
        var psi = new ProcessStartInfo
        {
            FileName = command,
            Arguments = arguments,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        using (var process = Process.Start(psi))
        {
            string output = process.StandardOutput.ReadToEnd();
            string error  = process.StandardError.ReadToEnd();
            process.WaitForExit();

            if (!string.IsNullOrEmpty(output))
                UnityEngine.Debug.Log("[xcodebuild] " + output.Substring(
                    output.Length > 2000 ? output.Length - 2000 : 0));
            if (!string.IsNullOrEmpty(error) && process.ExitCode != 0)
                UnityEngine.Debug.LogError("[xcodebuild] " + error.Substring(
                    error.Length > 2000 ? error.Length - 2000 : 0));

            return process.ExitCode;
        }
    }

    static void writeExportOptionsPlist(string path)
    {
        string dir = Path.GetDirectoryName(path);
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

        string plist = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<!DOCTYPE plist PUBLIC ""-//Apple//DTD PLIST 1.0//EN""
  ""http://www.apple.com/DTDs/PropertyList-1.0.dtd"">
<plist version=""1.0"">
<dict>
    <key>method</key>
    <string>app-store-connect</string>
    <key>destination</key>
    <string>upload</string>
    <key>signingStyle</key>
    <string>automatic</string>
    <key>uploadSymbols</key>
    <true/>
</dict>
</plist>";
        File.WriteAllText(path, plist);
    }
}
#endif
