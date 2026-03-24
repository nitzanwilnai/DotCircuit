#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

public static class PurchaseSuccessPopupBuilder
{
    const string PREFAB_PATH = "Assets/Resources/UI/PurchaseSuccessPopup.prefab";
    const string SPRITE_PATH = "Assets/Sprites/UI/PurchaseSuccessPopup/";

    static readonly Color COL_OVERLAY      = new Color(0.039f, 0.039f, 0.094f, 0.88f);
    static readonly Color COL_WHITE        = Color.white;
    static readonly Color COL_DIVIDER      = new Color(0.227f, 0.227f, 0.361f, 1f);
    static readonly Color COL_TEXT_PRIMARY = new Color(0.933f, 0.933f, 0.973f, 1f);
    static readonly Color COL_TEXT_MUTED   = new Color(0.608f, 0.608f, 0.769f, 1f);
    static readonly Color COL_GOLD_LABEL   = new Color(0.541f, 0.478f, 0.188f, 1f);
    static readonly Color COL_GOLD         = new Color(0.961f, 0.784f, 0.259f, 1f);

    static readonly Color COL_ICON_BUMPER   = new Color(0.102f, 0.063f, 0.063f, 1f);
    static readonly Color COL_ICON_WILDCARD = new Color(0.102f, 0.078f, 0.000f, 1f);
    static readonly Color COL_ICON_BOMB     = new Color(0.102f, 0.055f, 0.031f, 1f);
    static readonly Color COL_ICON_GOLD     = new Color(0.102f, 0.078f, 0.000f, 1f);

    static readonly Color COL_QTY_BUMPER   = new Color(0.608f, 0.608f, 0.769f, 1f);
    static readonly Color COL_QTY_WILDCARD = new Color(0.961f, 0.784f, 0.259f, 1f);
    static readonly Color COL_QTY_BOMB     = new Color(0.831f, 0.353f, 0.188f, 1f);
    static readonly Color COL_QTY_GOLD     = new Color(0.961f, 0.784f, 0.259f, 1f);

