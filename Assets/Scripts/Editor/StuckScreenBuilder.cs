#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

public static class StuckScreenBuilder
{
    const string PREFAB_PATH = "Assets/Resources/UI/StuckScreen.prefab";
    const string SPRITE_PATH = "Assets/Sprites/UI/StuckScreen/";

    static readonly Color COL_OVERLAY      = new Color(0.039f, 0.039f, 0.094f, 0.88f);
    static readonly Color COL_DIVIDER      = new Color(0.227f, 0.227f, 0.361f, 1f);
    static readonly Color COL_DIVIDER_RED  = new Color(0.290f, 0.165f, 0.165f, 1f);
    static readonly Color COL_TEXT_PRIMARY = new Color(0.933f, 0.933f, 0.973f, 1f);
    static readonly Color COL_TEXT_MUTED   = new Color(0.608f, 0.608f, 0.769f, 1f);
    static readonly Color COL_PURPLE       = new Color(0.482f, 0.361f, 0.961f, 1f);
    static readonly Color COL_DANGER       = new Color(0.886f, 0.294f, 0.290f, 1f);
    static readonly Color COL_DANGER_MUTED = new Color(0.608f, 0.251f, 0.251f, 1f);
    static readonly Color COL_PROGRESS_BG  = new Color(0.145f, 0.145f, 0.251f, 1f);

    [MenuItem("DOD/UI/Build StuckScreen Prefab")]
    public static void Build()
    {
        ensureFolders();

        GameObject root = new GameObject("StuckScreen");
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 25;
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight  = 0.5f;
        root.AddComponent<GraphicRaycaster>();

        // Full-screen dim overlay
        GameObject overlay = new GameObject("Overlay");
        overlay.transform.SetParent(root.transform, false);
        overlay.AddComponent<Image>().color = COL_OVERLAY;
        overlay.GetComponent<Image>().raycastTarget = true;
        stretchFull(overlay);

        GUIRef guiRef = root.AddComponent<GUIRef>();

        // Safe area for modal panels
        GameObject safeArea = new GameObject("SafeArea");
        safeArea.transform.SetParent(root.transform, false);
        RectTransform saRT = safeArea.AddComponent<RectTransform>();
        saRT.anchorMin = Vector2.zero; saRT.anchorMax = Vector2.one;
        saRT.offsetMin = Vector2.zero; saRT.offsetMax = Vector2.zero;
        safeArea.AddComponent<SafeAreaHandler>();

        // ── NORMAL PANEL ────────────────────────────────────────────────────
        GameObject normalPanel = createCentredModal(safeArea, "NormalPanel", 886f, "stuck_panel");

        VerticalLayoutGroup npVLG = normalPanel.AddComponent<VerticalLayoutGroup>();
        npVLG.childAlignment       = TextAnchor.UpperCenter;
        npVLG.padding              = new RectOffset(50, 50, 61, 50);
        npVLG.spacing              = 33f;
        npVLG.childControlWidth    = true;
        npVLG.childControlHeight   = false;
        npVLG.childForceExpandWidth  = true;
        npVLG.childForceExpandHeight = false;
        normalPanel.AddComponent<ContentSizeFitter>().verticalFit =
            ContentSizeFitter.FitMode.PreferredSize;

        createIconBadge(normalPanel, "StuckIcon", "icon_badge_purple", "icon_stuck", 155f);

        createCentredText(normalPanel, "Title",
            "You're stuck!", 50f, FontStyles.Bold, COL_TEXT_PRIMARY, 78f);
        TMP_Text npBody = createCentredText(normalPanel, "Body",
            "No powerups left and the track is jammed.\nChoose how to continue.",
            33f, FontStyles.Normal, COL_TEXT_MUTED, 105f);
        npBody.textWrappingMode = TextWrappingModes.Normal;

        addDivider(normalPanel, COL_DIVIDER);

        // Watch ad option
        (GameObject adCard, Button adBtn) = createOptionCard(normalPanel, "WatchAdCard",
            "option_card_primary", "icon_watch_ad", "#1A1040",
            "Watch a short ad", "Get 1 Bumper powerup — free",
            "Free", "#0F2A1A", "#3DBF8A", "#0F5A2A");

        // Ad unavailable overlay
        GameObject adOverlay = new GameObject("AdUnavailableOverlay");
        adOverlay.transform.SetParent(adCard.transform, false);
        adOverlay.AddComponent<Image>().color = new Color(0.1f, 0.1f, 0.18f, 0.7f);
        stretchFull(adOverlay);
        TMP_Text adOverlayLabel = createCentredText(adOverlay, "Label",
            "No ad available", 30f, FontStyles.Normal, COL_TEXT_MUTED, 0f);
        RectTransform aoRT = adOverlayLabel.gameObject.GetComponent<RectTransform>();
        aoRT.anchorMin = new Vector2(0f, 0.5f);
        aoRT.anchorMax = new Vector2(1f, 0.5f);
        aoRT.sizeDelta = new Vector2(0f, 55f);
        adOverlay.SetActive(false);

        // Spend gold option
        (_, Button goldBtn) = createOptionCard(normalPanel, "SpendGoldCard",
            "option_card_normal", "icon_gold_coin", "#1A1400",
            "Spend gold", "Clear the track instantly",
            "50 G", "#2A2010", "#F5C842", "#5A4A10");

        TMP_Text goldCostText = goldBtn.transform.parent
            .GetComponentsInChildren<TMP_Text>()[2];

        // Shop option
        (_, Button shopBtn) = createOptionCard(normalPanel, "ShopCard",
            "option_card_normal", "icon_shop", "#101A10",
            "Visit shop", "Buy more powerups",
            "Shop", "#1A1040", "#9B8AEE", "#3A2A7A");

        addDivider(normalPanel, COL_DIVIDER);

        // Continue counter
        GameObject counterRow = createHRow(normalPanel, "CounterRow", 22f, 61f);
        TMP_Text continueCountText = createCentredText(counterRow, "ContinueCountText",
            "1 of 3 continues used this level",
            28f, FontStyles.Normal, COL_DANGER_MUTED, 61f);

        // Progress bar
        GameObject progressTrack = new GameObject("ProgressTrack");
        progressTrack.transform.SetParent(normalPanel.transform, false);
        progressTrack.AddComponent<Image>().color = COL_PROGRESS_BG;
        progressTrack.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 17f);
        progressTrack.AddComponent<LayoutElement>().preferredHeight = 17f;

