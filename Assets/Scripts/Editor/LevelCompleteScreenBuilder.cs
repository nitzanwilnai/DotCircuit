#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

public static class LevelCompleteScreenBuilder
{
    const string PREFAB_PATH   = "Assets/Resources/UI/LevelCompleteScreen.prefab";
    const string SPRITE_PATH   = "Assets/Sprites/UI/LevelComplete/";

    static readonly Color COL_BG           = new Color(0.102f, 0.102f, 0.180f, 1f);
    static readonly Color COL_PANEL        = new Color(0.145f, 0.145f, 0.251f, 1f);
    static readonly Color COL_PANEL_BORDER = new Color(0.227f, 0.227f, 0.361f, 1f);
    static readonly Color COL_TEXT_PRIMARY = new Color(0.933f, 0.933f, 0.973f, 1f);
    static readonly Color COL_TEXT_MUTED   = new Color(0.608f, 0.608f, 0.769f, 1f);
    static readonly Color COL_GOLD         = new Color(0.961f, 0.784f, 0.259f, 1f);
    static readonly Color COL_PURPLE       = new Color(0.482f, 0.361f, 0.961f, 1f);
    static readonly Color COL_AD_BG        = new Color(0.165f, 0.165f, 0.314f, 1f);
    static readonly Color COL_TRANSPARENT  = new Color(0, 0, 0, 0);

    [MenuItem("DOD/UI/Build LevelCompleteScreen Prefab")]
    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Resources/UI"))
            AssetDatabase.CreateFolder("Assets/Resources", "UI");

        GameObject root = new GameObject("LevelCompleteScreen");
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight  = 0.5f;
        root.AddComponent<GraphicRaycaster>();

        // Backdrop
        GameObject backdrop = createPanel(root, "Backdrop", COL_BG, 0f);
        stretchFull(backdrop);

        // Safe area
        GameObject safeArea = new GameObject("SafeArea");
        safeArea.transform.SetParent(root.transform, false);
        RectTransform saRT = safeArea.AddComponent<RectTransform>();
        saRT.anchorMin = Vector2.zero; saRT.anchorMax = Vector2.one;
        saRT.offsetMin = Vector2.zero; saRT.offsetMax = Vector2.zero;
        safeArea.AddComponent<SafeAreaHandler>();

        // Container
        GameObject container = new GameObject("Container");
        container.transform.SetParent(safeArea.transform, false);
        RectTransform containerRT = container.AddComponent<RectTransform>();
        containerRT.anchorMin = new Vector2(0.5f, 0f);
        containerRT.anchorMax = new Vector2(0.5f, 1f);
        containerRT.sizeDelta = new Vector2(900f, 0f);
        containerRT.anchoredPosition = Vector2.zero;

        VerticalLayoutGroup vlg = container.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment       = TextAnchor.UpperCenter;
        vlg.spacing              = 33f;
        vlg.padding              = new RectOffset(55, 55, 110, 78);
        vlg.childControlWidth    = true;
        vlg.childControlHeight   = false;
        vlg.childForceExpandWidth  = true;
        vlg.childForceExpandHeight = false;

        // Level complete label
        createText(container, "LevelCompleteLabel", "LEVEL COMPLETE",
            36f, FontStyles.Normal, COL_TEXT_MUTED, height: 66f);

        // Level name
        createText(container, "LevelName", "Level 1",
            61f, FontStyles.Normal, COL_TEXT_PRIMARY, height: 100f);

        // Stars row
        GameObject starsRow = createHorizontalGroup(container, "StarsRow", 28f, height: 133f);
        Image star0 = createImageSlot(starsRow, "Star0", 110f, 110f);
        Image star1 = createImageSlot(starsRow, "Star1", 110f, 110f);
        Image star2 = createImageSlot(starsRow, "Star2", 110f, 110f);
        loadSprite(star0, "star_filled"); star0.preserveAspect = true;
        loadSprite(star1, "star_filled"); star1.preserveAspect = true;
        loadSprite(star2, "star_empty");  star2.preserveAspect = true;

