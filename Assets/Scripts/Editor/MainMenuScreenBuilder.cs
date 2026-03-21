#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

/// <summary>
/// Editor tool: builds MainMenuScreen.prefab and LevelSelectScreen.prefab
/// into Assets/Prefabs/UI/.
///
/// Run via menu:
///   DOD / UI / Build MainMenuScreen Prefab
///   DOD / UI / Build LevelSelectScreen Prefab
///   DOD / UI / Build All Menu Prefabs
///
/// BEFORE RUNNING:
///   1. Convert SVGs to PNGs (see README) and place in Assets/Sprites/UI/MainMenu/
///   2. Ensure TextMeshPro is imported (Window > TextMeshPro > Import TMP Essential Resources)
///   3. GUIRef.cs must be in the project (included in this package)
/// </summary>
public static class MainMenuScreenBuilder
{
    const string PREFAB_DIR  = "Assets/Resources/UI/";
    const string SPRITE_PATH = "Assets/Sprites/UI/MainMenu/";

    // ── Colors ────────────────────────────────────────────────────────────────
    static readonly Color COL_BG           = new Color(0.102f, 0.102f, 0.180f, 1f); // #1A1A2E
    static readonly Color COL_PANEL        = new Color(0.145f, 0.145f, 0.251f, 1f); // #252540
    static readonly Color COL_PANEL_BORDER = new Color(0.227f, 0.227f, 0.361f, 1f); // #3A3A5C
    static readonly Color COL_AD_BG        = new Color(0.165f, 0.165f, 0.314f, 1f); // #2A2A50
    static readonly Color COL_NAV_BG       = new Color(0.102f, 0.102f, 0.180f, 1f); // #1A1A2E
    static readonly Color COL_TEXT_PRIMARY = new Color(0.933f, 0.933f, 0.973f, 1f); // #EEEEF8
    static readonly Color COL_TEXT_MUTED   = new Color(0.608f, 0.608f, 0.769f, 1f); // #9B9BC4
    static readonly Color COL_GOLD         = new Color(0.961f, 0.784f, 0.259f, 1f); // #F5C842
    static readonly Color COL_PURPLE       = new Color(0.482f, 0.361f, 0.961f, 1f); // #7B5CF5
    static readonly Color COL_TRANSPARENT  = new Color(0f, 0f, 0f, 0f);
    static readonly Color COL_DIVIDER      = new Color(0.145f, 0.145f, 0.251f, 1f);

    // ── Menu items ────────────────────────────────────────────────────────────