    [MenuItem("DOD/UI/Build PurchaseSuccessPopup Prefab")]
    public static void Build()
    {
        ensureFolders();

        GameObject root = new GameObject("PurchaseSuccessPopup");
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30;
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight  = 0.5f;
        root.AddComponent<GraphicRaycaster>();

        // Dim overlay
        GameObject overlay = new GameObject("Overlay");
        overlay.transform.SetParent(root.transform, false);
        overlay.AddComponent<Image>().color = COL_OVERLAY;
        stretchFull(overlay);

        GUIRef guiRef = root.AddComponent<GUIRef>();

        // ── Modal sheet ─────────────────────────────────────────────────
        GameObject sheet = new GameObject("Sheet");
        sheet.transform.SetParent(root.transform, false);
        Image sheetBg = sheet.AddComponent<Image>();
        sheetBg.sprite = loadSprite("popup_panel");
        sheetBg.color  = COL_WHITE;
        sheetBg.type   = Image.Type.Sliced;
        RectTransform sheetRT = sheet.GetComponent<RectTransform>();
        sheetRT.anchorMin = new Vector2(0.5f, 0.5f);
        sheetRT.anchorMax = new Vector2(0.5f, 0.5f);
        sheetRT.pivot     = new Vector2(0.5f, 0.5f);
        sheetRT.anchoredPosition = Vector2.zero;
        sheetRT.sizeDelta = new Vector2(886f, 0f);  // 320 * 2.77
        sheet.AddComponent<ContentSizeFitter>().verticalFit =
            ContentSizeFitter.FitMode.PreferredSize;

        VerticalLayoutGroup sheetVLG = sheet.AddComponent<VerticalLayoutGroup>();
        sheetVLG.childAlignment       = TextAnchor.UpperCenter;
        sheetVLG.padding              = new RectOffset(50, 50, 44, 36);
        sheetVLG.spacing              = 20f;
        sheetVLG.childControlWidth    = true;
        sheetVLG.childControlHeight   = false;
        sheetVLG.childForceExpandWidth  = true;
        sheetVLG.childForceExpandHeight = false;

        // ── Success badge ───────────────────────────────────────────────
        GameObject badgeGreen = createBadge(sheet, "BadgeIconGreen",
            "badge_success_green", "icon_check_green");
        GameObject badgeGold = createBadge(sheet, "BadgeIconGold",
            "badge_success_gold", "icon_check_gold");
        badgeGold.SetActive(false);

        // ── Title + subtitle ────────────────────────────────────────────
        TMP_Text titleText = createCentredText(sheet, "TitleText",
            "Purchase successful!", 47f, FontStyles.Bold, COL_TEXT_PRIMARY, 72f);
        TMP_Text subText = createCentredText(sheet, "SubtitleText",
            "Items added to your inventory", 33f, FontStyles.Normal, COL_TEXT_MUTED, 50f);

        addDivider(sheet);

        // ── Reward row pool ─────────────────────────────────────────────
        string[] defaultNames    = { "Bumper",   "Wildcard",   "Bomb",     "Gold"     };
        string[] defaultDescs    = { "Ejects one container", "Matches any colour",
                                     "Clears one colour",   "Spend on continues" };
        string[] defaultIcons    = { "icon_bumper", "icon_wildcard", "icon_bomb", "icon_gold_coin" };
        Color[]  defaultIconBgs  = { COL_ICON_BUMPER, COL_ICON_WILDCARD,
                                     COL_ICON_BOMB,   COL_ICON_GOLD };
        Color[]  defaultQtyColors= { COL_QTY_BUMPER, COL_QTY_WILDCARD,
                                     COL_QTY_BOMB,   COL_QTY_GOLD };
        string[] defaultQtys     = { "+5", "+3", "+3", "+600" };

        for (int i = 0; i < 4; i++)
        {
            (GameObject rowGO, Image icon, TMP_Text name, TMP_Text desc, TMP_Text qty) =
                createRewardRow(sheet, i, defaultIcons[i], defaultIconBgs[i],
                    defaultNames[i], defaultDescs[i],
                    defaultQtys[i], defaultQtyColors[i]);

            guiRef.EditorAddGO($"RewardRow_{i}",     rowGO);
            guiRef.EditorAddImage($"RewardIcon_{i}",  icon);
            guiRef.EditorAddText($"RewardName_{i}",  name);
            guiRef.EditorAddText($"RewardDesc_{i}",  desc);
            guiRef.EditorAddText($"RewardQty_{i}",   qty);

            // Hide rows 3+ by default so ContentSizeFitter calculates correctly
            if (i >= 3) rowGO.SetActive(false);
        }

        // ── Gold balance row (hidden by default) ────────────────────────
        GameObject goldRow = new GameObject("GoldBalanceRow");
        goldRow.transform.SetParent(sheet.transform, false);
        Image goldRowBg = goldRow.AddComponent<Image>();
        goldRowBg.sprite = loadSprite("gold_balance_row_bg");
        goldRowBg.color  = COL_WHITE;
        goldRowBg.type   = Image.Type.Sliced;
        goldRow.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 133f); // 48*2.77
        goldRow.AddComponent<LayoutElement>().preferredHeight = 133f;

        HorizontalLayoutGroup grHLG = goldRow.AddComponent<HorizontalLayoutGroup>();
        grHLG.padding   = new RectOffset(39, 39, 0, 0); // 14*2.77
        grHLG.spacing   = 22f; // 8*2.77
        grHLG.childAlignment       = TextAnchor.MiddleLeft;
        grHLG.childControlWidth    = true;
        grHLG.childControlHeight   = true;
        grHLG.childForceExpandWidth  = false;
        grHLG.childForceExpandHeight = false;

        TMP_Text goldLabel = createText(goldRow, "GoldBalanceLabel",
            "New balance", 33f, FontStyles.Bold, COL_GOLD_LABEL, 133f);
        goldLabel.GetComponent<LayoutElement>().flexibleWidth = 1f;

        GameObject coinGO = new GameObject("CoinIcon");
        coinGO.transform.SetParent(goldRow.transform, false);
        Image coinImg = coinGO.AddComponent<Image>();
        coinImg.sprite = loadSprite("icon_gold_coin");
        coinImg.preserveAspect = true;
        coinGO.GetComponent<RectTransform>().sizeDelta = new Vector2(55f, 55f); // 20*2.77
        LayoutElement coinLE = coinGO.AddComponent<LayoutElement>();
        coinLE.preferredWidth = 55f; coinLE.minWidth = 55f;
        coinLE.preferredHeight = 55f;

