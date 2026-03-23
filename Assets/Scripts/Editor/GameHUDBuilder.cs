#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

public static class GameHUDBuilder
{
    const string PREFAB_PATH = "Assets/Resources/UI/GameHUD.prefab";
    const string SPRITE_PATH = "Assets/Sprites/UI/GameHUD/";

    static readonly Color COL_PANEL        = new Color(0.145f, 0.145f, 0.251f, 1f);
    static readonly Color COL_SHOP_BG      = new Color(0.165f, 0.165f, 0.314f, 1f);
    static readonly Color COL_DANGER_BG    = new Color(0.165f, 0.102f, 0.102f, 1f);
    static readonly Color COL_DANGER_BORD  = new Color(0.290f, 0.165f, 0.165f, 1f);
    static readonly Color COL_DANGER       = new Color(0.886f, 0.294f, 0.290f, 1f);
    static readonly Color COL_TEXT_PRIMARY = new Color(0.933f, 0.933f, 0.973f, 1f);
    static readonly Color COL_TEXT_MUTED   = new Color(0.608f, 0.608f, 0.769f, 1f);
    static readonly Color COL_GOLD         = new Color(0.961f, 0.784f, 0.259f, 1f);
    static readonly Color COL_PURPLE       = new Color(0.482f, 0.361f, 0.961f, 1f);
    static readonly Color COL_WHITE        = Color.white;
    static readonly Color COL_TRANSPARENT  = new Color(0f, 0f, 0f, 0f);