    [MenuItem("DOD/UI/Build All Menu Prefabs")]
    public static void BuildAll()
    {
        BuildMainMenu();
        BuildLevelSelect();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // MAIN MENU SCREEN
    // ─────────────────────────────────────────────────────────────────────────
    [MenuItem("DOD/UI/Build MainMenuScreen Prefab")]
    public static void BuildMainMenu()
    {
        ensureFolders();

        GameObject root = new GameObject("MainMenuScreen");
        setupCanvas(root);

        // Background
        GameObject bg = createFullStretchImage(root, "Background", COL_BG);

        // Scrollable content container
        GameObject container = createVerticalContainer(root, "Container",
            new RectOffset(20, 20, 18, 28), 14f);

        // ── Top bar ───────────────────────────────────────────────────────────
        GameObject topBar = createHorizontalContainer(container, "TopBar", 0f, 52f);
        topBar.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;

        // Gold pill
        GameObject goldPill = createRoundedPanel(topBar, "GoldPill", COL_PANEL, 36f, 80f);
        goldPill.AddComponent<HorizontalLayoutGroup>().padding = new RectOffset(8, 12, 0, 0);
        goldPill.GetComponent<HorizontalLayoutGroup>().spacing = 5f;
        goldPill.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
        goldPill.GetComponent<HorizontalLayoutGroup>().childControlWidth  = false;
        goldPill.GetComponent<HorizontalLayoutGroup>().childControlHeight = false;
        goldPill.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth  = false;
        goldPill.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
        goldPill.GetComponent<LayoutElement>().flexibleWidth = 0f;

        createImageSlot(goldPill, "GoldCoinIcon", 22f, 22f, "icon_gold_coin");
        TMP_Text goldText = createText(goldPill, "Gold", "340", 14f, FontStyles.Bold, COL_GOLD, 36f);

        // Spacer pushes settings to right
        createFlexSpacer(topBar);

        // Settings button
        GameObject settingsBtn = createSquareButton(topBar, "Settings", 36f, COL_PANEL, "icon_settings");

        addSpacer(container, 8f);

        // ── Hero ─────────────────────────────────────────────────────────────
        GameObject hero = createVerticalContainer(container, "Hero", new RectOffset(0, 0, 0, 0), 4f);
        hero.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;

        // Dot row
        GameObject dotRow = createHorizontalContainer(hero, "DotRow", 6f, 20f);
        dotRow.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
        string[] dotColors = { "#E05585", "#F5C842", "#4FA3E0", "#3DBF8A", "#D45A30", "#9B6BDE" };
        foreach (string hex in dotColors)
        {
            GameObject dot = new GameObject("Dot");
            dot.transform.SetParent(dotRow.transform, false);
            Image img = dot.AddComponent<Image>();
            ColorUtility.TryParseHtmlString(hex, out Color c);
            img.color = c;
            RectTransform rt = dot.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(12f, 12f);
            // Make it a circle sprite — assign via sprite if available, else use default
            LayoutElement le = dot.AddComponent<LayoutElement>();
            le.preferredWidth  = 12f;
            le.preferredHeight = 12f;
            le.minWidth  = 12f;
            le.minHeight = 12f;
        }

        createText(hero, "GameTitle",    "Dot Drop",       28f, FontStyles.Bold,   COL_TEXT_PRIMARY, 40f);
        createText(hero, "GameSubtitle", "Sort · Clear · Win", 12f, FontStyles.Normal, COL_TEXT_MUTED, 20f);

        addSpacer(container, 8f);

        // ── Level badge ───────────────────────────────────────────────────────
        GameObject levelBadge = createRoundedPanel(container, "LevelBadge", COL_PANEL, 80f, 0f);
        HorizontalLayoutGroup badgeHLG = levelBadge.AddComponent<HorizontalLayoutGroup>();
        badgeHLG.padding = new RectOffset(16, 16, 12, 12);
        badgeHLG.spacing = 14f;
        badgeHLG.childAlignment = TextAnchor.MiddleLeft;
        badgeHLG.childControlWidth  = false;
        badgeHLG.childControlHeight = true;
        badgeHLG.childForceExpandWidth  = false;
        badgeHLG.childForceExpandHeight = false;

        // Left: level number stack
        GameObject levelNumStack = createVerticalContainer(levelBadge, "LevelNumStack",
            new RectOffset(0, 0, 0, 0), 2f);
        levelNumStack.GetComponent<LayoutElement>().minWidth = 44f;
        levelNumStack.GetComponent<LayoutElement>().flexibleWidth = 0f;
        createText(levelNumStack, "CurrentLevelLabel", "Current level", 11f, FontStyles.Normal, COL_TEXT_MUTED, 16f);
        createText(levelNumStack, "CurrentLevel",      "12",            18f, FontStyles.Bold,   COL_TEXT_PRIMARY, 26f);

        // Middle: progress bar + percent
        GameObject progressStack = createVerticalContainer(levelBadge, "ProgressStack",
            new RectOffset(0, 0, 0, 0), 4f);
        progressStack.GetComponent<LayoutElement>().flexibleWidth = 1f;

        GameObject progressHeader = createHorizontalContainer(progressStack, "ProgressHeader", 0f, 16f);
        progressHeader.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
        createText(progressHeader, "ProgressLabel", "Progress", 10f, FontStyles.Normal, COL_TEXT_MUTED, 16f);
        createFlexSpacer(progressHeader);
        createText(progressHeader, "ProgressPercent", "62%", 10f, FontStyles.Normal, COL_TEXT_MUTED, 16f);

        GameObject trackGO = new GameObject("ProgressTrack");
        trackGO.transform.SetParent(progressStack.transform, false);
        Image trackImg = trackGO.AddComponent<Image>();
        trackImg.color = COL_PANEL_BORDER;
        trackGO.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 6f);
        trackGO.AddComponent<LayoutElement>().preferredHeight = 6f;

        GameObject fillGO = new GameObject("ProgressFill");
        fillGO.transform.SetParent(trackGO.transform, false);
        Image fillImg = fillGO.AddComponent<Image>();
        fillImg.color    = COL_PURPLE;
        fillImg.type     = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillAmount = 0.62f;
        RectTransform fillRT = fillGO.GetComponent<RectTransform>();
        fillRT.anchorMin = Vector2.zero;
        fillRT.anchorMax = Vector2.one;
        fillRT.offsetMin = Vector2.zero;
        fillRT.offsetMax = Vector2.zero;

        // Right: mini stars
        GameObject starsGO = createHorizontalContainer(levelBadge, "LevelStars", 3f, 14f);
        starsGO.GetComponent<LayoutElement>().minWidth = 44f;
        starsGO.GetComponent<LayoutElement>().flexibleWidth = 0f;
        Image star0 = createImageSlot(starsGO, "LevelStar0", 12f, 12f, "star_filled");
        Image star1 = createImageSlot(starsGO, "LevelStar1", 12f, 12f, "star_filled");
        Image star2 = createImageSlot(starsGO, "LevelStar2", 12f, 12f, "star_empty");

        // ── Powerup shelf ─────────────────────────────────────────────────────
        addSpacer(container, 4f);
        GameObject puShelf = createHorizontalContainer(container, "PowerupShelf", 8f, 80f);
        puShelf.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
        puShelf.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;

        (GameObject bumperChip,   TMP_Text bumperCount)   = createPowerupChip(puShelf, "Bumper",   "powerup_bumper",   "×3", "Bumper");
        (GameObject wildcardChip, TMP_Text wildcardCount) = createPowerupChip(puShelf, "Wildcard", "powerup_wildcard", "×1", "Wildcard");
        (GameObject bombChip,     TMP_Text bombCount)     = createPowerupChip(puShelf, "Bomb",     "powerup_bomb",     "×2", "Bomb");
        (GameObject shopChip,     TMP_Text _shopText)     = createPowerupChip(puShelf, "ShopChip", "icon_shop",        "Shop", "Get more",
            COL_AD_BG, COL_PURPLE);
        Button shopButton = shopChip.AddComponent<Button>();

        // ── Buttons ───────────────────────────────────────────────────────────
        addSpacer(container, 4f);
        Button playButton     = createWideButton(container, "Play",     "Play",              COL_PURPLE,      COL_TEXT_PRIMARY, 56f);
        Button continueButton = createWideButton(container, "Continue", "Continue level 12", COL_PANEL,       COL_TEXT_PRIMARY, 48f, true);

        // ── Bottom nav ────────────────────────────────────────────────────────
        addSpacer(container, 8f);
        GameObject navDivider = new GameObject("NavDivider");
        navDivider.transform.SetParent(container.transform, false);
        navDivider.AddComponent<Image>().color = COL_DIVIDER;
        navDivider.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 1f);
        navDivider.AddComponent<LayoutElement>().preferredHeight = 1f;
        addSpacer(container, 8f);

