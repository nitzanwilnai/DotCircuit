using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using TMPro;

public class Game : Singleton<Game>
{
    Balance m_balance = new Balance();
    GameData m_gameData = new GameData();

    [SerializeField] Board m_board;

    // UI
    Canvas m_canvas;
    GameObject m_mainMenuPanel;
    GameObject m_hudPanel;
    TextMeshProUGUI m_hudLevelText;
    TextMeshProUGUI m_continueButtonText;
    GameObject m_continueButton;

    // Level complete screen
    LevelCompleteScreen m_levelCompleteScreen;

    const string SAVE_KEY = "LastLevel";

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;

        setupCamera();
        Balance.Init(m_balance);
        Logic.AllocateGameData(m_gameData, m_balance);
        m_board.Init(m_gameData, m_balance, Camera.main);

        createUI();
        createLevelCompleteScreen();
        setMenuState(MENU_STATE.MAIN_MENU);
    }

    void Update()
    {
        if (m_gameData.MenuState == MENU_STATE.MAIN_MENU)
            return;

        if (m_gameData.GameState == GAME_STATE.PLAYING)
        {
            m_board.Tick(m_gameData, m_balance, Time.deltaTime);

            // Check if game just transitioned to WON (after win delay)
        }
        else if (m_gameData.GameState == GAME_STATE.WON)
        {
            // Show level complete screen (only once)
            if (!m_levelCompleteScreen.gameObject.activeSelf)
            {
                int goldEarned = 20;
                m_levelCompleteScreen.Show(
                    levelNumber:   m_gameData.CurrentLevel,
                    starsEarned:   3,
                    goldEarned:    goldEarned,
                    goldTotal:     goldEarned,
                    bumperCount:   1,
                    wildcardCount: 1,
                    bombCount:     1
                );
            }
        }
        else if (m_gameData.GameState == GAME_STATE.LOST)
        {
            // Deadlock — Board shows its overlay, wait for tap to retry
            if (m_board.CheckRestartInput())
            {
                m_board.Hide(m_balance);
                startLevel();
            }
        }
    }

    // --- Level complete callbacks ---

    void handleNextLevel()
    {
        m_levelCompleteScreen.Hide();
        m_board.Hide(m_balance);

        if (m_gameData.CurrentLevel < m_balance.NumLevels)
        {
            m_gameData.CurrentLevel++;
            PlayerPrefs.SetInt(SAVE_KEY, m_gameData.CurrentLevel);
            PlayerPrefs.Save();
            startLevel();
        }
        else
        {
            setMenuState(MENU_STATE.MAIN_MENU);
        }
    }

    void handleMenu()
    {
        m_levelCompleteScreen.Hide();
        setMenuState(MENU_STATE.MAIN_MENU);
    }

    void handleAdWatched()
    {
        // Placeholder — wire ad SDK here, then apply gold to GameData
    }

    // --- Menu actions ---

    void onNewGame()
    {
        m_gameData.CurrentLevel = 1;
        PlayerPrefs.SetInt(SAVE_KEY, 1);
        PlayerPrefs.Save();
        startLevel();
        setMenuState(MENU_STATE.IN_GAME);
    }

    void onContinue()
    {
        m_gameData.CurrentLevel = PlayerPrefs.GetInt(SAVE_KEY, 1);
        startLevel();
        setMenuState(MENU_STATE.IN_GAME);
    }

    void startLevel()
    {
        Balance.InitLevel(m_balance, m_gameData.CurrentLevel);
        Logic.StartGame(m_gameData, m_balance);
        m_board.Show(m_gameData, m_balance);
        m_hudLevelText.text = "LEVEL " + m_gameData.CurrentLevel;
    }

    void setMenuState(MENU_STATE state)
    {
        m_gameData.MenuState = state;
        m_mainMenuPanel.SetActive(state == MENU_STATE.MAIN_MENU);
        m_hudPanel.SetActive(state == MENU_STATE.IN_GAME);

        if (state == MENU_STATE.MAIN_MENU)
        {
            m_board.Hide(m_balance);
            m_levelCompleteScreen.Hide();
            updateContinueButton();
        }
    }

    void updateContinueButton()
    {
        int savedLevel = PlayerPrefs.GetInt(SAVE_KEY, 0);
        bool hasSave = savedLevel > 0;
        m_continueButton.SetActive(hasSave);
        if (hasSave)
            m_continueButtonText.text = "CONTINUE - LEVEL " + savedLevel;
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

    void createLevelCompleteScreen()
    {
        // Load prefab from Resources or find in Assets
        GameObject prefab = Resources.Load<GameObject>("UI/LevelCompleteScreen");
        if (prefab == null)
        {
            // Try loading from Prefabs path via instantiation at runtime
            // The prefab is built by the editor tool — if not in Resources,
            // create a minimal fallback
            Debug.LogWarning("LevelCompleteScreen prefab not found in Resources/UI/. " +
                "Run DOD/UI/Build LevelCompleteScreen Prefab first, then move to Resources/UI/.");
            return;
        }

        GameObject instance = Instantiate(prefab);
        m_levelCompleteScreen = instance.GetComponent<LevelCompleteScreen>();
        m_levelCompleteScreen.Init();

        m_levelCompleteScreen.OnNextLevel = handleNextLevel;
        m_levelCompleteScreen.OnMenu = handleMenu;
        m_levelCompleteScreen.OnAdWatched = handleAdWatched;
    }

    void createUI()
    {
        // EventSystem
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
        }

        // Canvas
        var canvasGo = new GameObject("UICanvas");
        m_canvas = canvasGo.AddComponent<Canvas>();
        m_canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        m_canvas.sortingOrder = 100;

        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGo.AddComponent<GraphicRaycaster>();

        createMainMenu(canvasGo.transform);
        createHud(canvasGo.transform);
    }

    void createMainMenu(Transform canvasTransform)
    {
        m_mainMenuPanel = new GameObject("MainMenuPanel");
        m_mainMenuPanel.transform.SetParent(canvasTransform, false);
        var panelRt = m_mainMenuPanel.AddComponent<RectTransform>();
        panelRt.anchorMin = Vector2.zero;
        panelRt.anchorMax = Vector2.one;
        panelRt.sizeDelta = Vector2.zero;
        var panelImg = m_mainMenuPanel.AddComponent<Image>();
        panelImg.color = new Color(0.08f, 0.08f, 0.12f, 1f);

        var titleGo = new GameObject("Title");
        titleGo.transform.SetParent(m_mainMenuPanel.transform, false);
        var titleRt = titleGo.AddComponent<RectTransform>();
        titleRt.anchoredPosition = new Vector2(0, 250);
        titleRt.sizeDelta = new Vector2(800, 120);
        var titleTmp = titleGo.AddComponent<TextMeshProUGUI>();
        titleTmp.text = "DOTS\nCOLLECTOR";
        titleTmp.fontSize = 72;
        titleTmp.color = Color.white;
        titleTmp.alignment = TextAlignmentOptions.Center;
        titleTmp.fontStyle = FontStyles.Bold;

        createUIButton("NewGameButton", "NEW GAME", m_mainMenuPanel.transform,
            new Vector2(0, -50), new Vector2(500, 100), 42, onNewGame);

        m_continueButton = createUIButton("ContinueButton", "CONTINUE",
            m_mainMenuPanel.transform, new Vector2(0, -200), new Vector2(500, 100), 42, onContinue);
        m_continueButtonText = m_continueButton.GetComponentInChildren<TextMeshProUGUI>();
    }

    void createHud(Transform canvasTransform)
    {
        m_hudPanel = new GameObject("HudPanel");
        m_hudPanel.transform.SetParent(canvasTransform, false);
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

    GameObject createUIButton(string name, string label, Transform parent,
        Vector2 position, Vector2 size, float fontSize, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);

        var rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = position;
        rt.sizeDelta = size;

        var img = go.AddComponent<Image>();
        img.color = new Color(0.25f, 0.25f, 0.35f);

        var btn = go.AddComponent<Button>();
        btn.onClick.AddListener(onClick);

        var colors = btn.colors;
        colors.normalColor = new Color(0.25f, 0.25f, 0.35f);
        colors.highlightedColor = new Color(0.35f, 0.35f, 0.50f);
        colors.pressedColor = new Color(0.15f, 0.15f, 0.25f);
        btn.colors = colors;

        var textGo = new GameObject("Text");
        textGo.transform.SetParent(go.transform, false);
        var textRt = textGo.AddComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.sizeDelta = Vector2.zero;

        var tmp = textGo.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = fontSize;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;

        return go;
    }
}
