#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

/// <summary>
/// Editor tool: builds LevelCompleteScreen.prefab into Assets/Prefabs/UI/.
/// Run via menu: DOD / UI / Build LevelCompleteScreen Prefab
///
/// BEFORE RUNNING:
///   1. Import the SVG files from SVG/ as PNG sprites into Assets/Sprites/UI/LevelComplete/
///   2. Ensure TextMeshPro is imported (Window > TextMeshPro > Import TMP Essential Resources)
///   3. The script will log warnings for any sprites it cannot find — assign them manually
///      in the prefab Inspector if needed.
/// </summary>
public static class LevelCompleteScreenBuilder
{
    const string PREFAB_PATH   = "Assets/Resources/UI/LevelCompleteScreen.prefab";
    const string SPRITE_PATH   = "Assets/Sprites/UI/LevelComplete/";

    // ── Colors matching the mockup ────────────────────────────────────────────
    static readonly Color COL_BG           = new Color(0.102f, 0.102f, 0.180f, 1f); // #1A1A2E
    static readonly Color COL_PANEL        = new Color(0.145f, 0.145f, 0.251f, 1f); // #252540
    static readonly Color COL_PANEL_BORDER = new Color(0.227f, 0.227f, 0.361f, 1f); // #3A3A5C
    static readonly Color COL_TEXT_PRIMARY = new Color(0.933f, 0.933f, 0.973f, 1f); // #EEEEF8
    static readonly Color COL_TEXT_MUTED   = new Color(0.608f, 0.608f, 0.769f, 1f); // #9B9BC4
    static readonly Color COL_GOLD         = new Color(0.961f, 0.784f, 0.259f, 1f); // #F5C842
    static readonly Color COL_PURPLE       = new Color(0.482f, 0.361f, 0.961f, 1f); // #7B5CF5
    static readonly Color COL_AD_BG        = new Color(0.165f, 0.165f, 0.314f, 1f); // #2A2A50
    static readonly Color COL_TRANSPARENT  = new Color(0,0,0,0);

