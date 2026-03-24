#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

public static class SetAppIcon
{
    [MenuItem("DOD/Set App Icon")]
    public static void Set()
    {
        string path = "Assets/Icons/app_icon_1024.png";

        // Ensure imported as Default texture (not Sprite) for icon use
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.isReadable = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 1024;
            importer.SaveAndReimport();
        }

        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (icon == null)
        {
            Debug.LogError($"[SetAppIcon] Icon not found at {path}");
            return;
        }

        // Set as default icon for all platforms
        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown,
            new Texture2D[] { icon });

        // iOS
        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.iOS,
            new Texture2D[] { icon });

        // Android
        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android,
            new Texture2D[] { icon });

        Debug.Log("[SetAppIcon] App icon set for all platforms");
    }
}
#endif