        // Stars hint
        createText(container, "StarsHint", "Clear without powerups for 3 stars",
            30f, FontStyles.Normal, COL_TEXT_MUTED, height: 55f);

        addSpacer(container, 11f);

        // Gold panel
        GameObject goldPanel = createRoundedPanel(container, "GoldPanel", COL_PANEL, height: 210f);
        HorizontalLayoutGroup goldHLG = goldPanel.AddComponent<HorizontalLayoutGroup>();
        goldHLG.childAlignment       = TextAnchor.MiddleLeft;
        goldHLG.padding              = new RectOffset(44, 44, 33, 33);
        goldHLG.childControlWidth    = true;
        goldHLG.childControlHeight   = true;
        goldHLG.childForceExpandWidth = true;

        GameObject goldLeft = createVerticalStack(goldPanel, "GoldLeft");
        createText(goldLeft, "GoldEarnedLabel", "Gold earned", 33f, FontStyles.Normal, COL_TEXT_MUTED, height: 50f);
        GameObject goldAmountRow = createHorizontalGroup(goldLeft, "GoldAmountRow", 17f, height: 83f);
        Image goldCoinImg = createImageSlot(goldAmountRow, "GoldCoin", 60f, 60f);
        loadSprite(goldCoinImg, "gold_coin");
        goldCoinImg.preserveAspect = true;
        TMP_Text goldEarnedText = createText(goldAmountRow, "GoldEarned", "20", 61f, FontStyles.Normal, COL_GOLD, height: 83f);

        GameObject goldRight = createVerticalStack(goldPanel, "GoldRight");
        goldRight.GetComponent<RectTransform>().sizeDelta = new Vector2(220f, 0f);
        createText(goldRight, "GoldTotalLabel", "Total", 33f, FontStyles.Normal, COL_TEXT_MUTED, height: 50f);
        createText(goldRight, "GoldTotal", "0", 39f, FontStyles.Normal, COL_TEXT_PRIMARY, height: 61f);

        // Ad button
        GameObject adButton = createRoundedPanel(container, "AdButton", COL_AD_BG, height: 177f);
        Button adButtonComp = adButton.AddComponent<Button>();
        HorizontalLayoutGroup adHLG = adButton.AddComponent<HorizontalLayoutGroup>();
        adHLG.childAlignment       = TextAnchor.MiddleLeft;
        adHLG.padding              = new RectOffset(39, 39, 28, 28);
        adHLG.spacing              = 28f;
        adHLG.childControlWidth    = true;
        adHLG.childControlHeight   = true;
        adHLG.childForceExpandWidth = false;

        Image adIcon = createImageSlot(adButton, "AdIcon", 89f, 89f);
        adIcon.preserveAspect = true;
        GameObject adTextStack = createVerticalStack(adButton, "AdTextStack");
        LayoutElement adTextLE = adTextStack.AddComponent<LayoutElement>();
        adTextLE.flexibleWidth = 1f;
        createText(adTextStack, "AdMainText", "Watch a short ad", 36f, FontStyles.Bold, COL_TEXT_PRIMARY, height: 55f);
        createText(adTextStack, "AdSubText", "Double your gold reward", 30f, FontStyles.Normal, COL_TEXT_MUTED, height: 44f);

        GameObject adRewardRow = createHorizontalGroup(adButton, "AdRewardRow", 11f, height: 78f);
        Image adCoinIcon = createImageSlot(adRewardRow, "AdCoinIcon", 50f, 50f);
        loadSprite(adCoinIcon, "gold_coin");
        adCoinIcon.preserveAspect = true;
        TMP_Text adRewardText = createText(adRewardRow, "AdReward", "40", 39f, FontStyles.Bold, COL_GOLD, height: 78f);

        // Claimed label
        GameObject adClaimedLabel = createText(container, "AdClaimedLabel",
            "Reward claimed!", 36f, FontStyles.Normal, COL_TEXT_MUTED, height: 100f).gameObject;
        adClaimedLabel.SetActive(false);

