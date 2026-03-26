using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// DOD pattern: pure visual layer for the level select screen.
/// Dynamically populates a scrollable grid of level cells from MetaData.
/// All navigation callbacks are assigned by Game before Show() is called.
/// </summary>
public class LevelSelectScreen : MonoBehaviour
{
    // ── Cached UI references ──────────────────────────────────────────────────
    TMP_Text   m_goldText;
    Button     m_navHomeButton;
    Transform  m_gridContent;    // GridLayoutGroup content inside ScrollRect
    ScrollRect m_scrollRect;

    // ── Cell pool (dynamically sized) ─────────────────────────────────────────
    GameObject[] m_levelCells;
    TMP_Text[]   m_levelNumbers;
    Image[][]    m_cellStars;
    GameObject[] m_lockIcons;
    Image[]      m_cellBgs;
    int          m_cellCount;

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

    // ── Internal ──────────────────────────────────────────────────────────────
    int m_currentLevel;

    public void Init()
    {
        GUIRef guiRef = GetComponent<GUIRef>();

        m_goldText      = guiRef.GetText("Gold");
        m_navHomeButton = guiRef.GetButton("NavHome");
        m_scrollRect    = GetComponentInChildren<ScrollRect>(true);
        m_gridContent   = m_scrollRect.content;

        m_navHomeButton.onClick.AddListener(() => OnNavHome?.Invoke());

        gameObject.SetActive(false);
    }

    public void Show(MetaData metaData, int numLevels)
    {
        m_currentLevel  = metaData.CurrentLevel;
        m_goldText.text = metaData.TotalGold.ToString();

        ensureCells(numLevels);

        for (int i = 0; i < numLevels; i++)
        {
            int levelNum    = i + 1;
            bool isUnlocked = levelNum <= metaData.HighestUnlockedLevel;
            bool isCurrent  = levelNum == metaData.CurrentLevel;
            int  stars      = metaData.LevelStars[levelNum];

            m_levelCells[i].SetActive(true);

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

        // Hide excess cells if pool is larger than numLevels
        for (int i = numLevels; i < m_cellCount; i++)
            m_levelCells[i].SetActive(false);

        // Scroll to show the current level
        Canvas.ForceUpdateCanvases();
        float normalizedPos = 1f - Mathf.Clamp01((float)(m_currentLevel - 1) / Mathf.Max(1, numLevels - 1));
        m_scrollRect.verticalNormalizedPosition = Mathf.Clamp01(normalizedPos + 0.05f);

        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Dynamic cell creation
    // ─────────────────────────────────────────────────────────────────────────
    void ensureCells(int needed)
    {
        if (m_levelCells != null && m_cellCount >= needed) return;

        int oldCount = m_cellCount;
        m_cellCount = needed;

        // Grow arrays
        var newCells   = new GameObject[needed];
        var newNums    = new TMP_Text[needed];
        var newStars   = new Image[needed][];
        var newLocks   = new GameObject[needed];
        var newBgs     = new Image[needed];

        if (m_levelCells != null)
        {
            System.Array.Copy(m_levelCells,   newCells, oldCount);
            System.Array.Copy(m_levelNumbers, newNums,  oldCount);
            System.Array.Copy(m_cellStars,    newStars, oldCount);
            System.Array.Copy(m_lockIcons,    newLocks, oldCount);
            System.Array.Copy(m_cellBgs,      newBgs,   oldCount);
        }

        for (int i = oldCount; i < needed; i++)
            createCell(i, newCells, newNums, newStars, newLocks, newBgs);

        m_levelCells   = newCells;
        m_levelNumbers = newNums;
        m_cellStars    = newStars;
        m_lockIcons    = newLocks;
        m_cellBgs      = newBgs;
    }

    void createCell(int index, GameObject[] cells, TMP_Text[] nums,
        Image[][] stars, GameObject[] locks, Image[] bgs)
    {
        int levelNum = index + 1;

        GameObject cell = new GameObject($"LevelCell_{levelNum}");
        cell.transform.SetParent(m_gridContent, false);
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

        cells[index] = cell;
        nums[index]  = numText;
        stars[index] = starImages;
        locks[index] = lockGO;
        bgs[index]   = cellBg;
    }
}
