#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

public static class MainMenuScreenBuilder
{
    const string PREFAB_DIR  = "Assets/Resources/UI/";
    const string SPRITE_PATH = "Assets/Sprites/UI/MainMenu/";

    // ── Colors ────────────────────────────────────────────────────────────────
    static readonly Color COL_BG           = new Color(0.102f, 0.102f, 0.180f, 1f);
    static readonly Color COL_PANEL        = new Color(0.145f, 0.145f, 0.251f, 1f);
    static readonly Color COL_PANEL_BORDER = new Color(0.227f, 0.227f, 0.361f, 1f);
    static readonly Color COL_AD_BG        = new Color(0.165f, 0.165f, 0.314f, 1f);
    static readonly Color COL_TEXT_PRIMARY = new Color(0.933f, 0.933f, 0.973f, 1f);
    static readonly Color COL_TEXT_MUTED   = new Color(0.608f, 0.608f, 0.769f, 1f);
    static readonly Color COL_GOLD         = new Color(0.961f, 0.784f, 0.259f, 1f);
    static readonly Color COL_PURPLE       = new Color(0.482f, 0.361f, 0.961f, 1f);
    static readonly Color COL_TRANSPARENT  = new Color(0f, 0f, 0f, 0f);
    static readonly Color COL_DIVIDER      = new Color(0.145f, 0.145f, 0.251f, 1f);

    [MenuItem("DOD/UI/Build All Menu Prefabs")]
    public static void BuildAll()
    {
        BuildMainMenu();
        BuildLevelSelect();
        LevelCompleteScreenBuilder.Build();
        GameHUDBuilder.Build();
        StuckScreenBuilder.Build();
        ShopScreenBuilder.Build();
        SettingsScreenBuilder.Build();
        PurchaseSuccessPopupBuilder.Build();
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

        createFullStretchImage(root, "Background", COL_BG);
        GameObject safeArea = createSafeArea(root);

        // ── Top bar (anchored to top of safe area, full width) ──────────────
        GameObject topBar = createAnchoredBar(safeArea, "TopBar", true, 100f, 44f);
        topBar.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;

        // Gold pill
        GameObject goldPill = createRoundedPanel(topBar, "GoldPill", COL_PANEL, 100f, 220f);
        HorizontalLayoutGroup gpHLG = goldPill.AddComponent<HorizontalLayoutGroup>();
        gpHLG.padding = new RectOffset(22, 33, 0, 0);
        gpHLG.spacing = 14f;
        gpHLG.childAlignment       = TextAnchor.MiddleLeft;
        gpHLG.childControlWidth    = true;
        gpHLG.childControlHeight   = true;
        gpHLG.childForceExpandWidth  = false;
        gpHLG.childForceExpandHeight = false;
        goldPill.GetComponent<LayoutElement>().flexibleWidth = 0f;

        createImageSlot(goldPill, "GoldCoinIcon", 60f, 60f, "icon_gold_coin");
        TMP_Text goldText = createText(goldPill, "Gold", "340", 40f, FontStyles.Bold, COL_GOLD, 100f);

        createFlexSpacer(topBar);

        GameObject settingsBtn = createSquareButton(topBar, "Settings", 100f, COL_PANEL, "icon_settings");

        // ── Content container (between top bar and bottom nav) ──────────────
        GameObject container = new GameObject("Container");
        container.transform.SetParent(safeArea.transform, false);
        RectTransform containerRT = container.AddComponent<RectTransform>();
        containerRT.anchorMin = new Vector2(0f, 0f);
        containerRT.anchorMax = new Vector2(1f, 1f);
        containerRT.offsetMin = new Vector2(0f, 32f);   // small bottom margin
        containerRT.offsetMax = new Vector2(0f, -150f);  // below top bar

        VerticalLayoutGroup vlg = container.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment       = TextAnchor.UpperCenter;
        vlg.spacing              = 36f;
        vlg.padding              = new RectOffset(55, 55, 32, 32);
        vlg.childControlWidth    = true;
        vlg.childControlHeight   = false;
        vlg.childForceExpandWidth  = true;
        vlg.childForceExpandHeight = false;

        // ── Hero ────────────────────────────────────────────────────────────
        GameObject hero = createVerticalContainer(container, "Hero", new RectOffset(0, 0, 0, 0), 12f);
        hero.GetComponent<LayoutElement>().preferredHeight = 258f;
        hero.GetComponent<LayoutElement>().minHeight = 258f;
        hero.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 258f);
        hero.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;

