using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// DOD pattern: pure visual layer for the level select screen.
/// Dynamically populates a scrollable grid of level cells from MetaData.
/// Cells are manually positioned (no LayoutGroup) so virtualization works —
/// only visible cells are active, inactive cells don't affect layout.
/// </summary>
public class LevelSelectScreen : MonoBehaviour
{
    // ── Cached UI references ──────────────────────────────────────────────────
    TMP_Text   m_goldText;
    Button     m_navHomeButton;
    RectTransform m_contentRT;
    ScrollRect m_scrollRect;
    RectTransform m_viewportRT;

    // ── Cell pool ─────────────────────────────────────────────────────────────
    GameObject[] m_levelCells;
    RectTransform[] m_cellRTs;
    TMP_Text[]   m_levelNumbers;
    Image[][]    m_cellStars;
    GameObject[] m_lockIcons;
    Image[]      m_cellBgs;
    int          m_cellCount;
    int          m_numLevels;

    // ── Grid layout constants ────────────────────────────────────────────────
    const int   COLS        = 5;
    const float CELL_W      = 166f;
    const float CELL_H      = 160f;
    const float SPACE_X     = 22f;
    const float SPACE_Y     = 22f;
    const float PAD_TOP     = 16f;
    const float PAD_BOTTOM  = 32f;
    float m_rowHeight;
    float m_padLeft; // calculated at runtime to center the grid

    // ── Sprites ───────────────────────────────────────────────────────────────
    [SerializeField] Sprite m_starFilledSprite;
    [SerializeField] Sprite m_starEmptySprite;
    [SerializeField] Sprite m_cellNormalSprite;
    [SerializeField] Sprite m_cellCurrentSprite;
    [SerializeField] Sprite m_lockSprite;

    // ── Colors ────────────────────────────────────────────────────────────────
    static readonly Color COL_CELL_LOCKED  = new Color(0.118f, 0.118f, 0.212f, 0.5f);
    static readonly Color COL_NUM_NORMAL   = new Color(0.933f, 0.933f, 0.973f, 1f);
    static readonly Color COL_NUM_CURRENT  = new Color(0.482f, 0.361f, 0.961f, 1f);
    static readonly Color COL_NUM_LOCKED   = new Color(0.608f, 0.608f, 0.769f, 0.5f);
    static readonly Color COL_TEXT_MUTED   = new Color(0.608f, 0.608f, 0.769f, 1f);

    // ── Callbacks ─────────────────────────────────────────────────────────────
    public System.Action          OnNavHome;
    public System.Action<int>     OnLevelSelected;

    // ── Cached metadata ──────────────────────────────────────────────────────
    MetaData m_metaData;

    public void Init()
    {
        GUIRef guiRef = GetComponent<GUIRef>();

        m_goldText      = guiRef.GetText("Gold");
        m_navHomeButton = guiRef.GetButton("NavHome");
        m_scrollRect    = GetComponentInChildren<ScrollRect>(true);
        m_contentRT     = m_scrollRect.content;
        m_viewportRT    = m_scrollRect.GetComponent<RectTransform>();
        m_rowHeight     = CELL_H + SPACE_Y;

        // Remove any LayoutGroup/ContentSizeFitter — we position manually
        var glg = m_contentRT.GetComponent<GridLayoutGroup>();
        if (glg != null) Object.Destroy(glg);
        var csf = m_contentRT.GetComponent<ContentSizeFitter>();
        if (csf != null) Object.Destroy(csf);

        m_navHomeButton.onClick.AddListener(() => OnNavHome?.Invoke());
        m_scrollRect.onValueChanged.AddListener(onScroll);

        gameObject.SetActive(false);
    }

