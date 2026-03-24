using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// DOD pattern: pure visual layer for the IAP purchase success popup.
///
/// Shown immediately after a successful IAP transaction completes.
/// Supports two display modes managed internally:
///   PowerupMode — shows a reward row per powerup granted
///   GoldMode    — shows a single gold row + new balance
///
/// Game calls Show() with the reward data; this screen never touches
/// MetaData or GameData directly. The actual inventory updates happen
/// in Game before Show() is called.
///
/// sortingOrder: 30 — topmost, above everything including StuckScreen (25)
/// </summary>
public class PurchaseSuccessPopup : MonoBehaviour
{
    const int MAX_REWARD_ROWS = 4; // supports up to 4 reward line items

    // ── Cached references ─────────────────────────────────────────────────────
    GameObject m_badgeIconGreen;     // checkmark icon for powerup purchases
    GameObject m_badgeIconGold;      // checkmark icon for gold purchases

    TMP_Text   m_titleText;
    TMP_Text   m_subtitleText;

    // Reward row pool
    GameObject[] m_rewardRows       = new GameObject[MAX_REWARD_ROWS];
    Image[]      m_rewardIcons      = new Image[MAX_REWARD_ROWS];
    TMP_Text[]   m_rewardNames      = new TMP_Text[MAX_REWARD_ROWS];
    TMP_Text[]   m_rewardDescs      = new TMP_Text[MAX_REWARD_ROWS];
    TMP_Text[]   m_rewardQtys       = new TMP_Text[MAX_REWARD_ROWS];

    // Gold balance row (only shown in gold mode)
    GameObject m_goldBalanceRow;
    TMP_Text   m_goldBalanceAmount;

    Button     m_ctaButton;

    // ── Sprites ───────────────────────────────────────────────────────────────
    [SerializeField] Sprite m_bumperSprite;
    [SerializeField] Sprite m_wildcardSprite;
    [SerializeField] Sprite m_bombSprite;
    [SerializeField] Sprite m_goldCoinSprite;

    // ── Colors ────────────────────────────────────────────────────────────────
    static readonly Color COL_BUMPER   = new Color(0.608f, 0.608f, 0.769f, 1f); // #9B9BC4
    static readonly Color COL_WILDCARD = new Color(0.961f, 0.784f, 0.259f, 1f); // #F5C842
    static readonly Color COL_BOMB     = new Color(0.831f, 0.353f, 0.188f, 1f); // #D45A30
    static readonly Color COL_GOLD     = new Color(0.961f, 0.784f, 0.259f, 1f); // #F5C842

    // ── Reward data struct ────────────────────────────────────────────────────
    public struct RewardItem
    {
        public enum RewardType { Bumper, Wildcard, Bomb, Gold }
        public RewardType Type;
        public int        Quantity;

        public RewardItem(RewardType type, int qty) { Type = type; Quantity = qty; }
    }

    // ── Callbacks ─────────────────────────────────────────────────────────────
    public System.Action OnDismiss;