    [MenuItem("DOD/UI/Build GameHUD Prefab")]
    public static void Build()
    {
        ensureFolders();

        GameObject root = new GameObject("GameHUD");
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5;
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight  = 0.5f;
        root.AddComponent<GraphicRaycaster>();

        Image rootImg = root.AddComponent<Image>();
        rootImg.color         = COL_TRANSPARENT;
        rootImg.raycastTarget = false;

        GUIRef guiRef = root.AddComponent<GUIRef>();

        // Safe area
        GameObject safeArea = new GameObject("SafeArea");
        safeArea.transform.SetParent(root.transform, false);
        RectTransform saRT = safeArea.AddComponent<RectTransform>();
        saRT.anchorMin = Vector2.zero; saRT.anchorMax = Vector2.one;
        saRT.offsetMin = Vector2.zero; saRT.offsetMax = Vector2.zero;
        safeArea.AddComponent<SafeAreaHandler>();

        // ── TOP BAR ─────────────────────────────────────────────────────────
        GameObject topBar = new GameObject("TopBar");
        topBar.transform.SetParent(safeArea.transform, false);
        RectTransform topRT = topBar.AddComponent<RectTransform>();
        topRT.anchorMin = new Vector2(0f, 1f);
        topRT.anchorMax = new Vector2(1f, 1f);
        topRT.pivot     = new Vector2(0.5f, 1f);
        topRT.offsetMin = new Vector2(44f, -172f);
        topRT.offsetMax = new Vector2(-44f, -39f);

        HorizontalLayoutGroup topHLG = topBar.AddComponent<HorizontalLayoutGroup>();
        topHLG.childAlignment        = TextAnchor.MiddleCenter;
        topHLG.childControlWidth     = true;
        topHLG.childControlHeight    = true;
        topHLG.childForceExpandWidth  = false;
        topHLG.childForceExpandHeight = false;
        topHLG.spacing = 0f;

        // Gold pill (same preferredWidth as pause button area to center the level badge)
        GameObject goldPill = createPill(topBar, "GoldPill", 200f, 94f);
        HorizontalLayoutGroup gpHLG = goldPill.AddComponent<HorizontalLayoutGroup>();
        gpHLG.padding              = new RectOffset(22, 33, 0, 0);
        gpHLG.spacing              = 14f;
        gpHLG.childAlignment       = TextAnchor.MiddleLeft;
        gpHLG.childControlWidth    = true;
        gpHLG.childControlHeight   = true;
        gpHLG.childForceExpandWidth  = false;
        gpHLG.childForceExpandHeight = false;
        createImageSlot(goldPill, "GoldCoinIcon", 50f, 50f, "icon_gold_coin");
        TMP_Text goldText = createText(goldPill, "GoldText", "0",
            36f, FontStyles.Bold, COL_GOLD, 94f);
        goldText.alignment = TextAlignmentOptions.Left;

        createFlexSpacer(topBar);

        // Level badge
        GameObject levelBadge = createPill(topBar, "LevelBadge", 250f, 94f);
        levelBadge.GetComponent<LayoutElement>().minWidth = 220f;
        HorizontalLayoutGroup lbHLG = levelBadge.AddComponent<HorizontalLayoutGroup>();
        lbHLG.childAlignment       = TextAnchor.MiddleCenter;
        lbHLG.childControlWidth    = true;
        lbHLG.childControlHeight   = true;
        lbHLG.padding = new RectOffset(33, 33, 0, 0);
        TMP_Text levelText = createText(levelBadge, "LevelText", "Level 1",
            36f, FontStyles.Bold, COL_TEXT_MUTED, 94f);
        levelText.alignment = TextAlignmentOptions.Center;

        createFlexSpacer(topBar);

        // Pause button wrapper (matches gold pill width to center level badge)
        GameObject pauseWrap = new GameObject("PauseWrap");
        pauseWrap.transform.SetParent(topBar.transform, false);
        HorizontalLayoutGroup pwHLG = pauseWrap.AddComponent<HorizontalLayoutGroup>();
        pwHLG.childAlignment = TextAnchor.MiddleRight;
        pwHLG.childControlWidth = false;
        pwHLG.childControlHeight = false;
        LayoutElement pwLE = pauseWrap.AddComponent<LayoutElement>();
        pwLE.preferredWidth = 200f; pwLE.minWidth = 200f;
        pwLE.preferredHeight = 94f;
        pwLE.flexibleWidth = 0f;

        GameObject pauseBtn = new GameObject("PauseButton");
        pauseBtn.transform.SetParent(pauseWrap.transform, false);
        pauseBtn.AddComponent<Image>().sprite = loadSprite("hud_pause_btn");
        pauseBtn.GetComponent<Image>().color = COL_WHITE;
        Button pauseBtnComp = pauseBtn.AddComponent<Button>();
        pauseBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(94f, 94f);
        LayoutElement pauseLE = pauseBtn.AddComponent<LayoutElement>();
        pauseLE.preferredWidth = 94f; pauseLE.minWidth = 94f;
        pauseLE.preferredHeight = 94f; pauseLE.minHeight = 94f;
        pauseLE.flexibleWidth = 0f;

        guiRef.EditorAddText("GoldText",      goldText);
        guiRef.EditorAddText("LevelText",     levelText);
        guiRef.EditorAddButton("PauseButton", pauseBtnComp);

        // ── POWERUP TRAY ────────────────────────────────────────────────────
        GameObject puTray = new GameObject("PowerupTray");
        puTray.transform.SetParent(safeArea.transform, false);
        RectTransform puRT = puTray.AddComponent<RectTransform>();
        puRT.anchorMin = new Vector2(0f, 0f);
        puRT.anchorMax = new Vector2(1f, 0f);
        puRT.pivot     = new Vector2(0.5f, 0f);
        puRT.offsetMin = new Vector2(39f, 33f);
        puRT.offsetMax = new Vector2(-39f, 280f);

        HorizontalLayoutGroup puHLG = puTray.AddComponent<HorizontalLayoutGroup>();
        puHLG.spacing              = 22f;
        puHLG.childAlignment       = TextAnchor.MiddleCenter;
        puHLG.childControlWidth    = true;
        puHLG.childControlHeight   = true;
        puHLG.childForceExpandWidth  = true;
        puHLG.childForceExpandHeight = false;

        string[] puNames   = { "Bumper",   "Wildcard",   "Bomb"   };
        string[] puSprites = { "powerup_bumper", "powerup_wildcard", "powerup_bomb" };

        for (int i = 0; i < 3; i++)
        {
            (Image cellBg, TMP_Text countText, Button btn) =
                createPowerupCell(puTray, puNames[i], puSprites[i], "×0", puNames[i],
                    COL_PANEL, "powerup_cell_normal");
            guiRef.EditorAddImage($"PowerupBg_{puNames[i]}",   cellBg);
            guiRef.EditorAddText($"PowerupCount_{puNames[i]}", countText);
            guiRef.EditorAddButton($"PowerupBtn_{puNames[i]}", btn);
        }

        (Image shopBg, TMP_Text shopCount, Button shopBtn) =
            createPowerupCell(puTray, "Shop", "icon_shop", "Shop", "Get more",
                COL_SHOP_BG, "powerup_cell_shop", COL_PURPLE);
        guiRef.EditorAddButton("ShopButton", shopBtn);

        // ── DEADLOCK MODAL ──────────────────────────────────────────────────
        GameObject modal = new GameObject("DeadlockModal");
        modal.transform.SetParent(safeArea.transform, false);
        RectTransform modalRT = modal.AddComponent<RectTransform>();
        modalRT.anchorMin        = new Vector2(0.5f, 0.5f);
        modalRT.anchorMax        = new Vector2(0.5f, 0.5f);
        modalRT.pivot            = new Vector2(0.5f, 0.5f);
        modalRT.anchoredPosition = Vector2.zero;
        modalRT.sizeDelta        = new Vector2(830f, 0f);

        modal.AddComponent<Image>().color = COL_DANGER_BG;
        modal.GetComponent<Image>().sprite = loadSprite("deadlock_panel");
        modal.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        VerticalLayoutGroup modalVLG = modal.AddComponent<VerticalLayoutGroup>();
        modalVLG.childAlignment       = TextAnchor.UpperCenter;
        modalVLG.padding              = new RectOffset(50, 50, 55, 50);
        modalVLG.spacing              = 33f;
        modalVLG.childControlWidth    = true;
        modalVLG.childControlHeight   = false;
        modalVLG.childForceExpandWidth  = true;
        modalVLG.childForceExpandHeight = false;

        // Warning icon
        GameObject iconWrap = new GameObject("WarningIconWrap");
        iconWrap.transform.SetParent(modal.transform, false);
        iconWrap.AddComponent<Image>().color = COL_DANGER_BG;
        iconWrap.GetComponent<Image>().sprite = loadSprite("deadlock_icon_bg");
        iconWrap.GetComponent<RectTransform>().sizeDelta = new Vector2(144f, 144f);
        LayoutElement iconWrapLE = iconWrap.AddComponent<LayoutElement>();
        iconWrapLE.preferredWidth = 144f; iconWrapLE.minWidth = 144f;
        iconWrapLE.preferredHeight = 144f; iconWrapLE.minHeight = 144f;

        GameObject warningIcon = new GameObject("WarningIcon");
        warningIcon.transform.SetParent(iconWrap.transform, false);
        warningIcon.AddComponent<Image>().sprite = loadSprite("icon_warning");
        warningIcon.GetComponent<Image>().preserveAspect = true;
        RectTransform wiRT = warningIcon.GetComponent<RectTransform>();
        wiRT.anchorMin = new Vector2(0.15f, 0.15f);
        wiRT.anchorMax = new Vector2(0.85f, 0.85f);
        wiRT.offsetMin = Vector2.zero;
        wiRT.offsetMax = Vector2.zero;

        TMP_Text modalTitle = createText(modal, "DeadlockTitle",
            "Deadlock!", 47f, FontStyles.Bold, COL_DANGER, 72f);
        modalTitle.alignment = TextAlignmentOptions.Center;

        TMP_Text modalSuggestion = createText(modal, "DeadlockSuggestion",
            "No containers match any column.\nUse a powerup to break the jam.",
            33f, FontStyles.Normal, COL_TEXT_MUTED, 100f);
        modalSuggestion.alignment = TextAlignmentOptions.Center;
        modalSuggestion.textWrappingMode = TextWrappingModes.Normal;

        GameObject divider = new GameObject("Divider");
        divider.transform.SetParent(modal.transform, false);
        divider.AddComponent<Image>().color = COL_DANGER_BORD;
        divider.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 3f);
        divider.AddComponent<LayoutElement>().preferredHeight = 3f;

