#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

/// <summary>
/// Editor tool: builds ShopScreen.prefab into Assets/Resources/UI/.
/// Run via menu: DOD / UI / Build ShopScreen Prefab
///
/// Layout (scrollable full screen):
///   TopBar        — back button | "Shop" title | gold pill
///   Powerups section
///     FeaturedCard  — bundle (IAP)
///     BumperCard    — ×5 bumpers
///     WildcardCard  — ×3 wildcards
///     BombCard      — ×3 bombs
///   Gold section
///     2×2 gold pack grid (100 / 250 / 600 / 1400)
///   RestoreLink
/// </summary>
public static class ShopScreenBuilder
{
    const string PREFAB_PATH = "Assets/Resources/UI/ShopScreen.prefab";
    const string SPRITE_PATH = "Assets/Sprites/UI/ShopAndSettings/";

    static readonly Color COL_BG           = new Color(0.102f, 0.102f, 0.180f, 1f);
    static readonly Color COL_PANEL        = new Color(0.145f, 0.145f, 0.251f, 1f);
    static readonly Color COL_FEATURED     = new Color(0.165f, 0.165f, 0.314f, 1f);
    static readonly Color COL_GOLD_BEST    = new Color(0.102f, 0.086f, 0.000f, 1f);
    static readonly Color COL_TEXT_PRIMARY = new Color(0.933f, 0.933f, 0.973f, 1f);
    static readonly Color COL_TEXT_MUTED   = new Color(0.608f, 0.608f, 0.769f, 1f);
    static readonly Color COL_GOLD         = new Color(0.961f, 0.784f, 0.259f, 1f);
    static readonly Color COL_PURPLE       = new Color(0.482f, 0.361f, 0.961f, 1f);
    static readonly Color COL_WHITE        = Color.white;
    static readonly Color COL_TRANSPARENT  = new Color(0f, 0f, 0f, 0f);