    [MenuItem("DOD/UI/Build LevelCompleteScreen Prefab")]
    public static void Build()
    {
        // Ensure output directory exists
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Resources/UI"))
            AssetDatabase.CreateFolder("Assets/Resources", "UI");

        // ── Root Canvas ───────────────────────────────────────────────────────
        GameObject root = new GameObject("LevelCompleteScreen");
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        root.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        root.GetComponent<CanvasScaler>().referenceResolution = new Vector2(390, 844);
        root.AddComponent<GraphicRaycaster>();

        // Semi-transparent backdrop
        GameObject backdrop = createPanel(root, "Backdrop", COL_BG, 0f);
        stretchFull(backdrop);

        // ── Screen container (phone width, centred) ───────────────────────────
        GameObject container = new GameObject("Container");
        container.transform.SetParent(root.transform, false);
        RectTransform containerRT = container.AddComponent<RectTransform>();
        containerRT.anchorMin = new Vector2(0.5f, 0f);
        containerRT.anchorMax = new Vector2(0.5f, 1f);
        containerRT.sizeDelta = new Vector2(320f, 0f);
        containerRT.anchoredPosition = Vector2.zero;

        VerticalLayoutGroup vlg = container.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.spacing = 12f;
        vlg.padding = new RectOffset(20, 20, 40, 28);
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        // ── "Level complete" label ────────────────────────────────────────────
        createText(container, "LevelCompleteLabel", "LEVEL COMPLETE",
            13f, FontStyles.Normal, COL_TEXT_MUTED, height: 24f);

        // ── Level name ────────────────────────────────────────────────────────
        createText(container, "LevelName", "Level 12",
            22f, FontStyles.Normal, COL_TEXT_PRIMARY, height: 36f);

        // ── Stars row ────────────────────────────────────────────────────────
        GameObject starsRow = createHorizontalGroup(container, "StarsRow", 10f, height: 48f);
        Image star0 = createImageSlot(starsRow, "Star0", 40f, 40f);
        Image star1 = createImageSlot(starsRow, "Star1", 40f, 40f);
        Image star2 = createImageSlot(starsRow, "Star2", 40f, 40f);

        loadSprite(star0, "star_filled");
        loadSprite(star1, "star_filled");
        loadSprite(star2, "star_empty");

        // ── Stars hint ────────────────────────────────────────────────────────
        createText(container, "StarsHint", "Clear without powerups for 3 stars",
            11f, FontStyles.Normal, COL_TEXT_MUTED, height: 20f);

        addSpacer(container, 4f);

        // ── Gold panel ────────────────────────────────────────────────────────
        GameObject goldPanel = createRoundedPanel(container, "GoldPanel", COL_PANEL, height: 76f);
        HorizontalLayoutGroup goldHLG = goldPanel.AddComponent<HorizontalLayoutGroup>();
        goldHLG.childAlignment = TextAnchor.MiddleLeft;
        goldHLG.padding = new RectOffset(16, 16, 12, 12);
        goldHLG.childControlWidth = false;
        goldHLG.childControlHeight = true;
        goldHLG.childForceExpandWidth = true;

        GameObject goldLeft = createVerticalStack(goldPanel, "GoldLeft");
        createText(goldLeft, "GoldEarnedLabel", "Gold earned", 12f, FontStyles.Normal, COL_TEXT_MUTED, height: 18f);
        GameObject goldAmountRow = createHorizontalGroup(goldLeft, "GoldAmountRow", 6f, height: 30f);
        createImageSlot(goldAmountRow, "GoldCoin", 22f, 22f);
        TMP_Text goldEarnedText = createText(goldAmountRow, "GoldEarned", "20", 22f, FontStyles.Normal, COL_GOLD, height: 30f);

        GameObject goldRight = createVerticalStack(goldPanel, "GoldRight");
        goldRight.GetComponent<RectTransform>().sizeDelta = new Vector2(80f, 0f);
        createText(goldRight, "GoldTotalLabel", "Total", 12f, FontStyles.Normal, COL_TEXT_MUTED, height: 18f);
        createText(goldRight, "GoldTotal", "340", 14f, FontStyles.Normal, COL_TEXT_PRIMARY, height: 22f);

        // ── Ad button ────────────────────────────────────────────────────────
        GameObject adButton = createRoundedPanel(container, "AdButton", COL_AD_BG, height: 64f);
        Button adButtonComp = adButton.AddComponent<Button>();
        HorizontalLayoutGroup adHLG = adButton.AddComponent<HorizontalLayoutGroup>();
        adHLG.childAlignment = TextAnchor.MiddleLeft;
        adHLG.padding = new RectOffset(14, 14, 10, 10);
        adHLG.spacing = 10f;
        adHLG.childControlWidth = false;
        adHLG.childControlHeight = true;
        adHLG.childForceExpandWidth = false;

        Image adIcon = createImageSlot(adButton, "AdIcon", 32f, 32f);
        GameObject adTextStack = createVerticalStack(adButton, "AdTextStack");
        LayoutElement adTextLE = adTextStack.AddComponent<LayoutElement>();
        adTextLE.flexibleWidth = 1f;
        createText(adTextStack, "AdMainText", "Watch a short ad", 13f, FontStyles.Bold, COL_TEXT_PRIMARY, height: 20f);
        createText(adTextStack, "AdSubText", "Double your gold reward", 11f, FontStyles.Normal, COL_TEXT_MUTED, height: 16f);

        GameObject adRewardRow = createHorizontalGroup(adButton, "AdRewardRow", 4f, height: 28f);
        createImageSlot(adRewardRow, "AdCoinIcon", 18f, 18f);
        TMP_Text adRewardText = createText(adRewardRow, "AdReward", "40", 14f, FontStyles.Bold, COL_GOLD, height: 28f);

        // "Claimed" label — hidden by default, shown after ad watched
        GameObject adClaimedLabel = createText(container, "AdClaimedLabel",
            "Reward claimed!", 13f, FontStyles.Normal, COL_TEXT_MUTED, height: 36f).gameObject;
        adClaimedLabel.SetActive(false);

        // ── Divider ──────────────────────────────────────────────────────────
        GameObject divider = new GameObject("Divider");
        divider.transform.SetParent(container.transform, false);
        Image divImg = divider.AddComponent<Image>();
        divImg.color = COL_PANEL_BORDER;
        divider.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 1f);