        TMP_Text goldAmount = createText(goldRow, "GoldBalanceAmount",
            "940", 44f, FontStyles.Bold, COL_GOLD, 133f);
        goldAmount.alignment = TextAlignmentOptions.Right;
        goldAmount.GetComponent<LayoutElement>().flexibleWidth = 0f;

        goldRow.SetActive(false);

        addDivider(sheet);

        // ── CTA button ──────────────────────────────────────────────────
        GameObject ctaGO = new GameObject("CtaButton");
        ctaGO.transform.SetParent(sheet.transform, false);
        Image ctaBg = ctaGO.AddComponent<Image>();
        ctaBg.sprite = loadSprite("btn_cta");
        ctaBg.color  = COL_WHITE;
        ctaBg.type   = Image.Type.Sliced;
        ctaGO.AddComponent<Button>();
        ctaGO.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 144f); // 52*2.77
        ctaGO.AddComponent<LayoutElement>().preferredHeight = 144f;

        TMP_Text ctaLabel = createCentredText(ctaGO, "CtaLabel",
            "Awesome, thanks!", 39f, FontStyles.Bold, COL_WHITE, 144f);
        stretchFull(ctaLabel.gameObject);

        // ── Wire GUIRef ─────────────────────────────────────────────────
        guiRef.EditorAddGO("BadgeIconGreen",      badgeGreen);
        guiRef.EditorAddGO("BadgeIconGold",       badgeGold);
        guiRef.EditorAddText("TitleText",         titleText);
        guiRef.EditorAddText("SubtitleText",      subText);
        guiRef.EditorAddGO("GoldBalanceRow",      goldRow);
        guiRef.EditorAddText("GoldBalanceAmount",  goldAmount);
        guiRef.EditorAddButton("CtaButton",       ctaGO.GetComponent<Button>());

        PurchaseSuccessPopup popup = root.AddComponent<PurchaseSuccessPopup>();

        // Assign serialized sprite fields for runtime use
        var so = new SerializedObject(popup);
        so.FindProperty("m_bumperSprite").objectReferenceValue   = loadSprite("icon_bumper");
        so.FindProperty("m_wildcardSprite").objectReferenceValue = loadSprite("icon_wildcard");
        so.FindProperty("m_bombSprite").objectReferenceValue     = loadSprite("icon_bomb");
        so.FindProperty("m_goldCoinSprite").objectReferenceValue = loadSprite("icon_gold_coin");
        so.ApplyModifiedPropertiesWithoutUndo();

        bool success;
        PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH, out success);
        GameObject.DestroyImmediate(root);
        if (success) Debug.Log($"[PurchaseSuccessPopupBuilder] Saved to {PREFAB_PATH}");
        else         Debug.LogError("[PurchaseSuccessPopupBuilder] Failed to save prefab.");
        AssetDatabase.Refresh();
    }

    // ── Helpers ─────────────────────────────────────────────────────────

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

    static GameObject createBadge(GameObject parent, string name,
        string bgSprite, string iconSprite)
    {
        GameObject wrap = new GameObject(name);
        wrap.transform.SetParent(parent.transform, false);
        Image bg = wrap.AddComponent<Image>();
        bg.sprite = loadSprite(bgSprite);
        bg.color  = COL_WHITE;
        bg.preserveAspect = true;
        wrap.GetComponent<RectTransform>().sizeDelta = new Vector2(120f, 120f);
        LayoutElement le = wrap.AddComponent<LayoutElement>();
        le.preferredWidth = 120f; le.minWidth = 120f;
        le.preferredHeight = 120f; le.minHeight = 120f;
        le.flexibleWidth = 0f;

        GameObject iconGO = new GameObject("Icon");
        iconGO.transform.SetParent(wrap.transform, false);
        Image iconImg = iconGO.AddComponent<Image>();
        iconImg.sprite = loadSprite(iconSprite);
        iconImg.color  = COL_WHITE;
        iconImg.preserveAspect = true;
        RectTransform irt = iconGO.GetComponent<RectTransform>();
        irt.anchorMin = new Vector2(0.15f, 0.15f);
        irt.anchorMax = new Vector2(0.85f, 0.85f);
        irt.offsetMin = Vector2.zero;
        irt.offsetMax = Vector2.zero;
        return wrap;
    }

    static (GameObject row, Image icon, TMP_Text name, TMP_Text desc, TMP_Text qty)
        createRewardRow(GameObject parent, int index, string iconSprite,
            Color iconBg, string nameStr, string descStr,
            string qtyStr, Color qtyColor)
    {
        GameObject row = new GameObject($"RewardRow_{index}");
        row.transform.SetParent(parent.transform, false);
        Image rowBg = row.AddComponent<Image>();
        rowBg.sprite = loadSprite("reward_row_bg");
        rowBg.color  = COL_WHITE;
        rowBg.type   = Image.Type.Sliced;
        row.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 130f);
        row.AddComponent<LayoutElement>().preferredHeight = 130f;

        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.padding   = new RectOffset(33, 39, 0, 0); // 12*2.77, 14*2.77
        hlg.spacing   = 33f; // 12*2.77
        hlg.childAlignment       = TextAnchor.MiddleLeft;
        hlg.childControlWidth    = true;
        hlg.childControlHeight   = true;
        hlg.childForceExpandWidth  = false;
        hlg.childForceExpandHeight = false;

        // Icon — sprite directly on the container, no nested child
        GameObject iconGO = new GameObject("Icon");
        iconGO.transform.SetParent(row.transform, false);
        Image iconImg = iconGO.AddComponent<Image>();
        iconImg.sprite = loadSprite(iconSprite);
        iconImg.preserveAspect = true;
        iconGO.GetComponent<RectTransform>().sizeDelta = new Vector2(88f, 88f);
        LayoutElement iwLE = iconGO.AddComponent<LayoutElement>();
        iwLE.preferredWidth = 88f; iwLE.minWidth = 88f; iwLE.preferredHeight = 88f;

        // Text stack
        GameObject textStack = new GameObject("TextStack");
        textStack.transform.SetParent(row.transform, false);
        VerticalLayoutGroup tsVLG = textStack.AddComponent<VerticalLayoutGroup>();
        tsVLG.spacing = 6f; // 2*2.77
        tsVLG.childControlWidth = true; tsVLG.childControlHeight = false;
        tsVLG.childForceExpandWidth = true;
        textStack.AddComponent<LayoutElement>().flexibleWidth = 1f;

        TMP_Text nameText = createText(textStack, "Name", nameStr,
            36f, FontStyles.Bold, COL_TEXT_PRIMARY, 55f); // 13*2.77, 20*2.77
        nameText.alignment = TextAlignmentOptions.Left;

        TMP_Text descText = createText(textStack, "Desc", descStr,
            28f, FontStyles.Normal, COL_TEXT_MUTED, 39f); // 10*2.77, 14*2.77
        descText.alignment = TextAlignmentOptions.Left;

        // Quantity
        TMP_Text qtyText = createText(row, "Qty", qtyStr,
            42f, FontStyles.Bold, qtyColor, 130f);
        qtyText.alignment = TextAlignmentOptions.Right;
        qtyText.GetComponent<LayoutElement>().flexibleWidth = 0f;
        qtyText.GetComponent<LayoutElement>().minWidth = 111f; // 40*2.77

        return (row, iconImg, nameText, descText, qtyText);
    }

    static void addDivider(GameObject parent)
    {
        GameObject go = new GameObject("Divider");
        go.transform.SetParent(parent.transform, false);
        go.AddComponent<Image>().color = COL_DIVIDER;
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 3f);
        go.AddComponent<LayoutElement>().preferredHeight = 3f;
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

    static TMP_Text createCentredText(GameObject parent, string name, string content,
        float size, FontStyles style, Color color, float height)
    {
        TMP_Text t = createText(parent, name, content, size, style, color, height);
        t.alignment = TextAlignmentOptions.Center;
        return t;
    }

    static Sprite loadSprite(string name)
    {
        // Try popup-specific sprites first, then ShopAndSettings for shared icons
        string[] paths = {
            SPRITE_PATH + name + ".png",
            "Assets/Sprites/UI/ShopAndSettings/" + name + ".png",
        };
        foreach (string path in paths)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null)
            {
                Debug.Log($"[PurchaseSuccessPopupBuilder] Loaded {name} from {path}");
                return sprite;
            }
        }
        Debug.LogWarning($"[PurchaseSuccessPopupBuilder] Sprite not found: {name}");
        return null;
    }
}
#endif