    // ─────────────────────────────────────────────────────────────────────────
    // Init
    // ─────────────────────────────────────────────────────────────────────────
    public void Init()
    {
        GUIRef guiRef = GetComponent<GUIRef>();

        m_badgeIconGreen  = guiRef.GetGO("BadgeIconGreen");
        m_badgeIconGold   = guiRef.GetGO("BadgeIconGold");
        m_titleText       = guiRef.GetText("TitleText");
        m_subtitleText    = guiRef.GetText("SubtitleText");
        m_goldBalanceRow  = guiRef.GetGO("GoldBalanceRow");
        m_goldBalanceAmount = guiRef.GetText("GoldBalanceAmount");
        m_ctaButton       = guiRef.GetButton("CtaButton");

        for (int i = 0; i < MAX_REWARD_ROWS; i++)
        {
            m_rewardRows[i]  = guiRef.GetGO($"RewardRow_{i}");
            m_rewardIcons[i] = guiRef.GetImage($"RewardIcon_{i}");
            m_rewardNames[i] = guiRef.GetText($"RewardName_{i}");
            m_rewardDescs[i] = guiRef.GetText($"RewardDesc_{i}");
            m_rewardQtys[i]  = guiRef.GetText($"RewardQty_{i}");
        }

        m_ctaButton.onClick.AddListener(handleDismiss);
        gameObject.SetActive(false);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // ShowPowerupPurchase — for bundle or individual powerup IAP
    // Call AFTER Game has already added the items to MetaData
    // ─────────────────────────────────────────────────────────────────────────
    public void ShowPowerupPurchase(string productDisplayName, List<RewardItem> rewards)
    {
        m_badgeIconGreen.SetActive(true);
        m_badgeIconGold.SetActive(false);
        m_goldBalanceRow.SetActive(false);

        m_titleText.text    = "Purchase successful!";
        m_subtitleText.text = $"{productDisplayName} added to your inventory";

        populateRows(rewards);
        gameObject.SetActive(true);
        rebuildLayout();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // ShowGoldPurchase — for gold pack IAP
    // goldAdded    : amount from this purchase
    // newBalance   : MetaData.TotalGold after the purchase
    // ─────────────────────────────────────────────────────────────────────────
    public void ShowGoldPurchase(int goldAdded, int newBalance)
    {
        m_badgeIconGreen.SetActive(false);
        m_badgeIconGold.SetActive(true);
        m_goldBalanceRow.SetActive(true);

        m_titleText.text    = "Purchase successful!";
        m_subtitleText.text = "Gold added to your balance";
        m_goldBalanceAmount.text = newBalance.ToString();

        var rewards = new List<RewardItem>
        {
            new RewardItem(RewardItem.RewardType.Gold, goldAdded)
        };
        populateRows(rewards);
        gameObject.SetActive(true);
        rebuildLayout();
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Private
    // ─────────────────────────────────────────────────────────────────────────
    void populateRows(List<RewardItem> rewards)
    {
        for (int i = 0; i < MAX_REWARD_ROWS; i++)
        {
            bool active = i < rewards.Count;
            m_rewardRows[i].SetActive(active);

            if (!active) continue;

            RewardItem item = rewards[i];
            m_rewardIcons[i].sprite = spriteForType(item.Type);
            m_rewardNames[i].text   = nameForType(item.Type);
            m_rewardDescs[i].text   = descForType(item.Type);
            m_rewardQtys[i].text    = $"+{item.Quantity}";
            m_rewardQtys[i].color   = colorForType(item.Type);
        }
    }

    void rebuildLayout()
    {
        // Force ContentSizeFitter to recalculate after showing/hiding rows
        var sheet = transform.Find("Sheet");
        if (sheet != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(sheet.GetComponent<RectTransform>());
    }

    void handleDismiss()
    {
        Hide();
        OnDismiss?.Invoke();
    }

    Sprite spriteForType(RewardItem.RewardType type)
    {
        switch (type)
        {
            case RewardItem.RewardType.Bumper:   return m_bumperSprite;
            case RewardItem.RewardType.Wildcard: return m_wildcardSprite;
            case RewardItem.RewardType.Bomb:     return m_bombSprite;
            case RewardItem.RewardType.Gold:     return m_goldCoinSprite;
            default: return null;
        }
    }

    string nameForType(RewardItem.RewardType type)
    {
        switch (type)
        {
            case RewardItem.RewardType.Bumper:   return "Bumper";
            case RewardItem.RewardType.Wildcard: return "Wildcard";
            case RewardItem.RewardType.Bomb:     return "Bomb";
            case RewardItem.RewardType.Gold:     return "Gold";
            default: return "";
        }
    }

    string descForType(RewardItem.RewardType type)
    {
        switch (type)
        {
            case RewardItem.RewardType.Bumper:   return "Ejects one container from the track";
            case RewardItem.RewardType.Wildcard: return "Matches any colour";
            case RewardItem.RewardType.Bomb:     return "Clears all dots of one colour";
            case RewardItem.RewardType.Gold:     return "Spend on continues when stuck";
            default: return "";
        }
    }

    Color colorForType(RewardItem.RewardType type)
    {
        switch (type)
        {
            case RewardItem.RewardType.Bumper:   return COL_BUMPER;
            case RewardItem.RewardType.Wildcard: return COL_WILDCARD;
            case RewardItem.RewardType.Bomb:     return COL_BOMB;
            case RewardItem.RewardType.Gold:     return COL_GOLD;
            default: return Color.white;
        }
    }
}