        GameObject navRow = createHorizontalContainer(container, "BottomNav", 0f, 56f);
        navRow.GetComponent<HorizontalLayoutGroup>().childAlignment       = TextAnchor.MiddleCenter;
        navRow.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;

        Button navHome        = createNavItem(navRow, "NavHome",        "icon_nav_home",        "Home",         true);
        Button navLevels      = createNavItem(navRow, "NavLevels",      "icon_nav_levels",      "Levels",       false);
        Button navLeaderboard = createNavItem(navRow, "NavLeaderboard", "icon_nav_leaderboard", "Leaderboard",  false);
        Button navProfile     = createNavItem(navRow, "NavProfile",     "icon_nav_profile",     "Profile",      false);

        // ── GUIRef ────────────────────────────────────────────────────────────
        GUIRef guiRef = root.AddComponent<GUIRef>();
        guiRef.EditorAddText("Gold",            goldText);
        guiRef.EditorAddText("CurrentLevel",    levelBadge.GetComponentsInChildren<TMP_Text>()[1]);
        guiRef.EditorAddText("ProgressPercent", progressHeader.GetComponentsInChildren<TMP_Text>()[1]);
        guiRef.EditorAddText("ContinueLevel",   continueButton.GetComponentInChildren<TMP_Text>());
        guiRef.EditorAddText("BumperCount",     bumperCount);
        guiRef.EditorAddText("WildcardCount",   wildcardCount);
        guiRef.EditorAddText("BombCount",       bombCount);
        guiRef.EditorAddImage("ProgressFill",   fillImg);
        guiRef.EditorAddImage("LevelStar0",     star0);
        guiRef.EditorAddImage("LevelStar1",     star1);
        guiRef.EditorAddImage("LevelStar2",     star2);
        guiRef.EditorAddButton("Play",          playButton);
        guiRef.EditorAddButton("Continue",      continueButton);
        guiRef.EditorAddButton("Settings",      settingsBtn.GetComponent<Button>());
        guiRef.EditorAddButton("Shop",          shopButton);
        guiRef.EditorAddButton("NavHome",        navHome);
        guiRef.EditorAddButton("NavLevels",      navLevels);
        guiRef.EditorAddButton("NavLeaderboard", navLeaderboard);
        guiRef.EditorAddButton("NavProfile",     navProfile);

