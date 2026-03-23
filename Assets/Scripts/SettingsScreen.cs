using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// DOD pattern: pure visual layer for the settings screen.
///
/// Sections:
///   Audio       — sound effects, music, haptics (toggle rows)
///   Notifications — push notifications (toggle row)
///   Legal       — privacy policy, terms of service (link rows, open URL)
///
/// No account system. Restore purchases is handled via the shop screen.
///
/// Init()  — wire GUIRef references once
/// Show()  — populate toggle states from MetaData
/// Hide()  — deactivate
///
/// Toggle changes fire immediately via On*Changed callbacks.
/// Game writes to MetaData and saves via MetaDataIO.
/// Legal links fire OnPrivacyPolicy / OnTerms — Game opens the URL.
/// </summary>
public class SettingsScreen : MonoBehaviour
{
    // ── URLs — set these before shipping ─────────────────────────────────────
    public const string URL_PRIVACY = "https://yourdomain.com/privacy";
    public const string URL_TERMS   = "https://yourdomain.com/terms";

    // ── Cached references ─────────────────────────────────────────────────────
    Button m_backButton;

    // Audio toggles
    Image  m_soundToggleImage;
    Image  m_musicToggleImage;
    Image  m_hapticsToggleImage;
    Button m_soundToggleButton;
    Button m_musicToggleButton;
    Button m_hapticsToggleButton;

    // Notifications toggle
    Image  m_notifToggleImage;
    Button m_notifToggleButton;

    // Legal rows
    Button m_privacyButton;
    Button m_termsButton;

    // Version label
    TMP_Text m_versionText;

    // ── Toggle sprites ────────────────────────────────────────────────────────
    [SerializeField] Sprite m_toggleOnSprite;
    [SerializeField] Sprite m_toggleOffSprite;

    // ── Internal toggle state (set from MetaData in Show()) ───────────────────
    bool m_soundEnabled;
    bool m_musicEnabled;
    bool m_hapticsEnabled;
    bool m_notifEnabled;

    // ── Callbacks ─────────────────────────────────────────────────────────────
    public System.Action         OnBack;
    public System.Action<bool>   OnSoundChanged;     // Game updates MetaData + AudioManager
    public System.Action<bool>   OnMusicChanged;
    public System.Action<bool>   OnHapticsChanged;
    public System.Action<bool>   OnNotifChanged;
    public System.Action         OnPrivacyPolicy;    // Game opens URL_PRIVACY
    public System.Action         OnTerms;            // Game opens URL_TERMS

    // ─────────────────────────────────────────────────────────────────────────
    // Init
    // ─────────────────────────────────────────────────────────────────────────
    public void Init()
    {
        GUIRef guiRef = GetComponent<GUIRef>();

        m_backButton = guiRef.GetButton("BackButton");

        m_soundToggleImage   = guiRef.GetImage("SoundToggle");
        m_musicToggleImage   = guiRef.GetImage("MusicToggle");
        m_hapticsToggleImage = guiRef.GetImage("HapticsToggle");
        m_notifToggleImage   = guiRef.GetImage("NotifToggle");

        m_soundToggleButton   = guiRef.GetButton("SoundToggleButton");
        m_musicToggleButton   = guiRef.GetButton("MusicToggleButton");
        m_hapticsToggleButton = guiRef.GetButton("HapticsToggleButton");
        m_notifToggleButton   = guiRef.GetButton("NotifToggleButton");

        m_privacyButton = guiRef.GetButton("PrivacyButton");
        m_termsButton   = guiRef.GetButton("TermsButton");
        m_versionText   = guiRef.GetText("VersionText");

        // Wire listeners once
        m_backButton.onClick.AddListener(() => OnBack?.Invoke());

        m_soundToggleButton.onClick.AddListener(handleSoundToggle);
        m_musicToggleButton.onClick.AddListener(handleMusicToggle);
        m_hapticsToggleButton.onClick.AddListener(handleHapticsToggle);
        m_notifToggleButton.onClick.AddListener(handleNotifToggle);

        m_privacyButton.onClick.AddListener(() => OnPrivacyPolicy?.Invoke());
        m_termsButton.onClick.AddListener(() => OnTerms?.Invoke());

        // Set version string
        m_versionText.text =
            $"Dot Drop v{Application.version} · Build {getBuildNumber()}";

        gameObject.SetActive(false);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Show — pass current MetaData values in
    // ─────────────────────────────────────────────────────────────────────────
    public void Show(bool soundEnabled, bool musicEnabled,
                     bool hapticsEnabled, bool notifEnabled)
    {
        m_soundEnabled   = soundEnabled;
        m_musicEnabled   = musicEnabled;
        m_hapticsEnabled = hapticsEnabled;
        m_notifEnabled   = notifEnabled;

        refreshAllToggles();
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Private
    // ─────────────────────────────────────────────────────────────────────────
    void handleSoundToggle()
    {
        m_soundEnabled = !m_soundEnabled;
        refreshToggle(m_soundToggleImage, m_soundEnabled);
        OnSoundChanged?.Invoke(m_soundEnabled);
    }

    void handleMusicToggle()
    {
        m_musicEnabled = !m_musicEnabled;
        refreshToggle(m_musicToggleImage, m_musicEnabled);
        OnMusicChanged?.Invoke(m_musicEnabled);
    }

    void handleHapticsToggle()
    {
        m_hapticsEnabled = !m_hapticsEnabled;
        refreshToggle(m_hapticsToggleImage, m_hapticsEnabled);
        OnHapticsChanged?.Invoke(m_hapticsEnabled);
    }

    void handleNotifToggle()
    {
        m_notifEnabled = !m_notifEnabled;
        refreshToggle(m_notifToggleImage, m_notifEnabled);
        OnNotifChanged?.Invoke(m_notifEnabled);
    }

    void refreshAllToggles()
    {
        refreshToggle(m_soundToggleImage,   m_soundEnabled);
        refreshToggle(m_musicToggleImage,   m_musicEnabled);
        refreshToggle(m_hapticsToggleImage, m_hapticsEnabled);
        refreshToggle(m_notifToggleImage,   m_notifEnabled);
    }

    void refreshToggle(Image img, bool isOn)
    {
        if (img == null) return;
        img.sprite = isOn ? m_toggleOnSprite : m_toggleOffSprite;
    }

    static string getBuildNumber()
    {
#if UNITY_IOS
        return UnityEngine.iOS.Device.buildNumber ?? "1";
#elif UNITY_ANDROID
        try {
            var context = new AndroidJavaClass("com.unity3d.player.UnityPlayer")
                .GetStatic<AndroidJavaObject>("currentActivity");
            var pInfo = context.Call<AndroidJavaObject>("getPackageManager")
                .Call<AndroidJavaObject>("getPackageInfo",
                    context.Call<string>("getPackageName"), 0);
            return pInfo.Get<int>("versionCode").ToString();
        } catch { return "1"; }
#else
        return "1";
#endif
    }
}
