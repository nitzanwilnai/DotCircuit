using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using TMPro;

// blah

public class Game : Singleton<Game>
{
    Balance m_balance = new Balance();
    GameData m_gameData = new GameData();
    MetaData m_metaData = new MetaData();

    [SerializeField] Board m_board;

    // UI screens
    MainMenuScreen m_mainMenuScreen;
    LevelSelectScreen m_levelSelectScreen;
    LevelCompleteScreen m_levelCompleteScreen;
    GameHUD m_gameHUD;
    StuckScreen m_stuckScreen;
    ShopScreen m_shopScreen;
    SettingsScreen m_settingsScreen;
    PurchaseSuccessPopup m_purchaseSuccessPopup;
    bool m_gameInProgress;
    bool m_lostHandled;
    int  m_baseGoldEarned;

    const string SAVE_KEY_LEVEL = "LastLevel";
    const string SAVE_KEY_GOLD  = "TotalGold";

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;

        setupCamera();
        loadMetaData();

        Balance.Init(m_balance);
        Logic.AllocateGameData(m_gameData, m_balance);
        m_board.Init(m_gameData, m_balance, Camera.main);

        AdManager.Init();
        IAPManager.Init(handlePurchase, handlePurchaseFailed);
        ensureEventSystem();
        loadScreens();

