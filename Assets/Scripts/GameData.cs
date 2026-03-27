public enum GAME_STATE
{
    PLAYING,
    WON,
    LOST
}

public enum MENU_STATE
{
    MAIN_MENU,
    LEVEL_SELECT,
    IN_GAME,
    SHOP,
    SETTINGS
}

public class GameData
{
    // Dots
    public int[] DotColumnColor;
    public int[] DotColumnCount;
    public int[] DotColor; // per-dot color [NumDotColumns * DotsPerColumn]

    // Track containers (parallel arrays, indexed [0..MaxContainersTotal-1])
    public int[] TrackContainerColor;
    public int[] TrackContainerCount;
    public float[] TrackContainerProgress;
    public float[] TrackContainerPrevProgress;
    public bool[] TrackContainerActive;
    public bool[] TrackContainerCollecting;
    public float[] TrackContainerCollectTimer;
    public int[] TrackContainerCollectColumn;
    public bool[] TrackContainerBlocked;
    public int[] TrackContainerSourceStack; // which stack this container came from
    public int[] TrackContainerOriginalCount; // count when first placed on track (for recycling)
    public int OnTrackCount;
    public int TrackCapacity;
    public int BonusTrackSlots; // temporary extra slots from Track Expand powerup

    // Container stacks (flat: stack s, position p -> index s * ContainersPerStack + p)
    // p=0 is bottom of stack, p=StackSize[s]-1 is top (pushed first)
    public int[] StackContainerColor;
    public int[] StackContainerCount;
    public int[] StackSize;

    // Input
    public int InputTapStackIndex;
    public bool InputRestart;

    // State
    public GAME_STATE GameState;
    public float GameTime;
    public float WinTimer;
    public float LoseTimer;
    public int CurrentLevel;
    public int ContinuesUsedThisLevel;
    public MENU_STATE MenuState;
}
