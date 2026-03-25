using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// DOD pattern: pure visual layer for the shop screen.
///
/// Two sections:
///   Powerup bundles — IAP only (no gold purchases)
///   Gold packs      — IAP only
///
/// Show() populates the player's current gold balance in the top bar.
/// All purchase callbacks fire to Game which handles the IAP SDK.
/// Restore purchases fires OnRestorePurchases for App Store compliance.
///
/// Product prices are set at runtime via SetProductPrice() after the
/// IAP SDK returns store listings — never hardcoded here.
/// </summary>
public class ShopScreen : MonoBehaviour
{
    // ── Product IDs — match your IAP catalogue exactly ────────────────────────
    public const string PRODUCT_BUNDLE    = "com.dotcircuit.powerup_bundle";
    public const string PRODUCT_BUMPER    = "com.dotcircuit.bumper_5";
    public const string PRODUCT_WILDCARD  = "com.dotcircuit.wildcard_3";
    public const string PRODUCT_BOMB      = "com.dotcircuit.bomb_3";
    public const string PRODUCT_GOLD_100  = "com.dotcircuit.gold_100";
    public const string PRODUCT_GOLD_250  = "com.dotcircuit.gold_250";
    public const string PRODUCT_GOLD_600  = "com.dotcircuit.gold_600";
    public const string PRODUCT_GOLD_1400 = "com.dotcircuit.gold_1400";

    // ── Cached references ─────────────────────────────────────────────────────
    TMP_Text m_goldText;
    Button   m_backButton;

    // Powerup buy buttons
    Button   m_bundleButton;
    Button   m_bumperButton;
    Button   m_wildcardButton;
    Button   m_bombButton;

    // Powerup price labels
    TMP_Text m_bundlePrice;
    TMP_Text m_bumperPrice;
    TMP_Text m_wildcardPrice;
    TMP_Text m_bombPrice;

    // Gold pack buy buttons
    Button   m_gold100Button;
    Button   m_gold250Button;
    Button   m_gold600Button;
    Button   m_gold1400Button;

    // Gold pack price labels
    TMP_Text m_gold100Price;
    TMP_Text m_gold250Price;
    TMP_Text m_gold600Price;
    TMP_Text m_gold1400Price;

    Button   m_restoreButton;

    // ── Callbacks ─────────────────────────────────────────────────────────────
    public System.Action            OnBack;
    public System.Action<string>    OnPurchase;          // passes product ID
    public System.Action            OnRestorePurchases;

