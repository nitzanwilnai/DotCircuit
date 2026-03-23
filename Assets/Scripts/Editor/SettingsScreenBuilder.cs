#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

/// <summary>
/// Editor tool: builds SettingsScreen.prefab into Assets/Resources/UI/.
/// Run via menu: DOD / UI / Build SettingsScreen Prefab
///
/// Layout (scrollable full screen):
///   TopBar        — back button | "Settings" title
///   Audio group   — sound effects | music | haptics (toggles)
///   Notifications — push notifications (toggle)
///   Legal group   — privacy policy | terms (chevron rows, open URL)
///   VersionText
/// </summary>
public static class SettingsScreenBuilder
{
    const string PREFAB_PATH = "Assets/Resources/UI/SettingsScreen.prefab";
    const string SPRITE_PATH = "Assets/Sprites/UI/ShopAndSettings/";

    static readonly Color COL_BG           = new Color(0.102f, 0.102f, 0.180f, 1f);
    static readonly Color COL_GROUP        = new Color(0.145f, 0.145f, 0.251f, 1f);
    static readonly Color COL_DIVIDER      = new Color(0.180f, 0.180f, 0.314f, 1f);
    static readonly Color COL_TEXT_PRIMARY = new Color(0.933f, 0.933f, 0.973f, 1f);
    static readonly Color COL_TEXT_MUTED   = new Color(0.608f, 0.608f, 0.769f, 1f);
    static readonly Color COL_VERSION      = new Color(0.227f, 0.227f, 0.361f, 1f);
    static readonly Color COL_WHITE        = Color.white;

    // Icon background colors
    static readonly Color COL_ICON_PURPLE = new Color(0.102f, 0.063f, 0.251f, 1f);
    static readonly Color COL_ICON_GREEN  = new Color(0.063f, 0.165f, 0.063f, 1f);
    static readonly Color COL_ICON_BLUE   = new Color(0.063f, 0.094f, 0.157f, 1f);
    static readonly Color COL_ICON_GRAY   = new Color(0.102f, 0.094f, 0.094f, 1f);

