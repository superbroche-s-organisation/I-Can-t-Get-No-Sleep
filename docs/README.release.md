# I Can't Get No Sleep (ICGNS)

## Description

Keep playing after 2 AM. At 6 AM, the next day begins and the game saves automatically. Stay where you are, including in the Mines, Skull Cavern and Volcano Dungeon. Includes progressive fatigue, configurable consumable recovery, a HUD gauge, a countdown and an optional red clock warning. Version 2.1 also fixes multiplayer dawn synchronization.

By default, items in the shipping bin are sold when you sleep or pass out from exhaustion. If you stay awake until 6AM, they remain in the bin for a later night, including after saving and reloading. Enable the optional dawn-shipping setting to sell them at 6AM with the normal sales screen and fades, then resume where you were.

## Download and installation

1. Install SMAPI.
2. Download `ICGNS-2.1.0.zip` from the [GitHub release](https://github.com/superbroche-s-organisation/I-Can-t-Get-No-Sleep/releases/tag/v2.1.0) or the mod's Nexus Mods Files tab when available.
3. Extract the **ICGNS** folder into your Stardew Valley **Mods** folder.
4. Launch the game through SMAPI.

The installed folder should contain `Mods/ICGNS/manifest.json` and `Mods/ICGNS/ICGNS.dll`. No configuration is required.

For an update, close the game and replace the previous installation with the new ICGNS folder, keeping your existing `config.json` to retain preferences. If you used a private test build, remove its old mod folder before installing ICGNS so both builds cannot run together. Items retained by the test build are imported automatically when you load your save.

## Configuration

If **Generic Mod Config Menu** is installed, open its mod options and select **I Can't Get No Sleep**. Select **Save** after changing these options:

| Option | Default | Effect |
| --- | --- | --- |
| Enable mod | On | The first option. Uncheck to restore normal 2AM pass-out, clock warnings and shipping. An ongoing day/save transition finishes first. |
| Enable sunrise | On | Brightens outdoor lighting from 4AM to 6AM. Uncheck when another mod handles dawn. |
| Sell shipping bin at 6AM | Off | Sells even when staying awake, using the normal fade, sales summary and save, then fades back to your position. Empty bins use the normal save screen. |
| Enable progressive fatigue | On | Applies fatigue after all-nighters. Turn off to remove penalties and pause progress. |
| Consumables reduce fatigue | On | Allows food and drinks to remove fatigue, independently of energy efficiency loss. |
| Minutes removed per energy point | 10 | Game minutes of fatigue removed per point of the item's full energy value. Adjustable from 0–60. Zero gives no relief. |
| Enable food energy efficiency loss | On | Reduces food energy gains with consecutive all-nighters. Uncheck for full gains without clearing the night count. |
| Efficiency lost per sleepless night | 10% | Percentage points lost per completed all-nighter, adjustable from 0–100. Zero keeps full efficiency. |
| Minimum consumable energy efficiency | 25% | Lowest energy recovery percentage, adjustable from 1–100%. Positive-energy items always restore at least one point. |
| Show fatigue bar | On | Shows a purple fatigue gauge beside health/energy from level 1. Hiding it does not remove fatigue penalties. Personal display setting. |
| Show time until next fatigue level | On | Displays the remaining game time when hovering over the gauge. Personal display setting. |
| Show red clock warning | Off | Colors the time red from the selected hour until the next day, without shaking or fatigue bubbles. Personal display setting. |
| Red warning starts at | 04:00 | Choose from 06:00 to the following 05:50, in ten-minute steps. Requires the red warning option. |

Changes apply without restarting. In multiplayer, the host controls the mod switch, dawn shipping, fatigue and all consumable settings. Each player chooses their sunrise, gauge, countdown and clock warning settings. Farmhand gameplay preferences apply in their own saves.

To let **Dynamic Dawn/Dusk**, **Golden Hours**, or another lighting mod handle sunrise, uncheck the option. Without GMCM, launch the game once with ICGNS and close it. In `Mods/ICGNS/config.json`, set:

```json
{
  "EnableMod": true,
  "EnableSunrise": true,
  "SellAt6AM": false,
  "EnableFatigue": true,
  "EnableConsumableFatigueRecovery": true,
  "FatigueRecoveryMinutesPerEnergy": 10,
  "EnableConsumableEnergyPenalty": true,
  "ConsumableEnergyLossPerNight": 10,
  "MinimumConsumableEnergyPercent": 25,
  "ShowFatigueBar": true,
  "ShowFatigueCountdown": true,
  "EnableClockWarning": false,
  "ClockWarningTime": 2800
}
```

The JSON shows the defaults. Restart after editing it manually. Set `EnableSunrise` to `false` to leave lighting to another mod. This keeps the 6AM day change and shipping behavior active. Disabling `EnableMod` restores normal gameplay; retained shipping items are still recovered safely.

Enable `EnableClockWarning` to turn the time red from `ClockWarningTime`. Use extended HHmm values: `2400` means midnight, `2800` means 04:00 and `2950` means 05:50. Ordinary after-midnight values such as `400` also work. Times use ten-minute steps; invalid values fall back to 04:00.

## Main features

- Removes the automatic 2AM pass-out; exhaustion and combat still work normally.
- Starts and saves a new day at 6AM while keeping native daily farm updates.
- By default, retains unsold shipping-bin items until you sleep or pass out from exhaustion.
- Optionally sells the shipping bin at 6AM with native fades and a sales screen, then returns to your preserved position.
- Adds gradual outdoor sunrise between 4AM and 6AM, respecting time speed and pauses.
- Preserves your exact position and the occupied floor's contents in the Mines, Skull Cavern and Volcano Dungeon when 6AM arrives.
- Keeps ordinary 6AM transitions visible with the game's localized saving text in the bottom-left; the scene briefly freezes during saving. Special overnight events and required level-up menus retain their native screens.
- Adds optional Generic Mod Config Menu checkboxes for the mod, sunrise, dawn shipping and fatigue, with English and French labels.
- Reduces fatigue when you consume energy-restoring food or drinks such as coffee.
- Limits repeated failed standard NPC and animal path searches during extended nights. Captures the scene on the GPU for the quiet save at 6AM.
- Keeps the clock's normal color by default, with an optional red warning at a customizable time. Clock shaking and hourly fatigue bubbles stay disabled.
- Shows a short morning message: "6AM, a new day begins!"
- Includes English and French messages.

## Progressive fatigue

After your first all-nighter ends at 6AM, you have twelve game hours before fatigue starts at 6PM. Every twelve additional hours adds another level:

- Levels 1 and 2: maximum energy is reduced by 10% and 20%, with normal movement speed.
- Level 3: 30% less maximum energy and only 0.25 less speed.
- Level 4: 40% less maximum energy and 0.50 less speed.
- Level 5 onward: maximum energy reduction is capped at 50%; speed continues to decrease gently by 0.25 per level, up to a maximum reduction of 2.

The Fatigue effect displays your current level. Sleeping in a bed or passing out from genuine overnight exhaustion resets it. Dawn shipping and awake saves preserve the counter. Each player's progress is saved separately and pauses while disconnected. Disabling fatigue removes its effects and pauses the counter. Completing a night with fatigue disabled clears it.

By default, energy-restoring food and drinks remove **ten game minutes of fatigue per point of the item's energy value**, including quality bonuses. Coffee removes **30 minutes**; Triple Shot Espresso removes **1 hour 20 minutes**. This works even at full energy. The gauge, countdown and penalties update immediately, and the gauge disappears below level 1. Recovery stops at zero, cannot be banked and affects only the consuming player. Health-only or negative-energy items give no fatigue relief. Disabling fatigue or the mod disables this recovery too.

With default settings, food and drink **energy gains** become weaker as all-nighters accumulate: **90% after one night, 80% after two**, then ten percentage points less per night, down to **25% from night eight**. Positive gains round to the nearest point and never fall below one. This includes Energy Tonic. Health recovery and the fatigue relief described above keep their full values. The saved night count belongs to each player and is reset by real sleep or genuine overnight exhaustion; eating cannot reset it. Disabling fatigue or the mod restores normal energy gains. The fatigue effect and gauge tooltip show the current percentage and relief rate when visible. Old fatigue saves estimate the starting count from their saved debt.

The five consumable settings let you toggle each effect independently and set its strength. They require progressive fatigue. Adjustments retain fatigue and the night count, so re-enabling energy loss applies the current settings to existing nights. Invalid manual numeric values are clamped to the menu's limits.

A purple **F** gauge appears next to the health and energy bars only after reaching fatigue level 1. It gradually fills up to level 10, when both penalties reach their caps. Hover over it to see the actual level, penalties and optional countdown, including levels above 10. Real sleep or disabling fatigue hides the gauge again.

## Requirements

- Stardew Valley **1.6.15, build 24356**.
- SMAPI **4.5.2 or later**.
- Windows 64-bit; compiled and checked against the Windows game installation.

No additional mod is required. Harmony is provided by SMAPI. **Generic Mod Config Menu** is optional and enables the in-game settings.

## Multiplayer

Install the same ICGNS version on the host and every player's computer, including split-screen players. The host controls the master switch, dawn shipping and fatigue. With default settings, shared shipping requires everyone online to sleep or pass out; separate wallets follow each player's sleep status. Optional dawn shipping sells online players' bins at 6AM regardless of sleep. Disconnected players' personal bins remain retained.

Multiplayer support is implemented, but a complete live multiplayer session has not yet been verified.

## Compatibility and removal

ICGNS patches the installed game's clock and day transition. If the expected code has changed, it disables its patches and reports the problem in the SMAPI log. Avoid combining it with mods that replace the same timed pass-out or shipping settlement behavior. The late clock display from ItsStardewTime is supported when installed.

The 6AM transition does not recover health or energy or charge rescue fees. Shops keep their usual opening hours. Occupied dungeon floors are retained during the session; after quitting and reloading, the game regenerates the same floor and you resume at its entrance. Temporary event maps keep the game's normal home fallback.

The reported location-dependent stutter after 2AM still needs confirmation in the affected player's setup.

Before uninstalling, sleep once and let shipping and saving finish. If you removed ICGNS while it was holding unsold items, reinstall it and load your save to recover them.