        GameObject useBtn = new GameObject("DeadlockUseButton");
        useBtn.transform.SetParent(modal.transform, false);
        useBtn.AddComponent<Image>().color = COL_DANGER;
        useBtn.GetComponent<Image>().sprite = loadSprite("btn_deadlock_use");
        Button useBtnComp = useBtn.AddComponent<Button>();
        useBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 139f);
        useBtn.AddComponent<LayoutElement>().preferredHeight = 139f;

        TMP_Text useBtnLabel = createText(useBtn, "Label", "Use Bumper  ×0",
            39f, FontStyles.Bold, COL_WHITE, 139f);
        useBtnLabel.alignment = TextAlignmentOptions.Center;
        RectTransform lblRT = useBtnLabel.gameObject.GetComponent<RectTransform>();
        lblRT.anchorMin = Vector2.zero; lblRT.anchorMax = Vector2.one;
        lblRT.offsetMin = Vector2.zero; lblRT.offsetMax = Vector2.zero;

        modal.SetActive(false);

        guiRef.EditorAddGO("DeadlockModal",         modal);
        guiRef.EditorAddText("DeadlockSuggestion",  modalSuggestion);
        guiRef.EditorAddButton("DeadlockUseButton", useBtnComp);

        root.AddComponent<GameHUD>();

        bool success;
        PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH, out success);
        GameObject.DestroyImmediate(root);
        if (success) Debug.Log($"[GameHUDBuilder] Saved to {PREFAB_PATH}");
        else         Debug.LogError("[GameHUDBuilder] Failed to save prefab.");
        AssetDatabase.Refresh();
    }

    static void ensureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Resources/UI"))
            AssetDatabase.CreateFolder("Assets/Resources", "UI");
    }

    static GameObject createPill(GameObject parent, string name, float minWidth, float height)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        Image img = go.AddComponent<Image>();
        img.sprite = loadSprite("hud_pill");
        img.color  = Color.white;
        img.type   = Image.Type.Sliced;
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(minWidth, height);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.minWidth        = minWidth;
        le.preferredWidth  = minWidth;
        le.preferredHeight = height;
        le.flexibleWidth   = 0f;
        return go;
    }

    static TMP_Text createText(GameObject parent, string name, string content,
        float size, FontStyles style, Color color, float height)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        TMP_Text t = go.AddComponent<TextMeshProUGUI>();
        t.text = content; t.fontSize = size; t.fontStyle = style; t.color = color;
        t.alignment = TextAlignmentOptions.Left;
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, height);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = height; le.flexibleWidth = 1f;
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
        img.preserveAspect = true;
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(w, h);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredWidth = w; le.minWidth = w;
        le.preferredHeight = h; le.minHeight = h;
        return img;
    }

    static (Image bg, TMP_Text count, Button btn) createPowerupCell(
        GameObject parent, string name, string iconSprite,
        string countStr, string labelStr,
        Color bgColor, string bgSpriteName,
        Color? accentColor = null)
    {
        Color accent = accentColor ?? COL_TEXT_PRIMARY;

        GameObject cell = new GameObject($"PUCell_{name}");
        cell.transform.SetParent(parent.transform, false);

        Image bg = cell.AddComponent<Image>();
        bg.sprite = loadSprite(bgSpriteName);
        bg.color  = Color.white;

        Button btn = cell.AddComponent<Button>();

        VerticalLayoutGroup vlg = cell.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment        = TextAnchor.MiddleCenter;
        vlg.padding               = new RectOffset(11, 11, 22, 19);
        vlg.spacing               = 8f;
        vlg.childControlWidth     = true;
        vlg.childControlHeight    = false;
        vlg.childForceExpandWidth = true;

        LayoutElement le = cell.AddComponent<LayoutElement>();
        le.flexibleWidth   = 1f;
        le.preferredHeight = 210f;

        cell.AddComponent<CanvasGroup>().alpha = 1f;

        createImageSlot(cell, "Icon", 66f, 66f, iconSprite);

        TMP_Text countText = createText(cell, "Count", countStr,
            30f, FontStyles.Bold, accent, 39f);
        countText.alignment = TextAlignmentOptions.Center;

        TMP_Text labelText = createText(cell, "Label", labelStr,
            25f, FontStyles.Normal, COL_TEXT_MUTED, 33f);
        labelText.alignment = TextAlignmentOptions.Center;

        return (bg, countText, btn);
    }

    static void createFlexSpacer(GameObject parent)
    {
        GameObject go = new GameObject("FlexSpacer");
        go.transform.SetParent(parent.transform, false);
        go.AddComponent<LayoutElement>().flexibleWidth = 1f;
        go.GetComponent<RectTransform>().sizeDelta = Vector2.zero;
    }

    static Sprite loadSprite(string name)
    {
        string path   = SPRITE_PATH + name + ".png";
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
            Debug.LogWarning($"[GameHUDBuilder] Sprite not found: {path}. Assign manually.");
        return sprite;
    }
}
#endif
