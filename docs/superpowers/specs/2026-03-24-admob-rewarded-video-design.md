# AdMob Rewarded Video — Design Spec

## Overview

Integrate Google AdMob rewarded video ads into the level complete screen. When the player watches an ad, they receive bonus gold (doubling their level reward). A popup confirms the reward using the existing PurchaseSuccessPopup.

## Components

### AdManager.cs (new file)

Static class following DOD conventions — no MonoBehaviour, no instance state beyond the loaded ad reference.

```
public static class AdManager
    static void Init()                    — called once in Game.Awake()
    static void LoadRewardedAd()          — pre-loads next ad
    static void ShowRewardedAd(
        Action onSuccess,
        Action onFailure)                 — shows ad, fires callback
    static bool IsAdLoaded                — true if an ad is ready
```

- Uses Google Mobile Ads SDK (`GoogleMobileAds.Api`)
- Test ad unit IDs:
  - iOS: `ca-app-pub-3940256099942544/1712485313`
  - Android: `ca-app-pub-3940256099942544/5224354917`
- Loads a new ad after each show (success or failure)
- All callbacks marshal to main thread (Google SDK handles this)

### Game.cs changes

**In Awake():**
```csharp
AdManager.Init();
```

**handleAdWatched() — replace placeholder:**
```csharp
void handleAdWatched()
{
    AdManager.ShowRewardedAd(
        onSuccess: () => {
            int bonusGold = m_baseGoldEarned;  // same as base = doubles total
            m_metaData.TotalGold += bonusGold;
            saveMetaData();

            // Show reward popup
            m_purchaseSuccessPopup.ShowGoldPurchase(bonusGold, m_metaData.TotalGold);

            // Update level complete screen — hide ad button, show claimed
            m_levelCompleteScreen.MarkAdWatched(m_metaData.TotalGold);
        },
        onFailure: () => {
            // Ad failed or was dismissed — do nothing, button stays
        }
    );
}
```

**New field:** `int m_baseGoldEarned` — stored when level completes, before any doubling.

### LevelCompleteScreen.cs changes

Add `MarkAdWatched(int newGoldTotal)` method:
- Hides ad button
- Shows "Reward claimed!" label (already exists: `m_adClaimedLabel`)
- Updates gold total text

### Packages/manifest.json

Add Google Mobile Ads Unity plugin:
```json
"com.google.ads.mobile": "https://github.com/googleads/googleads-mobile-unity.git#v9.4.0"
```

Note: May need to use the `.unitypackage` from Google's releases if the git URL doesn't resolve. The user may need to manually import via Unity Package Manager.

## Flow

1. Game starts → `AdManager.Init()` → SDK initializes → `LoadRewardedAd()`
2. Player completes level → level complete screen shows with "Watch a short ad" button
3. Player taps ad button → `Game.handleAdWatched()` → `AdManager.ShowRewardedAd()`
4. Ad plays full screen (Google SDK handles presentation)
5. Player finishes ad → `onSuccess` callback fires:
   - Gold doubled and saved
   - PurchaseSuccessPopup shows bonus gold + new balance
   - Level complete screen: ad button hidden, "Reward claimed!" shown
6. Player dismisses popup → OnDismiss fires → back to level complete screen
7. If ad fails to load or user dismisses early → `onFailure` → nothing changes

## Files Changed

| File | Change |
|------|--------|
| `Assets/Scripts/AdManager.cs` | New — static ad manager |
| `Assets/Scripts/Game.cs` | Init AdManager, wire handleAdWatched with real ad flow |
| `Assets/Scripts/LevelCompleteScreen.cs` | Add MarkAdWatched() method |
| `Packages/manifest.json` | Add Google Mobile Ads dependency |

## Test Plan

- [ ] AdManager.Init() runs without errors in Editor
- [ ] Test ad loads (check `IsAdLoaded` after a few seconds)
- [ ] Tapping "Watch a short ad" shows a test ad
- [ ] Completing the test ad triggers onSuccess — gold doubles, popup shows
- [ ] Dismissing ad early triggers onFailure — no gold change
- [ ] Ad button hidden and "Reward claimed!" shown after success
- [ ] New ad pre-loads after showing
- [ ] Works on both iOS and Android with test IDs