        GameObject progressFill = new GameObject("ProgressFill");
        progressFill.transform.SetParent(progressTrack.transform, false);
        Image progressFillImg = progressFill.AddComponent<Image>();
        progressFillImg.color      = COL_PURPLE;
        progressFillImg.type       = Image.Type.Filled;
        progressFillImg.fillMethod = Image.FillMethod.Horizontal;
        progressFillImg.fillAmount = 0.33f;
        stretchFull(progressFill);

        // Quit link
        TMP_Text quitText = createCentredText(normalPanel, "QuitButton",
            "Quit level without saving", 33f, FontStyles.Normal, COL_TEXT_MUTED, 61f);
        Button quitBtn = quitText.gameObject.AddComponent<Button>();
        quitBtn.transition = Selectable.Transition.None;

        // ── HARD WALL PANEL ─────────────────────────────────────────────────
        GameObject hardWallPanel = createCentredModal(safeArea, "HardWallPanel", 886f,
            "stuck_panel_hardwall");

        VerticalLayoutGroup hwVLG = hardWallPanel.AddComponent<VerticalLayoutGroup>();
        hwVLG.childAlignment       = TextAnchor.UpperCenter;
        hwVLG.padding              = new RectOffset(50, 50, 61, 50);
        hwVLG.spacing              = 33f;
        hwVLG.childControlWidth    = true;
        hwVLG.childControlHeight   = false;
        hwVLG.childForceExpandWidth  = true;
        hwVLG.childForceExpandHeight = false;
        hardWallPanel.AddComponent<ContentSizeFitter>().verticalFit =
            ContentSizeFitter.FitMode.PreferredSize;

        createIconBadge(hardWallPanel, "WarnIcon", "icon_badge_red", "icon_warning", 155f);

        createCentredText(hardWallPanel, "Title",
            "Completely stuck", 50f, FontStyles.Bold, COL_DANGER, 78f);
        createCentredText(hardWallPanel, "Body",
            "No powerups, no gold, and no ad available.",
            33f, FontStyles.Normal, COL_DANGER_MUTED, 61f);

        addDivider(hardWallPanel, COL_DIVIDER_RED);

        // Shop — only escape on hard wall
        (_, Button hwShopBtn) = createOptionCard(hardWallPanel, "HardWallShopCard",
            "option_card_danger", "icon_shop_red", "#1A1010",
            "Visit shop", "Get powerups to continue",
            null, null, null, null);

        // Ad card — greyed out
        (GameObject hwAdCard, _) = createOptionCard(hardWallPanel, "HardWallAdCard",
            "option_card_normal", "icon_watch_ad", "#1A1010",
            "Watch a short ad", "No ad available right now",
            "N/A", "#252540", "#9B9BC4", "#3A3A5C");
        CanvasGroup hwAdCG = hwAdCard.AddComponent<CanvasGroup>();
        hwAdCG.alpha          = 0.35f;
        hwAdCG.interactable   = false;
        hwAdCG.blocksRaycasts = false;

        addDivider(hardWallPanel, COL_DIVIDER_RED);

