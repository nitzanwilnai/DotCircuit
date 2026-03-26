using UnityEngine;

[System.Serializable]
public class Balance
{
    // Dots
    public const int MaxDotColumns = 5;
    public int NumDotColumns = 3;
    public int MaxDotsPerColumn = 60;
    public float DotStartY = 3.5f;
    public float DotSpacingY = 1.1f;
    public float DotSize = 0.85f;
    public float DotSlideSpeed = 15f;
    public float DotFlyDuration = 0.15f;

    // Track
    public float TrackLeft = -4f;
    public float TrackRight = 4f;
    public float TrackTop = 2.5f;
    public float TrackBottom = -1.5f;
    public float TrackLineWidth = 0.1f;

    // Containers
    public int NumContainerStacks = 3;
    public int MaxContainersPerStack = 24;
    public float ContainerSize = 2.0f;
    public float ContainerSpeed = 0.35f;
    public int TrackStartCapacity = 3;
    public float CollectInterval = 0.06f;
    public float ContainerPadding = 0.3f;
    public float WinDelay = 1f;
    public int ContainerCountMin = 8;
    public int ContainerCountMax = 20;
    public float ContainerSplitChance = 0f; // 0.0-1.0, chance a container splits into 2
    public int ContinueGoldCost = 50;
    public int MaxContinuesPerLevel = 3;

    // Stacks
    public float StackTopY = -3.0f;
    public float StackSpacingY = 1.3f;
    public float StackTapRadius = 1.3f;

    // Level config
    public int NumLevels = 1000;

    // Derived (one-time, for allocation)
    public int MaxContainersTotal;
    public float TrackPerimeter;
    public float[] DotColumnX;
    public float[] StackX;
    public float[] ColumnTrackProgress;
    public float ContainerEntryProgress;

    // Per-level (set in InitLevel)
    public int DotsPerColumn;
    public int ContainersPerStack;
    public int NumActiveColors;
    public int[] ActiveColorMap; // maps local color index (0..NumActiveColors-1) to global color (0..5)

    // One-time init for layout and allocation sizes
    public static void Init(Balance bal)
    {
        float trackWidth = bal.TrackRight - bal.TrackLeft;
        float trackHeight = bal.TrackTop - bal.TrackBottom;
        float r = trackHeight / 2f;
        float straightLen = trackWidth - 2f * r;
        float curveLen = Mathf.PI * r;
        bal.TrackPerimeter = 2f * straightLen + 2f * curveLen;
        bal.MaxContainersTotal = bal.NumContainerStacks * bal.MaxContainersPerStack;

        // Dot columns — allocate for max, calculate for default 3
        bal.DotColumnX = new float[MaxDotColumns];
        float straightLeft = bal.TrackLeft + r;
        float straightRight = bal.TrackRight - r;
        float colSpacing = (straightRight - straightLeft) / (bal.NumDotColumns + 1);
        for (int i = 0; i < bal.NumDotColumns; i++)
            bal.DotColumnX[i] = straightLeft + colSpacing * (i + 1);

        // Stack X — wider spacing than dot columns to avoid container overlap
        bal.StackX = new float[bal.NumContainerStacks];
        float stackTotalWidth = bal.NumContainerStacks * bal.ContainerSize
                                + (bal.NumContainerStacks - 1) * 0.5f;
        float stackStartX = -stackTotalWidth / 2f + bal.ContainerSize / 2f;
        for (int i = 0; i < bal.NumContainerStacks; i++)
            bal.StackX[i] = stackStartX + i * (bal.ContainerSize + 0.5f);

        // Column progress thresholds on top straight (right-to-left)
        bal.ColumnTrackProgress = new float[MaxDotColumns];
        for (int i = 0; i < bal.NumDotColumns; i++)
        {
            float distFromStart = (bal.TrackRight - r) - bal.DotColumnX[i];
            bal.ColumnTrackProgress[i] = distFromStart / bal.TrackPerimeter;
        }

        // Container entry at mid-bottom straight
        float bottomStart = (straightLen + curveLen) / bal.TrackPerimeter;
        float bottomEnd = (2f * straightLen + curveLen) / bal.TrackPerimeter;
        bal.ContainerEntryProgress = (bottomStart + bottomEnd) / 2f;
    }

    // Recalculate column X positions and track progress for current NumDotColumns
    public static void RecalcColumns(Balance bal)
    {
        float trackHeight = bal.TrackTop - bal.TrackBottom;
        float r = trackHeight / 2f;
        float straightLeft = bal.TrackLeft + r;
        float straightRight = bal.TrackRight - r;
        float colSpacing = (straightRight - straightLeft) / (bal.NumDotColumns + 1);
        for (int i = 0; i < bal.NumDotColumns; i++)
            bal.DotColumnX[i] = straightLeft + colSpacing * (i + 1);
        for (int i = 0; i < bal.NumDotColumns; i++)
        {
            float distFromStart = (bal.TrackRight - r) - bal.DotColumnX[i];
            bal.ColumnTrackProgress[i] = distFromStart / bal.TrackPerimeter;
        }
    }

