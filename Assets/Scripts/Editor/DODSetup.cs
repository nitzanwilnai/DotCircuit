using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using TMPro;

public static class DODSetup
{
    [MenuItem("DOD/1 - Create Scene and Prefabs")]
    public static void CreateSceneAndPrefabs()
    {
        createSpriteAssets();
        createPrefabs();
        setupScene();
        assignPrefabs();
        Debug.Log("DOD Setup complete: scene configured, prefabs created and assigned.");
    }

    [MenuItem("DOD/2 - Assign Prefabs to AssetManager")]
    public static void AssignPrefabsMenu()
    {
        assignPrefabs();
        Debug.Log("Prefabs assigned to AssetManager.");
    }

    static void createSpriteAssets()
    {
        Directory.CreateDirectory("Assets/Sprites");

        // Circle texture (for dots)
        int circleSize = 64;
        var circleTex = new Texture2D(circleSize, circleSize);
        float radius = circleSize / 2f;
        float radiusSq = radius * radius;
        for (int y = 0; y < circleSize; y++)
        {
            for (int x = 0; x < circleSize; x++)
            {
                float dx = x - radius + 0.5f;
                float dy = y - radius + 0.5f;
                circleTex.SetPixel(x, y, dx * dx + dy * dy <= radiusSq
                    ? Color.white : Color.clear);
            }
        }
        circleTex.Apply();
        File.WriteAllBytes("Assets/Sprites/Circle.png", circleTex.EncodeToPNG());
        Object.DestroyImmediate(circleTex);

        // Square texture (for containers)
        int squareSize = 8;
        var squareTex = new Texture2D(squareSize, squareSize);
        for (int y = 0; y < squareSize; y++)
            for (int x = 0; x < squareSize; x++)
                squareTex.SetPixel(x, y, Color.white);
        squareTex.Apply();
        File.WriteAllBytes("Assets/Sprites/Square.png", squareTex.EncodeToPNG());
        Object.DestroyImmediate(squareTex);

        AssetDatabase.Refresh();

        setSpriteImportSettings("Assets/Sprites/Circle.png", 64);
        setSpriteImportSettings("Assets/Sprites/Square.png", 8);
    }

    static void setSpriteImportSettings(string path, int pixelsPerUnit)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spritePixelsPerUnit = pixelsPerUnit;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    static void createPrefabs()
    {
        Directory.CreateDirectory("Assets/Prefabs");

        var circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Circle.png");
        var squareSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Square.png");

        // Dot prefab
        var dotGo = new GameObject("Dot");
        var dotSr = dotGo.AddComponent<SpriteRenderer>();
        dotSr.sprite = circleSprite;
        dotSr.color = Color.white;
        dotSr.sortingOrder = 1;
        PrefabUtility.SaveAsPrefabAsset(dotGo, "Assets/Prefabs/Dot.prefab");
        Object.DestroyImmediate(dotGo);

        // Container prefab (with child TextMesh for count)
        var containerGo = new GameObject("Container");
        var containerSr = containerGo.AddComponent<SpriteRenderer>();
        containerSr.sprite = squareSprite;
        containerSr.color = Color.white;
        containerSr.sortingOrder = 2;

        var textGo = new GameObject("CountText");
        textGo.transform.SetParent(containerGo.transform);
        textGo.transform.localPosition = new Vector3(0, 0, -0.01f);
        var tmp = textGo.AddComponent<TextMeshPro>();
        tmp.text = "";
        tmp.fontSize = 3f;
        tmp.color = Color.black;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.sortingOrder = 3;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.rectTransform.sizeDelta = new Vector2(2f, 1f);

        PrefabUtility.SaveAsPrefabAsset(containerGo, "Assets/Prefabs/Container.prefab");
        Object.DestroyImmediate(containerGo);
    }