    // ─────────────────────────────────────────────────────────────────────────
    // Init
    // ─────────────────────────────────────────────────────────────────────────
    public void Init()
    {
        GUIRef guiRef = GetComponent<GUIRef>();

        m_goldText     = guiRef.GetText("GoldText");
        m_backButton   = guiRef.GetButton("BackButton");
        m_restoreButton = guiRef.GetButton("RestoreButton");

        m_bundleButton   = guiRef.GetButton("BundleButton");
        m_bumperButton   = guiRef.GetButton("BumperButton");
        m_wildcardButton = guiRef.GetButton("WildcardButton");
        m_bombButton     = guiRef.GetButton("BombButton");

        m_bundlePrice   = guiRef.GetText("BundlePrice");
        m_bumperPrice   = guiRef.GetText("BumperPrice");
        m_wildcardPrice = guiRef.GetText("WildcardPrice");
        m_bombPrice     = guiRef.GetText("BombPrice");

        m_gold100Button  = guiRef.GetButton("Gold100Button");
        m_gold250Button  = guiRef.GetButton("Gold250Button");
        m_gold600Button  = guiRef.GetButton("Gold600Button");
        m_gold1400Button = guiRef.GetButton("Gold1400Button");

        m_gold100Price  = guiRef.GetText("Gold100Price");
        m_gold250Price  = guiRef.GetText("Gold250Price");
        m_gold600Price  = guiRef.GetText("Gold600Price");
        m_gold1400Price = guiRef.GetText("Gold1400Price");

        // Wire listeners once
        m_backButton.onClick.AddListener(() => OnBack?.Invoke());
        m_restoreButton.onClick.AddListener(() => OnRestorePurchases?.Invoke());

        m_bundleButton.onClick.AddListener(()   => OnPurchase?.Invoke(PRODUCT_BUNDLE));
        m_bumperButton.onClick.AddListener(()   => OnPurchase?.Invoke(PRODUCT_BUMPER));
        m_wildcardButton.onClick.AddListener(() => OnPurchase?.Invoke(PRODUCT_WILDCARD));
        m_bombButton.onClick.AddListener(()     => OnPurchase?.Invoke(PRODUCT_BOMB));

        m_gold100Button.onClick.AddListener(()  => OnPurchase?.Invoke(PRODUCT_GOLD_100));
        m_gold250Button.onClick.AddListener(()  => OnPurchase?.Invoke(PRODUCT_GOLD_250));
        m_gold600Button.onClick.AddListener(()  => OnPurchase?.Invoke(PRODUCT_GOLD_600));
        m_gold1400Button.onClick.AddListener(() => OnPurchase?.Invoke(PRODUCT_GOLD_1400));

        // Default price labels while IAP loads
        setDefaultPrices();

        gameObject.SetActive(false);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Show
    // ─────────────────────────────────────────────────────────────────────────
    public void Show(int gold)
    {
        m_goldText.text = gold.ToString();
        updateLocalizedPrices();
        gameObject.SetActive(true);
    }

    void updateLocalizedPrices()
    {
        trySetPrice(PRODUCT_BUNDLE,   m_bundlePrice);
        trySetPrice(PRODUCT_BUMPER,   m_bumperPrice);
        trySetPrice(PRODUCT_WILDCARD, m_wildcardPrice);
        trySetPrice(PRODUCT_BOMB,     m_bombPrice);
        trySetPrice(PRODUCT_GOLD_100,  m_gold100Price);
        trySetPrice(PRODUCT_GOLD_250,  m_gold250Price);
        trySetPrice(PRODUCT_GOLD_600,  m_gold600Price);
        trySetPrice(PRODUCT_GOLD_1400, m_gold1400Price);
    }

    void trySetPrice(string productId, TMPro.TMP_Text label)
    {
        string price = IAPManager.GetLocalizedPrice(productId);
        if (price != null) label.text = price;
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // SetProductPrice — call after IAP SDK returns localised price strings
    // productId : one of the PRODUCT_* constants above
    // price     : localised string e.g. "$0.99", "£0.79", "€0.99"
    // ─────────────────────────────────────────────────────────────────────────
    public void SetProductPrice(string productId, string price)
    {
        switch (productId)
        {
            case PRODUCT_BUNDLE:    m_bundlePrice.text   = price; break;
            case PRODUCT_BUMPER:    m_bumperPrice.text   = price; break;
            case PRODUCT_WILDCARD:  m_wildcardPrice.text = price; break;
            case PRODUCT_BOMB:      m_bombPrice.text     = price; break;
            case PRODUCT_GOLD_100:  m_gold100Price.text  = price; break;
            case PRODUCT_GOLD_250:  m_gold250Price.text  = price; break;
            case PRODUCT_GOLD_600:  m_gold600Price.text  = price; break;
            case PRODUCT_GOLD_1400: m_gold1400Price.text = price; break;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // SetPurchasing — disable all buttons while a purchase is in flight
    // ─────────────────────────────────────────────────────────────────────────
    public void SetPurchasing(bool isPurchasing)
    {
        Button[] all = {
            m_bundleButton, m_bumperButton, m_wildcardButton, m_bombButton,
            m_gold100Button, m_gold250Button, m_gold600Button, m_gold1400Button
        };
        foreach (Button b in all)
            b.interactable = !isPurchasing;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Private
    // ─────────────────────────────────────────────────────────────────────────
    void setDefaultPrices()
    {
        // Shown while IAP initialises — replaced by SetProductPrice()
        m_bundlePrice.text   = "$2.99";
        m_bumperPrice.text   = "$0.99";
        m_wildcardPrice.text = "$0.99";
        m_bombPrice.text     = "$0.99";
        m_gold100Price.text  = "$0.99";
        m_gold250Price.text  = "$1.99";
        m_gold600Price.text  = "$4.99";
        m_gold1400Price.text = "$9.99";
    }
}
