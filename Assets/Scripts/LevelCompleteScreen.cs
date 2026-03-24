using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// DOD pattern: this MonoBehaviour only handles visual presentation and input forwarding.
/// All game state changes (gold, powerups) are done via callbacks assigned externally by Game.
/// Init() wires references from GUIRef once. Show() populates data each time the screen appears.
/// </summary>
public class LevelCompleteScreen : MonoBehaviour
{
    // ── Cached UI references (populated in Init, never looked up again) ──────
    TMP_Text m_levelNameText;
    TMP_Text m_goldEarnedText;
    TMP_Text m_goldTotalText;
    TMP_Text m_adRewardText;

    Image[]  m_stars          = new Image[3];
    Image    m_adButtonIcon;
    GameObject m_adButton;
    GameObject m_adClaimedLabel;

    TMP_Text m_bumperCountText;
    TMP_Text m_wildcardCountText;
    TMP_Text m_bombCountText;

    Button   m_nextLevelButton;
    Button   m_menuButton;
    Button   m_adWatchButton;

    // ── Sprites (assign in Inspector or via Editor builder) ──────────────────
    [SerializeField] Sprite m_starFilledSprite;
    [SerializeField] Sprite m_starEmptySprite;

    // ── Callbacks assigned by Game before Show() is called ───────────────────
    public System.Action OnNextLevel;
    public System.Action OnMenu;
    public System.Action OnAdWatched;   // Game handles actual ad SDK call + gold doubling

    // ── Internal state ───────────────────────────────────────────────────────
    bool m_adWatched;
    int  m_baseGold;

    // ─────────────────────────────────────────────────────────────────────────
    // Init — called once after prefab is instantiated. Wires GUIRef references.
    // ─────────────────────────────────────────────────────────────────────────
    public void Init()
    {
        GUIRef guiRef = GetComponent<GUIRef>();

        m_levelNameText    = guiRef.GetText("LevelName");
        m_goldEarnedText   = guiRef.GetText("GoldEarned");
        m_goldTotalText    = guiRef.GetText("GoldTotal");
        m_adRewardText     = guiRef.GetText("AdReward");
        m_bumperCountText  = guiRef.GetText("BumperCount");
        m_wildcardCountText= guiRef.GetText("WildcardCount");
        m_bombCountText    = guiRef.GetText("BombCount");

        m_stars[0]         = guiRef.GetImage("Star0");
        m_stars[1]         = guiRef.GetImage("Star1");
        m_stars[2]         = guiRef.GetImage("Star2");

        m_adButton         = guiRef.GetGO("AdButton");
        m_adClaimedLabel   = guiRef.GetGO("AdClaimedLabel");

        m_nextLevelButton  = guiRef.GetButton("NextLevel");
        m_menuButton       = guiRef.GetButton("Menu");
        m_adWatchButton    = guiRef.GetButton("WatchAd");

        // Wire button listeners once in Init — not in Show (avoids duplicate accumulation)
        m_nextLevelButton.onClick.AddListener(handleNextLevel);
        m_menuButton.onClick.AddListener(handleMenu);
        m_adWatchButton.onClick.AddListener(handleWatchAd);

        gameObject.SetActive(false);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Show — call each time the screen should appear with fresh data
    // ─────────────────────────────────────────────────────────────────────────
    public void Show(int levelNumber, int starsEarned, int goldEarned, int goldTotal,
                     int bumperCount, int wildcardCount, int bombCount)
    {
        m_adWatched  = false;
        m_baseGold   = goldEarned;

        m_levelNameText.text     = $"Level {levelNumber}";
        m_goldEarnedText.text    = goldEarned.ToString();
        m_goldTotalText.text     = goldTotal.ToString();
        m_adRewardText.text      = (goldEarned * 2).ToString();
        m_bumperCountText.text   = $"+{bumperCount} Bumper";
        m_wildcardCountText.text = $"+{wildcardCount} Wildcard";
        m_bombCountText.text     = $"+{bombCount} Bomb";

        for (int i = 0; i < m_stars.Length; i++)
            m_stars[i].sprite = (i < starsEarned) ? m_starFilledSprite : m_starEmptySprite;

        m_adButton.SetActive(true);
        m_adClaimedLabel.SetActive(false);

        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    /// <summary>
    /// Called by Game after a rewarded ad completes — hides the ad button,
    /// shows "Reward claimed!", and updates the gold total display.
    /// </summary>
    public void MarkAdWatched(int newGoldTotal)
    {
        m_adButton.SetActive(false);
        m_adClaimedLabel.SetActive(true);
        m_goldTotalText.text = newGoldTotal.ToString();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Private input handlers — translate UI events into callbacks
    // ─────────────────────────────────────────────────────────────────────────
    void handleNextLevel()
    {
        OnNextLevel?.Invoke();
    }

    void handleMenu()
    {
        OnMenu?.Invoke();
    }

    void handleWatchAd()
    {
        if (m_adWatched) return;
        m_adWatched = true;

        m_adButton.SetActive(false);
        m_adClaimedLabel.SetActive(true);

        int doubledGold = m_baseGold * 2;
        m_goldEarnedText.text = doubledGold.ToString();

        // Notify Game — Game drives the actual ad SDK and applies the gold to GameData
        OnAdWatched?.Invoke();
    }
}