    [MenuItem("DOD/UI/Build SettingsScreen Prefab")]
    public static void Build()
    {
        ensureFolders();

        GameObject root = new GameObject("SettingsScreen");
        setupCanvas(root, 5);
        createBg(root, COL_BG);

        // Safe area
        GameObject safeArea = new GameObject("SafeArea");
        safeArea.transform.SetParent(root.transform, false);
        RectTransform saRT = safeArea.AddComponent<RectTransform>();
        saRT.anchorMin = Vector2.zero; saRT.anchorMax = Vector2.one;
        saRT.offsetMin = Vector2.zero; saRT.offsetMax = Vector2.zero;
        safeArea.AddComponent<SafeAreaHandler>();

        // Scroll view
        GameObject scrollView = new GameObject("ScrollView");
        scrollView.transform.SetParent(safeArea.transform, false);
        ScrollRect sr = scrollView.AddComponent<ScrollRect>();
        sr.horizontal = false; sr.vertical = true;
        sr.scrollSensitivity = 83f;
        stretchFull(scrollView);

        GameObject viewport = new GameObject("Viewport");
        viewport.transform.SetParent(scrollView.transform, false);
        viewport.AddComponent<RectMask2D>();
        stretchFull(viewport);
        sr.viewport = viewport.GetComponent<RectTransform>();

        GameObject content = new GameObject("Content");
        content.transform.SetParent(viewport.transform, false);
        VerticalLayoutGroup vlg = content.AddComponent<VerticalLayoutGroup>();
        vlg.padding              = new RectOffset(14, 14, 0, 32);
        vlg.spacing              = 39f;
        vlg.childControlWidth    = true;
        vlg.childControlHeight   = false;
        vlg.childForceExpandWidth  = true;
        vlg.childForceExpandHeight = false;
        content.AddComponent<ContentSizeFitter>().verticalFit =
            ContentSizeFitter.FitMode.PreferredSize;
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

        // Fixed spacer to balance close button on right
        addFixedSpacer(topBar, 94f);
        createFlexSpacer(topBar);
        TMP_Text titleText = createText(topBar, "ScreenTitle", "Settings",
            44f, FontStyles.Bold, COL_TEXT_PRIMARY, 94f);
        titleText.alignment = TextAlignmentOptions.Center;
        createFlexSpacer(topBar);

        // Close button (right side)
        Button backBtn = createCloseBtn(topBar, "BackButton", 94f);

        guiRef.EditorAddButton("BackButton", backBtn);

        // ── AUDIO GROUP ───────────────────────────────────────────────────────
        createSectionLabel(content, "Audio");
        GameObject audioGroup = createGroup(content, "AudioGroup");

        (Image soundToggleImg, Button soundToggleBtn) =
            createToggleRow(audioGroup, "SoundRow", "icon_sound", COL_ICON_PURPLE,
                "Sound effects", true, true);
        addGroupDivider(audioGroup);
        (Image musicToggleImg, Button musicToggleBtn) =
            createToggleRow(audioGroup, "MusicRow", "icon_music", COL_ICON_PURPLE,
                "Music", true, false);
        addGroupDivider(audioGroup);
        (Image hapticsToggleImg, Button hapticsToggleBtn) =
            createToggleRow(audioGroup, "HapticsRow", "icon_haptics", COL_ICON_PURPLE,
                "Haptics", false, false);

        guiRef.EditorAddImage("SoundToggle",   soundToggleImg);
        guiRef.EditorAddImage("MusicToggle",   musicToggleImg);
        guiRef.EditorAddImage("HapticsToggle", hapticsToggleImg);
        guiRef.EditorAddButton("SoundToggleButton",   soundToggleBtn);
        guiRef.EditorAddButton("MusicToggleButton",   musicToggleBtn);
        guiRef.EditorAddButton("HapticsToggleButton", hapticsToggleBtn);

        // ── NOTIFICATIONS GROUP ───────────────────────────────────────────────
        createSectionLabel(content, "Notifications");
        GameObject notifGroup = createGroup(content, "NotifGroup");

        (Image notifToggleImg, Button notifToggleBtn) =
            createToggleRow(notifGroup, "NotifRow", "icon_notifications",
                COL_ICON_GREEN, "Push notifications", true, false);

        guiRef.EditorAddImage("NotifToggle",         notifToggleImg);
        guiRef.EditorAddButton("NotifToggleButton",  notifToggleBtn);

        // ── LEGAL GROUP ───────────────────────────────────────────────────────
        createSectionLabel(content, "Legal");
        GameObject legalGroup = createGroup(content, "LegalGroup");

        Button privacyBtn = createLinkRow(legalGroup, "PrivacyRow",
            "icon_document", COL_ICON_GRAY, "Privacy policy");
        addGroupDivider(legalGroup);
        Button termsBtn = createLinkRow(legalGroup, "TermsRow",
            "icon_document", COL_ICON_GRAY, "Terms of service");

        guiRef.EditorAddButton("PrivacyButton", privacyBtn);
        guiRef.EditorAddButton("TermsButton",   termsBtn);

        // ── VERSION ───────────────────────────────────────────────────────────
        TMP_Text versionText = createText(content, "VersionText",
            "Dot Drop v1.0.0 · Build 1",
            28f, FontStyles.Normal, COL_VERSION, 61f);
        versionText.alignment = TextAlignmentOptions.Center;
        guiRef.EditorAddText("VersionText", versionText);

        SettingsScreen ss = root.AddComponent<SettingsScreen>();
        var ssSO = new SerializedObject(ss);
        ssSO.FindProperty("m_toggleOnSprite").objectReferenceValue = loadSprite("toggle_on");
        ssSO.FindProperty("m_toggleOffSprite").objectReferenceValue = loadSprite("toggle_off");
        ssSO.ApplyModifiedProperties();
        savePrefab(root, PREFAB_PATH);
    }

    // ── Row builders ──────────────────────────────────────────────────────────

    static (Image toggleImg, Button toggleBtn) createToggleRow(
        GameObject parent, string name, string iconSprite, Color iconBg,
        string label, bool isOn, bool addCanvasGroup)
    {
        GameObject row = new GameObject(name);
        row.transform.SetParent(parent.transform, false);
        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.padding   = new RectOffset(14, 14, 0, 0);
        hlg.spacing   = 33f;
        hlg.childAlignment       = TextAnchor.MiddleLeft;
        hlg.childControlWidth    = true;
        hlg.childControlHeight   = false;
        hlg.childForceExpandWidth  = false;
        hlg.childForceExpandHeight = false;
        row.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 144f);
        row.AddComponent<LayoutElement>().preferredHeight = 144f;

        // Icon badge
        GameObject iconWrap = new GameObject("IconWrap");
        iconWrap.transform.SetParent(row.transform, false);
        iconWrap.AddComponent<Image>().color = iconBg;
        iconWrap.GetComponent<RectTransform>().sizeDelta = new Vector2(83f, 83f);
        LayoutElement iwLE = iconWrap.AddComponent<LayoutElement>();
        iwLE.preferredWidth = 83f; iwLE.minWidth = 83f; iwLE.preferredHeight = 83f;
        createImageSlot(iconWrap, "Icon", 50f, 50f, iconSprite);

        // Label
        TMP_Text labelText = createText(row, "Label", label,
            36f, FontStyles.Normal, COL_TEXT_PRIMARY, 144f);
        labelText.GetComponent<LayoutElement>().flexibleWidth = 1f;