    public void Show(MetaData metaData, int numLevels)
    {
        m_metaData   = metaData;
        m_numLevels  = numLevels;
        m_goldText.text = metaData.TotalGold.ToString();

        ensureCells(numLevels);

        // Calculate left padding to center the grid horizontally
        float gridWidth = COLS * CELL_W + (COLS - 1) * SPACE_X;
        float viewportWidth = m_viewportRT.rect.width;
        if (viewportWidth <= 0) viewportWidth = 1080f; // fallback before layout
        m_padLeft = (viewportWidth - gridWidth) / 2f;
        if (m_padLeft < 0) m_padLeft = 0;

        // Set content height for full grid
        int totalRows = (numLevels + COLS - 1) / COLS;
        float contentHeight = PAD_TOP + totalRows * m_rowHeight - SPACE_Y + PAD_BOTTOM;
        m_contentRT.sizeDelta = new Vector2(m_contentRT.sizeDelta.x, contentHeight);

        // Reposition all cells with new padding and start all inactive
        for (int i = 0; i < m_cellCount; i++)
        {
            int row = i / COLS;
            int col = i % COLS;
            m_cellRTs[i].anchoredPosition = new Vector2(
                m_padLeft + col * (CELL_W + SPACE_X),
                -(PAD_TOP + row * m_rowHeight));
            m_levelCells[i].SetActive(false);
        }

        gameObject.SetActive(true);

        // Scroll to current level
        Canvas.ForceUpdateCanvases();
        float normalizedPos = 1f - Mathf.Clamp01((float)(metaData.CurrentLevel - 1) / Mathf.Max(1, numLevels - 1));
        m_scrollRect.verticalNormalizedPosition = Mathf.Clamp01(normalizedPos + 0.05f);

        updateVisibility();
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Manual cell positioning (row/col from index)
    // ─────────────────────────────────────────────────────────────────────────
    void positionCell(int index)
    {
        int row = index / COLS;
        int col = index % COLS;
        float x = PAD_LEFT + col * (CELL_W + SPACE_X);
        float y = -(PAD_TOP + row * m_rowHeight);
        m_cellRTs[index].anchoredPosition = new Vector2(x, y);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Scroll virtualization
    // ─────────────────────────────────────────────────────────────────────────
    void onScroll(Vector2 _)
    {
        updateVisibility();
    }

    void updateVisibility()
    {
        if (m_levelCells == null || m_numLevels == 0) return;

        float contentY = m_contentRT.anchoredPosition.y;
        float viewHeight = m_viewportRT.rect.height;

        // Visible range in content space
        float visibleTop = contentY - m_rowHeight;
        float visibleBottom = contentY + viewHeight + m_rowHeight;

        int totalRows = (m_numLevels + COLS - 1) / COLS;
        int firstRow = Mathf.Max(0, Mathf.FloorToInt((visibleTop - PAD_TOP) / m_rowHeight));
        int lastRow  = Mathf.Min(totalRows - 1, Mathf.FloorToInt((visibleBottom - PAD_TOP) / m_rowHeight));

        int firstCell = firstRow * COLS;
        int lastCell  = Mathf.Min(m_numLevels - 1, (lastRow + 1) * COLS - 1);

        for (int i = 0; i < m_numLevels; i++)
        {
            bool shouldBeVisible = i >= firstCell && i <= lastCell;
            bool isActive = m_levelCells[i].activeSelf;

            if (shouldBeVisible && !isActive)
            {
                populateCell(i);
                m_levelCells[i].SetActive(true);
            }
            else if (!shouldBeVisible && isActive)
            {
                m_levelCells[i].SetActive(false);
            }
        }
    }

    void populateCell(int i)
    {
        int levelNum    = i + 1;
        bool isUnlocked = levelNum <= m_metaData.HighestUnlockedLevel;
        bool isCurrent  = levelNum == m_metaData.CurrentLevel;
        int  stars      = m_metaData.LevelStars[levelNum];

        m_cellBgs[i].sprite = isCurrent ? m_cellCurrentSprite : m_cellNormalSprite;
        m_cellBgs[i].color  = isUnlocked ? Color.white : COL_CELL_LOCKED;

        m_levelNumbers[i].text  = levelNum.ToString();
        m_levelNumbers[i].color = isCurrent  ? COL_NUM_CURRENT
                                : isUnlocked ? COL_NUM_NORMAL
                                :              COL_NUM_LOCKED;

        bool showStars = isUnlocked && !isCurrent;
        for (int s = 0; s < 3; s++)
        {
            m_cellStars[i][s].gameObject.SetActive(showStars);
            if (showStars)
                m_cellStars[i][s].sprite = (s < stars) ? m_starFilledSprite : m_starEmptySprite;
        }

        m_lockIcons[i].SetActive(!isUnlocked);
        m_levelNumbers[i].gameObject.SetActive(isUnlocked);

        Button btn = m_levelCells[i].GetComponent<Button>();
        if (btn != null) btn.interactable = isUnlocked;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Dynamic cell creation
    // ─────────────────────────────────────────────────────────────────────────
    void ensureCells(int needed)
    {
        if (m_levelCells != null && m_cellCount >= needed) return;

        int oldCount = m_cellCount;
        m_cellCount = needed;

        var newCells   = new GameObject[needed];
        var newRTs     = new RectTransform[needed];
        var newNums    = new TMP_Text[needed];
        var newStars   = new Image[needed][];
        var newLocks   = new GameObject[needed];
        var newBgs     = new Image[needed];

        if (m_levelCells != null)
        {
            System.Array.Copy(m_levelCells,   newCells, oldCount);
            System.Array.Copy(m_cellRTs,      newRTs,   oldCount);
            System.Array.Copy(m_levelNumbers, newNums,  oldCount);
            System.Array.Copy(m_cellStars,    newStars, oldCount);
            System.Array.Copy(m_lockIcons,    newLocks, oldCount);
            System.Array.Copy(m_cellBgs,      newBgs,   oldCount);
        }

        for (int i = oldCount; i < needed; i++)
            createCell(i, newCells, newRTs, newNums, newStars, newLocks, newBgs);

        m_levelCells   = newCells;
        m_cellRTs      = newRTs;
        m_levelNumbers = newNums;
        m_cellStars    = newStars;
        m_lockIcons    = newLocks;
        m_cellBgs      = newBgs;
    }

    void createCell(int index, GameObject[] cells, RectTransform[] rts, TMP_Text[] nums,
        Image[][] stars, GameObject[] locks, Image[] bgs)
    {
        int levelNum = index + 1;

        GameObject cell = new GameObject($"LevelCell_{levelNum}");
        RectTransform rt = cell.AddComponent<RectTransform>();
        cell.transform.SetParent(m_contentRT, false);
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot     = new Vector2(0f, 1f);
        rt.sizeDelta = new Vector2(CELL_W, CELL_H);

        Image cellBg = cell.AddComponent<Image>();
        cellBg.sprite = m_cellNormalSprite;
        cellBg.color  = Color.white;
        cellBg.type   = Image.Type.Sliced;
        Button btn = cell.AddComponent<Button>();
        int captured = levelNum;
        btn.onClick.AddListener(() => OnLevelSelected?.Invoke(captured));

        VerticalLayoutGroup vlg = cell.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment       = TextAnchor.MiddleCenter;
        vlg.padding              = new RectOffset(4, 4, 8, 8);
        vlg.spacing              = 4f;
        vlg.childControlWidth    = true;
        vlg.childControlHeight   = false;
        vlg.childForceExpandWidth  = true;
        vlg.childForceExpandHeight = false;

        // Lock icon
        GameObject lockGO = new GameObject("Lock");
        lockGO.transform.SetParent(cell.transform, false);
        Image lockImg = lockGO.AddComponent<Image>();
        lockImg.sprite = m_lockSprite;
        lockImg.color = COL_TEXT_MUTED;
        lockImg.preserveAspect = true;
        lockGO.GetComponent<RectTransform>().sizeDelta = new Vector2(26f, 26f);
        LayoutElement lockLE = lockGO.AddComponent<LayoutElement>();
        lockLE.preferredHeight = 26f;
        lockLE.preferredWidth = 26f;
        lockLE.minWidth = 26f;
        lockLE.flexibleWidth = 0f;
        lockGO.SetActive(false);

        // Level number
        GameObject numGO = new GameObject("Num");
        numGO.transform.SetParent(cell.transform, false);
        TMP_Text numText = numGO.AddComponent<TextMeshProUGUI>();
        numText.text = levelNum.ToString();
        numText.fontSize = 32f;
        numText.fontStyle = FontStyles.Bold;
        numText.color = COL_NUM_NORMAL;
        numText.alignment = TextAlignmentOptions.Center;
        numGO.AddComponent<LayoutElement>().preferredHeight = 40f;

        // Stars row
        GameObject starsRow = new GameObject("Stars");
        starsRow.transform.SetParent(cell.transform, false);
        HorizontalLayoutGroup hlg = starsRow.AddComponent<HorizontalLayoutGroup>();
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.spacing = 3f;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;
        starsRow.AddComponent<LayoutElement>().preferredHeight = 22f;

        Image[] starImages = new Image[3];
        for (int s = 0; s < 3; s++)
        {
            GameObject starGO = new GameObject($"Star{s}");
            starGO.transform.SetParent(starsRow.transform, false);
            Image starImg = starGO.AddComponent<Image>();
            starImg.sprite = m_starEmptySprite;
            starImg.preserveAspect = true;
            starGO.GetComponent<RectTransform>().sizeDelta = new Vector2(20f, 20f);
            starImages[s] = starImg;
        }

        // Position based on grid index (use local rt, m_cellRTs not assigned yet)
        int row = index / COLS;
        int col = index % COLS;
        rt.anchoredPosition = new Vector2(
            m_padLeft + col * (CELL_W + SPACE_X),
            -(PAD_TOP + row * m_rowHeight));
        cell.SetActive(false);

        cells[index] = cell;
        rts[index]   = rt;
        nums[index]  = numText;
        stars[index] = starImages;
        locks[index] = lockGO;
        bgs[index]   = cellBg;
    }
}
