using UnityEngine;

[System.Serializable]
public class Balance
{
    // Dots
    public int NumDotColumns = 3;
    public int MaxDotsPerColumn = 60;
    public float DotStartY = 3.5f;
    public float DotSpacingY = 0.40f;
    public float DotSize = 0.48f;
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
    public int MaxContainersPerStack = 6;
    public float ContainerSize = 0.9f;
    public float ContainerSpeed = 0.35f;
    public int TrackStartCapacity = 3;
    public float CollectInterval = 0.06f;
    public float ContainerPadding = 0.3f;
    public float WinDelay = 1f;
    public int ContainerCount = 10;
    public int ContinueGoldCost = 50;
    public int MaxContinuesPerLevel = 3;

    // Stacks
    public float StackTopY = -3.5f;
    public float StackSpacingY = 0.95f;
    public float StackTapRadius = 1.3f;

    // Level config
    public int NumLevels = 30;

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

    // One-time init for layout and allocation sizes
    public static void Init(Balance bal)
    {
        float trackWidth = bal.TrackRight - bal.TrackLeft;
        float trackHeight = bal.TrackTop - bal.TrackBottom;
        bal.TrackPerimeter = 2f * (trackWidth + trackHeight);
        bal.MaxContainersTotal = bal.NumContainerStacks * bal.MaxContainersPerStack;

        bal.DotColumnX = new float[bal.NumDotColumns];
        float spacing = trackWidth / (bal.NumDotColumns + 1);
        for (int i = 0; i < bal.NumDotColumns; i++)
            bal.DotColumnX[i] = bal.TrackLeft + spacing * (i + 1);

        bal.StackX = new float[bal.NumContainerStacks];
        for (int i = 0; i < bal.NumContainerStacks; i++)
            bal.StackX[i] = bal.DotColumnX[i];

        bal.ColumnTrackProgress = new float[bal.NumDotColumns];
        for (int i = 0; i < bal.NumDotColumns; i++)
        {
            float distFromTR = bal.TrackRight - bal.DotColumnX[i];
            bal.ColumnTrackProgress[i] = distFromTR / bal.TrackPerimeter;
        }

        float bottomStartProgress = (trackWidth + trackHeight) / bal.TrackPerimeter;
        float bottomEndProgress = (trackWidth + trackHeight + trackWidth) / bal.TrackPerimeter;
        bal.ContainerEntryProgress = (bottomStartProgress + bottomEndProgress) / 2f;
    }

    // Per-level init
    public static void InitLevel(Balance bal, int level)
    {
        bal.NumActiveColors = GetNumActiveColors(level);
        bal.DotsPerColumn = bal.NumActiveColors * 10;
        bal.ContainersPerStack = bal.NumActiveColors;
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