        GameObject dotRow = createHorizontalContainer(hero, "DotRow", 17f, 56f);
        dotRow.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
        Sprite circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Circle.png");
        string[] dotColors = { "#E05585", "#F5C842", "#4FA3E0", "#3DBF8A", "#D45A30", "#9B6BDE" };
        foreach (string hex in dotColors)
        {
            GameObject dot = new GameObject("Dot");
            dot.transform.SetParent(dotRow.transform, false);
            Image img = dot.AddComponent<Image>();
            if (circleSprite != null) img.sprite = circleSprite;
            ColorUtility.TryParseHtmlString(hex, out Color c);
            img.color = c;
            dot.GetComponent<RectTransform>().sizeDelta = new Vector2(33f, 33f);
            LayoutElement le = dot.AddComponent<LayoutElement>();
            le.preferredWidth = 33f; le.preferredHeight = 33f;
            le.minWidth = 33f; le.minHeight = 33f;
        }

        TMP_Text titleText = createText(hero, "GameTitle",    "Dot Circuit",      95f, FontStyles.Bold,   COL_TEXT_PRIMARY, 130f);
        titleText.alignment = TextAlignmentOptions.Center;
        TMP_Text subtitleText = createText(hero, "GameSubtitle", "Sort · Clear · Win",  33f, FontStyles.Normal, COL_TEXT_MUTED,   56f);
        subtitleText.alignment = TextAlignmentOptions.Center;

        addSpacer(container, 32f);

        // ── Level badge ─────────────────────────────────────────────────────
        GameObject levelBadge = createRoundedPanel(container, "LevelBadge", COL_PANEL, 220f, 0f);
        HorizontalLayoutGroup badgeHLG = levelBadge.AddComponent<HorizontalLayoutGroup>();
        badgeHLG.padding               = new RectOffset(44, 44, 33, 33);
        badgeHLG.spacing               = 39f;
        badgeHLG.childAlignment        = TextAnchor.MiddleLeft;
        badgeHLG.childControlWidth     = true;
        badgeHLG.childControlHeight    = true;
        badgeHLG.childForceExpandWidth = false;
        badgeHLG.childForceExpandHeight = false;

        // Left: level number stack
        GameObject levelNumStack = createVerticalContainer(levelBadge, "LevelNumStack",
            new RectOffset(0, 0, 0, 0), 6f);
        levelNumStack.GetComponent<LayoutElement>().minWidth = 200f;
        levelNumStack.GetComponent<LayoutElement>().preferredWidth = 200f;
        levelNumStack.GetComponent<LayoutElement>().flexibleWidth = 0f;
        createText(levelNumStack, "CurrentLevelLabel", "Current level", 30f, FontStyles.Normal, COL_TEXT_MUTED, 44f);
        createText(levelNumStack, "CurrentLevel",      "1",             50f, FontStyles.Bold,   COL_TEXT_PRIMARY, 72f);

        // Middle: progress bar + percent
        GameObject progressStack = createVerticalContainer(levelBadge, "ProgressStack",
            new RectOffset(0, 0, 0, 0), 12f);
        progressStack.GetComponent<LayoutElement>().flexibleWidth = 1f;

