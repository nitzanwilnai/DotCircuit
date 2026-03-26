# Difficulty Curve for Levels 19-30

## Overview

Add an engagement-optimized difficulty curve for levels 19-30 using **number of dot columns** (3, 4, or 5) as the primary lever, while keeping container stacks fixed at 3. Dot size auto-scales when columns exceed 3 to prevent visual overlap.

## Difficulty Curve

| Level | Columns | Role | Pattern Position |
|-------|---------|------|-----------------|
| 19 | 3 | Comfort | Intro to 6 colors |
| 20 | 3 | Comfort | Settle in |
| 21 | 4 | Challenge | First taste of 4 cols |
| 22 | 3 | Breather | Relief |
| 23 | 4 | Ramp | 4 cols again |
| 24 | 5 | Spike | First 5-col level |
| 25 | 3 | Breather | Recovery |
| 26 | 4 | Ramp | Building back up |
| 27 | 4 | Challenge | Sustained pressure |
| 28 | 5 | Bigger Spike | Hardest level |
| 29 | 3 | Breather | Victory lap |
| 30 | 4 | Final | Satisfying finish |

## Key Design Decisions

**Dot columns vs container stacks are now decoupled.** `NumDotColumns` varies 3-5 per level. `NumContainerStacks` stays at 3. More columns means containers have more collection points to visit (more laps around the track).

**Total dots stay roughly constant (~180) regardless of column count.** This keeps game length consistent. `DotsPerColumn` scales inversely: 60/45/36 for 3/4/5 columns. The difficulty increase comes from spatial complexity, not length.

**Total containers stay at `numStacks * numColors` (18 for 6 colors).** Container count is tied to stacks (3), not dot columns. Each container's dots are distributed across all columns.

**Dot size auto-scales for 4+ columns:**
- 3 columns: DotSize = 0.85 (current)
- 4 columns: DotSize = 0.65 (fits with ~0.15 gap)
- 5 columns: DotSize = 0.50 (fits with ~0.17 gap)

**Arrays pre-allocated for max 5 columns.**

## Generation Changes

In `generateLevel`, the round/layer structure changes:
- `totalContainers = numStacks * numColors` (was `numCols * numColors`)
- Round loop: `numStacks` rounds (was `numCols`)
- Stack assignment: `layer % numStacks` (was `layer % numCols`)
- Dot distribution still uses `numCols` for spreading dots across columns