        // ── Powerups row ──────────────────────────────────────────────────────
        createText(container, "PowerupsLabel", "POWERUPS EARNED THIS LEVEL",
            11f, FontStyles.Normal, COL_TEXT_MUTED, height: 20f);

        GameObject powerupsRow = createHorizontalGroup(container, "PowerupsRow", 8f, height: 80f);
        powerupsRow.AddComponent<LayoutElement>().preferredHeight = 80f;

        GameObject bumperChip    = createPowerupChip(powerupsRow, "BumperChip",    "powerup_bumper");
        GameObject wildcardChip  = createPowerupChip(powerupsRow, "WildcardChip",  "powerup_wildcard");
        GameObject bombChip      = createPowerupChip(powerupsRow, "BombChip",      "powerup_bomb");

        TMP_Text bumperCount   = bumperChip.GetComponentInChildren<TMP_Text>();
        TMP_Text wildcardCount = wildcardChip.GetComponentInChildren<TMP_Text>();
        TMP_Text bombCount     = bombChip.GetComponentInChildren<TMP_Text>();

        addSpacer(container, 4f);

        // ── Next level button ────────────────────────────────────────────────
        Button nextLevelButton = createButton(container, "NextLevel", "Next level", COL_PURPLE, COL_TEXT_PRIMARY, height: 56f);

        // ── Menu button ──────────────────────────────────────────────────────
        Button menuButton = createButton(container, "Menu", "Back to menu", COL_TRANSPARENT, COL_TEXT_MUTED, height: 48f, outline: true);

        // ── Wire GUIRef ───────────────────────────────────────────────────────
        GUIRef guiRef = root.AddComponent<GUIRef>();
        guiRef.EditorAddText("LevelName",      container.GetComponentInChildren<TMP_Text>());  // placeholder — set below
        guiRef.EditorAddText("GoldEarned",     goldEarnedText);
        guiRef.EditorAddText("GoldTotal",      goldRight.GetComponentInChildren<TMP_Text>());
        guiRef.EditorAddText("AdReward",       adRewardText);
        guiRef.EditorAddText("BumperCount",    bumperCount);
        guiRef.EditorAddText("WildcardCount",  wildcardCount);
        guiRef.EditorAddText("BombCount",      bombCount);
        guiRef.EditorAddImage("Star0",         star0);
        guiRef.EditorAddImage("Star1",         star1);
        guiRef.EditorAddImage("Star2",         star2);
        guiRef.EditorAddGO("AdButton",         adButton);
        guiRef.EditorAddGO("AdClaimedLabel",   adClaimedLabel);
        guiRef.EditorAddButton("NextLevel",    nextLevelButton);
        guiRef.EditorAddButton("Menu",         menuButton);
        guiRef.EditorAddButton("WatchAd",      adButtonComp);

        // Wire LevelCompleteScreen component
        root.AddComponent<LevelCompleteScreen>();