        root.AddComponent<MainMenuScreen>();

        savePrefab(root, "MainMenuScreen");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // LEVEL SELECT SCREEN
    // ─────────────────────────────────────────────────────────────────────────
    [MenuItem("DOD/UI/Build LevelSelectScreen Prefab")]
    public static void BuildLevelSelect()
    {
        ensureFolders();

        const int MAX_LEVELS  = 30;
        const int COLS        = 4;

        GameObject root = new GameObject("LevelSelectScreen");
        setupCanvas(root);

        createFullStretchImage(root, "Background", COL_BG);

        GameObject container = createVerticalContainer(root, "Container",
            new RectOffset(20, 20, 18, 20), 12f);

        // ── Top bar ───────────────────────────────────────────────────────────
        GameObject topBar = createHorizontalContainer(container, "TopBar", 0f, 44f);
        topBar.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
        createText(topBar, "ScreenTitle", "Levels", 16f, FontStyles.Bold, COL_TEXT_PRIMARY, 44f);
        createFlexSpacer(topBar);
        GameObject goldPill = createRoundedPanel(topBar, "GoldPill", COL_PANEL, 36f, 80f);
        goldPill.GetComponent<LayoutElement>().flexibleWidth = 0f;
        HorizontalLayoutGroup gpHLG = goldPill.AddComponent<HorizontalLayoutGroup>();
        gpHLG.padding   = new RectOffset(8, 12, 0, 0);
        gpHLG.spacing   = 5f;
        gpHLG.childAlignment = TextAnchor.MiddleLeft;
        gpHLG.childControlWidth  = false;
        gpHLG.childControlHeight = false;
        gpHLG.childForceExpandWidth  = false;
        gpHLG.childForceExpandHeight = false;
        createImageSlot(goldPill, "GoldCoinIconLS", 22f, 22f, "icon_gold_coin");
        TMP_Text goldTextLS = createText(goldPill, "Gold", "340", 14f, FontStyles.Bold, COL_GOLD, 36f);

        // ── Chapter 1 ─────────────────────────────────────────────────────────
        createText(container, "Chapter1Label", "Chapter 1 — Intro",
            11f, FontStyles.Normal, COL_TEXT_MUTED, 18f);

        GameObject grid1 = createGridContainer(container, "Grid1", COLS, 8f);

        // ── Chapter 2 ─────────────────────────────────────────────────────────
        createText(container, "Chapter2Label", "Chapter 2 — Strategy",
            11f, FontStyles.Normal, COL_TEXT_MUTED, 18f);

        GameObject grid2 = createGridContainer(container, "Grid2", COLS, 8f);

        // ── Build level cells ─────────────────────────────────────────────────
        GUIRef guiRef = root.AddComponent<GUIRef>();
        guiRef.EditorAddText("Gold",            goldTextLS);

        for (int i = 0; i < MAX_LEVELS; i++)
        {
            int levelNum     = i + 1;
            GameObject grid  = (levelNum <= 15) ? grid1 : grid2;

            // Cell root with button
            GameObject cell = new GameObject($"LevelCell_{levelNum}");
            cell.transform.SetParent(grid.transform, false);
            Image cellBg = cell.AddComponent<Image>();
            cellBg.sprite = loadSprite("level_cell_normal");
            cellBg.color  = Color.white;
            cellBg.type   = Image.Type.Sliced;
            RectTransform cellRT = cell.GetComponent<RectTransform>();
            cellRT.sizeDelta = new Vector2(0f, 64f);
            cell.AddComponent<LayoutElement>().preferredHeight = 64f;
            Button cellBtn = cell.AddComponent<Button>();

            // Vertical layout inside cell
            VerticalLayoutGroup cellVLG = cell.AddComponent<VerticalLayoutGroup>();
            cellVLG.childAlignment       = TextAnchor.MiddleCenter;
            cellVLG.padding              = new RectOffset(4, 4, 6, 6);
            cellVLG.spacing              = 3f;
            cellVLG.childControlWidth    = true;
            cellVLG.childControlHeight   = false;
            cellVLG.childForceExpandWidth  = true;
            cellVLG.childForceExpandHeight = false;

            // Lock icon (hidden by default for unlocked levels)
            GameObject lockGO = new GameObject($"LevelLock_{levelNum}");
            lockGO.transform.SetParent(cell.transform, false);
            Image lockImg = lockGO.AddComponent<Image>();
            lockImg.sprite = loadSprite("icon_lock");
            lockImg.color  = COL_TEXT_MUTED;
            lockGO.GetComponent<RectTransform>().sizeDelta = new Vector2(20f, 20f);
            lockGO.AddComponent<LayoutElement>().preferredHeight = 20f;
            lockGO.SetActive(false);

            // Level number
            TMP_Text numText = createText(cell, $"LevelNum_{levelNum}",
                levelNum.ToString(), 13f, FontStyles.Bold, COL_TEXT_PRIMARY, 18f);
            numText.alignment = TextAlignmentOptions.Center;

            // Stars row
            GameObject starsRow = createHorizontalContainer(cell, $"StarsRow_{levelNum}", 2f, 10f);
            starsRow.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            starsRow.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            Image s0 = createImageSlot(starsRow, $"LevelStar_{levelNum}_0", 9f, 9f, "star_filled");
            Image s1 = createImageSlot(starsRow, $"LevelStar_{levelNum}_1", 9f, 9f, "star_empty");
            Image s2 = createImageSlot(starsRow, $"LevelStar_{levelNum}_2", 9f, 9f, "star_empty");

            // Register all refs
            guiRef.EditorAddGO($"LevelCell_{levelNum}",    cell);
            guiRef.EditorAddText($"LevelNum_{levelNum}",   numText);
            guiRef.EditorAddGO($"LevelLock_{levelNum}",    lockGO);
            guiRef.EditorAddImage($"LevelCellBg_{levelNum}", cellBg);
            guiRef.EditorAddImage($"LevelStar_{levelNum}_0", s0);
            guiRef.EditorAddImage($"LevelStar_{levelNum}_1", s1);
            guiRef.EditorAddImage($"LevelStar_{levelNum}_2", s2);
        }

        // ── Bottom nav ────────────────────────────────────────────────────────
        addSpacer(container, 8f);
        GameObject navDivLS = new GameObject("NavDivider");
        navDivLS.transform.SetParent(container.transform, false);
        navDivLS.AddComponent<Image>().color = COL_DIVIDER;
        navDivLS.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 1f);
        navDivLS.AddComponent<LayoutElement>().preferredHeight = 1f;
        addSpacer(container, 8f);

