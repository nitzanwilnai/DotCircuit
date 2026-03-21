using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using TMPro;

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

    // HUD
    Canvas m_hudCanvas;
    GameObject m_hudPanel;
    TextMeshProUGUI m_hudLevelText;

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

        ensureEventSystem();
        createHud();
        loadScreens();

        setMenuState(MENU_STATE.MAIN_MENU);
    }

    void Update()
    {
        if (m_gameData.MenuState != MENU_STATE.IN_GAME)
            return;

        if (m_gameData.GameState == GAME_STATE.PLAYING)
        {
            m_board.Tick(m_gameData, m_balance, Time.deltaTime);
        }
        else if (m_gameData.GameState == GAME_STATE.WON)
        {
            if (!m_levelCompleteScreen.gameObject.activeSelf)
            {
                m_board.Hide(m_balance);
                int goldEarned = 20;
                m_metaData.TotalGold += goldEarned;
                m_metaData.LevelStars[m_gameData.CurrentLevel] = 3;

                if (m_gameData.CurrentLevel >= m_metaData.HighestUnlockedLevel
                    && m_gameData.CurrentLevel < m_balance.NumLevels)
                    m_metaData.HighestUnlockedLevel = m_gameData.CurrentLevel + 1;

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
            if (m_board.CheckRestartInput())
            {
                m_board.Hide(m_balance);
                startLevel(m_gameData.CurrentLevel);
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
        // Placeholder — wire ad SDK here
    }

    // --- Main menu callbacks ---

    void handlePlay()
    {
        startLevel(m_metaData.CurrentLevel);
        setMenuState(MENU_STATE.IN_GAME);
    }

    void handleContinue()
    {
        startLevel(m_metaData.CurrentLevel);
        setMenuState(MENU_STATE.IN_GAME);
    }

    void handleSettings() { /* placeholder */ }
    void handleShop()     { /* placeholder */ }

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
        saveMetaData();

        Balance.InitLevel(m_balance, level);
        Logic.StartGame(m_gameData, m_balance);
        m_board.Show(m_gameData, m_balance);
        m_hudLevelText.text = "LEVEL " + level;
    }

    void setMenuState(MENU_STATE state)
    {
        m_gameData.MenuState = state;

        m_mainMenuScreen.Hide();
        m_levelSelectScreen.Hide();
        m_levelCompleteScreen.Hide();
        m_hudPanel.SetActive(false);
        m_board.Hide(m_balance);

        switch (state)
        {
            case MENU_STATE.MAIN_MENU:
                m_mainMenuScreen.Show(m_metaData);
                break;
            case MENU_STATE.LEVEL_SELECT:
                m_levelSelectScreen.Show(m_metaData);
                break;
            case MENU_STATE.IN_GAME:
                m_hudPanel.SetActive(true);
                break;
        }
    }

    // --- Persistence ---

    void loadMetaData()
    {
        m_metaData.CurrentLevel         = PlayerPrefs.GetInt(SAVE_KEY_LEVEL, 1);
        m_metaData.HighestUnlockedLevel = PlayerPrefs.GetInt("HighestLevel", 1);
        m_metaData.TotalGold            = PlayerPrefs.GetInt(SAVE_KEY_GOLD, 0);

        for (int i = 1; i <= m_balance.NumLevels; i++)
            m_metaData.LevelStars[i] = PlayerPrefs.GetInt("Stars_" + i, 0);
    }

    void saveMetaData()
    {
        PlayerPrefs.SetInt(SAVE_KEY_LEVEL, m_metaData.CurrentLevel);
        PlayerPrefs.SetInt("HighestLevel",  m_metaData.HighestUnlockedLevel);
        PlayerPrefs.SetInt(SAVE_KEY_GOLD,   m_metaData.TotalGold);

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

    void createHud()
    {
        var canvasGo = new GameObject("HudCanvas");
        m_hudCanvas = canvasGo.AddComponent<Canvas>();
        m_hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        m_hudCanvas.sortingOrder = 50;

        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGo.AddComponent<GraphicRaycaster>();

        m_hudPanel = new GameObject("HudPanel");
        m_hudPanel.transform.SetParent(canvasGo.transform, false);
        var hudRt = m_hudPanel.AddComponent<RectTransform>();
        hudRt.anchorMin = Vector2.zero;
        hudRt.anchorMax = Vector2.one;
        hudRt.sizeDelta = Vector2.zero;

        var levelGo = new GameObject("LevelText");
        levelGo.transform.SetParent(m_hudPanel.transform, false);
        var levelRt = levelGo.AddComponent<RectTransform>();
        levelRt.anchorMin = new Vector2(0.5f, 1f);
        levelRt.anchorMax = new Vector2(0.5f, 1f);
        levelRt.pivot = new Vector2(0.5f, 1f);
        levelRt.anchoredPosition = new Vector2(0, -30);
        levelRt.sizeDelta = new Vector2(400, 80);
        m_hudLevelText = levelGo.AddComponent<TextMeshProUGUI>();
        m_hudLevelText.text = "LEVEL 1";
        m_hudLevelText.fontSize = 36;
        m_hudLevelText.color = new Color(1f, 1f, 1f, 0.7f);
        m_hudLevelText.alignment = TextAlignmentOptions.Center;

        m_hudPanel.SetActive(false);
    }

    void loadScreens()
    {
        // Main menu
        var mainMenuPrefab = Resources.Load<GameObject>("UI/MainMenuScreen");
        if (mainMenuPrefab != null)
        {
            var instance = Instantiate(mainMenuPrefab);
            m_mainMenuScreen = instance.GetComponent<MainMenuScreen>();
            m_mainMenuScreen.Init();
            m_mainMenuScreen.OnPlay          = handlePlay;
            m_mainMenuScreen.OnContinue      = handleContinue;
            m_mainMenuScreen.OnSettings      = handleSettings;
            m_mainMenuScreen.OnShop          = handleShop;
            m_mainMenuScreen.OnNavLevels     = handleNavLevels;
            m_mainMenuScreen.OnNavLeaderboard = handleNavLeaderboard;
            m_mainMenuScreen.OnNavProfile    = handleNavProfile;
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
            m_levelSelectScreen = instance.GetComponent<LevelSelectScreen>();
            m_levelSelectScreen.Init();
            m_levelSelectScreen.OnNavHome        = handleNavHome;
            m_levelSelectScreen.OnNavLeaderboard = handleNavLeaderboard;
            m_levelSelectScreen.OnNavProfile     = handleNavProfile;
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
            m_levelCompleteScreen = instance.GetComponent<LevelCompleteScreen>();
            m_levelCompleteScreen.Init();
            m_levelCompleteScreen.OnNextLevel = handleNextLevel;
            m_levelCompleteScreen.OnMenu      = handleLevelCompleteMenu;
            m_levelCompleteScreen.OnAdWatched = handleAdWatched;
        }
        else
        {
            Debug.LogWarning("LevelCompleteScreen prefab not found. Run DOD/UI/Build LevelCompleteScreen Prefab.");
        }
    }
}