    // Per-level init
    public static void InitLevel(Balance bal, int level)
    {
        // Deterministic seed so the same level always generates the same layout
        // Placed here (before color shuffle) so InitLevel + StartGame are both deterministic
        UnityEngine.Random.InitState((int)((uint)level * 2654435761u));

        bal.NumActiveColors = GetNumActiveColors(level);
        bal.NumDotColumns = GetNumDotColumns(level);
        bal.DotsPerColumn = bal.NumActiveColors * 10 * 3 / bal.NumDotColumns;
        bal.ContainersPerStack = bal.NumActiveColors;
        bal.DotSize = bal.NumDotColumns <= 3 ? 0.85f : bal.NumDotColumns == 4 ? 0.65f : 0.50f;
        GetContainerRange(level, out bal.ContainerCountMin, out bal.ContainerCountMax, out bal.ContainerSplitChance);
        RecalcColumns(bal);

        // Pick a random subset of colors from all 6, shuffled
        int[] allColors = { 0, 1, 2, 3, 4, 5 };
        // Fisher-Yates shuffle the full set
        for (int i = 5; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            int tmp = allColors[i];
            allColors[i] = allColors[j];
            allColors[j] = tmp;
        }
        // Take the first NumActiveColors
        bal.ActiveColorMap = new int[bal.NumActiveColors];
        for (int i = 0; i < bal.NumActiveColors; i++)
            bal.ActiveColorMap[i] = allColors[i];
    }

    // ── Difficulty curve ─────────────────────────────────────────────────────
    //
    // Levels 1-30: hand-tuned (original design).
    // Levels 31-1000: formula-based, repeating a 10-level engagement block:
    //   pos 0,1 = comfort  |  2,3 = challenge  |  4 = breather
    //   5,6 = ramp         |  7 = spike         |  8 = breather  |  9 = challenge
    //
    // "Progression" (0.0-1.0) rises with level and controls baseline difficulty.
    // Higher progression = smaller containers, more splits, more columns.

    static float GetProgression(int level)
    {
        // 0.0 at level 31, approaches 1.0 around level 500, flat after
        if (level <= 30) return 0f;
        return Mathf.Clamp01((level - 30f) / 470f);
    }

    // Role within a 10-level block: 0=comfort 1=challenge 2=spike
    static int GetBlockRole(int level)
    {
        if (level <= 30) return -1; // hand-tuned
        int pos = (level - 1) % 10;
        switch (pos)
        {
            case 0: case 1:             return 0; // comfort
            case 4: case 8:             return 0; // breather (same as comfort)
            case 2: case 3: case 9:     return 1; // challenge
            case 5: case 6:             return 1; // ramp (same as challenge)
            case 7:                     return 2; // spike
            default:                    return 1;
        }
    }

    public static int GetNumDotColumns(int level)
    {
        // Levels 1-30: original hand-tuned values
        if (level <= 20) return 3;
        if (level <= 30)
        {
            switch (level)
            {
                case 21: case 23: case 26: case 27: case 30: return 4;
                case 24: case 28: return 5;
                default: return 3;
            }
        }

        // Levels 31+: based on role and progression
        int role = GetBlockRole(level);
        float p = GetProgression(level);

        if (role == 0) // comfort/breather
            return p < 0.5f ? 3 : 4;
        if (role == 2) // spike
            return p < 0.3f ? 4 : 5;
        // challenge/ramp
        return p < 0.4f ? 3 : 4;
    }

    public static void GetContainerRange(int level, out int min, out int max, out float splitChance)
    {
        // Levels 1-30: original hand-tuned values
        if (level <= 5)       { min = 15; max = 30; splitChance = 0.0f; return; }
        if (level <= 10)      { min = 12; max = 25; splitChance = 0.1f; return; }
        if (level <= 18)      { min = 10; max = 22; splitChance = 0.2f; return; }
        if (level <= 30)
        {
            switch (level)
            {
                case 19: case 20:           min = 15; max = 30; splitChance = 0.1f; return;
                case 22: case 25: case 29:  min = 12; max = 25; splitChance = 0.1f; return;
                case 21: case 23: case 26:
                case 27: case 30:           min = 8;  max = 20; splitChance = 0.3f; return;
                case 24: case 28:           min = 4;  max = 12; splitChance = 0.5f; return;
                default:                    min = 10; max = 22; splitChance = 0.2f; return;
            }
        }

        // Levels 31+: formula-based
        float p = GetProgression(level);
        int role = GetBlockRole(level);

        // Baseline shrinks with progression: min goes 12→4, max goes 28→14
        int baseMin = (int)Mathf.Lerp(12f, 4f, p);
        int baseMax = (int)Mathf.Lerp(28f, 14f, p);
        float baseSplit = Mathf.Lerp(0.1f, 0.4f, p);

        if (role == 0) // comfort/breather: wider range, less splitting
        {
            min = baseMin + 3;
            max = baseMax + 4;
            splitChance = Mathf.Max(0f, baseSplit - 0.1f);
        }
        else if (role == 2) // spike: tightest range, most splitting
        {
            min = Mathf.Max(4, baseMin - 2);
            max = Mathf.Max(8, baseMax - 6);
            splitChance = Mathf.Min(0.6f, baseSplit + 0.2f);
        }
        else // challenge/ramp
        {
            min = baseMin;
            max = baseMax;
            splitChance = baseSplit;
        }

        // Clamp to valid range
        min = Mathf.Clamp(min, 4, 30);
        max = Mathf.Clamp(max, min + 4, 30);
    }

    public static int GetNumActiveColors(int level)
    {
        if (level <= 1) return 2;
        if (level <= 5) return 3;
        if (level <= 10) return 4;
        if (level <= 18) return 5;
        return 6;
    }
}
 