        // Divider
        GameObject divider = new GameObject("Divider");
        divider.transform.SetParent(container.transform, false);
        divider.AddComponent<Image>().color = COL_PANEL_BORDER;
        divider.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 3f);

        // Powerups
        createText(container, "PowerupsLabel", "POWERUPS EARNED THIS LEVEL",
            30f, FontStyles.Normal, COL_TEXT_MUTED, height: 55f);

        GameObject powerupsRow = createHorizontalGroup(container, "PowerupsRow", 22f, height: 220f);
        powerupsRow.AddComponent<LayoutElement>().preferredHeight = 220f;

        GameObject bumperChip   = createPowerupChip(powerupsRow, "BumperChip",   "powerup_bumper");
        GameObject wildcardChip = createPowerupChip(powerupsRow, "WildcardChip", "powerup_wildcard");
        GameObject bombChip     = createPowerupChip(powerupsRow, "BombChip",     "powerup_bomb");

        TMP_Text bumperCount   = bumperChip.GetComponentInChildren<TMP_Text>();
        TMP_Text wildcardCount = wildcardChip.GetComponentInChildren<TMP_Text>();
        TMP_Text bombCount     = bombChip.GetComponentInChildren<TMP_Text>();

        addSpacer(container, 11f);

        // Buttons
        Button nextLevelButton = createButton(container, "NextLevel", "Next level", COL_PURPLE, COL_TEXT_PRIMARY, height: 155f);
        Button menuButton      = createButton(container, "Menu", "Back to menu", COL_TRANSPARENT, COL_TEXT_MUTED, height: 133f, outline: true);

        // Wire GUIRef
        GUIRef guiRef = root.AddComponent<GUIRef>();
        guiRef.EditorAddText("LevelName",     container.GetComponentInChildren<TMP_Text>());
        guiRef.EditorAddText("GoldEarned",    goldEarnedText);
        guiRef.EditorAddText("GoldTotal",     goldRight.GetComponentInChildren<TMP_Text>());
        guiRef.EditorAddText("AdReward",      adRewardText);
        guiRef.EditorAddText("BumperCount",   bumperCount);
        guiRef.EditorAddText("WildcardCount", wildcardCount);
        guiRef.EditorAddText("BombCount",     bombCount);
        guiRef.EditorAddImage("Star0",        star0);
        guiRef.EditorAddImage("Star1",        star1);
        guiRef.EditorAddImage("Star2",        star2);
        guiRef.EditorAddGO("AdButton",        adButton);
        guiRef.EditorAddGO("AdClaimedLabel",  adClaimedLabel);
        guiRef.EditorAddButton("NextLevel",   nextLevelButton);
        guiRef.EditorAddButton("Menu",        menuButton);
        guiRef.EditorAddButton("WatchAd",     adButtonComp);

        LevelCompleteScreen lcs = root.AddComponent<LevelCompleteScreen>();
        var lcsSO = new SerializedObject(lcs);
        lcsSO.FindProperty("m_starFilledSprite").objectReferenceValue =
            loadSpriteAsset("star_filled");
        lcsSO.FindProperty("m_starEmptySprite").objectReferenceValue =
            loadSpriteAsset("star_empty");
        lcsSO.ApplyModifiedProperties();

        bool success;
        PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH, out success);
        GameObject.DestroyImmediate(root);

        if (success) Debug.Log($"[LevelCompleteScreenBuilder] Prefab saved to {PREFAB_PATH}");
        else         Debug.LogError("[LevelCompleteScreenBuilder] Failed to save prefab.");
        AssetDatabase.Refresh();
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    static GameObject createPanel(GameObject parent, string name, Color color, float alpha)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        go.AddComponent<Image>().color = new Color(color.r, color.g, color.b, alpha);
        return go;
    }

    static GameObject createRoundedPanel(GameObject parent, string name, Color color, float height)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        go.AddComponent<Image>().color = color;
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, height);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = height;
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
        t.alignment = TextAlignmentOptions.Center;
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, height);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.flexibleWidth   = 1f;
        return t;
    }

    static Image createImageSlot(GameObject parent, string name, float w, float h)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        Image img = go.AddComponent<Image>();
        img.color = Color.white;
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(w, h);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredWidth = w; le.minWidth = w;
        le.preferredHeight = h; le.minHeight = h;
        return img;
    }

    static GameObject createHorizontalGroup(GameObject parent, string name, float spacing, float height)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        HorizontalLayoutGroup hlg = go.AddComponent<HorizontalLayoutGroup>();
        hlg.childAlignment       = TextAnchor.MiddleCenter;
        hlg.spacing              = spacing;
        hlg.childControlWidth    = true;
        hlg.childControlHeight   = true;
        hlg.childForceExpandWidth = false;
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, height);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.flexibleWidth   = 1f;
        return go;
    }

    static GameObject createVerticalStack(GameObject parent, string name)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        VerticalLayoutGroup vlg = go.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment       = TextAnchor.MiddleLeft;
        vlg.childControlWidth    = true;
        vlg.childControlHeight   = false;
        vlg.childForceExpandWidth = true;
        vlg.spacing = 6f;
        go.AddComponent<LayoutElement>().flexibleWidth = 1f;
        return go;
    }

    static Button createButton(GameObject parent, string name, string label,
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
            Outline outlineComp = go.AddComponent<Outline>();
            outlineComp.effectColor   = COL_PANEL_BORDER;
            outlineComp.effectDistance = new Vector2(2f, -2f);
        }
        TMP_Text t = createText(go, "Label", label, 42f, FontStyles.Normal, textColor, height);
        t.alignment = TextAlignmentOptions.Center;
        stretchFull(t.gameObject);
        return btn;
    }

    static GameObject createPowerupChip(GameObject parent, string name, string spriteName)
    {
        GameObject chip = new GameObject(name);
        chip.transform.SetParent(parent.transform, false);
        chip.AddComponent<Image>().color = COL_PANEL;
        VerticalLayoutGroup chipVLG = chip.AddComponent<VerticalLayoutGroup>();
        chipVLG.childAlignment       = TextAnchor.MiddleCenter;
        chipVLG.padding              = new RectOffset(17, 17, 22, 22);
        chipVLG.spacing              = 11f;
        chipVLG.childControlWidth    = true;
        chipVLG.childControlHeight   = false;
        chipVLG.childForceExpandWidth = true;
        LayoutElement chipLE = chip.AddComponent<LayoutElement>();
        chipLE.flexibleWidth   = 1f;
        chipLE.preferredHeight = 220f;

        Image iconImg = createImageSlot(chip, "Icon", 78f, 78f);
        loadSprite(iconImg, spriteName);
        iconImg.preserveAspect = true;
        iconImg.GetComponent<LayoutElement>().flexibleWidth = 0f;

        TMP_Text countText = createText(chip, "Count", "+1", 30f, FontStyles.Normal, COL_TEXT_MUTED, height: 44f);
        countText.alignment = TextAlignmentOptions.Center;
        return chip;
    }

    static void addSpacer(GameObject parent, float height)
    {
        GameObject spacer = new GameObject("Spacer");
        spacer.transform.SetParent(parent.transform, false);
        LayoutElement le = spacer.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.flexibleWidth   = 1f;
    }

    static void stretchFull(GameObject go)
    {
        RectTransform rt = go.GetComponent<RectTransform>();
        if (rt == null) rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static Sprite loadSpriteAsset(string spriteName)
    {
        string path = SPRITE_PATH + spriteName + ".png";
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
            Debug.LogWarning($"[LevelCompleteScreenBuilder] Sprite not found at {path}.");
        return sprite;
    }

    static void loadSprite(Image target, string spriteName)
    {
        Sprite sprite = loadSpriteAsset(spriteName);
        if (sprite != null) target.sprite = sprite;
        else Debug.LogWarning($"[LevelCompleteScreenBuilder] Sprite not found: {spriteName}.");
    }
}
#endif
