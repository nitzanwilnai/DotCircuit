using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// DOD pattern: pure visual layer for the in-game HUD.
///
/// The HUD has three zones:
///   TopBar        — gold pill | level badge | pause button
///   PowerupTray   — bumper | wildcard | bomb | shop (always visible at bottom)
///   DeadlockModal — centred warning shown when Logic detects deadlock (hidden otherwise)
///
/// The HUD does NOT render the game board, dot columns, track, or container stacks.
/// Those are Unity scene objects owned by Board.
///
/// Powerups activate immediately on tap — no second-tap confirm.
/// Shop navigates away via OnShop callback.
/// Deadlock suggestion = cheapest available powerup, resolved by Logic externally.
///
/// Init()         — wire GUIRef references once
/// Show()         — call when a level starts
/// Hide()         — call when leaving gameplay
/// Tick()         — call every frame from Board.Tick() to sync gold + powerup counts
/// ShowDeadlock() — call when Logic.IsDeadlock() is true
/// HideDeadlock() — call after a powerup resolves the deadlock
/// </summary>
public class GameHUD : MonoBehaviour
{
    const int POWERUP_COUNT = 3; // 0=bumper 1=wildcard 2=bomb

    // ── Top bar ───────────────────────────────────────────────────────────────
    TMP_Text m_goldText;
    TMP_Text m_levelText;
    Button   m_pauseButton;

    // ── Powerup tray ──────────────────────────────────────────────────────────
    Image[]    m_powerupCellBgs  = new Image[POWERUP_COUNT];
    TMP_Text[] m_powerupCounts   = new TMP_Text[POWERUP_COUNT];
    Button[]   m_powerupButtons  = new Button[POWERUP_COUNT];
    Button     m_shopButton;

    // ── Deadlock modal ────────────────────────────────────────────────────────
    GameObject m_deadlockModal;
    TMP_Text   m_deadlockSuggestionText;
    Button     m_deadlockUseButton;

    // ── Sprites (assign via Inspector or Editor builder) ──────────────────────
    [SerializeField] Sprite m_powerupCellNormalSprite;
    [SerializeField] Sprite m_powerupCellDeadlockSprite;

    // ── Colors ────────────────────────────────────────────────────────────────
    static readonly Color COL_TEXT_PRIMARY = new Color(0.933f, 0.933f, 0.973f, 1f);
    static readonly Color COL_TEXT_MUTED   = new Color(0.608f, 0.608f, 0.769f, 1f);
    static readonly Color COL_GOLD         = new Color(0.961f, 0.784f, 0.259f, 1f);
    static readonly Color COL_DANGER       = new Color(0.886f, 0.294f, 0.290f, 1f);

    // ── Callbacks ─────────────────────────────────────────────────────────────
    public System.Action       OnPause;
    public System.Action       OnShop;
    public System.Action<int>  OnPowerupTapped;      // index: 0=bumper 1=wildcard 2=bomb
    public System.Action       OnDeadlockUsePowerup; // fires suggested powerup immediately

