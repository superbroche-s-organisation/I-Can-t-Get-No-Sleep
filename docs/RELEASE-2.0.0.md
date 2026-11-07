## Progressive fatigue

Stay awake through your first 6 AM dawn and fatigue begins at 6 PM that day. Every 12 additional in-game hours adds a level. Maximum energy drops by 10% per level, up to 50%. Movement speed starts decreasing at level 3. Sleeping or passing out from genuine overnight exhaustion resets fatigue.

A purple gauge appears next to health and energy from level 1. Hover over it to see your current level, penalties and the time until the next level. **Enable progressive fatigue**, **Show fatigue bar** and **Show time until next fatigue level** are on by default and can be toggled separately in Generic Mod Config Menu or `config.json`. In multiplayer, the host controls whether fatigue is active and each player controls their gauge and countdown.

## Fixes and performance

- Dawn music follows your current location, including the Mines and interiors.
- Repeated failed NPC and animal path searches reuse cached results even when alternating between blocked destinations.
- The quiet 6 AM save copies the world and HUD on the GPU. In the same solo test with three lighting mods loaded, capture time fell from about 83 ms to 2 ms. The original report of persistent stutter after 2 AM still needs confirmation in the affected player's setup.

## Installation and requirements

Download **ICGNS-2.0.0.zip** and extract the **ICGNS** folder into your game's **Mods** folder. Close the game before replacing an existing installation and keep `config.json` to retain your settings. The ZIP is also ready for Nexus Mods.

Requires **Stardew Valley 1.6.15 (build 24356)** and **SMAPI 4.5.2 or later** on **64-bit Windows**. Generic Mod Config Menu is optional. The build passed **605 automated checks**, including GPU rendering. Dawn saving and fatigue settings were verified in solo play. A full live multiplayer session remains to be tested.

See the [full changelog](https://github.com/superbroche-s-organisation/I-Can-t-Get-No-Sleep/blob/v2.0.0/CHANGELOG.md).
