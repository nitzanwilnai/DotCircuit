using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// DOD pattern: pure visual layer for the main menu screen.
/// Init() wires GUIRef references once.
/// Show() populates all data from MetaData each time the screen appears.
/// All state changes happen via callbacks assigned by Game before Show() is called.
/// </summary>
public class MainMenuScreen : MonoBehaviour
{
    // ── Cached UI references (populated in Init, never looked up again) ──────
    TMP_Text m_goldText;
    TMP_Text m_currentLevelText;
    TMP_Text m_progressPercentText;
    TMP_Text m_continueLevelText;

    Image    m_progressFill;
    Image[]  m_levelStars       = new Image[3];

    TMP_Text m_bumperCountText;
    TMP_Text m_wildcardCountText;
    TMP_Text m_bombCountText;

    Button   m_playButton;
    Button   m_continueButton;
    Button   m_settingsButton;
    Button   m_shopButton;

    // ── Nav buttons ───────────────────────────────────────────────────────────
    Button   m_navHomeButton;
    Button   m_navLevelsButton;
    Button   m_navLeaderboardButton;
    Button   m_navProfileButton;

    // ── Sprites (assigned in Editor or via builder) ───────────────────────────
    [SerializeField] Sprite m_starFilledSprite;
    [SerializeField] Sprite m_starEmptySprite;

    // ── Callbacks assigned by Game before Show() ──────────────────────────────
    public System.Action OnPlay;
    public System.Action OnContinue;
    public System.Action OnSettings;
    public System.Action OnShop;
    public System.Action OnNavLevels;
    public System.Action OnNavLeaderboard;
    public System.Action OnNavProfile;

    // ─────────────────────────────────────────────────────────────────────────
    // Init — called once after prefab is instantiated
    // ─────────────────────────────────────────────────────────────────────────
    public void Init()
    {
        GUIRef guiRef = GetComponent<GUIRef>();

        m_goldText             = guiRef.GetText("Gold");
        m_currentLevelText     = guiRef.GetText("CurrentLevel");
        m_progressPercentText  = guiRef.GetText("ProgressPercent");
        m_continueLevelText    = guiRef.GetText("ContinueLevel");
        m_bumperCountText      = guiRef.GetText("BumperCount");
        m_wildcardCountText    = guiRef.GetText("WildcardCount");
        m_bombCountText        = guiRef.GetText("BombCount");

        m_progressFill         = guiRef.GetImage("ProgressFill");
        m_levelStars[0]        = guiRef.GetImage("LevelStar0");
        m_levelStars[1]        = guiRef.GetImage("LevelStar1");
        m_levelStars[2]        = guiRef.GetImage("LevelStar2");

        m_playButton           = guiRef.GetButton("Play");
        m_continueButton       = guiRef.GetButton("Continue");
        m_settingsButton       = guiRef.GetButton("Settings");
        m_shopButton           = guiRef.GetButton("Shop");
        m_navHomeButton        = guiRef.GetButton("NavHome");
        m_navLevelsButton      = guiRef.GetButton("NavLevels");
        m_navLeaderboardButton = guiRef.GetButton("NavLeaderboard");
        m_navProfileButton     = guiRef.GetButton("NavProfile");

        // Wire listeners once in Init — not in Show
        m_playButton.onClick.AddListener(()           => OnPlay?.Invoke());
        m_continueButton.onClick.AddListener(()       => OnContinue?.Invoke());
        m_settingsButton.onClick.AddListener(()       => OnSettings?.Invoke());
        m_shopButton.onClick.AddListener(()           => OnShop?.Invoke());
        m_navHomeButton.onClick.AddListener(()        => { /* already home */ });
        m_navLevelsButton.onClick.AddListener(()      => OnNavLevels?.Invoke());
        m_navLeaderboardButton.onClick.AddListener(() => OnNavLeaderboard?.Invoke());
        m_navProfileButton.onClick.AddListener(()     => OnNavProfile?.Invoke());

        gameObject.SetActive(false);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Show — call each time the screen should appear with fresh MetaData
    // ─────────────────────────────────────────────────────────────────────────
    public void Show(MetaData metaData)
    {
        m_goldText.text            = metaData.TotalGold.ToString();
        m_currentLevelText.text    = metaData.CurrentLevel.ToString();
        m_continueLevelText.text   = $"Continue level {metaData.CurrentLevel}";

        int starsEarned = metaData.LevelStars[metaData.CurrentLevel];
        for (int i = 0; i < m_levelStars.Length; i++)
            m_levelStars[i].sprite = (i < starsEarned) ? m_starFilledSprite : m_starEmptySprite;

        // Progress within current level shown as stars out of 3
        int progressPct = Mathf.RoundToInt((starsEarned / 3f) * 100f);
        m_progressPercentText.text = $"{progressPct}%";
        m_progressFill.fillAmount  = starsEarned / 3f;

        m_bumperCountText.text   = $"×{metaData.BumperCount}";
        m_wildcardCountText.text = $"×{metaData.WildcardCount}";
        m_bombCountText.text     = $"×{metaData.BombCount}";

        // Hide continue button if on level 1 with no progress
        m_continueButton.gameObject.SetActive(metaData.CurrentLevel > 1 || starsEarned > 0);

        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