        // Toggle image (sprite swap)
        GameObject toggleGO = new GameObject("Toggle");
        toggleGO.transform.SetParent(row.transform, false);
        Image toggleImg = toggleGO.AddComponent<Image>();
        toggleImg.sprite = loadSprite(isOn ? "toggle_on" : "toggle_off");
        toggleImg.preserveAspect = false;
        toggleGO.GetComponent<RectTransform>().sizeDelta = new Vector2(127f, 78f);
        LayoutElement tLE = toggleGO.AddComponent<LayoutElement>();
        tLE.preferredWidth = 127f; tLE.minWidth = 127f;
        tLE.preferredHeight = 78f; tLE.minHeight = 78f;
        Button toggleBtn = toggleGO.AddComponent<Button>();
        toggleBtn.transition = Selectable.Transition.None;

        return (toggleImg, toggleBtn);
    }

    static Button createLinkRow(GameObject parent, string name,
        string iconSprite, Color iconBg, string label)
    {
        GameObject row = new GameObject(name);
        row.transform.SetParent(parent.transform, false);
        Button btn = row.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.padding   = new RectOffset(14, 14, 0, 0);
        hlg.spacing   = 33f;
        hlg.childAlignment       = TextAnchor.MiddleLeft;
        hlg.childControlWidth    = true;
        hlg.childControlHeight   = false;
        hlg.childForceExpandWidth  = false;
        hlg.childForceExpandHeight = false;
        row.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 144f);
        row.AddComponent<LayoutElement>().preferredHeight = 144f;

        GameObject iconWrap = new GameObject("IconWrap");
        iconWrap.transform.SetParent(row.transform, false);
        iconWrap.AddComponent<Image>().color = iconBg;
        iconWrap.GetComponent<RectTransform>().sizeDelta = new Vector2(83f, 83f);
        LayoutElement iwLE = iconWrap.AddComponent<LayoutElement>();
        iwLE.preferredWidth = 83f; iwLE.minWidth = 83f; iwLE.preferredHeight = 83f;
        createImageSlot(iconWrap, "Icon", 50f, 50f, iconSprite);

        TMP_Text labelText = createText(row, "Label", label,
            36f, FontStyles.Normal, COL_TEXT_PRIMARY, 144f);
        labelText.GetComponent<LayoutElement>().flexibleWidth = 1f;

        // Chevron
        createImageSlot(row, "Chevron", 50f, 50f, "icon_chevron");

        return btn;
    }

    // ── Group / section helpers ───────────────────────────────────────────────

    static GameObject createGroup(GameObject parent, string name)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        Image bg = go.AddComponent<Image>();
        bg.sprite = loadSprite("settings_group_bg");
        bg.color  = Color.white;
        VerticalLayoutGroup vlg = go.AddComponent<VerticalLayoutGroup>();
        vlg.childControlWidth    = true;
        vlg.childControlHeight   = false;
        vlg.childForceExpandWidth  = true;
        vlg.childForceExpandHeight = false;
        go.AddComponent<ContentSizeFitter>().verticalFit =
            ContentSizeFitter.FitMode.PreferredSize;
        go.AddComponent<LayoutElement>().flexibleWidth = 1f;
        return go;
    }

    static void addGroupDivider(GameObject parent)
    {
        GameObject go = new GameObject("Divider");
        go.transform.SetParent(parent.transform, false);
        go.AddComponent<Image>().color = COL_DIVIDER;
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 1f);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = 1f;
        le.flexibleWidth   = 1f;
    }

    static void createSectionLabel(GameObject parent, string text)
    {
        TMP_Text t = createText(parent, $"Sec_{text}", text.ToUpper(),
            30f, FontStyles.Normal, new Color(0.608f, 0.608f, 0.769f, 1f), 50f);
        t.characterSpacing = 60f;
        t.alignment = TextAlignmentOptions.Left;
        t.GetComponent<LayoutElement>().preferredHeight = 50f;
    }

    // ── Common helpers ────────────────────────────────────────────────────────

    static void ensureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Resources/UI"))
            AssetDatabase.CreateFolder("Assets/Resources", "UI");
    }

    static void setupCanvas(GameObject root, int sortOrder)
    {
        Canvas c = root.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = sortOrder;
        CanvasScaler sc = root.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1080f, 1920f);
        sc.matchWidthOrHeight  = 0.14f;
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
        go.AddComponent<Image>().color = COL_GROUP;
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

    static void addFixedSpacer(GameObject parent, float width)
    {
        GameObject go = new GameObject("FixedSpacer");
        go.transform.SetParent(parent.transform, false);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredWidth = width; le.minWidth = width; le.flexibleWidth = 0f;
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(width, 0f);
    }

    static void savePrefab(GameObject root, string path)
    {
        bool success;
        PrefabUtility.SaveAsPrefabAsset(root, path, out success);
        GameObject.DestroyImmediate(root);
        if (success) Debug.Log($"[SettingsScreenBuilder] Saved to {path}");
        else         Debug.LogError($"[SettingsScreenBuilder] Failed to save {path}");
        AssetDatabase.Refresh();
    }

    static Sprite loadSprite(string name)
    {
        string path   = SPRITE_PATH + name + ".png";
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
            Debug.LogWarning($"[SettingsScreenBuilder] Sprite not found: {path}. Assign manually.");
        return sprite;
    }
}
#endif
