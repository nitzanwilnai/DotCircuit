/// <summary>
/// DOD pattern: data that persists across play sessions.
/// Saved/loaded via MetaDataIO. Never part of a game session.
/// </summary>
public class MetaData
{
    public int   TotalGold;
    public int   CurrentLevel;
    public int   HighestUnlockedLevel;

    // Per-level star ratings — index = level number (1-based, index 0 unused)
    public int[] LevelStars;

    // Powerup inventory
    public int   BumperCount;
    public int   WildcardCount;
    public int   BombCount;

    // Settings
    public bool  SoundEnabled;
    public bool  MusicEnabled;
    public bool  HapticsEnabled;
    public bool  NotifEnabled;

    // Current level progress (percentage of dots collected, 0-100)
    public int   LevelProgressPercent;

    public MetaData()
    {
        SoundEnabled         = true;
        MusicEnabled         = true;
        HapticsEnabled       = false;
        NotifEnabled         = true;
        CurrentLevel         = 1;
        HighestUnlockedLevel = 1;
        TotalGold            = 0;
        LevelStars           = new int[1001]; // supports up to 1000 levels (1-indexed)
    }
}