    [MenuItem("DOD/UI/Build ShopScreen Prefab")]
    public static void Build()
    {
        ensureFolders();

        GameObject root = new GameObject("ShopScreen");
        setupCanvas(root, 5);

        // Full-screen background
        createBg(root, COL_BG);

        // Safe area
        GameObject safeArea = new GameObject("SafeArea");
        safeArea.transform.SetParent(root.transform, false);
        RectTransform saRT = safeArea.AddComponent<RectTransform>();
        saRT.anchorMin = Vector2.zero; saRT.anchorMax = Vector2.one;
        saRT.offsetMin = Vector2.zero; saRT.offsetMax = Vector2.zero;
        safeArea.AddComponent<SafeAreaHandler>();

        // Scroll view fills safe area
        GameObject scrollView = new GameObject("ScrollView");
        scrollView.transform.SetParent(safeArea.transform, false);
        ScrollRect sr = scrollView.AddComponent<ScrollRect>();
        sr.horizontal = false; sr.vertical = true;
        sr.scrollSensitivity = 83f;
        stretchFull(scrollView);

        // Viewport
        GameObject viewport = new GameObject("Viewport");
        viewport.transform.SetParent(scrollView.transform, false);
        viewport.AddComponent<RectMask2D>();
        stretchFull(viewport);
        sr.viewport = viewport.GetComponent<RectTransform>();

        // Content container
        GameObject content = new GameObject("Content");
        content.transform.SetParent(viewport.transform, false);
        VerticalLayoutGroup vlg = content.AddComponent<VerticalLayoutGroup>();
        vlg.padding              = new RectOffset(14, 14, 0, 24);
        vlg.spacing              = 33f;
        vlg.childControlWidth    = true;
        vlg.childControlHeight   = false;
        vlg.childForceExpandWidth  = true;
        vlg.childForceExpandHeight = false;
        ContentSizeFitter csf = content.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        RectTransform contentRT = content.GetComponent<RectTransform>();
        contentRT.anchorMin = new Vector2(0f, 1f);
        contentRT.anchorMax = new Vector2(1f, 1f);
        contentRT.pivot     = new Vector2(0.5f, 1f);
        contentRT.offsetMin = Vector2.zero;
        contentRT.offsetMax = Vector2.zero;
        sr.content = contentRT;

        GUIRef guiRef = root.AddComponent<GUIRef>();

        // ── TOP BAR ───────────────────────────────────────────────────────────
        GameObject topBar = createHRow(content, "TopBar", 22f, 155f);
        topBar.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(0, 0, 14, 6);
        topBar.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;

        // Gold pill (left side)
        GameObject goldPill = new GameObject("GoldPill");
        goldPill.transform.SetParent(topBar.transform, false);
        goldPill.AddComponent<Image>().color = COL_PANEL;
        HorizontalLayoutGroup gpHLG = goldPill.AddComponent<HorizontalLayoutGroup>();
        gpHLG.padding   = new RectOffset(8, 12, 0, 0);
        gpHLG.spacing   = 14f;
        gpHLG.childAlignment       = TextAnchor.MiddleCenter;
        gpHLG.childControlWidth    = true;
        gpHLG.childControlHeight   = false;
        gpHLG.childForceExpandWidth  = false;
        gpHLG.childForceExpandHeight = false;
        goldPill.GetComponent<RectTransform>().sizeDelta = new Vector2(222f, 94f);
        LayoutElement gpLE = goldPill.AddComponent<LayoutElement>();
        gpLE.preferredHeight = 94f; gpLE.minWidth = 194f; gpLE.flexibleWidth = 0f;
        createImageSlot(goldPill, "GoldIcon", 50f, 50f, "icon_gold_coin");
        TMP_Text goldText = createText(goldPill, "GoldText", "340",
            36f, FontStyles.Bold, COL_GOLD, 94f);

        createFlexSpacer(topBar);
        TMP_Text titleText = createText(topBar, "ScreenTitle", "Shop",
            44f, FontStyles.Bold, COL_TEXT_PRIMARY, 94f);
        titleText.alignment = TextAlignmentOptions.Center;
        createFlexSpacer(topBar);

        // Close button (right side)
        Button backBtn = createCloseBtn(topBar, "BackButton", 94f);

        guiRef.EditorAddButton("BackButton", backBtn);
        guiRef.EditorAddText("GoldText",    goldText);

        // ── POWERUPS SECTION ──────────────────────────────────────────────────
        createSectionLabel(content, "Powerups");

        // Featured bundle card
        (Button bundleBtn, TMP_Text bundlePrice) = createShopCard(content,
            "BundleCard", "shop_card_featured", "icon_bundle", "#1A1040",
            "Powerup bundle", "5× Bumper · 3× Wildcard · 3× Bomb",
            "$2.99", true, "Best value");
        guiRef.EditorAddButton("BundleButton", bundleBtn);
        guiRef.EditorAddText("BundlePrice",   bundlePrice);

        // Individual powerup cards
        (Button bumperBtn, TMP_Text bumperPrice) = createShopCard(content,
            "BumperCard", "shop_card_normal", "icon_bumper", "#1A1010",
            "Bumper ×5", "Ejects one container from the track", "$0.99");
        guiRef.EditorAddButton("BumperButton", bumperBtn);
        guiRef.EditorAddText("BumperPrice",   bumperPrice);

        (Button wildcardBtn, TMP_Text wildcardPrice) = createShopCard(content,
            "WildcardCard", "shop_card_normal", "icon_wildcard", "#1A1400",
            "Wildcard ×3", "Matches any colour", "$0.99");
        guiRef.EditorAddButton("WildcardButton", wildcardBtn);
        guiRef.EditorAddText("WildcardPrice",   wildcardPrice);

        (Button bombBtn, TMP_Text bombPrice) = createShopCard(content,
            "BombCard", "shop_card_normal", "icon_bomb", "#1A0E08",
            "Bomb ×3", "Clears all dots of one colour", "$0.99");
        guiRef.EditorAddButton("BombButton", bombBtn);
        guiRef.EditorAddText("BombPrice",   bombPrice);

        // ── GOLD SECTION ──────────────────────────────────────────────────────
        createSectionLabel(content, "Gold");

        // 2×2 grid
        GameObject goldGrid = new GameObject("GoldGrid");
        goldGrid.transform.SetParent(content.transform, false);
        GridLayoutGroup glg = goldGrid.AddComponent<GridLayoutGroup>();
        glg.constraint      = GridLayoutGroup.Constraint.FixedColumnCount;
        glg.constraintCount = 2;
        glg.cellSize        = new Vector2(487f, 277f);
        glg.spacing         = new Vector2(28f, 28f);
        glg.childAlignment  = TextAnchor.UpperCenter;
        ContentSizeFitter goldCSF = goldGrid.AddComponent<ContentSizeFitter>();
        goldCSF.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        goldGrid.AddComponent<LayoutElement>().flexibleWidth = 1f;

        (Button g100Btn, TMP_Text g100Price)  = createGoldCard(goldGrid, "Gold100",  "100 G",  "$0.99",  false);
        (Button g600Btn, TMP_Text g600Price)  = createGoldCard(goldGrid, "Gold600",  "600 G",  "$4.99",  true);
        (Button g250Btn, TMP_Text g250Price)  = createGoldCard(goldGrid, "Gold250",  "250 G",  "$1.99",  false);
        (Button g1400Btn, TMP_Text g1400Price)= createGoldCard(goldGrid, "Gold1400", "1400 G", "$9.99",  false);

        guiRef.EditorAddButton("Gold100Button",  g100Btn);
        guiRef.EditorAddButton("Gold250Button",  g250Btn);
        guiRef.EditorAddButton("Gold600Button",  g600Btn);
        guiRef.EditorAddButton("Gold1400Button", g1400Btn);
        guiRef.EditorAddText("Gold100Price",  g100Price);
        guiRef.EditorAddText("Gold250Price",  g250Price);
        guiRef.EditorAddText("Gold600Price",  g600Price);
        guiRef.EditorAddText("Gold1400Price", g1400Price);

        // Restore link
        TMP_Text restoreText = createText(content, "RestoreButton",
            "Restore purchases", 33f, FontStyles.Normal, COL_TEXT_MUTED, 89f);
        restoreText.alignment = TextAlignmentOptions.Center;
        Button restoreBtn = restoreText.gameObject.AddComponent<Button>();
        restoreBtn.transition = Selectable.Transition.None;
        guiRef.EditorAddButton("RestoreButton", restoreBtn);

        root.AddComponent<ShopScreen>();
        savePrefab(root, PREFAB_PATH);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    static (Button btn, TMP_Text priceText) createShopCard(
        GameObject parent, string name, string bgSprite, string iconSprite,
        string iconBgHex, string title, string subtitle, string price,
        bool featured = false, string badgeLabel = null)
    {
        GameObject card = new GameObject(name);
        card.transform.SetParent(parent.transform, false);
        Image cardBg = card.AddComponent<Image>();
        cardBg.sprite = loadSprite(bgSprite);
        cardBg.color  = Color.white;
        Button btn = card.AddComponent<Button>();
        card.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 199f);
        LayoutElement le = card.AddComponent<LayoutElement>();
        le.preferredHeight = 199f; le.flexibleWidth = 1f;

        HorizontalLayoutGroup hlg = card.AddComponent<HorizontalLayoutGroup>();
        hlg.padding   = new RectOffset(14, 14, 14, 14);
        hlg.spacing   = 33f;
        hlg.childAlignment       = TextAnchor.MiddleLeft;
        hlg.childControlWidth    = true;
        hlg.childControlHeight   = true;
        hlg.childForceExpandWidth  = false;
        hlg.childForceExpandHeight = false;

        // Featured badge (absolute position above card)
        if (!string.IsNullOrEmpty(badgeLabel))
        {
            GameObject badge = new GameObject("FeaturedBadge");
            badge.transform.SetParent(card.transform, false);
            Image badgeBg = badge.AddComponent<Image>();
            badgeBg.sprite = loadSprite("badge_featured");
            badgeBg.color  = Color.white;
            RectTransform bRT = badge.GetComponent<RectTransform>();
            bRT.anchorMin = new Vector2(0f, 1f);
            bRT.anchorMax = new Vector2(0f, 1f);
            bRT.pivot     = new Vector2(0f, 0f);
            bRT.anchoredPosition = new Vector2(39f, 11f);
            bRT.sizeDelta = new Vector2(222f, 55f);
            TMP_Text badgeTxt = createText(badge, "Label", badgeLabel,
                25f, FontStyles.Bold, new Color(0.784f, 0.753f, 0.973f, 1f), 55f);
            badgeTxt.alignment = TextAlignmentOptions.Center;
            stretchFull(badgeTxt.gameObject);
        }

        // Icon
        Color iconBgColor; ColorUtility.TryParseHtmlString(iconBgHex, out iconBgColor);
        GameObject iconWrap = new GameObject("IconWrap");
        iconWrap.transform.SetParent(card.transform, false);
        iconWrap.AddComponent<Image>().color = iconBgColor;
        iconWrap.GetComponent<RectTransform>().sizeDelta = new Vector2(122f, 122f);
        LayoutElement iwLE = iconWrap.AddComponent<LayoutElement>();
        iwLE.preferredWidth = 122f; iwLE.minWidth = 122f; iwLE.preferredHeight = 122f;
        createImageSlot(iconWrap, "Icon", 78f, 78f, iconSprite);

        // Text stack
        GameObject textStack = new GameObject("TextStack");
        textStack.transform.SetParent(card.transform, false);
        VerticalLayoutGroup tsVLG = textStack.AddComponent<VerticalLayoutGroup>();
        tsVLG.spacing = 6f;
        tsVLG.childControlWidth = true; tsVLG.childControlHeight = false;
        tsVLG.childForceExpandWidth = true;
        textStack.AddComponent<LayoutElement>().flexibleWidth = 1f;

        TMP_Text titleTxt = createText(textStack, "Title", title,
            36f, FontStyles.Bold, new Color(0.933f, 0.933f, 0.973f, 1f), 55f);
        titleTxt.alignment = TextAlignmentOptions.Left;
        TMP_Text subTxt = createText(textStack, "Subtitle", subtitle,
            28f, FontStyles.Normal, new Color(0.608f, 0.608f, 0.769f, 1f), 39f);
        subTxt.alignment = TextAlignmentOptions.Left;

        // Price button
        GameObject priceBtn = new GameObject("PriceButton");
        priceBtn.transform.SetParent(card.transform, false);
        Image priceBg = priceBtn.AddComponent<Image>();
        priceBg.sprite = loadSprite("btn_buy_purple");
        priceBg.color  = Color.white;
        priceBtn.AddComponent<Button>();
        priceBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(188f, 100f);
        LayoutElement pLE = priceBtn.AddComponent<LayoutElement>();
        pLE.preferredWidth = 188f; pLE.minWidth = 166f; pLE.preferredHeight = 100f;
        TMP_Text priceText = createText(priceBtn, "PriceLabel", price,
            30f, FontStyles.Bold, Color.white, 100f);
        priceText.alignment = TextAlignmentOptions.Center;
        stretchFull(priceText.gameObject);

        return (btn, priceText);
    }

