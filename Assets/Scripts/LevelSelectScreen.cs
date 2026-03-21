using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// DOD pattern: pure visual layer for the level select screen.
/// Dynamically populates a grid of level cells from MetaData.
/// All navigation callbacks are assigned by Game before Show() is called.
/// </summary>
public class LevelSelectScreen : MonoBehaviour
{
    const int MAX_LEVELS         = 30;
    const int LEVELS_PER_CHAPTER = 15;

    // ── Cached UI references ──────────────────────────────────────────────────
    TMP_Text m_goldText;
    Button   m_navHomeButton;
    Button   m_navLeaderboardButton;
    Button   m_navProfileButton;

    // ── Level cell pool (pre-allocated) ───────────────────────────────────────
    GameObject[] m_levelCells   = new GameObject[MAX_LEVELS];
    TMP_Text[]   m_levelNumbers = new TMP_Text[MAX_LEVELS];
    Image[][]    m_cellStars    = new Image[MAX_LEVELS][];
    GameObject[] m_lockIcons    = new GameObject[MAX_LEVELS];
    Image[]      m_cellBgs      = new Image[MAX_LEVELS];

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

    // ── Callbacks ─────────────────────────────────────────────────────────────
    public System.Action          OnNavHome;
    public System.Action          OnNavLeaderboard;
    public System.Action          OnNavProfile;
    public System.Action<int>     OnLevelSelected;  // passes level number (1-based)

    // ── Internal ──────────────────────────────────────────────────────────────
    int m_currentLevel;

    // ─────────────────────────────────────────────────────────────────────────
    // Init — called once. Expects level cell GameObjects to already exist
    // in the hierarchy (built by the Editor builder). Wires references via GUIRef.
    // ─────────────────────────────────────────────────────────────────────────
    public void Init()
    {
        GUIRef guiRef = GetComponent<GUIRef>();

        m_goldText             = guiRef.GetText("Gold");
        m_navHomeButton        = guiRef.GetButton("NavHome");
        m_navLeaderboardButton = guiRef.GetButton("NavLeaderboard");
        m_navProfileButton     = guiRef.GetButton("NavProfile");

        for (int i = 0; i < MAX_LEVELS; i++)
        {
            int levelNum = i + 1;
            m_levelCells[i]   = guiRef.GetGO($"LevelCell_{levelNum}");
            m_levelNumbers[i] = guiRef.GetText($"LevelNum_{levelNum}");
            m_lockIcons[i]    = guiRef.GetGO($"LevelLock_{levelNum}");
            m_cellBgs[i]      = guiRef.GetImage($"LevelCellBg_{levelNum}");

            m_cellStars[i]    = new Image[3];
            m_cellStars[i][0] = guiRef.GetImage($"LevelStar_{levelNum}_0");
            m_cellStars[i][1] = guiRef.GetImage($"LevelStar_{levelNum}_1");
            m_cellStars[i][2] = guiRef.GetImage($"LevelStar_{levelNum}_2");

            // Wire click — capture levelNum by value
            Button btn = m_levelCells[i].GetComponent<Button>();
            if (btn != null)
            {
                int captured = levelNum;
                btn.onClick.AddListener(() => handleLevelCellTapped(captured));
            }
        }

        m_navHomeButton.onClick.AddListener(()        => OnNavHome?.Invoke());
        m_navLeaderboardButton.onClick.AddListener(() => OnNavLeaderboard?.Invoke());
        m_navProfileButton.onClick.AddListener(()     => OnNavProfile?.Invoke());

        gameObject.SetActive(false);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Show — populates all level cells from MetaData
    // ─────────────────────────────────────────────────────────────────────────
    public void Show(MetaData metaData)
    {
        m_currentLevel       = metaData.CurrentLevel;
        m_goldText.text      = metaData.TotalGold.ToString();

        for (int i = 0; i < MAX_LEVELS; i++)
        {
            int levelNum    = i + 1;
            bool isUnlocked = levelNum <= metaData.HighestUnlockedLevel;
            bool isCurrent  = levelNum == metaData.CurrentLevel;
            int  stars      = metaData.LevelStars[levelNum];

            // Background sprite
            m_cellBgs[i].sprite = isCurrent ? m_cellCurrentSprite : m_cellNormalSprite;
            m_cellBgs[i].color  = isUnlocked ? Color.white : COL_CELL_LOCKED;

            // Level number
            m_levelNumbers[i].text  = levelNum.ToString();
            m_levelNumbers[i].color = isCurrent  ? COL_NUM_CURRENT
                                    : isUnlocked ? COL_NUM_NORMAL
                                    :              COL_NUM_LOCKED;

            // Stars (only shown on unlocked, non-current cells)
            bool showStars = isUnlocked && !isCurrent;
            for (int s = 0; s < 3; s++)
            {
                m_cellStars[i][s].gameObject.SetActive(showStars);
                if (showStars)
                    m_cellStars[i][s].sprite = (s < stars) ? m_starFilledSprite : m_starEmptySprite;
            }

            // Lock icon
            m_lockIcons[i].SetActive(!isUnlocked);

            // Button interactability
            Button btn = m_levelCells[i].GetComponent<Button>();
            if (btn != null) btn.interactable = isUnlocked;
        }

        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Private
    // ─────────────────────────────────────────────────────────────────────────
    void handleLevelCellTapped(int levelNum)
    {
        OnLevelSelected?.Invoke(levelNum);
    }
}