        // ── Save prefab ───────────────────────────────────────────────────────
        bool success;
        PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH, out success);
        GameObject.DestroyImmediate(root);

        if (success)
            Debug.Log($"[LevelCompleteScreenBuilder] Prefab saved to {PREFAB_PATH}");
        else
            Debug.LogError("[LevelCompleteScreenBuilder] Failed to save prefab.");

        AssetDatabase.Refresh();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    static GameObject createPanel(GameObject parent, string name, Color color, float alpha)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        Image img = go.AddComponent<Image>();
        img.color = new Color(color.r, color.g, color.b, alpha);
        return go;
    }

    static GameObject createRoundedPanel(GameObject parent, string name, Color color, float height)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        Image img = go.AddComponent<Image>();
        img.color = color;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(0f, height);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.flexibleWidth = 1f;
        return go;
    }

    static TMP_Text createText(GameObject parent, string name, string content,
        float size, FontStyles style, Color color, float height)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        TMP_Text t = go.AddComponent<TextMeshProUGUI>();
        t.text = content;
        t.fontSize = size;
        t.fontStyle = style;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(0f, height);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.flexibleWidth = 1f;
        return t;
    }

    static Image createImageSlot(GameObject parent, string name, float w, float h)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        Image img = go.AddComponent<Image>();
        img.color = Color.white;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(w, h);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredWidth = w;
        le.preferredHeight = h;
        le.minWidth = w;
        le.minHeight = h;
        return img;
    }

    static GameObject createHorizontalGroup(GameObject parent, string name, float spacing, float height)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        HorizontalLayoutGroup hlg = go.AddComponent<HorizontalLayoutGroup>();
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.spacing = spacing;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(0f, height);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.flexibleWidth = 1f;
        return go;
    }

    static GameObject createVerticalStack(GameObject parent, string name)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        VerticalLayoutGroup vlg = go.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.MiddleLeft;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.spacing = 2f;
        go.AddComponent<LayoutElement>().flexibleWidth = 1f;
        return go;
    }

    static Button createButton(GameObject parent, string name, string label,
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
        le.flexibleWidth = 1f;

        if (outline)
        {
            Outline outlineComp = go.AddComponent<Outline>();
            outlineComp.effectColor = COL_PANEL_BORDER;
            outlineComp.effectDistance = new Vector2(1f, -1f);
        }

        TMP_Text t = createText(go, "Label", label, 15f, FontStyles.Normal, textColor, height);
        t.alignment = TextAlignmentOptions.Center;
        stretchFull(t.gameObject);
        return btn;
    }

    static GameObject createPowerupChip(GameObject parent, string name, string spriteName)
    {
        GameObject chip = new GameObject(name);
        chip.transform.SetParent(parent.transform, false);
        Image chipImg = chip.AddComponent<Image>();
        chipImg.color = COL_PANEL;
        VerticalLayoutGroup chipVLG = chip.AddComponent<VerticalLayoutGroup>();
        chipVLG.childAlignment = TextAnchor.MiddleCenter;
        chipVLG.padding = new RectOffset(6, 6, 8, 8);
        chipVLG.spacing = 4f;
        chipVLG.childControlWidth = true;
        chipVLG.childControlHeight = false;
        chipVLG.childForceExpandWidth = true;
        LayoutElement chipLE = chip.AddComponent<LayoutElement>();
        chipLE.flexibleWidth = 1f;
        chipLE.preferredHeight = 80f;

        Image iconImg = createImageSlot(chip, "Icon", 28f, 28f);
        loadSprite(iconImg, spriteName);

        TMP_Text countText = createText(chip, "Count", "+1", 11f, FontStyles.Normal, COL_TEXT_MUTED, height: 16f);
        countText.alignment = TextAlignmentOptions.Center;
        return chip;
    }

    static void addSpacer(GameObject parent, float height)
    {
        GameObject spacer = new GameObject("Spacer");
        spacer.transform.SetParent(parent.transform, false);
        LayoutElement le = spacer.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.flexibleWidth = 1f;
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

    static void loadSprite(Image target, string spriteName)
    {
        string path = SPRITE_PATH + spriteName + ".png";
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite != null)
            target.sprite = sprite;
        else
            Debug.LogWarning($"[LevelCompleteScreenBuilder] Sprite not found at {path}. " +
                             $"Assign manually in the Inspector after importing SVGs as PNGs.");
    }
}
#endif
