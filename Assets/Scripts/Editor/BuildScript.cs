#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class BuildScript
{
    static readonly string[] scenes = new string[]
    {
        "Assets/Scenes/SampleScene.unity"
    };

    [MenuItem("DOD/Build/iOS")]
    public static void BuildIOS()
    {
        PlayerSettings.productName = "Dot Circuit";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS,
            "com.nitzan.games.dotcircuit");

        BuildReport report = BuildPipeline.BuildPlayer(scenes,
            "Builds/iOS", BuildTarget.iOS, BuildOptions.None);

        if (report.summary.result == BuildResult.Succeeded)
        {
            Debug.Log("[BuildScript] iOS build succeeded: " +
                report.summary.outputPath);
        }
        else
        {
            Debug.LogError("[BuildScript] iOS build failed: " +
                report.summary.result);
        }
    }

    [MenuItem("DOD/Build/Android")]
    public static void BuildAndroid()
    {
        PlayerSettings.productName = "Dot Circuit";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,
            "com.nitzan.games.dotcircuit");

        BuildReport report = BuildPipeline.BuildPlayer(scenes,
            "Builds/Android/DotCircuit.apk", BuildTarget.Android,
            BuildOptions.None);

        if (report.summary.result == BuildResult.Succeeded)
        {
            Debug.Log("[BuildScript] Android build succeeded: " +
                report.summary.outputPath);
        }
        else
        {
            Debug.LogError("[BuildScript] Android build failed: " +
                report.summary.result);
        }
    }
}
#endif