        TMP_Text hwQuitText = createCentredText(hardWallPanel, "HardWallQuitButton",
            "Quit level without saving", 33f, FontStyles.Normal, COL_DANGER, 61f);
        Button hwQuitBtn = hwQuitText.gameObject.AddComponent<Button>();
        hwQuitBtn.transition = Selectable.Transition.None;

        hardWallPanel.SetActive(false);

        // ── GUIRef ──────────────────────────────────────────────────────────
        guiRef.EditorAddGO("NormalPanel",          normalPanel);
        guiRef.EditorAddGO("HardWallPanel",        hardWallPanel);
        guiRef.EditorAddGO("AdUnavailableOverlay", adOverlay);
        guiRef.EditorAddGO("HardWallAdCard",       hwAdCard);

        guiRef.EditorAddText("GoldCostText",       goldCostText);
        guiRef.EditorAddText("ContinueCountText",  continueCountText);

        guiRef.EditorAddImage("ContinueProgressFill", progressFillImg);

        guiRef.EditorAddButton("WatchAdButton",      adBtn);
        guiRef.EditorAddButton("SpendGoldButton",    goldBtn);
        guiRef.EditorAddButton("ShopButton",         shopBtn);
        guiRef.EditorAddButton("QuitButton",         quitBtn);
        guiRef.EditorAddButton("HardWallShopButton", hwShopBtn);
        guiRef.EditorAddButton("HardWallQuitButton", hwQuitBtn);

        root.AddComponent<StuckScreen>();