        GameObject progressHeader = createHorizontalContainer(progressStack, "ProgressHeader", 0f, 44f);
        progressHeader.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
        createText(progressHeader, "ProgressLabel",   "Progress", 28f, FontStyles.Normal, COL_TEXT_MUTED, 44f);
        createFlexSpacer(progressHeader);
        createText(progressHeader, "ProgressPercent", "0%",       28f, FontStyles.Normal, COL_TEXT_MUTED, 44f);

        GameObject trackGO = new GameObject("ProgressTrack");
        trackGO.transform.SetParent(progressStack.transform, false);
        trackGO.AddComponent<Image>().color = COL_PANEL_BORDER;
        trackGO.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 17f);
        trackGO.AddComponent<LayoutElement>().preferredHeight = 17f;

        GameObject fillGO = new GameObject("ProgressFill");
        fillGO.transform.SetParent(trackGO.transform, false);
        Image fillImg = fillGO.AddComponent<Image>();
        fillImg.color      = COL_PURPLE;
        // Use anchors to control width instead of fillAmount (which needs a sprite)
        RectTransform fillRT = fillGO.GetComponent<RectTransform>();
        fillRT.anchorMin = Vector2.zero;
        fillRT.anchorMax = new Vector2(0f, 1f);  // start at zero width
        fillRT.offsetMin = Vector2.zero;
        fillRT.offsetMax = Vector2.zero;

        // Right: mini stars
        GameObject starsGO = createHorizontalContainer(levelBadge, "LevelStars", 8f, 39f);
        starsGO.GetComponent<LayoutElement>().minWidth = 130f;
        starsGO.GetComponent<LayoutElement>().preferredWidth = 130f;
        starsGO.GetComponent<LayoutElement>().flexibleWidth = 0f;
        Image star0 = createImageSlot(starsGO, "LevelStar0", 33f, 33f, "star_empty");
        Image star1 = createImageSlot(starsGO, "LevelStar1", 33f, 33f, "star_empty");
        Image star2 = createImageSlot(starsGO, "LevelStar2", 33f, 33f, "star_empty");

        // ── Powerup shelf ───────────────────────────────────────────────────
        addSpacer(container, 32f);
        GameObject puShelf = new GameObject("PowerupShelf");
        puShelf.transform.SetParent(container.transform, false);
        GridLayoutGroup puGrid = puShelf.AddComponent<GridLayoutGroup>();
        puGrid.constraint      = GridLayoutGroup.Constraint.FixedColumnCount;
        puGrid.constraintCount = 4;
        puGrid.cellSize        = new Vector2(220f, 220f);
        puGrid.spacing         = new Vector2(22f, 0f);
        puGrid.childAlignment  = TextAnchor.MiddleCenter;
        puShelf.AddComponent<LayoutElement>().flexibleWidth = 1f;
        puShelf.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        (GameObject bumperChip,   TMP_Text bumperCount)   = createPowerupChip(puShelf, "Bumper",   "powerup_bumper",   "×0", "Bumper");
        (GameObject wildcardChip, TMP_Text wildcardCount) = createPowerupChip(puShelf, "Wildcard", "powerup_wildcard", "×0", "Wildcard");
        (GameObject bombChip,     TMP_Text bombCount)     = createPowerupChip(puShelf, "Bomb",     "powerup_bomb",     "×0", "Bomb");
        (GameObject shopChip,     TMP_Text _shopText)     = createPowerupChip(puShelf, "ShopChip", "icon_shop",        "Shop", "Get more",
            COL_AD_BG, COL_PURPLE);
        Button shopButton = shopChip.AddComponent<Button>();

        // ── Buttons ─────────────────────────────────────────────────────────
        addSpacer(container, 32f);
        Button playButton     = createWideButton(container, "Play",     "Play",              COL_PURPLE, COL_TEXT_PRIMARY, 155f);
        Button continueButton = createWideButton(container, "Continue", "Choose level",      COL_PANEL,  COL_TEXT_PRIMARY, 133f, true);

        // ── GUIRef ──────────────────────────────────────────────────────────
        GUIRef guiRef = root.AddComponent<GUIRef>();
        guiRef.EditorAddText("Gold",            goldText);
        guiRef.EditorAddText("CurrentLevel",    levelNumStack.GetComponentsInChildren<TMP_Text>()[1]);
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

        MainMenuScreen mms = root.AddComponent<MainMenuScreen>();
        // Assign star sprites via SerializedObject
        var mmsSO = new SerializedObject(mms);
        mmsSO.FindProperty("m_starFilledSprite").objectReferenceValue = loadSprite("star_filled");
        mmsSO.FindProperty("m_starEmptySprite").objectReferenceValue = loadSprite("star_empty");
        mmsSO.ApplyModifiedProperties();
        savePrefab(root, "MainMenuScreen");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // LEVEL SELECT SCREEN
    // ─────────────────────────────────────────────────────────────────────────
    [MenuItem("DOD/UI/Build LevelSelectScreen Prefab")]
    public static void BuildLevelSelect()
    {
        ensureFolders();

        const int MAX_LEVELS = 30;
        const int COLS       = 5;

        GameObject root = new GameObject("LevelSelectScreen");
        setupCanvas(root);

        createFullStretchImage(root, "Background", COL_BG);
        GameObject safeAreaLS = createSafeArea(root);

        // ── Top bar (anchored to top of safe area, full width) ──────────────
        GameObject topBarLS = createAnchoredBar(safeAreaLS, "TopBar", true, 100f, 44f);
        topBarLS.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;

        // Gold pill (left side)
        GameObject goldPill = createRoundedPanel(topBarLS, "GoldPill", COL_PANEL, 100f, 220f);
        goldPill.GetComponent<LayoutElement>().flexibleWidth = 0f;
        HorizontalLayoutGroup gpHLG = goldPill.AddComponent<HorizontalLayoutGroup>();
        gpHLG.padding   = new RectOffset(22, 33, 0, 0);
        gpHLG.spacing   = 14f;
        gpHLG.childAlignment       = TextAnchor.MiddleLeft;
        gpHLG.childControlWidth    = true;
        gpHLG.childControlHeight   = true;
        gpHLG.childForceExpandWidth  = false;
        gpHLG.childForceExpandHeight = false;
        createImageSlot(goldPill, "GoldCoinIconLS", 60f, 60f, "icon_gold_coin");
        TMP_Text goldTextLS = createText(goldPill, "Gold", "0", 40f, FontStyles.Bold, COL_GOLD, 100f);

        createFlexSpacer(topBarLS);
        TMP_Text lsTitle = createText(topBarLS, "ScreenTitle", "Levels", 44f, FontStyles.Bold, COL_TEXT_PRIMARY, 100f);
        lsTitle.alignment = TextAlignmentOptions.Center;
        createFlexSpacer(topBarLS);

        // Close button (right side)
        GameObject closeBtn = new GameObject("NavHome");
        closeBtn.transform.SetParent(topBarLS.transform, false);
        closeBtn.AddComponent<Image>().color = COL_PANEL;
        Button backBtnComp = closeBtn.AddComponent<Button>();
        closeBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(100f, 100f);
        LayoutElement closeLE = closeBtn.AddComponent<LayoutElement>();
        closeLE.preferredWidth = 100f; closeLE.minWidth = 100f;
        closeLE.preferredHeight = 100f; closeLE.flexibleWidth = 0f;
        TMP_Text closeText = createText(closeBtn, "Label", "X", 44f, FontStyles.Bold, COL_TEXT_PRIMARY, 100f);
        closeText.alignment = TextAlignmentOptions.Center;
        stretchFull(closeText.gameObject);

        // ── Content container (between top bar and bottom) ──────────────────
        GameObject container = new GameObject("Container");
        container.transform.SetParent(safeAreaLS.transform, false);
        RectTransform containerRT = container.AddComponent<RectTransform>();
        containerRT.anchorMin = new Vector2(0f, 0f);
        containerRT.anchorMax = new Vector2(1f, 1f);
        containerRT.offsetMin = new Vector2(0f, 32f);
        containerRT.offsetMax = new Vector2(0f, -200f);  // clear top bar (100+44+56 buffer)

        VerticalLayoutGroup vlgLS = container.AddComponent<VerticalLayoutGroup>();
        vlgLS.childAlignment       = TextAnchor.UpperCenter;
        vlgLS.spacing              = 0f;
        vlgLS.padding              = new RectOffset(55, 55, 16, 32);
        vlgLS.childControlWidth    = true;
        vlgLS.childControlHeight   = true;
        vlgLS.childForceExpandWidth  = true;
        vlgLS.childForceExpandHeight = false;

        // ── Chapter 1 ───────────────────────────────────────────────────────
        createText(container, "Chapter1Label", "Chapter 1 — Intro",
            30f, FontStyles.Normal, COL_TEXT_MUTED, 44f);
        addSpacer(container, 12f);
        GameObject grid1 = createGridContainer(container, "Grid1", COLS, 22f);

        addSpacer(container, 36f);
        // ── Chapter 2 ───────────────────────────────────────────────────────
        createText(container, "Chapter2Label", "Chapter 2 — Strategy",
            30f, FontStyles.Normal, COL_TEXT_MUTED, 44f);
        addSpacer(container, 12f);
        GameObject grid2 = createGridContainer(container, "Grid2", COLS, 22f);

        // ── Build level cells ───────────────────────────────────────────────
        GUIRef guiRef = root.AddComponent<GUIRef>();
        guiRef.EditorAddText("Gold", goldTextLS);

        for (int i = 0; i < MAX_LEVELS; i++)
        {
            int levelNum    = i + 1;
            GameObject grid = (levelNum <= 15) ? grid1 : grid2;

            GameObject cell = new GameObject($"LevelCell_{levelNum}");
            cell.transform.SetParent(grid.transform, false);
            Image cellBg = cell.AddComponent<Image>();
            cellBg.sprite = loadSprite("level_cell_normal");
            cellBg.color  = Color.white;
            cellBg.type   = Image.Type.Sliced;
            cell.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 178f);
            cell.AddComponent<LayoutElement>().preferredHeight = 178f;
            cell.AddComponent<Button>();

            VerticalLayoutGroup cellVLG = cell.AddComponent<VerticalLayoutGroup>();
            cellVLG.childAlignment       = TextAnchor.MiddleCenter;
            cellVLG.padding              = new RectOffset(11, 11, 17, 17);
            cellVLG.spacing              = 8f;
            cellVLG.childControlWidth    = true;
            cellVLG.childControlHeight   = false;
            cellVLG.childForceExpandWidth  = true;
            cellVLG.childForceExpandHeight = false;

            // Lock icon
            GameObject lockGO = new GameObject($"LevelLock_{levelNum}");
            lockGO.transform.SetParent(cell.transform, false);
            Image lockImg = lockGO.AddComponent<Image>();
            lockImg.sprite = loadSprite("icon_lock");
            lockImg.color = COL_TEXT_MUTED;
            lockImg.preserveAspect = true;
            lockGO.GetComponent<RectTransform>().sizeDelta = new Vector2(30f, 30f);
            LayoutElement lockLE = lockGO.AddComponent<LayoutElement>();
            lockLE.preferredHeight = 30f;
            lockLE.preferredWidth = 30f;
            lockLE.minWidth = 30f;
            lockLE.flexibleWidth = 0f;
            lockGO.SetActive(false);

            // Level number
            TMP_Text numText = createText(cell, $"LevelNum_{levelNum}",
                levelNum.ToString(), 36f, FontStyles.Bold, COL_TEXT_PRIMARY, 50f);
            numText.alignment = TextAlignmentOptions.Center;

            // Stars row
            GameObject starsRow = createHorizontalContainer(cell, $"StarsRow_{levelNum}", 6f, 28f);
            starsRow.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            starsRow.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            Image s0 = createImageSlot(starsRow, $"LevelStar_{levelNum}_0", 25f, 25f, "star_filled");
            Image s1 = createImageSlot(starsRow, $"LevelStar_{levelNum}_1", 25f, 25f, "star_empty");
            Image s2 = createImageSlot(starsRow, $"LevelStar_{levelNum}_2", 25f, 25f, "star_empty");

            guiRef.EditorAddGO($"LevelCell_{levelNum}",       cell);
            guiRef.EditorAddText($"LevelNum_{levelNum}",      numText);
            guiRef.EditorAddGO($"LevelLock_{levelNum}",       lockGO);
            guiRef.EditorAddImage($"LevelCellBg_{levelNum}",  cellBg);
            guiRef.EditorAddImage($"LevelStar_{levelNum}_0",  s0);
            guiRef.EditorAddImage($"LevelStar_{levelNum}_1",  s1);
            guiRef.EditorAddImage($"LevelStar_{levelNum}_2",  s2);
        }

        guiRef.EditorAddButton("NavHome", backBtnComp);

        LevelSelectScreen lss = root.AddComponent<LevelSelectScreen>();
        var lssSO = new SerializedObject(lss);
        lssSO.FindProperty("m_starFilledSprite").objectReferenceValue = loadSprite("star_filled");
        lssSO.FindProperty("m_starEmptySprite").objectReferenceValue = loadSprite("star_empty");
        lssSO.FindProperty("m_cellNormalSprite").objectReferenceValue = loadSprite("level_cell_normal");
        lssSO.FindProperty("m_cellCurrentSprite").objectReferenceValue = loadSprite("level_cell_current");
        lssSO.FindProperty("m_lockSprite").objectReferenceValue = loadSprite("icon_lock");
        lssSO.ApplyModifiedProperties();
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

    static GameObject createAnchoredBar(GameObject root, string name,
        bool anchorTop, float height, float margin)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(root.transform, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        if (anchorTop)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot     = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(margin, -height - margin);
            rt.offsetMax = new Vector2(-margin, -margin);
        }
        else
        {
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot     = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(margin, margin);
            rt.offsetMax = new Vector2(-margin, height + margin);
        }
        HorizontalLayoutGroup hlg = go.AddComponent<HorizontalLayoutGroup>();
        hlg.childControlWidth    = true;
        hlg.childControlHeight   = true;
        hlg.childForceExpandWidth  = false;
        hlg.childForceExpandHeight = false;
        hlg.spacing = 0f;
        return go;
    }

    /// <summary>Creates a SafeArea panel as child of root. All content should be parented to this.</summary>
    static GameObject createSafeArea(GameObject root)
    {
        GameObject safeArea = new GameObject("SafeArea");
        safeArea.transform.SetParent(root.transform, false);
        RectTransform rt = safeArea.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        safeArea.AddComponent<SafeAreaHandler>();
        return safeArea;
    }

    static void setupCanvas(GameObject root)
    {
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode  = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5;
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode     = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight  = 0.5f;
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
        stretchFull(go);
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
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.flexibleWidth = 1f;
        return go;
    }

    static void stretchFull(GameObject go)
    {
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static GameObject createHorizontalContainer(GameObject parent, string name,
        float spacing, float height)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        HorizontalLayoutGroup hlg = go.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing              = spacing;
        hlg.childAlignment       = TextAnchor.MiddleLeft;
        hlg.childControlWidth    = true;
        hlg.childControlHeight   = true;
        hlg.childForceExpandWidth  = false;
        hlg.childForceExpandHeight = false;
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, height);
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
        glg.cellSize        = new Vector2(166f, 178f);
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
        go.AddComponent<Image>().color = color;
        float w = minWidth > 0f ? minWidth : 0f;
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(w, height);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        if (minWidth > 0f) { le.minWidth = minWidth; le.preferredWidth = minWidth; }
        le.flexibleWidth = 1f;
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
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, height);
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
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(w, h);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredWidth = w; le.minWidth = w;
        le.preferredHeight = h; le.minHeight = h;
        return img;
    }

    static GameObject createSquareButton(GameObject parent, string name,
        float size, Color bgColor, string spriteName = "")
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        go.AddComponent<Image>().color = bgColor;
        go.AddComponent<Button>();
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(size, size);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredWidth = size; le.minWidth = size;
        le.preferredHeight = size; le.minHeight = size;
        le.flexibleWidth = 0f;
        if (!string.IsNullOrEmpty(spriteName))
        {
            GameObject iconGO = new GameObject("Icon");
            iconGO.transform.SetParent(go.transform, false);
            Image icon = iconGO.AddComponent<Image>();
            icon.sprite = loadSprite(spriteName);
            icon.color = Color.white;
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
        go.AddComponent<Image>().color = bgColor;
        Button btn = go.AddComponent<Button>();
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, height);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.flexibleWidth   = 1f;
        if (outline)
        {
            Outline o = go.AddComponent<Outline>();
            o.effectColor   = COL_PANEL_BORDER;
            o.effectDistance = new Vector2(2f, -2f);
        }
        TMP_Text t = createText(go, "Label", label, 44f, FontStyles.Bold, textColor, height);
        t.alignment = TextAlignmentOptions.Center;
        stretchFull(t.gameObject);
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
        vlg.padding               = new RectOffset(17, 17, 22, 22);
        vlg.spacing               = 8f;
        vlg.childControlWidth     = true;
        vlg.childControlHeight    = false;
        vlg.childForceExpandWidth = false;
        LayoutElement le = chip.AddComponent<LayoutElement>();
        le.flexibleWidth   = 1f;
        le.preferredHeight = 220f;

        Image iconImg = createImageSlot(chip, $"{name}Icon", 72f, 72f, spriteName);
        iconImg.preserveAspect = true;
        iconImg.GetComponent<LayoutElement>().flexibleWidth = 0f;
        TMP_Text countText = createText(chip, $"{name}Count", countStr, 30f, FontStyles.Bold, accent, 39f);
        countText.alignment = TextAlignmentOptions.Center;
        TMP_Text labelText = createText(chip, $"{name}Label", labelStr, 28f, FontStyles.Normal, accent, 33f);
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
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 155f);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = 155f;
        le.flexibleWidth   = 1f;

        VerticalLayoutGroup vlg = go.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment        = TextAnchor.MiddleCenter;
        vlg.padding               = new RectOffset(0, 0, 11, 11);
        vlg.spacing               = 8f;
        vlg.childControlWidth     = true;
        vlg.childControlHeight    = false;
        vlg.childForceExpandWidth = true;

        GameObject iconWrap = new GameObject("IconWrap");
        iconWrap.transform.SetParent(go.transform, false);
        iconWrap.AddComponent<Image>().color = iconBg;
        iconWrap.GetComponent<RectTransform>().sizeDelta = new Vector2(89f, 89f);
        LayoutElement iwle = iconWrap.AddComponent<LayoutElement>();
        iwle.preferredWidth = 89f; iwle.preferredHeight = 89f;
        iwle.flexibleWidth = 0f;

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

        TMP_Text t = createText(go, "NavLabel", label, 28f, FontStyles.Normal, textColor, 39f);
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
        spacer.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, height);
        LayoutElement le = spacer.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.minHeight       = height;
        le.flexibleWidth   = 1f;
        le.flexibleHeight  = 0f;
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