    static (Button btn, TMP_Text priceText) createGoldCard(
        GameObject parent, string name, string amount, string price, bool isBest)
    {
        GameObject card = new GameObject(name);
        card.transform.SetParent(parent.transform, false);
        Image bg = card.AddComponent<Image>();
        bg.sprite = loadSprite(isBest ? "gold_card_best" : "gold_card_normal");
        bg.color  = Color.white;
        Button btn = card.AddComponent<Button>();

        VerticalLayoutGroup vlg = card.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment        = TextAnchor.MiddleCenter;
        vlg.padding               = new RectOffset(10, 10, 12, 12);
        vlg.spacing               = 11f;
        vlg.childControlWidth     = true;
        vlg.childControlHeight    = false;
        vlg.childForceExpandWidth = true;

        if (isBest)
        {
            TMP_Text bestBadge = createText(card, "BestBadge", "Best value",
                25f, FontStyles.Bold, new Color(0.961f, 0.784f, 0.259f, 1f), 44f);
            bestBadge.alignment = TextAlignmentOptions.Center;
        }

        TMP_Text amountText = createText(card, "Amount", amount,
            42f, FontStyles.Bold, new Color(0.961f, 0.784f, 0.259f, 1f), 61f);
        amountText.alignment = TextAlignmentOptions.Center;

        TMP_Text priceText = createText(card, "Price", price,
            28f, FontStyles.Normal, new Color(0.608f, 0.608f, 0.769f, 1f), 39f);
        priceText.alignment = TextAlignmentOptions.Center;

        // Buy button
        GameObject buyBtn = new GameObject("BuyBtn");
        buyBtn.transform.SetParent(card.transform, false);
        Image buyBg = buyBtn.AddComponent<Image>();
        buyBg.sprite = loadSprite(isBest ? "btn_buy_gold" : "btn_buy_gold_outline");
        buyBg.color  = Color.white;
        buyBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 78f);
        buyBtn.AddComponent<LayoutElement>().preferredHeight = 78f;
        TMP_Text buyLabel = createText(buyBtn, "Label", "Buy",
            30f, FontStyles.Bold,
            isBest ? new Color(0.353f, 0.251f, 0f, 1f)
                   : new Color(0.961f, 0.784f, 0.259f, 1f), 78f);
        buyLabel.alignment = TextAlignmentOptions.Center;
        stretchFull(buyLabel.gameObject);