        setMenuState(MENU_STATE.MAIN_MENU);
    }

    void Update()
    {
        if (m_gameData.MenuState != MENU_STATE.IN_GAME)
            return;

        if (m_gameData.GameState == GAME_STATE.PLAYING)
        {
            m_board.Tick(m_gameData, m_balance, m_metaData, Time.deltaTime);

            if (m_gameHUD != null)
                m_gameHUD.Tick(m_metaData.TotalGold, new int[] {
                    m_metaData.BumperCount,
                    m_metaData.WildcardCount,
                    m_metaData.BombCount
                });
        }
        else if (m_gameData.GameState == GAME_STATE.WON)
        {
            if (!m_levelCompleteScreen.gameObject.activeSelf)
            {
                m_board.Hide(m_balance);
                if (m_gameHUD != null) m_gameHUD.Hide();
                int goldEarned = 20;
                m_baseGoldEarned = goldEarned;
                m_metaData.TotalGold += goldEarned;
                m_metaData.LevelStars[m_gameData.CurrentLevel] = 3;

                if (m_gameData.CurrentLevel >= m_metaData.HighestUnlockedLevel
                    && m_gameData.CurrentLevel < m_balance.NumLevels)
                    m_metaData.HighestUnlockedLevel = m_gameData.CurrentLevel + 1;

                m_metaData.LevelProgressPercent = 0;
                m_gameInProgress = false;
                saveMetaData();

                m_levelCompleteScreen.Show(
                    levelNumber:   m_gameData.CurrentLevel,
                    starsEarned:   3,
                    goldEarned:    goldEarned,
                    goldTotal:     m_metaData.TotalGold,
                    bumperCount:   1,
                    wildcardCount: 1,
                    bombCount:     1
                );
            }
        }
        else if (m_gameData.GameState == GAME_STATE.LOST)
        {
            // Hide board behind the stuck/deadlock screen (once)
            if (!m_lostHandled)
            {
                m_lostHandled = true;
                m_board.Hide(m_balance);
                if (m_gameHUD != null) m_gameHUD.Hide();
                m_gameInProgress = false;

                // Show stuck screen with gold cost
                if (m_stuckScreen != null)
                    m_stuckScreen.Show(m_balance.ContinueGoldCost, m_metaData.TotalGold,
                        true, m_gameData.ContinuesUsedThisLevel, 3);
            }
        }
    }

    // --- Level complete callbacks ---

    void handleNextLevel()
    {
        m_levelCompleteScreen.Hide();

        if (m_gameData.CurrentLevel < m_balance.NumLevels)
        {
            startLevel(m_gameData.CurrentLevel + 1);
        }
        else
        {
            setMenuState(MENU_STATE.MAIN_MENU);
        }
    }

    void handleLevelCompleteMenu()
    {
        m_levelCompleteScreen.Hide();
        setMenuState(MENU_STATE.MAIN_MENU);
    }

    void handleAdWatched()
    {
        AdManager.ShowRewardedAd(
            onSuccess: () =>
            {
                int bonusGold = m_baseGoldEarned;
                m_metaData.TotalGold += bonusGold;
                saveMetaData();

                if (m_purchaseSuccessPopup != null)
                    m_purchaseSuccessPopup.ShowGoldPurchase(bonusGold, m_metaData.TotalGold);

                if (m_levelCompleteScreen != null)
                    m_levelCompleteScreen.MarkAdWatched(m_metaData.TotalGold);
            },
            onFailure: () =>
            {
                Debug.Log("[Game] Ad failed or dismissed — no reward");
            }
        );
    }

    // --- Main menu callbacks ---

    void handlePlay()
    {
        // Resume if a game is already in progress (paused), otherwise start fresh
        if (m_gameInProgress
            && m_gameData.CurrentLevel == m_metaData.CurrentLevel)
        {
            // Resume — show board with existing game data
            m_board.Show(m_gameData, m_balance);
            if (m_gameHUD != null) m_gameHUD.Show(m_gameData.CurrentLevel);
            setMenuState(MENU_STATE.IN_GAME);
        }
        else
        {
            startLevel(m_metaData.CurrentLevel);
            setMenuState(MENU_STATE.IN_GAME);
        }
    }

    void handleContinue()
    {
        setMenuState(MENU_STATE.LEVEL_SELECT);
    }

    void handleSettings() { setMenuState(MENU_STATE.SETTINGS); }
    void handleShop()     { setMenuState(MENU_STATE.SHOP); }
    void handlePause()
    {
        updateLevelProgress();
        saveMetaData();
        setMenuState(MENU_STATE.MAIN_MENU);
    }

    void updateLevelProgress()
    {
        int totalDots = bal.DotsPerColumn * bal.NumDotColumns;
        int remaining = 0;
        for (int c = 0; c < m_balance.NumDotColumns; c++)
            remaining += m_gameData.DotColumnCount[c];
        int collected = totalDots - remaining;
        m_metaData.LevelProgressPercent = totalDots > 0
            ? Mathf.RoundToInt((collected / (float)totalDots) * 100f) : 0;
    }

    Balance bal => m_balance;

    // --- Powerup handlers ---

    void handlePowerupTapped(int index)
    {
        // 0=Bumper, 1=Wildcard, 2=Bomb
        switch (index)
        {
            case 0: // Bumper
                if (m_metaData.BumperCount <= 0) return;
                if (Logic.UseBumper(m_gameData, m_balance))
                {
                    m_metaData.BumperCount--;
                    saveMetaData();
                }
                break;
            case 1: // Wildcard
                if (m_metaData.WildcardCount <= 0) return;
                if (Logic.UseWildcard(m_gameData, m_balance))
                {
                    m_metaData.WildcardCount--;
                    saveMetaData();
                }
                break;
            case 2: // Bomb
                if (m_metaData.BombCount <= 0) return;
                int destroyed = Logic.UseBomb(m_gameData, m_balance);
                if (destroyed > 0)
                {
                    m_metaData.BombCount--;
                    saveMetaData();
                }
                break;
        }
    }

    void handleDeadlockUsePowerup()
    {
        // Use the cheapest available powerup
        if (m_metaData.BumperCount > 0)
            handlePowerupTapped(0);
        else if (m_metaData.WildcardCount > 0)
            handlePowerupTapped(1);
        else if (m_metaData.BombCount > 0)
            handlePowerupTapped(2);
    }

    void handleNavLevels()
    {
        setMenuState(MENU_STATE.LEVEL_SELECT);
    }

    void handleNavHome()
    {
        setMenuState(MENU_STATE.MAIN_MENU);
    }

    void handleNavLeaderboard() { /* placeholder */ }
    void handleNavProfile()     { /* placeholder */ }

    // --- Level select callbacks ---

    void handleLevelSelected(int levelNum)
    {
        startLevel(levelNum);
        setMenuState(MENU_STATE.IN_GAME);
    }

    // --- Core ---

    void startLevel(int level)
    {
        m_gameData.CurrentLevel = level;
        m_metaData.CurrentLevel = level;
        m_metaData.LevelProgressPercent = 0;
        m_gameInProgress = true;
        m_lostHandled = false;
        saveMetaData();

        Balance.InitLevel(m_balance, level);
        Logic.StartGame(m_gameData, m_balance);
        m_board.Show(m_gameData, m_balance);
        if (m_gameHUD != null) m_gameHUD.Show(level);
    }

    void setMenuState(MENU_STATE state)
    {
        m_gameData.MenuState = state;

        if (m_mainMenuScreen != null) m_mainMenuScreen.Hide();
        if (m_levelSelectScreen != null) m_levelSelectScreen.Hide();
        if (m_levelCompleteScreen != null) m_levelCompleteScreen.Hide();
        if (m_gameHUD != null) m_gameHUD.Hide();
        if (m_stuckScreen != null) m_stuckScreen.Hide();
        if (m_shopScreen != null) m_shopScreen.Hide();
        if (m_settingsScreen != null) m_settingsScreen.Hide();

        // Only hide board when leaving gameplay — not when entering IN_GAME
        if (state != MENU_STATE.IN_GAME)
            m_board.Hide(m_balance);

        switch (state)
        {
            case MENU_STATE.MAIN_MENU:
                if (m_mainMenuScreen != null) m_mainMenuScreen.Show(m_metaData, m_gameInProgress);
                break;
            case MENU_STATE.LEVEL_SELECT:
                if (m_levelSelectScreen != null) m_levelSelectScreen.Show(m_metaData, m_balance.NumLevels);
                break;
            case MENU_STATE.IN_GAME:
                if (m_gameHUD != null) m_gameHUD.Show(m_gameData.CurrentLevel);
                break;
            case MENU_STATE.SHOP:
                if (m_shopScreen != null) m_shopScreen.Show(m_metaData.TotalGold);
                break;
            case MENU_STATE.SETTINGS:
                if (m_settingsScreen != null) m_settingsScreen.Show(
                    m_metaData.SoundEnabled, m_metaData.MusicEnabled,
                    m_metaData.HapticsEnabled, m_metaData.NotifEnabled);
                break;
        }
    }

    // --- Persistence ---

    void loadMetaData()
    {
        m_metaData.CurrentLevel         = PlayerPrefs.GetInt(SAVE_KEY_LEVEL, 1);
        m_metaData.HighestUnlockedLevel = PlayerPrefs.GetInt("HighestLevel", 1);
        m_metaData.TotalGold            = PlayerPrefs.GetInt(SAVE_KEY_GOLD, 0);
        m_metaData.BumperCount          = PlayerPrefs.GetInt("Bumpers", 1);
        m_metaData.WildcardCount        = PlayerPrefs.GetInt("Wildcards", 2);
        m_metaData.BombCount            = PlayerPrefs.GetInt("Bombs", 1);
        m_metaData.HapticsEnabled       = PlayerPrefs.GetInt("Haptics", 0) == 1;
        m_metaData.NotifEnabled         = PlayerPrefs.GetInt("Notif", 1) == 1;
        m_metaData.LevelProgressPercent = 0;  // progress is session-only, always start fresh
        PlayerPrefs.DeleteKey("LevelProgress"); // clean up stale key from older versions

        for (int i = 1; i <= m_balance.NumLevels; i++)
            m_metaData.LevelStars[i] = PlayerPrefs.GetInt("Stars_" + i, 0);
    }

    void saveMetaData()
    {
        PlayerPrefs.SetInt(SAVE_KEY_LEVEL, m_metaData.CurrentLevel);
        PlayerPrefs.SetInt("HighestLevel",  m_metaData.HighestUnlockedLevel);
        PlayerPrefs.SetInt(SAVE_KEY_GOLD,   m_metaData.TotalGold);
        PlayerPrefs.SetInt("Bumpers",       m_metaData.BumperCount);
        PlayerPrefs.SetInt("Wildcards",     m_metaData.WildcardCount);
        PlayerPrefs.SetInt("Bombs",         m_metaData.BombCount);
        PlayerPrefs.SetInt("Haptics",       m_metaData.HapticsEnabled ? 1 : 0);
        PlayerPrefs.SetInt("Notif",         m_metaData.NotifEnabled ? 1 : 0);
        // LevelProgressPercent is session-only, not persisted

        for (int i = 1; i <= m_balance.NumLevels; i++)
            PlayerPrefs.SetInt("Stars_" + i, m_metaData.LevelStars[i]);

        PlayerPrefs.Save();
    }

    // --- Setup ---

    void setupCamera()
    {
        var cam = Camera.main;
        cam.orthographic = true;
        cam.orthographicSize = 10f;
        cam.transform.position = new Vector3(0, 0, -10);
        cam.backgroundColor = new Color(0.1f, 0.1f, 0.15f);
    }

    void ensureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
        }
    }

    void assignCanvasCamera(GameObject instance)
    {
        if (instance == null) return;
        Canvas canvas = instance.GetComponent<Canvas>();
        if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceCamera)
            canvas.worldCamera = Camera.main;
    }

    void loadScreens()
    {
        // Main menu
        var mainMenuPrefab = Resources.Load<GameObject>("UI/MainMenuScreen");
        if (mainMenuPrefab != null)
        {
            var instance = Instantiate(mainMenuPrefab);
            assignCanvasCamera(instance);
            m_mainMenuScreen = instance.GetComponent<MainMenuScreen>();
            m_mainMenuScreen.Init();
            m_mainMenuScreen.OnPlay          = handlePlay;
            m_mainMenuScreen.OnContinue      = handleContinue;
            m_mainMenuScreen.OnSettings      = handleSettings;
            m_mainMenuScreen.OnShop          = handleShop;
        }
        else
        {
            Debug.LogWarning("MainMenuScreen prefab not found. Run DOD/UI/Build All Menu Prefabs.");
        }

        // Level select
        var levelSelectPrefab = Resources.Load<GameObject>("UI/LevelSelectScreen");
        if (levelSelectPrefab != null)
        {
            var instance = Instantiate(levelSelectPrefab);
            assignCanvasCamera(instance);
            m_levelSelectScreen = instance.GetComponent<LevelSelectScreen>();
            m_levelSelectScreen.Init();
            m_levelSelectScreen.OnNavHome        = handleNavHome;
            m_levelSelectScreen.OnLevelSelected  = handleLevelSelected;
        }
        else
        {
            Debug.LogWarning("LevelSelectScreen prefab not found. Run DOD/UI/Build All Menu Prefabs.");
        }

        // Level complete
        var lcPrefab = Resources.Load<GameObject>("UI/LevelCompleteScreen");
        if (lcPrefab != null)
        {
            var instance = Instantiate(lcPrefab);
            assignCanvasCamera(instance);
            m_levelCompleteScreen = instance.GetComponent<LevelCompleteScreen>();
            m_levelCompleteScreen.Init();
            m_levelCompleteScreen.OnNextLevel = handleNextLevel;
            m_levelCompleteScreen.OnMenu      = handleLevelCompleteMenu;
            m_levelCompleteScreen.OnAdWatched = handleAdWatched;
        }
        else
        {
            Debug.LogWarning("LevelCompleteScreen prefab not found. Run DOD/UI/Build All Menu Prefabs.");
        }

        // Game HUD
        var hudPrefab = Resources.Load<GameObject>("UI/GameHUD");
        if (hudPrefab != null)
        {
            var instance = Instantiate(hudPrefab);
            assignCanvasCamera(instance);
            m_gameHUD = instance.GetComponent<GameHUD>();
            m_gameHUD.Init();
            m_gameHUD.OnPause             = handlePause;
            m_gameHUD.OnShop              = handleShop;
            m_gameHUD.OnPowerupTapped     = handlePowerupTapped;
            m_gameHUD.OnDeadlockUsePowerup = handleDeadlockUsePowerup;
        }
        else
        {
            Debug.LogWarning("GameHUD prefab not found. Run DOD/UI/Build All Menu Prefabs.");
        }

        // Stuck screen
        var stuckPrefab = Resources.Load<GameObject>("UI/StuckScreen");
        if (stuckPrefab != null)
        {
            var instance = Instantiate(stuckPrefab);
            assignCanvasCamera(instance);
            m_stuckScreen = instance.GetComponent<StuckScreen>();
            m_stuckScreen.Init();
            m_stuckScreen.OnWatchAd   = handleStuckWatchAd;
            m_stuckScreen.OnSpendGold = handleStuckSpendGold;
            m_stuckScreen.OnShop      = handleShop;
            m_stuckScreen.OnQuit      = () => setMenuState(MENU_STATE.MAIN_MENU);
        }
        else
        {
            Debug.LogWarning("StuckScreen prefab not found. Run DOD/UI/Build All Menu Prefabs.");
        }

        // Shop screen
        var shopPrefab = Resources.Load<GameObject>("UI/ShopScreen");
        if (shopPrefab != null)
        {
            var instance = Instantiate(shopPrefab);
            m_shopScreen = instance.GetComponent<ShopScreen>();
            m_shopScreen.Init();
            m_shopScreen.OnBack             = () => setMenuState(MENU_STATE.MAIN_MENU);
            m_shopScreen.OnPurchase         = handleShopPurchase;
            m_shopScreen.OnRestorePurchases = () => IAPManager.RestorePurchases();
        }
        else
        {
            Debug.LogWarning("ShopScreen prefab not found. Run DOD/UI/Build All Menu Prefabs.");
        }

        // Settings screen
        var settingsPrefab = Resources.Load<GameObject>("UI/SettingsScreen");
        if (settingsPrefab != null)
        {
            var instance = Instantiate(settingsPrefab);
            m_settingsScreen = instance.GetComponent<SettingsScreen>();
            m_settingsScreen.Init();
            m_settingsScreen.OnBack           = () => setMenuState(MENU_STATE.MAIN_MENU);
            m_settingsScreen.OnSoundChanged   = (on) => { m_metaData.SoundEnabled = on; saveMetaData(); };
            m_settingsScreen.OnMusicChanged   = (on) => { m_metaData.MusicEnabled = on; saveMetaData(); };
            m_settingsScreen.OnHapticsChanged = (on) => { m_metaData.HapticsEnabled = on; saveMetaData(); };
            m_settingsScreen.OnNotifChanged   = (on) => { m_metaData.NotifEnabled = on; saveMetaData(); };
            m_settingsScreen.OnPrivacyPolicy  = () => Application.OpenURL("https://nitzanwilnai.github.io/DotCircuit/privacy.html");
            m_settingsScreen.OnTerms          = () => Application.OpenURL("https://dotdrop.game/terms");
        }
        else
        {
            Debug.LogWarning("SettingsScreen prefab not found. Run DOD/UI/Build All Menu Prefabs.");
        }

        // Purchase success popup
        var popupPrefab = Resources.Load<GameObject>("UI/PurchaseSuccessPopup");
        if (popupPrefab != null)
        {
            var instance = Instantiate(popupPrefab);
            m_purchaseSuccessPopup = instance.GetComponent<PurchaseSuccessPopup>();
            m_purchaseSuccessPopup.Init();
            m_purchaseSuccessPopup.OnDismiss = () =>
            {
                if (m_shopScreen != null && m_shopScreen.gameObject.activeSelf)
                    m_shopScreen.Show(m_metaData.TotalGold);
            };
        }
    }

    // --- Shop purchase handlers ---

    void handleShopPurchase(string productId)
    {
        IAPManager.Purchase(productId);
    }

    void handlePurchaseFailed(string error)
    {
        Debug.Log($"[Game] Purchase failed: {error}");
    }

    void handlePurchase(string productId)
    {
        int goldAdded = 0;
        var rewards = new System.Collections.Generic.List<PurchaseSuccessPopup.RewardItem>();

        switch (productId)
        {
            case ShopScreen.PRODUCT_BUNDLE:
                m_metaData.BumperCount   += 5;
                m_metaData.WildcardCount += 3;
                m_metaData.BombCount     += 3;
                rewards.Add(new PurchaseSuccessPopup.RewardItem(
                    PurchaseSuccessPopup.RewardItem.RewardType.Bumper, 5));
                rewards.Add(new PurchaseSuccessPopup.RewardItem(
                    PurchaseSuccessPopup.RewardItem.RewardType.Wildcard, 3));
                rewards.Add(new PurchaseSuccessPopup.RewardItem(
                    PurchaseSuccessPopup.RewardItem.RewardType.Bomb, 3));
                break;
            case ShopScreen.PRODUCT_BUMPER:
                m_metaData.BumperCount += 5;
                rewards.Add(new PurchaseSuccessPopup.RewardItem(
                    PurchaseSuccessPopup.RewardItem.RewardType.Bumper, 5));
                break;
            case ShopScreen.PRODUCT_WILDCARD:
                m_metaData.WildcardCount += 3;
                rewards.Add(new PurchaseSuccessPopup.RewardItem(
                    PurchaseSuccessPopup.RewardItem.RewardType.Wildcard, 3));
                break;
            case ShopScreen.PRODUCT_BOMB:
                m_metaData.BombCount += 3;
                rewards.Add(new PurchaseSuccessPopup.RewardItem(
                    PurchaseSuccessPopup.RewardItem.RewardType.Bomb, 3));
                break;
            case ShopScreen.PRODUCT_GOLD_100:
                goldAdded = 100;
                m_metaData.TotalGold += goldAdded;
                break;
            case ShopScreen.PRODUCT_GOLD_250:
                goldAdded = 250;
                m_metaData.TotalGold += goldAdded;
                break;
            case ShopScreen.PRODUCT_GOLD_600:
                goldAdded = 600;
                m_metaData.TotalGold += goldAdded;
                break;
            case ShopScreen.PRODUCT_GOLD_1400:
                goldAdded = 1400;
                m_metaData.TotalGold += goldAdded;
                break;
        }
        saveMetaData();

        // Show purchase success popup
        if (m_purchaseSuccessPopup != null)
        {
            if (goldAdded > 0)
                m_purchaseSuccessPopup.ShowGoldPurchase(goldAdded, m_metaData.TotalGold);
            else if (rewards.Count > 0)
                m_purchaseSuccessPopup.ShowPowerupPurchase(productDisplayName(productId), rewards);
        }

        // Refresh the shop screen with updated gold
        if (m_shopScreen != null && m_shopScreen.gameObject.activeSelf)
            m_shopScreen.Show(m_metaData.TotalGold);
        Debug.Log($"[Shop] Purchased {productId} (free)");
    }

    static string productDisplayName(string productId)
    {
        switch (productId)
        {
            case ShopScreen.PRODUCT_BUNDLE:   return "Powerup Bundle";
            case ShopScreen.PRODUCT_BUMPER:   return "Bumper Pack";
            case ShopScreen.PRODUCT_WILDCARD: return "Wildcard Pack";
            case ShopScreen.PRODUCT_BOMB:     return "Bomb Pack";
            default: return "Purchase";
        }
    }

    // --- Stuck screen handlers ---

    void handleStuckWatchAd()
    {
        // Placeholder — wire ad SDK here, then grant 1 bumper
        m_metaData.BumperCount++;
        m_gameData.ContinuesUsedThisLevel++;
        saveMetaData();
        m_stuckScreen.Hide();
        resumeAfterStuck();
    }

    void handleStuckSpendGold()
    {
        if (m_metaData.TotalGold >= m_balance.ContinueGoldCost)
        {
            m_metaData.TotalGold -= m_balance.ContinueGoldCost;
            m_gameData.ContinuesUsedThisLevel++;
            // Clear the track
            for (int i = 0; i < m_balance.MaxContainersTotal; i++)
            {
                if (m_gameData.TrackContainerActive[i])
                {
                    m_gameData.TrackContainerActive[i] = false;
                    m_gameData.TrackContainerCollecting[i] = false;
                    m_gameData.TrackContainerBlocked[i] = false;
                    m_gameData.OnTrackCount--;
                }
            }
            saveMetaData();
            m_stuckScreen.Hide();
            resumeAfterStuck();
        }
        else
        {
            handleShop();
        }
    }

    void resumeAfterStuck()
    {
        m_gameData.GameState = GAME_STATE.PLAYING;
        m_gameData.LoseTimer = 0f;
        m_lostHandled = false;
        m_gameInProgress = true;
        m_board.Show(m_gameData, m_balance);
        if (m_gameHUD != null) m_gameHUD.Show(m_gameData.CurrentLevel);
        m_gameData.MenuState = MENU_STATE.IN_GAME;
    }
}
