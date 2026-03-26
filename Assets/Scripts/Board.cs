using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class Board : MonoBehaviour
{
    // Dot visuals [NumDotColumns * MaxDotsPerColumn]
    GameObject[] m_dotObjects;

    // Dot slide animation (Board-level visual state)
    float[] m_dotColumnSlideY;
    int[] m_prevDotColumnCount;

    // Flying dots pool
    const int MAX_FLYING_DOTS = 30;
    GameObject[] m_flyingDotObjects;
    SpriteRenderer[] m_flyingDotSprites;
    bool[] m_flyingDotActive;
    Vector3[] m_flyingDotStart;
    Vector3[] m_flyingDotEnd;
    float[] m_flyingDotTimer;

    // Track
    SpriteRenderer m_trackSprite;
    TextMeshPro m_capacityText;

    // Track container pool [MaxContainersTotal]
    GameObject[] m_trackContainerObjects;
    SpriteRenderer[] m_trackContainerSprites;
    TextMeshPro[] m_trackContainerTexts;

    // Stack container visuals [MaxContainersTotal]
    GameObject[] m_stackContainerObjects;
    SpriteRenderer[] m_stackContainerSprites;
    TextMeshPro[] m_stackContainerTexts;

    // Bottom dot outline rings [NumDotColumns]
    GameObject[] m_bottomDotRings;

    // Connector lines between dot columns and track [NumDotColumns]
    GameObject[] m_connectorLines;

    // Stack tap labels [NumContainerStacks]
    TextMeshPro[] m_tapLabels;

    // Stack top outlines [NumContainerStacks]
    GameObject[] m_stackTopRings;

    // Overlay
    GameObject m_overlayBgObject;
    TextMeshPro m_overlayText;

    Camera m_camera;
    Sprite m_squareSprite;
    Sprite m_ringSprite;
    Sprite m_rectRingSprite;

    static readonly Color[] COLORS =
    {
        new Color(0.878f, 0.333f, 0.522f), // 0 Pink    #E05585
        new Color(0.961f, 0.784f, 0.259f), // 1 Yellow  #F5C842
        new Color(0.310f, 0.639f, 0.878f), // 2 Blue    #4FA3E0
        new Color(0.239f, 0.749f, 0.541f), // 3 Green   #3DBF8A
        new Color(0.831f, 0.353f, 0.188f), // 4 Orange  #D45A30
        new Color(0.608f, 0.420f, 0.871f), // 5 Purple  #9B6BDE
    };

    static readonly Color WILDCARD_COLOR_VISUAL = new Color(0.9f, 0.9f, 0.95f); // bright white

    static Color getContainerColor(int colorIndex)
    {
        if (colorIndex < 0 || colorIndex >= COLORS.Length) return WILDCARD_COLOR_VISUAL;
        return COLORS[colorIndex];
    }

    public void Init(GameData gd, Balance bal, Camera cam)
    {
        m_camera = cam;
        m_squareSprite = createSquareSprite();
        m_ringSprite = createRingSprite();
        m_rectRingSprite = createRoundedRectRingSprite();

        m_dotColumnSlideY = new float[Balance.MaxDotColumns];
        m_prevDotColumnCount = new int[Balance.MaxDotColumns];

        createDots(gd, bal);
        createFlyingDots(bal);
        createTrack(bal);
        createTrackContainers(bal);
        createStackContainers(bal);
        createBoardExtras(bal);
        createOverlay();
    }

    public void Show(GameData gd, Balance bal)
    {
        // Show track and capacity text
        m_trackSprite.gameObject.SetActive(true);
        m_capacityText.gameObject.SetActive(true);

        // Reset slide offsets
        for (int c = 0; c < Balance.MaxDotColumns; c++)
        {
            m_dotColumnSlideY[c] = 0f;
            if (c < bal.NumDotColumns)
                m_prevDotColumnCount[c] = gd.DotColumnCount[c];
            else
                m_prevDotColumnCount[c] = 0;
        }

        // Update dot sizes for current level
        for (int c = 0; c < Balance.MaxDotColumns; c++)
        {
            for (int d = 0; d < bal.MaxDotsPerColumn; d++)
            {
                int idx = c * bal.MaxDotsPerColumn + d;
                m_dotObjects[idx].transform.localScale = new Vector3(bal.DotSize, bal.DotSize, 1f);
            }
        }
        // Update bottom ring sizes
        float ringSize = bal.DotSize + 0.2f;
        for (int c = 0; c < Balance.MaxDotColumns; c++)
        {
            m_bottomDotRings[c].transform.localScale = new Vector3(ringSize, ringSize, 1f);
        }

        // Position and activate dots (per-dot colors, up to current level's DotsPerColumn)
        for (int c = 0; c < bal.NumDotColumns; c++)
        {
            int count = gd.DotColumnCount[c];
            for (int d = 0; d < bal.MaxDotsPerColumn; d++)
            {
                int idx = c * bal.MaxDotsPerColumn + d;
                bool active = d < count;
                m_dotObjects[idx].SetActive(active);
                if (active)
                {
                    m_dotObjects[idx].GetComponent<SpriteRenderer>().color = COLORS[gd.DotColor[idx]];
                    float x = bal.DotColumnX[c];
                    float y = bal.DotStartY + (count - 1 - d) * bal.DotSpacingY;
                    m_dotObjects[idx].transform.localPosition = new Vector3(x, y, 0);
                }
            }
        }
        // Deactivate dots for unused columns
        for (int c = bal.NumDotColumns; c < Balance.MaxDotColumns; c++)
        {
            for (int d = 0; d < bal.MaxDotsPerColumn; d++)
            {
                int idx = c * bal.MaxDotsPerColumn + d;
                m_dotObjects[idx].SetActive(false);
            }
        }

        // Track containers — restore from GameData (supports resume)
        for (int i = 0; i < bal.MaxContainersTotal; i++)
        {
            if (gd.TrackContainerActive[i])
            {
                m_trackContainerObjects[i].SetActive(true);
                m_trackContainerSprites[i].color = getContainerColor(gd.TrackContainerColor[i]);
                m_trackContainerTexts[i].text = gd.TrackContainerCount[i].ToString();
                m_trackContainerObjects[i].transform.localPosition =
                    getTrackPosition(gd.TrackContainerProgress[i], bal);
            }
            else
            {
                m_trackContainerObjects[i].SetActive(false);
            }
        }

        // Stack containers
        for (int s = 0; s < bal.NumContainerStacks; s++)
        {
            for (int p = 0; p < bal.MaxContainersPerStack; p++)
            {
                int idx = s * bal.MaxContainersPerStack + p;
                bool active = p < gd.StackSize[s];
                m_stackContainerObjects[idx].SetActive(active);
                if (active)
                {
                    m_stackContainerSprites[idx].color = getContainerColor(gd.StackContainerColor[idx]);
                    m_stackContainerTexts[idx].text = gd.StackContainerCount[idx].ToString();
                    float x = bal.StackX[s];
                    float y = bal.StackTopY - (gd.StackSize[s] - 1 - p) * bal.StackSpacingY;
                    m_stackContainerObjects[idx].transform.localPosition = new Vector3(x, y, 0);
                }
            }
        }

        // Capacity
        m_capacityText.text = gd.OnTrackCount + " / " + gd.TrackCapacity;

        // Flying dots — all inactive
        for (int i = 0; i < MAX_FLYING_DOTS; i++)
        {
            m_flyingDotActive[i] = false;
            m_flyingDotObjects[i].SetActive(false);
        }

        // Overlay hidden
        m_overlayBgObject.SetActive(false);
        m_overlayText.gameObject.SetActive(false);
    }

    public void Hide(Balance bal)
    {
        for (int i = 0; i < m_dotObjects.Length; i++)
            m_dotObjects[i].SetActive(false);
        for (int i = 0; i < bal.MaxContainersTotal; i++)
        {
            m_trackContainerObjects[i].SetActive(false);
            m_stackContainerObjects[i].SetActive(false);
        }
        for (int i = 0; i < MAX_FLYING_DOTS; i++)
        {
            m_flyingDotActive[i] = false;
            m_flyingDotObjects[i].SetActive(false);
        }
        for (int c = 0; c < m_bottomDotRings.Length; c++)
        {
            m_bottomDotRings[c].SetActive(false);
            m_connectorLines[c].SetActive(false);
        }
        for (int s = 0; s < m_stackTopRings.Length; s++)
            m_stackTopRings[s].SetActive(false);
        m_overlayBgObject.SetActive(false);
        m_overlayText.gameObject.SetActive(false);
        m_trackSprite.gameObject.SetActive(false);
        m_capacityText.gameObject.SetActive(false);
    }

    public void Tick(GameData gd, Balance bal, MetaData meta, float dt)
    {
        handleInput(gd, bal);

        for (int c = 0; c < bal.NumDotColumns; c++)
            m_prevDotColumnCount[c] = gd.DotColumnCount[c];

        Logic.Tick(gd, bal, meta, dt);

        for (int c = 0; c < bal.NumDotColumns; c++)
        {
            int collected = m_prevDotColumnCount[c] - gd.DotColumnCount[c];
            if (collected > 0)
            {
                m_dotColumnSlideY[c] += collected * bal.DotSpacingY;
                spawnFlyingDots(c, collected, gd, bal);
            }
        }

        for (int c = 0; c < bal.NumDotColumns; c++)
            m_dotColumnSlideY[c] = Mathf.Lerp(m_dotColumnSlideY[c], 0f,
                Mathf.Min(1f, bal.DotSlideSpeed * dt));

        updateFlyingDots(bal, dt);
        syncVisuals(gd, bal);
    }

    public bool CheckRestartInput()
    {
        var pointer = Pointer.current;
        if (pointer == null) return false;
        return pointer.press.wasPressedThisFrame;
    }

    // --- Private ---

    void handleInput(GameData gd, Balance bal)
    {
        gd.InputTapStackIndex = -1;

        var pointer = Pointer.current;
        if (pointer == null) return;
        if (!pointer.press.wasPressedThisFrame) return;

        Vector2 screenPos = pointer.position.ReadValue();
        Vector3 worldPos = m_camera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, 0));

        for (int s = 0; s < bal.NumContainerStacks; s++)
        {
            if (gd.StackSize[s] <= 0) continue;
            float sx = bal.StackX[s];
            float sy = bal.StackTopY;
            float dx = worldPos.x - sx;
            float dy = worldPos.y - sy;
            if (dx * dx + dy * dy < bal.StackTapRadius * bal.StackTapRadius)
            {
                gd.InputTapStackIndex = s;
                break;
            }
        }
    }

    void spawnFlyingDots(int column, int count, GameData gd, Balance bal)
    {
        Vector3 targetPos = new Vector3(bal.DotColumnX[column], bal.DotStartY, 0);
        for (int i = 0; i < bal.MaxContainersTotal; i++)
        {
            if (!gd.TrackContainerActive[i]) continue;
            if (!gd.TrackContainerCollecting[i]) continue;
            if (gd.TrackContainerCollectColumn[i] != column) continue;
            targetPos = getTrackPosition(gd.TrackContainerProgress[i], bal);
            break;
        }

        float startX = bal.DotColumnX[column];
        float startY = bal.DotStartY + m_dotColumnSlideY[column];

        for (int n = 0; n < count; n++)
        {
            int collectedDotIdx = column * bal.MaxDotsPerColumn + gd.DotColumnCount[column] + n;
            int dotColor = 0;
            if (collectedDotIdx < Balance.MaxDotColumns * bal.MaxDotsPerColumn)
                dotColor = gd.DotColor[collectedDotIdx];

            for (int i = 0; i < MAX_FLYING_DOTS; i++)
            {
                if (m_flyingDotActive[i]) continue;
                m_flyingDotActive[i] = true;
                m_flyingDotStart[i] = new Vector3(startX, startY, 0);
                m_flyingDotEnd[i] = targetPos;
                m_flyingDotTimer[i] = 0f;
                m_flyingDotSprites[i].color = COLORS[dotColor];
                m_flyingDotObjects[i].SetActive(true);
                m_flyingDotObjects[i].transform.localPosition = m_flyingDotStart[i];
                break;
            }
        }
    }

    void updateFlyingDots(Balance bal, float dt)
    {
        for (int i = 0; i < MAX_FLYING_DOTS; i++)
        {
            if (!m_flyingDotActive[i]) continue;
            m_flyingDotTimer[i] += dt;
            float t = Mathf.Clamp01(m_flyingDotTimer[i] / bal.DotFlyDuration);
            float eased = 1f - (1f - t) * (1f - t);
            m_flyingDotObjects[i].transform.localPosition =
                Vector3.Lerp(m_flyingDotStart[i], m_flyingDotEnd[i], eased);
            if (t >= 1f)
            {
                m_flyingDotActive[i] = false;
                m_flyingDotObjects[i].SetActive(false);
            }
        }
    }

    void syncVisuals(GameData gd, Balance bal)
    {
        // Dots — reposition based on count and slide offset
        for (int c = 0; c < bal.NumDotColumns; c++)
        {
            int count = gd.DotColumnCount[c];
            for (int d = 0; d < bal.MaxDotsPerColumn; d++)
            {
                int idx = c * bal.MaxDotsPerColumn + d;
                bool active = d < count;
                m_dotObjects[idx].SetActive(active);
                if (active)
                {
                    float x = bal.DotColumnX[c];
                    float y = bal.DotStartY + (count - 1 - d) * bal.DotSpacingY
                              + m_dotColumnSlideY[c];
                    m_dotObjects[idx].transform.localPosition = new Vector3(x, y, 0);
                }
            }
        }

        // Track sprite — swap to deadlock variant when losing
        bool isDeadlocking = gd.LoseTimer > 0f;
        Sprite targetTrackSprite = isDeadlocking
            ? AssetManager.Instance.TrackDeadlockSprite
            : AssetManager.Instance.TrackSprite;
        if (m_trackSprite.sprite != targetTrackSprite && targetTrackSprite != null)
            m_trackSprite.sprite = targetTrackSprite;

        // Track containers — swap sprite for collecting state
        Sprite normalBlock = AssetManager.Instance.ContainerBlockSprite;
        Sprite activeBlock = AssetManager.Instance.ContainerBlockActiveSprite;
        for (int i = 0; i < bal.MaxContainersTotal; i++)
        {
            if (gd.TrackContainerActive[i])
            {
                m_trackContainerObjects[i].SetActive(true);
                m_trackContainerSprites[i].color = getContainerColor(gd.TrackContainerColor[i]);
                m_trackContainerTexts[i].text = gd.TrackContainerCount[i].ToString();
                m_trackContainerObjects[i].transform.localPosition =
                    getTrackPosition(gd.TrackContainerProgress[i], bal);

                // Swap to active sprite when collecting
                Sprite target = gd.TrackContainerCollecting[i] ? activeBlock : normalBlock;
                if (target != null && m_trackContainerSprites[i].sprite != target)
                    m_trackContainerSprites[i].sprite = target;
            }
            else
            {
                m_trackContainerObjects[i].SetActive(false);
            }
        }

        // Stack containers — only show top 4 from each stack
        const int MAX_VISIBLE_PER_STACK = 4;
        for (int s = 0; s < bal.NumContainerStacks; s++)
        {
            int stackSize = gd.StackSize[s];
            int showStart = Mathf.Max(0, stackSize - MAX_VISIBLE_PER_STACK);
            int visibleCount = stackSize - showStart;

            for (int p = 0; p < bal.MaxContainersPerStack; p++)
            {
                int idx = s * bal.MaxContainersPerStack + p;
                bool active = p >= showStart && p < stackSize;
                m_stackContainerObjects[idx].SetActive(active);
                if (active)
                {
                    m_stackContainerSprites[idx].color = getContainerColor(gd.StackContainerColor[idx]);
                    m_stackContainerTexts[idx].text = gd.StackContainerCount[idx].ToString();
                    float x = bal.StackX[s];
                    float y = bal.StackTopY - (visibleCount - 1 - (p - showStart)) * bal.StackSpacingY;
                    m_stackContainerObjects[idx].transform.localPosition = new Vector3(x, y, 0);
                }
            }
        }

        // Bottom dot outline rings + connector lines
        for (int c = 0; c < bal.NumDotColumns; c++)
        {
            int count = gd.DotColumnCount[c];
            if (count > 0)
            {
                float x = bal.DotColumnX[c];
                float bottomY = bal.DotStartY + m_dotColumnSlideY[c];

                m_bottomDotRings[c].SetActive(true);
                m_bottomDotRings[c].transform.localPosition = new Vector3(x, bottomY, 0);

                m_connectorLines[c].SetActive(true);
                float lineTop = bottomY - bal.DotSize * 0.5f;
                float lineBot = bal.TrackTop;
                float lineY = (lineTop + lineBot) / 2f;
                float lineH = Mathf.Max(0f, lineTop - lineBot);
                m_connectorLines[c].transform.localPosition = new Vector3(x, lineY, 0);
                m_connectorLines[c].transform.localScale = new Vector3(0.04f, lineH, 1f);
            }
            else
            {
                m_bottomDotRings[c].SetActive(false);
                m_connectorLines[c].SetActive(false);
            }
        }

        // Stack top outlines
        for (int s = 0; s < bal.NumContainerStacks; s++)
        {
            if (gd.StackSize[s] > 0)
            {
                float x = bal.StackX[s];
                m_stackTopRings[s].SetActive(true);
                m_stackTopRings[s].transform.localPosition = new Vector3(x, bal.StackTopY, 0);
            }
            else
            {
                m_stackTopRings[s].SetActive(false);
            }
        }

        // Capacity
        m_capacityText.text = gd.OnTrackCount + " / " + gd.TrackCapacity;

        // Overlay — only for LOST (WON is handled by LevelCompleteScreen in Game)
        if (gd.GameState == GAME_STATE.LOST)
        {
            m_overlayBgObject.SetActive(true);
            m_overlayText.gameObject.SetActive(true);
            m_overlayText.text = "DEADLOCK!\n\nTap to Retry";
        }
    }

    // --- Visual creation (called once in Init, uses Max values) ---

    void createDots(GameData gd, Balance bal)
    {
        int total = Balance.MaxDotColumns * bal.MaxDotsPerColumn;
        m_dotObjects = new GameObject[total];
        for (int c = 0; c < Balance.MaxDotColumns; c++)
        {
            for (int d = 0; d < bal.MaxDotsPerColumn; d++)
            {
                int idx = c * bal.MaxDotsPerColumn + d;
                var go = AssetManager.Instance.GetDotObject(transform);
                go.name = "Dot_" + c + "_" + d;
                go.transform.localScale = new Vector3(bal.DotSize, bal.DotSize, 1f);
                go.GetComponent<SpriteRenderer>().color = Color.white;
                m_dotObjects[idx] = go;
                go.SetActive(false);
            }
        }
    }

    void createFlyingDots(Balance bal)
    {
        m_flyingDotObjects = new GameObject[MAX_FLYING_DOTS];
        m_flyingDotSprites = new SpriteRenderer[MAX_FLYING_DOTS];
        m_flyingDotActive = new bool[MAX_FLYING_DOTS];
        m_flyingDotStart = new Vector3[MAX_FLYING_DOTS];
        m_flyingDotEnd = new Vector3[MAX_FLYING_DOTS];
        m_flyingDotTimer = new float[MAX_FLYING_DOTS];
        for (int i = 0; i < MAX_FLYING_DOTS; i++)
        {
            var go = AssetManager.Instance.GetDotObject(transform);
            go.name = "FlyingDot_" + i;
            go.transform.localScale = new Vector3(bal.DotSize, bal.DotSize, 1f);
            go.GetComponent<SpriteRenderer>().sortingOrder = 4;
            m_flyingDotObjects[i] = go;
            m_flyingDotSprites[i] = go.GetComponent<SpriteRenderer>();
            go.SetActive(false);
        }
    }

    void createTrackContainers(Balance bal)
    {
        Sprite blockSprite = AssetManager.Instance.ContainerBlockSprite;
        m_trackContainerObjects = new GameObject[bal.MaxContainersTotal];
        m_trackContainerSprites = new SpriteRenderer[bal.MaxContainersTotal];
        m_trackContainerTexts = new TextMeshPro[bal.MaxContainersTotal];
        for (int i = 0; i < bal.MaxContainersTotal; i++)
        {
            var go = AssetManager.Instance.GetContainerObject(transform);
            go.name = "TrackContainer_" + i;
            go.transform.localScale = new Vector3(bal.ContainerSize, bal.ContainerSize, 1f);
            m_trackContainerObjects[i] = go;
            m_trackContainerSprites[i] = go.GetComponent<SpriteRenderer>();
            if (blockSprite != null) m_trackContainerSprites[i].sprite = blockSprite;
            m_trackContainerTexts[i] = go.GetComponentInChildren<TextMeshPro>();
            go.SetActive(false);
        }
    }

    void createStackContainers(Balance bal)
    {
        Sprite blockSprite = AssetManager.Instance.ContainerBlockSprite;
        m_stackContainerObjects = new GameObject[bal.MaxContainersTotal];
        m_stackContainerSprites = new SpriteRenderer[bal.MaxContainersTotal];
        m_stackContainerTexts = new TextMeshPro[bal.MaxContainersTotal];
        for (int i = 0; i < bal.MaxContainersTotal; i++)
        {
            var go = AssetManager.Instance.GetContainerObject(transform);
            go.name = "StackContainer_" + i;
            go.transform.localScale = new Vector3(bal.ContainerSize, bal.ContainerSize, 1f);
            m_stackContainerObjects[i] = go;
            m_stackContainerSprites[i] = go.GetComponent<SpriteRenderer>();
            if (blockSprite != null) m_stackContainerSprites[i].sprite = blockSprite;
            m_stackContainerTexts[i] = go.GetComponentInChildren<TextMeshPro>();
            go.SetActive(false);
        }
    }

    void createTrack(Balance bal)
    {
        var trackGo = new GameObject("Track");
        trackGo.transform.SetParent(transform);
        var sr = trackGo.AddComponent<SpriteRenderer>();
        sr.sprite = AssetManager.Instance.TrackSprite;
        sr.sortingOrder = 0;
        m_trackSprite = sr;

        // Scale sprite to match track dimensions
        float trackWidth = bal.TrackRight - bal.TrackLeft;
        float trackHeight = bal.TrackTop - bal.TrackBottom;
        float cx = (bal.TrackLeft + bal.TrackRight) / 2f;
        float cy = (bal.TrackTop + bal.TrackBottom) / 2f;
        trackGo.transform.localPosition = new Vector3(cx, cy, 0);

        // Scale: sprite is 264x130 at its native pixelsPerUnit
        Sprite sp = sr.sprite;
        if (sp != null)
        {
            float spriteW = sp.rect.width / sp.pixelsPerUnit;
            float spriteH = sp.rect.height / sp.pixelsPerUnit;
            trackGo.transform.localScale = new Vector3(
                trackWidth / spriteW,
                trackHeight / spriteH, 1f);
        }
        else
        {
            trackGo.transform.localScale = new Vector3(trackWidth, trackHeight, 1f);
        }

        m_capacityText = createTextObject("CapacityText", "",
            8f, new Color(0.29f, 0.29f, 0.42f), 5, transform);
        m_capacityText.transform.localPosition = new Vector3(cx, cy, 0);
    }

    void createBoardExtras(Balance bal)
    {
        // Bottom dot outline rings — white ring at 30% opacity around bottom dot
        m_bottomDotRings = new GameObject[Balance.MaxDotColumns];
        for (int c = 0; c < Balance.MaxDotColumns; c++)
        {
            var go = new GameObject("BottomRing_" + c);
            go.transform.SetParent(transform);
            float ringSize = bal.DotSize + 0.2f;
            go.transform.localScale = new Vector3(ringSize, ringSize, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = m_ringSprite;
            sr.color = new Color(1f, 1f, 1f, 0.3f);
            sr.sortingOrder = 2;
            m_bottomDotRings[c] = go;
            go.SetActive(false);
        }

        // Connector lines — thin dark lines from dot column bottom to track top
        m_connectorLines = new GameObject[Balance.MaxDotColumns];
        for (int c = 0; c < Balance.MaxDotColumns; c++)
        {
            var go = new GameObject("Connector_" + c);
            go.transform.SetParent(transform);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = m_squareSprite;
            sr.color = new Color(0.18f, 0.18f, 0.31f); // #2e2e4e
            sr.sortingOrder = 0;
            m_connectorLines[c] = go;
            go.SetActive(false);
        }

        // Stack top outline rings
        m_stackTopRings = new GameObject[bal.NumContainerStacks];
        for (int s = 0; s < bal.NumContainerStacks; s++)
        {
            var go = new GameObject("StackRing_" + s);
            go.transform.SetParent(transform);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = m_rectRingSprite;
            sr.color = new Color(1f, 1f, 1f, 0.22f);
            sr.sortingOrder = 3;
            float ringSize = bal.ContainerSize + 0.15f;
            go.transform.localScale = new Vector3(ringSize, ringSize, 1f);
            m_stackTopRings[s] = go;
            go.SetActive(false);
        }

        // Tap labels removed — they overlap with the powerup tray
        m_tapLabels = new TextMeshPro[0];
    }

    void createOverlay()
    {
        var overlayGo = new GameObject("OverlayBg");
        overlayGo.transform.SetParent(transform);
        overlayGo.transform.localScale = new Vector3(30f, 30f, 1f);
        overlayGo.transform.localPosition = Vector3.zero;
        var sr = overlayGo.AddComponent<SpriteRenderer>();
        sr.sprite = m_squareSprite;
        sr.color = new Color(0, 0, 0, 0.75f);
        sr.sortingOrder = 10;
        m_overlayBgObject = overlayGo;
        m_overlayBgObject.SetActive(false);

        m_overlayText = createTextObject("OverlayText", "",
            8f, Color.white, 11, transform);
        m_overlayText.transform.localPosition = Vector3.zero;
        m_overlayText.gameObject.SetActive(false);
    }

    // --- Helpers ---

    Vector3 getTrackPosition(float progress, Balance bal)
    {
        float trackHeight = bal.TrackTop - bal.TrackBottom;
        float r = trackHeight / 2f;
        float cy = (bal.TrackTop + bal.TrackBottom) / 2f;
        float straightLen = (bal.TrackRight - bal.TrackLeft) - 2f * r;
        float curveLen = Mathf.PI * r;
        float dist = progress * bal.TrackPerimeter;
        float inset = 0.4f; // offset toward track center

        // Segment 0: Top straight (right-to-left)
        if (dist <= straightLen)
        {
            float t = dist / straightLen;
            return new Vector3(
                Mathf.Lerp(bal.TrackRight - r, bal.TrackLeft + r, t),
                bal.TrackTop - inset, 0);
        }
        dist -= straightLen;

        // Segment 1: Left semicircle (top-to-bottom, clockwise)
        if (dist <= curveLen)
        {
            float t = dist / curveLen;
            float angle = Mathf.PI / 2f + t * Mathf.PI;
            float cx = bal.TrackLeft + r;
            float ri = r - inset;
            return new Vector3(
                cx + ri * Mathf.Cos(angle),
                cy + ri * Mathf.Sin(angle), 0);
        }
        dist -= curveLen;

        // Segment 2: Bottom straight (left-to-right)
        if (dist <= straightLen)
        {
            float t = dist / straightLen;
            return new Vector3(
                Mathf.Lerp(bal.TrackLeft + r, bal.TrackRight - r, t),
                bal.TrackBottom + inset, 0);
        }
        dist -= straightLen;

        // Segment 3: Right semicircle (bottom-to-top, clockwise)
        float t4 = Mathf.Clamp01(dist / curveLen);
        float angle4 = -Mathf.PI / 2f + t4 * Mathf.PI;
        float cx4 = bal.TrackRight - r;
        float ri4 = r - inset;
        return new Vector3(
            cx4 + ri4 * Mathf.Cos(angle4),
            cy + ri4 * Mathf.Sin(angle4), 0);
    }

    Sprite createSquareSprite()
    {
        var tex = new Texture2D(4, 4);
        var pixels = new Color[16];
        for (int i = 0; i < 16; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
    }

    Sprite createRoundedRectRingSprite()
    {
        int w = 104, h = 64;
        float rx = 16f; // corner radius in pixels
        float strokeW = 3f;
        var tex = new Texture2D(w, h);
        tex.filterMode = FilterMode.Bilinear;

        for (int py = 0; py < h; py++)
        {
            for (int px = 0; px < w; px++)
            {
                // Signed distance to rounded rectangle border
                float x = px + 0.5f;
                float y = py + 0.5f;
                float hw = w / 2f, hh = h / 2f;
                float dx = Mathf.Abs(x - hw) - (hw - rx);
                float dy = Mathf.Abs(y - hh) - (hh - rx);
                float outside;
                if (dx > 0 && dy > 0)
                    outside = Mathf.Sqrt(dx * dx + dy * dy) - rx;
                else
                    outside = Mathf.Max(dx, dy) - rx; // inside flat edges
                // Map: negative = inside, positive = outside. Border at 0.
                float dist = Mathf.Abs(outside) - strokeW * 0.5f;
                float alpha = Mathf.Clamp01(1f - dist);
                tex.SetPixel(px, py, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), w);
    }

    Sprite createRingSprite()
    {
        int size = 64;
        var tex = new Texture2D(size, size);
        tex.filterMode = FilterMode.Bilinear;
        float center = size / 2f;
        float outerR = center - 1f;
        float innerR = outerR - 3f;
        float outerRSq = outerR * outerR;
        float innerRSq = innerR * innerR;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center + 0.5f;
                float dy = y - center + 0.5f;
                float distSq = dx * dx + dy * dy;
                bool inRing = distSq <= outerRSq && distSq >= innerRSq;
                tex.SetPixel(x, y, inRing ? Color.white : Color.clear);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    TextMeshPro createTextObject(string name, string text, float fontSize,
        Color color, int sortingOrder, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.sortingOrder = sortingOrder;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.rectTransform.sizeDelta = new Vector2(5f, 2f);
        return tmp;
    }
}
