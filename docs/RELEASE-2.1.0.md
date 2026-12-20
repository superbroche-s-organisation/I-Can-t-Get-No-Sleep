# I Can't Get No Sleep 2.1.0

## Multiplayer dawn fixes

- Players in different locations keep their own positions, occupied mine floors, energy, health and exhaustion when the day changes at 6 AM, including when the host is asleep.
- Before 6 AM, every connected player must accept sleep or genuinely pass out before the night can be skipped. Cancelling sleep revokes that request; delayed sleep-state packets are handled.
- Sleeping after 2 AM no longer triggers the game's excessive energy penalty for extended clock times. Awake players do not receive a free energy refill at dawn.

## Consumables and fatigue

Energy-restoring food and drinks can reduce fatigue, even at full energy. By default, each point of the item's full energy value removes ten game minutes of fatigue: coffee removes **30 minutes**, and Triple Shot Espresso removes **1 hour 20 minutes**. Quality bonuses count, and the gauge and penalties update immediately.

Food energy gains also decrease with consecutive all-nighters by default: **90% after one night, 80% after two**, down to **25% from night eight**. Positive gains round to the nearest point, with a minimum of one. Health recovery and fatigue relief keep their full values. Energy Tonic follows the energy penalty too.

The saved night count belongs to each player. Eating does not reset it; real sleep or genuine overnight exhaustion does. Older fatigue records are migrated from their saved debt.

Generic Mod Config Menu now has independent controls:

| Setting | Default | Range |
| --- | --- | --- |
| Consumables reduce fatigue | On | On / Off |
| Minutes removed per energy point | 10 | 0–60 game minutes |
| Enable food energy efficiency loss | On | On / Off |
| Efficiency lost per sleepless night | 10 points | 0–100 percentage points |
| Minimum consumable energy efficiency | 25% | 1–100% |

Changes apply immediately and preserve existing counters. In multiplayer, the host controls these settings. Disabling progressive fatigue or the mod disables both effects. The fatigue and gauge tooltips show the active rates in English or French.

## Optional red clock warning

Enable a red time display at your preferred hour. The warning defaults to **off**, with **04:00** as its starting time. Choose from 06:00 to the following 05:50 in ten-minute steps. This is a personal display setting and supports ItsStardewTime. Clock shaking and hourly fatigue bubbles remain suppressed.

## Installation and validation

Download **ICGNS-2.1.0.zip** and extract the **ICGNS** folder into your game's **Mods** folder. Close the game before updating and keep your existing `config.json`. Install the same version on the host and every player's computer. The ZIP is ready for Nexus Mods uploads.

Requires **Stardew Valley 1.6.15 (build 24356)** and **SMAPI 4.5.2 or later** on **64-bit Windows**. Generic Mod Config Menu is optional.

Built with the real game and SMAPI libraries and passed **786 automated checks**, including GPU rendering and native food consumption. The multiplayer dawn fix was verified in **eight live LAN scenarios** with two game processes. New consumable settings were checked with automated host/client contexts; Internet latency, reconnects and split-screen sessions need further live validation.

See the [full changelog](https://github.com/superbroche-s-organisation/I-Can-t-Get-No-Sleep/blob/v2.1.0/CHANGELOG.md).