    // ─────────────────────────────────────────────────────────────────────────
    // Init — wire GUIRef once
    // ─────────────────────────────────────────────────────────────────────────
    public void Init()
    {
        GUIRef guiRef = GetComponent<GUIRef>();

        // Top bar
        m_goldText    = guiRef.GetText("GoldText");
        m_levelText   = guiRef.GetText("LevelText");
        m_pauseButton = guiRef.GetButton("PauseButton");
        m_pauseButton.onClick.AddListener(() => OnPause?.Invoke());

        // Powerup tray
        string[] names = { "Bumper", "Wildcard", "Bomb" };
        for (int i = 0; i < POWERUP_COUNT; i++)
        {
            int captured = i;
            m_powerupCellBgs[i] = guiRef.GetImage($"PowerupBg_{names[i]}");
            m_powerupCounts[i]  = guiRef.GetText($"PowerupCount_{names[i]}");
            m_powerupButtons[i] = guiRef.GetButton($"PowerupBtn_{names[i]}");
            m_powerupButtons[i].onClick.AddListener(() => OnPowerupTapped?.Invoke(captured));
        }

        m_shopButton = guiRef.GetButton("ShopButton");
        m_shopButton.onClick.AddListener(() => OnShop?.Invoke());

        // Deadlock modal
        m_deadlockModal         = guiRef.GetGO("DeadlockModal");
        m_deadlockSuggestionText = guiRef.GetText("DeadlockSuggestion");
        m_deadlockUseButton     = guiRef.GetButton("DeadlockUseButton");
        m_deadlockUseButton.onClick.AddListener(() => OnDeadlockUsePowerup?.Invoke());

        m_deadlockModal.SetActive(false);
        gameObject.SetActive(false);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Show / Hide
    // ─────────────────────────────────────────────────────────────────────────
    public void Show(int levelNumber)
    {
        m_levelText.text = $"Level {levelNumber}";
        m_deadlockModal.SetActive(false);
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Tick — call every frame from Board.Tick()
    // powerupCounts : [bumperCount, wildcardCount, bombCount]
    // ─────────────────────────────────────────────────────────────────────────
    public void Tick(int gold, int[] powerupCounts)
    {
        m_goldText.text = gold.ToString();

        for (int i = 0; i < POWERUP_COUNT; i++)
        {
            bool hasAny = powerupCounts[i] > 0;
            m_powerupCounts[i].text  = $"×{powerupCounts[i]}";
            m_powerupCounts[i].color = hasAny ? COL_TEXT_PRIMARY : COL_TEXT_MUTED;

            CanvasGroup cg = m_powerupButtons[i].GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = hasAny ? 1f : 0.35f;
            m_powerupButtons[i].interactable = hasAny;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // ShowDeadlock — centred modal over the game board
    //
    // suggestedIndex : 0=bumper 1=wildcard 2=bomb  (-1 = no powerups left)
    // suggestedName  : display name e.g. "Bumper"
    // suggestedCount : how many remain, shown on the CTA button
    // ─────────────────────────────────────────────────────────────────────────
    public void ShowDeadlock(int suggestedIndex, string suggestedName, int suggestedCount)
    {
        m_deadlockModal.SetActive(true);

        bool hasSuggestion = suggestedIndex >= 0 && suggestedCount > 0;

        if (hasSuggestion)
        {
            m_deadlockSuggestionText.text = $"Use {suggestedName} to break the jam.";
            m_deadlockUseButton.gameObject.SetActive(true);

            // Update CTA button label
            TMP_Text btnLabel = m_deadlockUseButton.GetComponentInChildren<TMP_Text>();
            if (btnLabel != null)
                btnLabel.text = $"Use {suggestedName}  ×{suggestedCount}";

            // Highlight suggested cell red, reset others
            for (int i = 0; i < POWERUP_COUNT; i++)
            {
                m_powerupCellBgs[i].sprite = (i == suggestedIndex)
                    ? m_powerupCellDeadlockSprite
                    : m_powerupCellNormalSprite;

                m_powerupCounts[i].color = (i == suggestedIndex)
                    ? COL_DANGER
                    : COL_TEXT_MUTED;
            }
        }
        else
        {
            m_deadlockSuggestionText.text = "No powerups left — you're stuck!";
            m_deadlockUseButton.gameObject.SetActive(false);

            for (int i = 0; i < POWERUP_COUNT; i++)
            {
                m_powerupCellBgs[i].sprite = m_powerupCellNormalSprite;
                m_powerupCounts[i].color   = COL_TEXT_MUTED;
            }
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // HideDeadlock — call after a powerup resolves the jam
    // ─────────────────────────────────────────────────────────────────────────
    public void HideDeadlock()
    {
        m_deadlockModal.SetActive(false);

        for (int i = 0; i < POWERUP_COUNT; i++)
        {
            m_powerupCellBgs[i].sprite = m_powerupCellNormalSprite;
            m_powerupCounts[i].color   = COL_TEXT_PRIMARY;
        }
    }
}