        bool success;
        PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH, out success);
        GameObject.DestroyImmediate(root);
        if (success) Debug.Log($"[StuckScreenBuilder] Saved to {PREFAB_PATH}");
        else         Debug.LogError("[StuckScreenBuilder] Failed to save prefab.");
        AssetDatabase.Refresh();
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    static void ensureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Resources/UI"))
            AssetDatabase.CreateFolder("Assets/Resources", "UI");
    }

    static void stretchFull(GameObject go)
    {
        RectTransform rt = go.GetComponent<RectTransform>();
        if (rt == null) rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    static GameObject createCentredModal(GameObject parent, string name,
        float width, string bgSprite)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        Image img = go.AddComponent<Image>();
        img.sprite = loadSprite(bgSprite);
        img.color = Color.white;
        img.raycastTarget = true;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot     = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(width, 0f);
        rt.anchoredPosition = Vector2.zero;
        return go;
    }

    static void createIconBadge(GameObject parent, string name,
        string bgSprite, string iconSprite, float size)
    {
        GameObject wrap = new GameObject(name);
        wrap.transform.SetParent(parent.transform, false);
        wrap.AddComponent<Image>().sprite = loadSprite(bgSprite);
        wrap.GetComponent<RectTransform>().sizeDelta = new Vector2(size, size);
        LayoutElement le = wrap.AddComponent<LayoutElement>();
        le.preferredWidth = size; le.minWidth = size;
        le.preferredHeight = size; le.minHeight = size;

        GameObject iconGO = new GameObject("Icon");
        iconGO.transform.SetParent(wrap.transform, false);
        iconGO.AddComponent<Image>().sprite = loadSprite(iconSprite);
        iconGO.GetComponent<Image>().preserveAspect = true;
        RectTransform irt = iconGO.GetComponent<RectTransform>();
        irt.anchorMin = new Vector2(0.15f, 0.15f);
        irt.anchorMax = new Vector2(0.85f, 0.85f);
        irt.offsetMin = Vector2.zero; irt.offsetMax = Vector2.zero;
    }

    static TMP_Text createCentredText(GameObject parent, string name, string content,
        float size, FontStyles style, Color color, float height)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        TMP_Text t = go.AddComponent<TextMeshProUGUI>();
        t.text = content; t.fontSize = size; t.fontStyle = style; t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, height);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = height; le.flexibleWidth = 1f;
        return t;
    }

    static (GameObject card, Button btn) createOptionCard(
        GameObject parent, string cardName, string bgSprite,
        string iconSprite, string iconBgHex,
        string title, string subtitle,
        string badgeLabel, string badgeBgHex,
        string badgeTextHex, string badgeBorderHex)
    {
        GameObject card = new GameObject(cardName);
        card.transform.SetParent(parent.transform, false);
        card.AddComponent<Image>().sprite = loadSprite(bgSprite);
        card.GetComponent<Image>().color = Color.white;
        Button btn = card.AddComponent<Button>();
        card.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 188f);
        LayoutElement le = card.AddComponent<LayoutElement>();
        le.preferredHeight = 188f; le.flexibleWidth = 1f;

        HorizontalLayoutGroup hlg = card.AddComponent<HorizontalLayoutGroup>();
        hlg.padding              = new RectOffset(39, 39, 33, 33);
        hlg.spacing              = 33f;
        hlg.childAlignment       = TextAnchor.MiddleLeft;
        hlg.childControlWidth    = true;
        hlg.childControlHeight   = true;
        hlg.childForceExpandWidth  = false;
        hlg.childForceExpandHeight = false;

        // Icon slot
        if (!string.IsNullOrEmpty(iconSprite))
        {
            GameObject iconWrap = new GameObject("IconWrap");
            iconWrap.transform.SetParent(card.transform, false);
            if (!string.IsNullOrEmpty(iconBgHex))
            {
                ColorUtility.TryParseHtmlString(iconBgHex, out Color c);
                iconWrap.AddComponent<Image>().color = c;
            }
            else
            {
                iconWrap.AddComponent<Image>().color = Color.clear;
            }
            iconWrap.GetComponent<RectTransform>().sizeDelta = new Vector2(111f, 111f);
            LayoutElement iwLE = iconWrap.AddComponent<LayoutElement>();
            iwLE.preferredWidth = 111f; iwLE.minWidth = 111f;
            iwLE.preferredHeight = 111f;

            GameObject iconGO = new GameObject("Icon");
            iconGO.transform.SetParent(iconWrap.transform, false);
            iconGO.AddComponent<Image>().sprite = loadSprite(iconSprite);
            iconGO.GetComponent<Image>().preserveAspect = true;
            RectTransform irt = iconGO.GetComponent<RectTransform>();
            irt.anchorMin = new Vector2(0.12f, 0.12f);
            irt.anchorMax = new Vector2(0.88f, 0.88f);
            irt.offsetMin = Vector2.zero; irt.offsetMax = Vector2.zero;
        }

        // Text stack
        GameObject textStack = new GameObject("TextStack");
        textStack.transform.SetParent(card.transform, false);
        VerticalLayoutGroup tsVLG = textStack.AddComponent<VerticalLayoutGroup>();
        tsVLG.spacing = 6f;
        tsVLG.childControlWidth = true; tsVLG.childControlHeight = false;
        tsVLG.childForceExpandWidth = true;
        textStack.AddComponent<LayoutElement>().flexibleWidth = 1f;

        TMP_Text titleText = createCentredText(textStack, "Title", title,
            36f, FontStyles.Bold, COL_TEXT_PRIMARY, 55f);
        titleText.alignment = TextAlignmentOptions.Left;

        if (!string.IsNullOrEmpty(subtitle))
        {
            TMP_Text subText = createCentredText(textStack, "Subtitle", subtitle,
                30f, FontStyles.Normal, COL_TEXT_MUTED, 44f);
            subText.alignment = TextAlignmentOptions.Left;
        }

        // Badge
        if (!string.IsNullOrEmpty(badgeLabel))
        {
            GameObject badge = new GameObject("Badge");
            badge.transform.SetParent(card.transform, false);
            if (!string.IsNullOrEmpty(badgeBgHex))
            {
                ColorUtility.TryParseHtmlString(badgeBgHex, out Color c);
                badge.AddComponent<Image>().color = c;
            }
            else
            {
                badge.AddComponent<Image>().color = Color.clear;
            }
            badge.GetComponent<RectTransform>().sizeDelta = new Vector2(166f, 72f);
            LayoutElement bLE = badge.AddComponent<LayoutElement>();
            bLE.preferredWidth = 166f; bLE.minWidth = 166f;
            bLE.preferredHeight = 72f;

            TMP_Text badgeText = createCentredText(badge, "Label", badgeLabel,
                30f, FontStyles.Bold, Color.white, 72f);
            if (!string.IsNullOrEmpty(badgeTextHex))
            {
                ColorUtility.TryParseHtmlString(badgeTextHex, out Color c);
                badgeText.color = c;
            }
            stretchFull(badgeText.gameObject);
        }

        return (card, btn);
    }

    static GameObject createHRow(GameObject parent, string name,
        float spacing, float height)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        HorizontalLayoutGroup hlg = go.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing              = spacing;
        hlg.childAlignment       = TextAnchor.MiddleCenter;
        hlg.childControlWidth    = true;
        hlg.childControlHeight   = true;
        hlg.childForceExpandWidth  = true;
        hlg.childForceExpandHeight = false;
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, height);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = height; le.flexibleWidth = 1f;
        return go;
    }

    static void addDivider(GameObject parent, Color color)
    {
        GameObject go = new GameObject("Divider");
        go.transform.SetParent(parent.transform, false);
        go.AddComponent<Image>().color = color;
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 3f);
        go.AddComponent<LayoutElement>().preferredHeight = 3f;
    }

    static Sprite loadSprite(string name)
    {
        string path   = SPRITE_PATH + name + ".png";
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
            Debug.LogWarning($"[StuckScreenBuilder] Sprite not found: {path}. Assign manually.");
        return sprite;
    }
}
#endif
