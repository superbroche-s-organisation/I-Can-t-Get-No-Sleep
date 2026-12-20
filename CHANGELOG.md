# Changelog — I Can't Get No Sleep (ICGNS)

Changes are listed from newest to oldest. Earlier versions were private development builds.

## 2.1.0 — 2026-12-20

### Added

- Added independent GMCM switches for consumable fatigue relief and energy efficiency loss. Configure fatigue relief from 0–60 game minutes per energy point, energy loss from 0–100 percentage points per sleepless night, and minimum efficiency from 1–100%. Defaults retain both effects with 10 minutes, 10 points and a 25% floor. Changes apply immediately; fatigue and night counters are retained. The host synchronizes these settings to farmhands, and English/French tooltips show the active rates. Energy Tonic respects disabled or zero-loss settings too.
- Food and drink energy recovery now decreases with consecutive all-nighters: 90% after one, 80% after two, down to a minimum of 25% after eight. Positive gains round to the nearest point, with a minimum of one. Each player's night count is saved independently and resets with real sleep or genuine overnight exhaustion. Fatigue relief keeps its full existing value; eating does not reset the night count. Energy Tonic uses the reduced recovery too. Disabling fatigue or the mod restores normal gains. Older fatigue saves are migrated from their recorded debt.
- Energy-restoring food and drinks now reduce fatigue by ten game minutes per point of the item's energy value, including quality bonuses and consumption at full energy. Coffee removes thirty minutes; Triple Shot Espresso removes eighty. The gauge, countdown and penalties update immediately. Recovery is per player, stops at zero and is inactive when fatigue or the mod is disabled.
- Optional red clock warning with a configurable start time in Generic Mod Config Menu, adjustable in ten-minute steps from 06:00 to the following 05:50. The warning defaults to off with a 04:00 threshold and resets at the new day. Each player chooses their own setting, including with ItsStardewTime installed. Clock shaking and hourly fatigue bubbles remain suppressed.

### Fixed

- Capture each player's awake position and energy when the shared new-day transition starts, including farmhands receiving it before their local 6 AM tick. Players in different locations retain their own positions and occupied dungeon floors.
- Accept a farmhand's active copy of a permanent map when recording an awake position.
- Preserve awake players' energy, health and exhaustion from their own transition snapshot. Late sleepers use the game's 2 AM recovery limit, avoiding the extra energy loss triggered by extended times after 3 AM.
- Require every connected player to accept sleep or genuinely pass out before the host can skip the night before 6 AM. A delayed sleep-state packet is retried and cancelling sleep revokes the request. Awake players can continue until the automatic 6 AM day change.

### Validation

- Passed 786 automated checks with the installed Stardew Valley 1.6.15 and SMAPI 4.5.2 libraries, including GPU rendering, native meal completion, Energy Tonic, independent GMCM settings, persistence, host-setting synchronization and the day-transition patches.
- The multiplayer dawn fix was also verified in eight live LAN scenarios using two game processes, including different locations and mixed sleep. Consumable configuration is covered by automated host/client-context checks; Internet latency, reconnects and split-screen sessions require further live validation.

## 2.0.0 — 2026-11-07

### Added

- Progressive fatigue starts twelve game hours after the first all-nighter, at 6 PM. Each further twelve hours lowers maximum energy by another 10%, capped at 50%. Movement slows by 0.25 per level from level 3, capped at 2.
- Added a purple fatigue gauge beside the native health and energy bars. It first appears at fatigue level 1, fills up to the penalty caps at level 10, and shows the actual level and penalties on hover. `ShowFatigueBar` is a personal setting and defaults to on.
- Added an independent **Enable progressive fatigue** checkbox, on by default and controlled by the host in multiplayer. Turning it off removes penalties and pauses the counter. Ending a night with fatigue disabled clears it.
- Added an optional countdown in the gauge's hover tooltip, on by default and based on in-game time.
- Each player's fatigue is saved separately, survives awake dawns and reloads, and pauses while disconnected. Sleeping or passing out from genuine overnight exhaustion resets it. Added a visible fatigue effect and level notifications in English and French.

### Fixed

- After an all-nighter, morning music respects the current location instead of starting the general outdoor theme in the Mines or silent interiors. Mine ambience, existing mine tracks, fog and silent-floor rules remain active; explicit map music, custom regional themes and normal wake-ups keep their native behavior.
- Prevented a queued morning theme from replacing the location's music after the 6AM transition, with or without the shipping screen.

### Performance

- Cache failed late-night NPC and animal paths by destination and search limit. Alternating between blocked routes now reuses both failures until their short retry windows expire.
- Copy the quiet 6AM save's world and HUD textures on the GPU, avoiding a synchronous full-screen readback.

### Validation

- Passed 605 automated checks against the installed game and SMAPI libraries, including GPU rendering. A live solo test verified dawn saving and the fatigue toggle. Live multiplayer and the reported player's stutter remain to be verified in their respective setups.

## 1.3.0 — 2026-10-20