    static void setupScene()
    {
        // Use the current scene
        var scene = EditorSceneManager.GetActiveScene();

        // Configure camera
        var cam = Camera.main;
        if (cam != null)
        {
            cam.orthographic = true;
            cam.orthographicSize = 10f;
            cam.transform.position = new Vector3(0, 0, -10);
            cam.backgroundColor = new Color(0.1f, 0.1f, 0.15f);
        }

        // Create AssetManager (if not present)
        var am = Object.FindAnyObjectByType<AssetManager>();
        if (am == null)
        {
            var amGo = new GameObject("AssetManager");
            am = amGo.AddComponent<AssetManager>();
        }

        // Create Board (if not present)
        var board = Object.FindAnyObjectByType<Board>();
        if (board == null)
        {
            var boardGo = new GameObject("Board");
            board = boardGo.AddComponent<Board>();
        }

        // Create Game (if not present)
        var game = Object.FindAnyObjectByType<Game>();
        if (game == null)
        {
            var gameGo = new GameObject("Game");
            game = gameGo.AddComponent<Game>();
        }

        // Assign Board reference on Game
        var gameSo = new SerializedObject(game);
        gameSo.FindProperty("m_board").objectReferenceValue = board;
        gameSo.ApplyModifiedProperties();

        EditorUtility.SetDirty(game);
        EditorSceneManager.MarkSceneDirty(scene);
    }

    static void assignPrefabs()
    {
        var am = Object.FindAnyObjectByType<AssetManager>();
        if (am == null)
        {
            Debug.LogError("No AssetManager found in scene. Run 'DOD/1 - Create Scene and Prefabs' first.");
            return;
        }

        var dotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Dot.prefab");
        var containerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Container.prefab");

        if (dotPrefab == null || containerPrefab == null)
        {
            Debug.LogError("Prefabs not found. Run 'DOD/1 - Create Scene and Prefabs' first.");
            return;
        }

        // Ensure ALL UI sprites are imported as Sprite (Single)
        string[] spriteDirs = {
            "Assets/Sprites/UI/GameBoard",
            "Assets/Sprites/UI/LevelComplete",
            "Assets/Sprites/UI/MainMenu",
            "Assets/Sprites/UI/GameHUD",
            "Assets/Sprites/UI/StuckScreen",
            "Assets/Sprites/UI/ShopAndSettings",
            "Assets/Sprites/UI/PurchaseSuccessPopup",
        };
        foreach (string dir in spriteDirs)
        {
            if (!System.IO.Directory.Exists(dir)) continue;
            foreach (string pngPath in System.IO.Directory.GetFiles(dir, "*.png"))
            {
                string assetPath = pngPath.Replace("\\", "/");
                var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (imp != null)
                {
                    imp.textureType = TextureImporterType.Sprite;
                    imp.spriteImportMode = SpriteImportMode.Single;
                    imp.filterMode = FilterMode.Bilinear;
                    imp.textureCompression = TextureImporterCompression.Uncompressed;
                    imp.SaveAndReimport();
                }
            }
        }

        var trackSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/GameBoard/track_loop.png");
        var trackDeadlockSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/GameBoard/track_loop_deadlock.png");
        var containerBlockSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/GameBoard/container_block.png");
        var containerBlockActiveSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/GameBoard/container_block_active.png");

        var so = new SerializedObject(am);
        so.FindProperty("m_dotPrefab").objectReferenceValue = dotPrefab;
        so.FindProperty("m_containerPrefab").objectReferenceValue = containerPrefab;
        so.FindProperty("m_trackSprite").objectReferenceValue = trackSprite;
        so.FindProperty("m_trackDeadlockSprite").objectReferenceValue = trackDeadlockSprite;
        so.FindProperty("m_containerBlockSprite").objectReferenceValue = containerBlockSprite;
        so.FindProperty("m_containerBlockActiveSprite").objectReferenceValue = containerBlockActiveSprite;
        so.ApplyModifiedProperties();

        EditorUtility.SetDirty(am);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }
}
