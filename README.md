# I Can't Get No Sleep (ICGNS)

![I Can't Get No Sleep](marketing/nexus/i-cant-get-no-sleep-header-sv-v2-1300x372.png)

A Stardew Valley mod that lets you keep playing after 2 AM. At 6 AM, a new day begins and the game saves automatically. Progressive fatigue gradually reduces maximum energy and movement speed after all-nighters. The fatigue system, HUD gauge and countdown each have their own setting.

By default, shipping-bin items are sold when you sleep or pass out from exhaustion. If you stay awake until 6AM, they remain in the bin, including after saving and reloading. An optional setting enables normal shipping and the sales screen at 6AM instead.

## Download and install

Download **[ICGNS-2.1.0.zip](https://github.com/superbroche-s-organisation/I-Can-t-Get-No-Sleep/releases/download/v2.1.0/ICGNS-2.1.0.zip)** from the [v2.1.0 release](https://github.com/superbroche-s-organisation/I-Can-t-Get-No-Sleep/releases/tag/v2.1.0), or use the [ZIP included in this repository](releases/ICGNS-2.1.0.zip?raw=true). This is the compiled mod for installation and Nexus Mods uploads.

GitHub also provides automatic **Source code (zip)** and **Source code (tar.gz)** downloads for development.

1. Install SMAPI.
2. Extract the **ICGNS** folder from the ZIP into your game's **Mods** folder.
3. Launch Stardew Valley through SMAPI.

Requires Stardew Valley **1.6.15 (build 24356)**, SMAPI **4.5.2 or later**, and Windows 64-bit. No configuration or additional mod is required.

For an update from a private test build, close the game and remove its old mod folder before installing ICGNS. Retained shipping items and wake-up markers are imported automatically when loading a save.

## Configuration

With **Generic Mod Config Menu** installed, open its mod options and select **I Can't Get No Sleep**. The options appear in this order:

| Option | Default | Behavior |
| --- | --- | --- |
| Enable mod | On | Turn off to restore normal 2AM pass-out, clock warnings and shipping. An ongoing save finishes first. |
| Enable sunrise | On | Gradually brighten outdoors from 4AM to 6AM. Turn off to use another lighting mod. |
| Sell shipping bin at 6AM | Off | Sell even when staying awake: normal fade, shipping summary/save, then fade back to your position. Empty bins use the normal save screen. |
| Enable progressive fatigue | On | Apply fatigue after all-nighters. Turn off to remove the penalties and pause progress. |
| Consumables reduce fatigue | On | Allow energy-restoring food and drinks to reduce fatigue. Independent of energy efficiency loss. |
| Minutes removed per energy point | 10 | Game minutes of fatigue removed per point of the item's full energy value. Adjustable from 0–60; zero gives no relief. |
| Enable food energy efficiency loss | On | Reduce energy gains with consecutive all-nighters. Turn off for full gains while retaining the night count. |
| Efficiency lost per sleepless night | 10% | Percentage points lost per completed all-nighter, adjustable from 0–100. Zero keeps full efficiency. |
| Minimum consumable energy efficiency | 25% | Energy efficiency floor, adjustable from 1–100%. Positive-energy items always give at least one point. |
| Show fatigue bar | On | Show a purple gauge beside health and energy from fatigue level 1. |
| Show time until next fatigue level | On | Show the game time remaining in the gauge's hover tooltip. |
| Show red clock warning | Off | Turn the time red from the chosen hour until the next day. Keeps shaking and fatigue bubbles disabled. |
| Red warning starts at | 04:00 | Choose from 06:00 to the following 05:50, in ten-minute steps. Requires the red warning option. |

Changes apply without restarting. Select **Save** to keep them. GMCM is optional. In multiplayer, the host controls mod activation, dawn shipping, fatigue and all consumable settings. Each player chooses their sunrise, gauge, countdown and clock warning settings. Farmhand gameplay preferences apply in their own saves.

To let **Dynamic Dawn/Dusk**, **Golden Hours**, or another lighting mod control sunrise, uncheck this option. Without GMCM, launch the game once with ICGNS, close it, then edit `Mods/ICGNS/config.json`:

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

The JSON above shows the defaults. Restart after editing it manually. Set `EnableSunrise` to `false` to let another mod handle lighting; this leaves the 6AM day change and shipping rules active. Setting `EnableMod` to `false` restores vanilla gameplay; retained shipping items are still recovered safely.

For `ClockWarningTime`, use Stardew's extended HHmm notation: `2400` is midnight, `2800` is 04:00 and `2950` is 05:50. Ordinary after-midnight values such as `400` for 04:00 also work. Choose a valid ten-minute time; invalid values fall back to 04:00. Set `EnableClockWarning` to `true` to use it.

## Features

- Keep playing past 2AM, with the next day starting and saving at 6AM.
- By default, retain shipping-bin items until you sleep or pass out from exhaustion.
- Optionally sell at 6AM with the normal sales screen and fades, while keeping your position.
- Gradual outdoor sunrise from 4AM to 6AM, respecting clock speed and pauses.
- Stay on the same Mines, Skull Cavern or Volcano Dungeon floor at 6AM, with your position and the floor's contents preserved.
- Visible scene with localized saving text in the bottom-left during ordinary 6AM transitions; the scene briefly freezes while saving.
- Optional Generic Mod Config Menu checkboxes for the mod, sunrise, dawn shipping and fatigue.
- Reduce fatigue with energy-restoring food and drinks, including coffee.
- Optional red clock warning at a configurable time, without shaking or hourly fatigue bubbles. Off by default.
- Short morning notification: "6AM, a new day begins!"
- English and French messages.

The native daily farm updates, exhaustion, combat, special overnight events, and required level-up menus remain active. Staying awake does not recover health or energy or charge rescue fees.

Generated dungeon floors are kept during the current session. Quitting and reloading regenerates the floor, placing you at its entrance on the same level. Temporary event maps retain the game's normal fallback.

## Progressive fatigue

The first awake dawn starts a twelve-game-hour grace period. Fatigue begins at 6 PM that day, then rises every twelve hours until you sleep.

| Time after the first awake dawn | Level | Maximum energy reduction | Speed reduction |
| --- | --- | --- | --- |
| 12 hours (6PM) | 1 | 10% | None |
| 24 hours (next 6AM) | 2 | 20% | None |
| 36 hours | 3 | 30% | 0.25 |
| 48 hours | 4 | 40% | 0.50 |
| 60 hours | 5 | 50% | 0.75 |
| Each further 12 hours | +1 | Capped at 50% | Another 0.25, capped at 2 |

The visible **Fatigue** effect shows your level. An optional purple **F** gauge appears beside the native health and energy bars from level 1. It fills between thresholds and reaches full at level 10, when both penalties are capped. Hover to see the actual level, penalties and optional countdown in game hours and minutes, including levels above 10. The gauge disappears after real sleep or when fatigue is disabled.

Bed sleep or a genuine overnight exhaustion pass-out resets fatigue; the synthetic 6AM transition and dawn shipping do not. Penalties use the normal maximum including other buffs, without permanently changing your base stats. Removing fatigue does not itself grant energy; sleeping uses the game's normal recovery.

By default, energy-restoring food and drinks reduce fatigue by **ten game minutes per point of the item's energy value**, even when your energy bar is full. Coffee removes **30 minutes**, and Triple Shot Espresso removes **1 hour 20 minutes**. Quality bonuses count. The gauge, countdown and penalties update immediately, and the gauge hides again below level 1. Recovery stops at zero and cannot be banked. Health-only or negative-energy items give no fatigue relief. This applies only while fatigue and the mod are enabled, and only to the player consuming the item.

With default settings, consecutive all-nighters also reduce the **energy actually restored** by food and drinks: **90% after one night, 80% after two**, then ten percentage points less per night, down to **25% from the eighth night onward**. Gains round to the nearest energy point, with a minimum of one for positive-energy items. Health recovery and fatigue relief keep their full values. This separate night count survives food use, saving and reloading; real sleep or genuine overnight exhaustion resets it. Energy Tonic follows the same reduced recovery. Disabling fatigue or the mod restores normal food energy. The fatigue effect and gauge tooltip show the current recovery percentage and fatigue relief rate when visible. Older fatigue records estimate the initial night count from their saved debt.

Use the five consumable settings above to switch each effect independently or change its strength. Both require progressive fatigue to be enabled. Changing only these settings retains accumulated fatigue and sleepless nights; re-enabling energy loss applies it to the retained count. Out-of-range manual numeric values are clamped to the menu's limits.

Progress is saved per player, including split-screen players. Reloading preserves the level and partial twelve-hour interval. The counter pauses while disconnected. Disabling fatigue or the whole mod removes its effect and pauses progress. Finishing a night with fatigue disabled clears the counter. Existing saves start tracking from their first all-nighter with this feature installed.

The release passed 786 automated checks against the real game and SMAPI libraries, including native food consumption, GMCM settings, host-setting synchronization and GPU rendering. Earlier live tests verified solo dawn saving and fatigue toggles; the multiplayer dawn fix passed eight live LAN scenarios using two game processes on one PC.

## Multiplayer

Install the same version on the host and every player's computer, including split-screen players. The host controls the mod switch, dawn shipping and fatigue. With default settings and shared money, shipping requires all online players to sleep or pass out; separate wallets follow each player's sleep status. Enabling dawn shipping sells online players' bins at 6AM even if they stayed awake; disconnected players' personal bins remain retained.

Everyone connected must accept sleep or genuinely pass out before skipping the night. Anyone remaining awake can continue until 6 AM. Each awake player keeps their own position and energy, including when players are in different locations or the host is asleep. Late sleepers use the game's 2 AM recovery limit.

Eight live LAN scenarios verified this fix with two game processes, including mixed sleep, distinct Town/Mines/Skull Cavern locations and late sleep. Internet latency, reconnects and split-screen play require further validation. [Multiplayer validation](docs/recap-maj-fatigue/VALIDATION.md)

## Late-night performance

During extended nights, failed standard NPC and animal path searches are cached per destination and search limit for up to one second, including when the same character alternates between blocked destinations. The quiet 6AM save copies the current scene and HUD on the GPU to avoid reading full-screen textures back into CPU memory.

The pathfinding test uses the installed game's pathfinder and alternates two blocked destinations. The original player's location-dependent stutter still needs confirmation in their setup.

## Build from source

Install a .NET SDK that can target .NET 6 and install SMAPI in your game directory. References are read from your own game installation; game libraries are not included in this repository.

From the repository root in PowerShell:

```powershell
.\scripts\Build.ps1 -GamePath 'C:\Path\To\Stardew Valley' -RunTests
```

The script writes the mod ZIP to `artifacts/`. Use `-RunGraphicsTests` to also run rendering checks on the GPU in a hidden window. Tests use the installed game's DLLs and do not load a player save. The preview migration checks additionally use a local private-build archive when available; that archive is not distributed.

Without the game installed, test the fatigue clock and balance rules with `dotnet run --project tests/fatigue-logic/ICGNS.Fatigue.Tests.csproj --configuration Release`. This compiles the actual fatigue progress model; it does not validate the game API integration or replace `Build.ps1 -RunTests` before a release.

Every new public release must include an installable `ICGNS-<version>.zip`, followed by GitHub's automatic source archives. The [release procedure](releases/README.md) validates the compiled package and blocks publication when it is missing.

## Documentation and assets

- [Player guide](docs/README.release.md)
- [Changelog](CHANGELOG.md)
- [Development notes in French](docs/DEVELOPMENT.fr.md)
- [Nexus Mods description](marketing/nexus/description.md)
- [Nexus header and source artwork](marketing/nexus/)
- [YouTube thumbnail](marketing/youtube/)

Before uninstalling, sleep once and let shipping and saving finish. If ICGNS was removed while holding unsold items, reinstall it and load your save to recover them.
