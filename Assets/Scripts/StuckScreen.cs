using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// DOD pattern: pure visual layer for the "stuck" screen.
///
/// Shown when the player has no powerups and the track is deadlocked.
/// Offers three escape routes: watch ad, spend gold, visit shop.
///
/// Two display states managed internally:
///   Normal  — at least one escape route is available (ad, gold, or shop)
///   HardWall — no gold, no ad available; only the shop escape remains
///
/// Continue counter (continues used this level) lives in GameData and is
/// reset each level by Logic.StartLevel(). It is passed into Show() — this
/// screen never reads GameData or MetaData directly.
///
/// Gold cost to clear the track comes from Balance.ContinueGoldCost,
/// set at tool time by the designer.
///
/// If the player taps "Spend gold" and cannot afford it, OnShop fires
/// (redirect to shop) — no inline error state.
/// </summary>
public class StuckScreen : MonoBehaviour
{
    // ── Panel references ──────────────────────────────────────────────────────
    GameObject m_normalPanel;
    GameObject m_hardWallPanel;

    // ── Normal panel references ───────────────────────────────────────────────
    TMP_Text   m_goldCostText;        // "50 G" on the spend-gold option
    TMP_Text   m_continueCountText;   // "1 of 3 continues used this level"
    Image      m_continueProgressFill;
    Button     m_watchAdButton;
    Button     m_spendGoldButton;
    Button     m_shopButton;
    Button     m_quitButton;
    GameObject m_adUnavailableOverlay; // dims ad card when no ad ready

    // ── Hard wall panel references ────────────────────────────────────────────
    Button     m_hardWallShopButton;
    Button     m_hardWallQuitButton;
    GameObject m_hardWallAdCard;       // greyed-out ad card shown as unavailable

    // ── Callbacks assigned by Game before Show() ──────────────────────────────
    public System.Action OnWatchAd;    // Game handles ad SDK + grants 1 Bumper
    public System.Action OnSpendGold;  // Game checks balance; redirects to shop if insufficient
    public System.Action OnShop;       // Navigate to shop screen
    public System.Action OnQuit;       // Quit level without saving

    // ── Internal state ────────────────────────────────────────────────────────
    int  m_continueGoldCost;
    int  m_maxContinues;

    // ─────────────────────────────────────────────────────────────────────────
    // Init — wire GUIRef once
    // ─────────────────────────────────────────────────────────────────────────
    public void Init()
    {
        GUIRef guiRef = GetComponent<GUIRef>();

        m_normalPanel   = guiRef.GetGO("NormalPanel");
        m_hardWallPanel = guiRef.GetGO("HardWallPanel");

        // Normal panel
        m_goldCostText          = guiRef.GetText("GoldCostText");
        m_continueCountText     = guiRef.GetText("ContinueCountText");
        m_continueProgressFill  = guiRef.GetImage("ContinueProgressFill");
        m_watchAdButton         = guiRef.GetButton("WatchAdButton");
        m_spendGoldButton       = guiRef.GetButton("SpendGoldButton");
        m_shopButton            = guiRef.GetButton("ShopButton");
        m_quitButton            = guiRef.GetButton("QuitButton");
        m_adUnavailableOverlay  = guiRef.GetGO("AdUnavailableOverlay");

        // Hard wall panel
        m_hardWallShopButton    = guiRef.GetButton("HardWallShopButton");
        m_hardWallQuitButton    = guiRef.GetButton("HardWallQuitButton");
        m_hardWallAdCard        = guiRef.GetGO("HardWallAdCard");

        // Wire listeners once in Init
        m_watchAdButton.onClick.AddListener(()      => OnWatchAd?.Invoke());
        m_spendGoldButton.onClick.AddListener(()    => OnSpendGold?.Invoke());
        m_shopButton.onClick.AddListener(()         => OnShop?.Invoke());
        m_quitButton.onClick.AddListener(()         => OnQuit?.Invoke());
        m_hardWallShopButton.onClick.AddListener(() => OnShop?.Invoke());
        m_hardWallQuitButton.onClick.AddListener(() => OnQuit?.Invoke());

        gameObject.SetActive(false);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Show — called by Game when deadlock + no powerups is detected
    //
    // continueGoldCost  : from Balance.ContinueGoldCost
    // playerGold        : from MetaData.TotalGold
    // adAvailable       : whether ad SDK has a filled ad right now
    // continuesUsed     : how many continues used this level (from GameData)
    // maxContinues      : from Balance.MaxContinuesPerLevel
    // ─────────────────────────────────────────────────────────────────────────
    public void Show(int continueGoldCost, int playerGold,
                     bool adAvailable, int continuesUsed, int maxContinues)
    {
        m_continueGoldCost = continueGoldCost;
        m_maxContinues     = maxContinues;

        bool canAffordGold = playerGold >= continueGoldCost;
        bool hasAnyEscape  = adAvailable || canAffordGold;

        if (hasAnyEscape)
        {
            showNormalPanel(continueGoldCost, adAvailable,
                            canAffordGold, continuesUsed, maxContinues);
        }
        else
        {
            showHardWallPanel();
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
    void showNormalPanel(int goldCost, bool adAvailable,
                         bool canAffordGold, int continuesUsed, int maxContinues)
    {
        m_normalPanel.SetActive(true);
        m_hardWallPanel.SetActive(false);

        // Gold cost label
        m_goldCostText.text = $"{goldCost} G";

        // Dim gold button if player can't afford; tapping still fires OnSpendGold
        // which Game redirects to shop
        CanvasGroup goldCG = m_spendGoldButton.GetComponent<CanvasGroup>();
        if (goldCG != null) goldCG.alpha = canAffordGold ? 1f : 0.5f;

        // Ad availability
        m_adUnavailableOverlay.SetActive(!adAvailable);
        m_watchAdButton.interactable = adAvailable;

        // Continue counter
        int used    = Mathf.Clamp(continuesUsed, 0, maxContinues);
        int display = used + 1; // about to use the next one
        m_continueCountText.text = $"{display} of {maxContinues} continues used this level";

        float fillAmount = maxContinues > 0 ? (float)display / maxContinues : 0f;
        m_continueProgressFill.fillAmount = Mathf.Clamp01(fillAmount);

        // Dim and lock all escape routes if at continue limit
        bool atLimit = continuesUsed >= maxContinues;
        m_watchAdButton.interactable    = adAvailable && !atLimit;
        m_spendGoldButton.interactable  = !atLimit;
        m_shopButton.interactable       = true; // shop always available

        if (atLimit)
            m_continueCountText.text = $"Continue limit reached ({maxContinues} of {maxContinues})";
    }

    void showHardWallPanel()
    {
        m_normalPanel.SetActive(false);
        m_hardWallPanel.SetActive(true);
    }
}