        return (btn, priceText);
    }

    static void createSectionLabel(GameObject parent, string text)
    {
        TMP_Text t = createText(parent, $"{text}Label", text.ToUpper(),
            30f, FontStyles.Normal, new Color(0.608f, 0.608f, 0.769f, 1f), 55f);
        t.characterSpacing = 60f;
        t.alignment = TextAlignmentOptions.Left;
    }

    static void ensureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Resources/UI"))
            AssetDatabase.CreateFolder("Assets/Resources", "UI");
    }

    static void setupCanvas(GameObject root, int sortOrder)
    {
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortOrder;
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight  = 0.14f;
        root.AddComponent<GraphicRaycaster>();
    }

    static void createBg(GameObject parent, Color color)
    {
        GameObject go = new GameObject("Background");
        go.transform.SetParent(parent.transform, false);
        go.AddComponent<Image>().color = color;
        stretchFull(go);
    }

    static void stretchFull(GameObject go)
    {
        RectTransform rt = go.GetComponent<RectTransform>();
        if (rt == null) rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    static GameObject createHRow(GameObject parent, string name,
        float spacing, float height)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        HorizontalLayoutGroup hlg = go.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = spacing;
        hlg.childAlignment       = TextAnchor.MiddleLeft;
        hlg.childControlWidth    = true;
        hlg.childControlHeight   = true;
        hlg.childForceExpandWidth  = false;
        hlg.childForceExpandHeight = false;
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, height);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = height; le.flexibleWidth = 1f;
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
        img.color = Color.white; img.preserveAspect = true;
        if (!string.IsNullOrEmpty(spriteName)) img.sprite = loadSprite(spriteName);
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(w, h);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredWidth = w; le.minWidth = w;
        le.preferredHeight = h; le.minHeight = h;
        return img;
    }

    static Button createIconBtn(GameObject parent, string name,
        string spriteName, float size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        Image img = go.AddComponent<Image>();
        img.sprite = loadSprite(spriteName); img.color = Color.white;
        Button btn = go.AddComponent<Button>();
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(size, size);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredWidth = size; le.minWidth = size;
        le.preferredHeight = size; le.minHeight = size;
        le.flexibleWidth = 0f;
        return btn;
    }

    static Button createCloseBtn(GameObject parent, string name, float size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        go.AddComponent<Image>().color = COL_PANEL;
        Button btn = go.AddComponent<Button>();
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(size, size);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredWidth = size; le.minWidth = size;
        le.preferredHeight = size; le.minHeight = size;
        le.flexibleWidth = 0f;
        GameObject txtGO = new GameObject("Label");
        txtGO.transform.SetParent(go.transform, false);
        TextMeshProUGUI t = txtGO.AddComponent<TextMeshProUGUI>();
        t.text = "\u2715"; t.fontSize = 44f; t.fontStyle = FontStyles.Normal;
        t.color = COL_TEXT_PRIMARY;
        t.alignment = TextAlignmentOptions.Center;
        RectTransform trt = txtGO.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
        return btn;
    }

    static void createFlexSpacer(GameObject parent)
    {
        GameObject go = new GameObject("FlexSpacer");
        go.transform.SetParent(parent.transform, false);
        go.AddComponent<LayoutElement>().flexibleWidth = 1f;
        go.GetComponent<RectTransform>().sizeDelta = Vector2.zero;
    }

    static void savePrefab(GameObject root, string path)
    {
        bool success;
        PrefabUtility.SaveAsPrefabAsset(root, path, out success);
        GameObject.DestroyImmediate(root);
        if (success) Debug.Log($"[ShopScreenBuilder] Saved to {path}");
        else         Debug.LogError($"[ShopScreenBuilder] Failed to save {path}");
        AssetDatabase.Refresh();
    }

    static Sprite loadSprite(string name)
    {
        string path   = SPRITE_PATH + name + ".png";
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
            Debug.LogWarning($"[ShopScreenBuilder] Sprite not found: {path}. Assign manually.");
        return sprite;
    }
}
#endif
