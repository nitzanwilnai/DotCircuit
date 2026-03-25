#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System;
using System.Reflection;

/// <summary>
/// Utility to set the Game view resolution from editor scripts.
/// Uses reflection to access internal Unity APIs.
/// </summary>
public static class GameViewResolution
{
    // App Store required screenshot sizes
    public static readonly (string name, int width, int height)[] AppStoreResolutions = new[]
    {
        ("iPhone_6.9",    1320, 2868),  // iPhone 16 Pro Max (6.9")
        ("iPhone_6.7",    1290, 2796),  // iPhone 15 Pro Max (6.7")
        ("iPhone_6.5",    1284, 2778),  // iPhone 14 Plus (6.5")
        ("iPhone_5.5",    1242, 2208),  // iPhone 8 Plus (5.5")
        ("iPad_13",       2064, 2752),  // iPad Pro 13" (M4)
        ("iPad_12.9",     2048, 2732),  // iPad Pro 12.9" (6th gen)
    };

    /// <summary>
    /// Sets the Game view to a custom resolution. Returns true on success.
    /// </summary>
    public static bool SetResolution(int width, int height)
    {
        try
        {
            var gameViewType = Type.GetType("UnityEditor.GameView,UnityEditor");
            if (gameViewType == null) return false;

            var gameView = EditorWindow.GetWindow(gameViewType);
            if (gameView == null) return false;

            // Get the GameViewSizesInstance
            var sizesType = Type.GetType("UnityEditor.GameViewSizes,UnityEditor");
            var singleType = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            var instanceProp = singleType.GetProperty("instance");
            var sizesInstance = instanceProp.GetValue(null, null);

            // Get current group
            var getGroupMethod = sizesType.GetMethod("GetGroup");
            var currentGroupType = (int)Enum.Parse(
                Type.GetType("UnityEditor.GameViewSizeGroupType,UnityEditor"),
                EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android
                    ? "Android" : "iOS");
            var group = getGroupMethod.Invoke(sizesInstance, new object[] { currentGroupType });

            // Create a new fixed resolution size
            var gameViewSizeType = Type.GetType("UnityEditor.GameViewSize,UnityEditor");
            var gameViewSizeTypeEnum = Type.GetType("UnityEditor.GameViewSizeType,UnityEditor");
            var fixedRes = Enum.Parse(gameViewSizeTypeEnum, "FixedResolution");

            var constructor = gameViewSizeType.GetConstructor(new Type[] {
                gameViewSizeTypeEnum, typeof(int), typeof(int), typeof(string)
            });

            string label = $"AppStore_{width}x{height}";
            var newSize = constructor.Invoke(new object[] { fixedRes, width, height, label });

            // Check if this size already exists, if not add it
            var getCountMethod = group.GetType().GetMethod("GetTotalCount");
            var getGameViewSizeMethod = group.GetType().GetMethod("GetGameViewSize");
            int totalCount = (int)getCountMethod.Invoke(group, null);

            int existingIdx = -1;
            for (int i = 0; i < totalCount; i++)
            {
                var size = getGameViewSizeMethod.Invoke(group, new object[] { i });
                var widthProp = size.GetType().GetProperty("width");
                var heightProp = size.GetType().GetProperty("height");
                int w = (int)widthProp.GetValue(size, null);
                int h = (int)heightProp.GetValue(size, null);
                if (w == width && h == height)
                {
                    existingIdx = i;
                    break;
                }
            }

            if (existingIdx < 0)
            {
                var addMethod = group.GetType().GetMethod("AddCustomSize");
                addMethod.Invoke(group, new object[] { newSize });
                existingIdx = (int)getCountMethod.Invoke(group, null) - 1;
            }

            // Set the selected size index on the GameView
            var selectedProp = gameViewType.GetProperty("selectedSizeIndex",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            selectedProp.SetValue(gameView, existingIdx, null);

            gameView.Repaint();
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[GameViewResolution] Failed to set {width}x{height}: {e.Message}");
            return false;
        }
    }
}
#endif