        GameObject navRowLS = createHorizontalContainer(container, "BottomNav", 0f, 56f);
        navRowLS.GetComponent<HorizontalLayoutGroup>().childAlignment        = TextAnchor.MiddleCenter;
        navRowLS.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;

        Button navHomeLS        = createNavItem(navRowLS, "NavHome",        "icon_nav_home",        "Home",        false);
        Button navLevelsLS      = createNavItem(navRowLS, "NavLevels",      "icon_nav_levels",      "Levels",      true);
        Button navLeaderboardLS = createNavItem(navRowLS, "NavLeaderboard", "icon_nav_leaderboard", "Leaderboard", false);
        Button navProfileLS     = createNavItem(navRowLS, "NavProfile",     "icon_nav_profile",     "Profile",     false);

        guiRef.EditorAddButton("NavHome",        navHomeLS);
        guiRef.EditorAddButton("NavLeaderboard", navLeaderboardLS);
        guiRef.EditorAddButton("NavProfile",     navProfileLS);

        root.AddComponent<LevelSelectScreen>();

        savePrefab(root, "LevelSelectScreen");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Shared helpers
    // ─────────────────────────────────────────────────────────────────────────

    static void ensureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Resources/UI"))
            AssetDatabase.CreateFolder("Assets/Resources", "UI");
    }

    static void setupCanvas(GameObject root)
    {
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode  = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5;
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode          = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution  = new Vector2(390f, 844f);
        scaler.screenMatchMode      = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight   = 0.5f;
        root.AddComponent<GraphicRaycaster>();
    }

    static void savePrefab(GameObject root, string name)
    {
        string path = PREFAB_DIR + name + ".prefab";
        bool success;
        PrefabUtility.SaveAsPrefabAsset(root, path, out success);
        GameObject.DestroyImmediate(root);
        if (success) Debug.Log($"[MainMenuScreenBuilder] Saved {path}");
        else         Debug.LogError($"[MainMenuScreenBuilder] Failed to save {path}");
        AssetDatabase.Refresh();
    }

    static GameObject createFullStretchImage(GameObject parent, string name, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        go.AddComponent<Image>().color = color;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return go;
    }

    static GameObject createVerticalContainer(GameObject parent, string name,
        RectOffset padding, float spacing)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        VerticalLayoutGroup vlg = go.AddComponent<VerticalLayoutGroup>();
        vlg.padding              = padding;
        vlg.spacing              = spacing;
        vlg.childAlignment       = TextAnchor.UpperCenter;
        vlg.childControlWidth    = true;
        vlg.childControlHeight   = false;
        vlg.childForceExpandWidth  = true;
        vlg.childForceExpandHeight = false;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return go;
    }

    static GameObject createHorizontalContainer(GameObject parent, string name,
        float spacing, float height)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        HorizontalLayoutGroup hlg = go.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing              = spacing;
        hlg.childAlignment       = TextAnchor.MiddleLeft;
        hlg.childControlWidth    = false;
        hlg.childControlHeight   = true;
        hlg.childForceExpandWidth  = false;
        hlg.childForceExpandHeight = false;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(0f, height);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.flexibleWidth   = 1f;
        return go;
    }

    static GameObject createGridContainer(GameObject parent, string name, int cols, float spacing)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        GridLayoutGroup glg = go.AddComponent<GridLayoutGroup>();
        glg.constraint      = GridLayoutGroup.Constraint.FixedColumnCount;
        glg.constraintCount = cols;
        glg.cellSize        = new Vector2(60f, 64f);
        glg.spacing         = new Vector2(spacing, spacing);
        glg.childAlignment  = TextAnchor.UpperLeft;
        ContentSizeFitter csf = go.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        go.AddComponent<LayoutElement>().flexibleWidth = 1f;
        return go;
    }

    static GameObject createRoundedPanel(GameObject parent, string name,
        Color color, float height, float minWidth)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        Image img = go.AddComponent<Image>();
        img.color = color;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(0f, height);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        if (minWidth > 0f) le.minWidth = minWidth;
        le.flexibleWidth   = 1f;
        return go;
    }

    static TMP_Text createText(GameObject parent, string name, string content,
        float size, FontStyles style, Color color, float height)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        TMP_Text t = go.AddComponent<TextMeshProUGUI>();
        t.text      = content;
        t.fontSize  = size;
        t.fontStyle = style;
        t.color     = color;
        t.alignment = TextAlignmentOptions.Left;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(0f, height);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.flexibleWidth   = 1f;
        return t;
    }

    static Image createImageSlot(GameObject parent, string name,
        float w, float h, string spriteName = "")
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        Image img = go.AddComponent<Image>();
        img.color = Color.white;
        if (!string.IsNullOrEmpty(spriteName)) img.sprite = loadSprite(spriteName);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(w, h);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredWidth  = w; le.minWidth  = w;
        le.preferredHeight = h; le.minHeight = h;
        return img;
    }

    static GameObject createSquareButton(GameObject parent, string name,
        float size, Color bgColor, string spriteName = "")
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        Image bg = go.AddComponent<Image>();
        bg.color = bgColor;
        Button btn = go.AddComponent<Button>();
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(size, size);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredWidth  = size; le.minWidth  = size;
        le.preferredHeight = size; le.minHeight = size;
        le.flexibleWidth = 0f;
        if (!string.IsNullOrEmpty(spriteName))
        {
            GameObject iconGO = new GameObject("Icon");
            iconGO.transform.SetParent(go.transform, false);
            Image icon = iconGO.AddComponent<Image>();
            icon.sprite = loadSprite(spriteName);
            icon.color  = Color.white;
            RectTransform irt = iconGO.GetComponent<RectTransform>();
            irt.anchorMin = new Vector2(0.15f, 0.15f);
            irt.anchorMax = new Vector2(0.85f, 0.85f);
            irt.offsetMin = Vector2.zero;
            irt.offsetMax = Vector2.zero;
        }
        return go;
    }

    static Button createWideButton(GameObject parent, string name, string label,
        Color bgColor, Color textColor, float height, bool outline = false)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        Image img = go.AddComponent<Image>();
        img.color = bgColor;
        Button btn = go.AddComponent<Button>();
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(0f, height);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.flexibleWidth   = 1f;
        if (outline)
        {
            Outline o = go.AddComponent<Outline>();
            o.effectColor    = COL_PANEL_BORDER;
            o.effectDistance = new Vector2(1f, -1f);
        }
        TMP_Text t = createText(go, "Label", label, 16f, FontStyles.Bold, textColor, height);
        t.alignment = TextAlignmentOptions.Center;
        RectTransform trt = t.gameObject.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
        return btn;
    }

    static (GameObject chip, TMP_Text countText) createPowerupChip(
        GameObject parent, string name, string spriteName,
        string countStr, string labelStr,
        Color? bgColor = null, Color? accentColor = null)
    {
        Color bg     = bgColor     ?? COL_PANEL;
        Color accent = accentColor ?? COL_TEXT_MUTED;

        GameObject chip = new GameObject($"Chip_{name}");
        chip.transform.SetParent(parent.transform, false);
        chip.AddComponent<Image>().color = bg;
        VerticalLayoutGroup vlg = chip.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment        = TextAnchor.MiddleCenter;
        vlg.padding               = new RectOffset(6, 6, 8, 8);
        vlg.spacing               = 3f;
        vlg.childControlWidth     = true;
        vlg.childControlHeight    = false;
        vlg.childForceExpandWidth = true;
        LayoutElement le = chip.AddComponent<LayoutElement>();
        le.flexibleWidth   = 1f;
        le.preferredHeight = 80f;

        createImageSlot(chip, $"{name}Icon", 26f, 26f, spriteName);
        TMP_Text countText = createText(chip, $"{name}Count", countStr, 11f, FontStyles.Bold,   accent, 14f);
        countText.alignment = TextAlignmentOptions.Center;
        TMP_Text labelText  = createText(chip, $"{name}Label", labelStr, 10f, FontStyles.Normal, accent, 12f);
        labelText.alignment = TextAlignmentOptions.Center;

        return (chip, countText);
    }

    static Button createNavItem(GameObject parent, string name,
        string spriteName, string label, bool isActive)
    {
        Color iconColor = isActive ? COL_PURPLE : COL_TEXT_MUTED;
        Color textColor = isActive ? COL_PURPLE : COL_TEXT_MUTED;
        Color iconBg    = isActive ? COL_AD_BG  : COL_TRANSPARENT;

        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        go.AddComponent<Image>().color = COL_TRANSPARENT;
        Button btn = go.AddComponent<Button>();
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(0f, 56f);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = 56f;
        le.flexibleWidth   = 1f;

        VerticalLayoutGroup vlg = go.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment        = TextAnchor.MiddleCenter;
        vlg.padding               = new RectOffset(0, 0, 4, 4);
        vlg.spacing               = 3f;
        vlg.childControlWidth     = false;
        vlg.childControlHeight    = false;
        vlg.childForceExpandWidth = false;

        // Icon container
        GameObject iconWrap = new GameObject("IconWrap");
        iconWrap.transform.SetParent(go.transform, false);
        Image iconBgImg = iconWrap.AddComponent<Image>();
        iconBgImg.color = iconBg;
        RectTransform iwr = iconWrap.GetComponent<RectTransform>();
        iwr.sizeDelta = new Vector2(32f, 32f);
        LayoutElement iwle = iconWrap.AddComponent<LayoutElement>();
        iwle.preferredWidth = 32f; iwle.preferredHeight = 32f;

        GameObject iconGO = new GameObject("Icon");
        iconGO.transform.SetParent(iconWrap.transform, false);
        Image iconImg = iconGO.AddComponent<Image>();
        iconImg.sprite = loadSprite(spriteName);
        iconImg.color  = iconColor;
        RectTransform irt = iconGO.GetComponent<RectTransform>();
        irt.anchorMin = new Vector2(0.1f, 0.1f);
        irt.anchorMax = new Vector2(0.9f, 0.9f);
        irt.offsetMin = Vector2.zero;
        irt.offsetMax = Vector2.zero;

        // Label
        TMP_Text t = createText(go, "NavLabel", label, 10f, FontStyles.Normal, textColor, 14f);
        t.alignment = TextAlignmentOptions.Center;

        return btn;
    }

    static void createFlexSpacer(GameObject parent)
    {
        GameObject spacer = new GameObject("FlexSpacer");
        spacer.transform.SetParent(parent.transform, false);
        spacer.AddComponent<LayoutElement>().flexibleWidth = 1f;
        spacer.GetComponent<RectTransform>().sizeDelta = Vector2.zero;
    }

    static void addSpacer(GameObject parent, float height)
    {
        GameObject spacer = new GameObject("Spacer");
        spacer.transform.SetParent(parent.transform, false);
        LayoutElement le = spacer.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.flexibleWidth   = 1f;
    }

    static Sprite loadSprite(string name)
    {
        string path   = SPRITE_PATH + name + ".png";
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
            Debug.LogWarning($"[MainMenuScreenBuilder] Sprite not found: {path}. Assign manually.");
        return sprite;
    }
}
#endif