### Added

- Added **Enable mod** as the first GMCM checkbox (`EnableMod`, default `true`). Turning it off restores the normal clock, late-hour warnings, timed pass-out and shipping behavior. An already-started day transition finishes safely first.
- Added **Sell shipping bin at 6AM** (`SellAt6AM`, default `false`). When enabled, staying awake until 6AM sells the bin through the native settlement, fades to the normal shipping summary and save, then fades back to your preserved position. Empty bins use the normal save screen.
- In multiplayer, the host controls these two gameplay settings; sunrise remains a personal visual preference. Disconnected players' personal shipping bins remain retained.

### Performance

- Added a narrowly scoped retry limit for identical failed standard NPC/animal path searches between 2AM and 6AM. Failed requests retry after at most one second and invalidate when the map, actor tile, destination, search limit, date or clock changes. Successful paths, combat AI, custom endpoint algorithms, events and daytime searches keep native behavior.
- Reduced forced world-buffer rendering to the final pre-dawn interval needed by the quiet save. Native shipping transitions don't request this extra buffer.
- The reported location-dependent stutter could not be reproduced from the report alone; these changes address avoidable late-night work, without claiming its exact cause is confirmed.

### Validation

- Added regression checks against the real game's pathfinder, runtime enable/disable behavior, shipping eligibility/inventory filtering, native fade selection, GMCM option order and defaults, and rendering selection.

## 1.2.0 — 2026-10-16

### Fixed

- Staying awake until 6AM in the Mines, Skull Cavern or Volcano Dungeon no longer sends you home. The occupied floor, its contents, your exact position and facing direction are preserved during the day change.
- Protected floors include those occupied by awake farmhands. Unoccupied floors and ordinary nights still use the game's normal dungeon cleanup.
- After quitting and reloading, generated dungeon floors are recreated by the game; you resume at the same floor's entrance to avoid spawning inside a new wall or rock.

### Added

- Optional Generic Mod Config Menu support, with an **Enable sunrise** checkbox and English/French labels and tooltips.
- The sunrise setting now takes effect immediately from the menu. Save your changes in GMCM to keep them for future sessions.

### Changed

- Replaced the bottom-left save icon with the game's localized saving text and animated dots, while keeping the scene visible during ordinary 6AM transitions.
- Added regression checks for dungeon continuity, consecutive all-nighters, ordinary sleep, GMCM callbacks, and compatibility with the installed GMCM API.

## 1.1.0 — 2026-10-15

### Added

- Added the optional `EnableSunrise` setting in `Mods/ICGNS/config.json`. Its default value is `true`, preserving ICGNS's gradual outdoor sunrise from 4AM to 6AM.
- Added English and French instructions for using the setting with lighting mods such as Dynamic Dawn/Dusk and Golden Hours.

### Changed

- Setting `EnableSunrise` to `false` leaves dawn lighting to other mods. The 6AM day change, automatic save, save icon, and shipping rules remain active.
- Each player can choose this visual setting independently. Restart the game after changing it.
- The compiled Windows/SMAPI package is available as `ICGNS-1.1.0.zip` for direct installation and Nexus Mods uploads.
- GitHub publication now requires a verified installable `ICGNS-<version>.zip`, with GitHub's automatic source archives below it. Publishing a new release containing only sources is blocked.

### Configuration

Launch the game once with this version, close it, and set the following in `Mods/ICGNS/config.json` to turn off ICGNS's dawn lighting:

```json
{
  "EnableSunrise": false
}
```

Compatibility in a live game with Dynamic Dawn/Dusk and Golden Hours still needs verification.

## 1.0.0 — 2026-10-15

### Changed

- Standardized the public name as I Can't Get No Sleep.
- Renamed the installation folder, DLL, assembly, namespaces, and public mod ID to ICGNS / Tom.ICGNS.
- Updated English and French messages and installation instructions.
- Prepared the Nexus release ZIP with an English README and no bundled game libraries or development tools.

### Added

- Automatic migration of private test-build shipping inventories and wake-up markers, preserving item quantities, quality, custom data, and existing ICGNS inventories.
- Migration of disconnected players' retained shipping items and safe repeat imports without duplication.

## 0.2.1

### Fixed

- Fixed sunrise darkening the world by fading the subtractive lighting mask to neutral daylight.
- Preserved visible scene colors during saving with opaque world-buffer rendering.
- Kept the scene available for capture at 100% zoom.

## 0.2.0

### Changed

- Added gradual outdoor sunrise from 4AM to 6AM.
- Removed late-hour red clock warnings, clock shaking, and hourly fatigue bubbles.
- Kept ordinary 6AM save transitions visible with a small save icon.
- Simplified the morning notification to "6AM, a new day begins!" (with a French translation).

## 0.1.0

### Added

- Added play through the night and native next-day saving at 6AM.
- Retained shipping items when staying awake; allowed shipping after voluntary sleep or genuine exhaustion.
- Added multiplayer shipping policies and persistence for retained items.
