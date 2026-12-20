using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Netcode;
using StardewValley;
using StardewValley.Buffs;
using StardewValley.Locations;
using StardewValley.Network;

namespace ICGNS.Tests;

internal static class MultiplayerNightChecks
{
    private static Farmer[] online = Array.Empty<Farmer>();
    private static int newDayCalls;
    private static bool sawBedFade;

    internal static void Run(Action<bool, string> check)
    {
        ModEntry? previousMod = ModEntry.Instance;
        Game1? previousGame = Game1.game1;
        Farmer? previousPlayer = Game1.player;
        var previousWorld = Game1.netWorldState;
        int previousDay = Game1.dayOfMonth, previousYear = Game1.year, previousTime = Game1.timeOfDay;
        byte previousMode = Game1.multiplayerMode;
        List<MineShaft> previousMines = MineShaft.activeMines.ToList();
        Harmony fixture = new("Tom.ICGNS.NightFixture");
        Harmony patches = new("Tom.ICGNS.NightRegression");
        try
        {
            Game1.game1 = (Game1)RuntimeHelpers.GetUninitializedObject(typeof(Game1));
            Game1.netWorldState = new NetRoot<NetWorldState>(new NetWorldState());
            Game1.dayOfMonth = 1;
            Game1.year = 1;
            Game1.timeOfDay = 3000;
            Game1.multiplayerMode = 2;
            ModEntry mod = new();
            mod.Config.SellAt6AM = true; // Avoid creating a graphics device in this fixture.
            AccessTools.Field(typeof(ModEntry), "<Instance>k__BackingField").SetValue(null, mod);
            Farmer host = MakeFarmer(1), guest = MakeFarmer(2);
            online = new[] { host, guest };
            SetLocal(host);
            int day = Game1.Date.TotalDays;

            fixture.Patch(AccessTools.PropertyGetter(typeof(Game1), nameof(Game1.IsMultiplayer)),
                prefix: new HarmonyMethod(typeof(MultiplayerNightChecks), nameof(IsMultiplayer)));
            fixture.Patch(AccessTools.PropertyGetter(typeof(Game1), nameof(Game1.HasDedicatedHost)),
                prefix: new HarmonyMethod(typeof(MultiplayerNightChecks), nameof(NoDedicatedHost)));
            fixture.Patch(AccessTools.Method(typeof(Game1), nameof(Game1.getOnlineFarmers)),
                prefix: new HarmonyMethod(typeof(MultiplayerNightChecks), nameof(OnlineFarmers)));
            // Execute the installed game's energy/health recovery block verbatim.
            // The unrelated quests, mail and content setup require a loaded world.
            fixture.Patch(AccessTools.Method(typeof(Farmer), nameof(Farmer.dayupdate)),
                transpiler: new HarmonyMethod(typeof(MultiplayerNightChecks), nameof(OnlyNativeRecovery)));
            fixture.Patch(AccessTools.Method(typeof(Game1), nameof(Game1.NewDay)),
                transpiler: new HarmonyMethod(typeof(MultiplayerNightChecks), nameof(RecordNewDay)));
            fixture.Patch(AccessTools.Method(typeof(AnimatedSprite), nameof(AnimatedSprite.faceDirection)),
                prefix: new HarmonyMethod(typeof(MultiplayerNightChecks), nameof(SkipSprite)));

            host.timeWentToBed.Value = 2700;
            host.dayupdate(3000);
            check(host.Stamina == 67.5f, "The native extended-night fixture must reproduce severe energy loss after sleeping at 3 AM.");

            patches.Patch(AccessTools.Method(typeof(Farmer), nameof(Farmer.dayupdate)),
                prefix: new HarmonyMethod(typeof(GamePatches), nameof(GamePatches.PreserveEnergyBeforeDayUpdate)),
                postfix: new HarmonyMethod(typeof(GamePatches), nameof(GamePatches.PreserveEnergyAfterDayUpdate)));
            patches.Patch(AccessTools.Method(typeof(Game1), nameof(Game1.NewDay)),
                prefix: new HarmonyMethod(typeof(GamePatches), nameof(GamePatches.BeforeNewDay)),
                postfix: new HarmonyMethod(typeof(GamePatches), nameof(GamePatches.AfterNewDay)));

            host.Stamina = 270;
            mod.State.Value = new MorningState();
            mod.State.Value.PrepareNight(host, day, true);
            host.dayupdate(3000);
            check(host.Stamina == 270 && !mod.State.Value.DawnStarted,
                "A full-energy 3 AM sleeper must keep their energy, independently of another player's awake dawn.");

            host.timeWentToBed.Value = 2930;
            host.Stamina = 20;
            mod.State.Value = new MorningState();
            mod.State.Value.PrepareNight(host, day, true);
            host.dayupdate(3000);
            check(host.Stamina == 135, "A low-energy 5:30 AM sleeper must use the native 2 AM recovery limit.");

            host.timeWentToBed.Value = 2200;
            host.Stamina = 20;
            mod.State.Value = new MorningState();
            mod.State.Value.PrepareNight(host, day, true);
            host.dayupdate(3000);
            check(host.Stamina == 270, "An early sleeper must recover normally while an awake farmhand plays until dawn.");

            // A farmhand's live location can differ from its shadow-world instance.
            GameLocation shadow = MakeLocation<GameLocation>("Town");
            GameLocation activeTown = MakeLocation<GameLocation>("Town");
            fixture.Patch(AccessTools.Method(typeof(Game1), nameof(Game1.getLocationFromNameInLocationsList)),
                prefix: new HarmonyMethod(typeof(MultiplayerNightChecks), nameof(ShadowTown)));
            shadowTown = shadow;
            SetLocal(guest);
            guest.currentLocation = activeTown;
            Game1.currentLocation = activeTown;
            guest.Position = new Vector2(640.5f, 704.25f);
            guest.FacingDirection = 3;
            guest.Stamina = 21;
            guest.health = 32;
            Game1.multiplayerMode = 1;
            Game1.timeOfDay = 2950; // The host's new-day packet may arrive before its 6 AM clock packet.
            mod.State.Value = new MorningState();
            Game1.NewDay(0f);
            MorningState guestNight = mod.State.Value;
            check(guestNight.DawnStarted && guestNight.AwakeVitals == (21f, 32, false)
                && guest.modData.ContainsKey(MorningState.PositionKey) && sawBedFade,
                "A remote new-day request must capture the awake farmhand's own position and energy before its clock reaches 6 AM.");
            check(!guest.isInBed.Value && guest.timeWentToBed.Value == 0,
                "The shipping fade must not turn an awake farmhand into a real sleeper.");
            guest.Stamina = 270; // Simulate recovery/net updates before the dayupdate hook.
            guest.health = 100;
            Game1.NewDay(0f);
            check(guestNight.AwakeVitals == (21f, 32, false), "Repeated new-day requests must preserve the first per-player snapshot.");
            guest.dayupdate(3000);
            check(guest.Stamina == 21 && guest.health == 32, "An awake farmhand must keep their own low energy and health.");
            Game1.dayOfMonth++;
            check(MorningState.ApplyPosition(guest) && guest.currentLocation == activeTown
                && guest.Position == new Vector2(640.5f, 704.25f) && guest.FacingDirection == 3,
                "The farmhand must return to the exact active town instance, not a bed or shadow copy.");

            MineShaft mine = MakeLocation<MineShaft>("UndergroundMine37");
            MineShaft skull = MakeLocation<MineShaft>("UndergroundMine145");
            MineShaft.activeMines.Clear();
            MineShaft.activeMines.AddRange(new[] { mine, skull });
            Game1.timeOfDay = 3000;
            host.timeWentToBed.Value = 0;
            SetLocal(host);
            host.currentLocation = mine;
            Game1.currentLocation = mine;
            host.Position = new Vector2(128, 192);
            host.Stamina = 37;
            MorningState hostNight = new();
            hostNight.PrepareNight(host, Game1.Date.TotalDays, true);
            SetLocal(guest);
            guest.currentLocation = skull;
            Game1.currentLocation = skull;
            guest.Position = new Vector2(256, 320);
            guest.Stamina = 11;
            guestNight = new MorningState();
            guestNight.PrepareNight(guest, Game1.Date.TotalDays, true);
            Game1.dayOfMonth++;
            DungeonContinuity.ClearUnoccupied(MineShaft.activeMines, online, MineShaft.clearActiveMines);
            check(MineShaft.activeMines.Contains(mine) && MineShaft.activeMines.Contains(skull),
                "Players on different dungeon floors must both retain their occupied floors.");
            foreach (var (farmer, state, floor, energy) in new[]
                { (host, hostNight, mine, 37f), (guest, guestNight, skull, 11f) })
            {
                SetLocal(farmer);
                Game1.currentLocation = floor;
                mod.State.Value = state;
                farmer.dayupdate(3000);
                check(MorningState.ApplyPosition(farmer) && farmer.currentLocation == floor && farmer.Stamina == energy,
                    "Each awake player must retain their own floor and stamina, independently of the other player's location.");
            }

            SetLocal(host);
            Game1.multiplayerMode = 2;
            Game1.timeOfDay = 2500;
            host.timeWentToBed.Value = 2500;
            guest.timeWentToBed.Value = 0;
            host.modData.Remove(SalePolicy.PassOutDayKey);
            guest.modData.Remove(SalePolicy.PassOutDayKey);
            mod.State.Value = new MorningState();
            newDayCalls = 0;
            Game1.NewDay(0f);
            check(newDayCalls == 0 && !mod.State.Value.NightPrepared,
                "The host must not skip the night before 6 AM while any connected player is awake.");
            guest.isInBed.Value = true;
            Game1.NewDay(0f);
            check(newDayCalls == 0, "Lying in bed without accepting sleep must not authorize skipping the night.");
            guest.timeWentToBed.Value = 2500;
            GamePatches.ResumePendingSleep();
            check(newDayCalls == 1 && mod.State.Value.PendingSleepPause is null,
                "A delayed bedtime packet must resume the pending night once all connected players have accepted sleep.");
            guest.timeWentToBed.Value = 0;
            mod.State.Value = new MorningState();
            Game1.NewDay(0f);
            check(newDayCalls == 1, "Cancelling sleep must revoke permission to skip the night.");
            host.timeWentToBed.Value = 0;
            GamePatches.ResumePendingSleep();
            check(mod.State.Value.PendingSleepPause is null,
                "The host cancelling sleep must discard its pending request.");
            host.timeWentToBed.Value = 2500;
            guest.modData[SalePolicy.PassOutDayKey] = Game1.Date.TotalDays.ToString(System.Globalization.CultureInfo.InvariantCulture);
            Game1.NewDay(0f);
            check(newDayCalls == 2, "A genuine exhaustion pass-out must count as sleeping.");
            guest.modData.Clear();
            host.timeWentToBed.Value = 0;
            host.currentLocation = mine;
            Game1.currentLocation = mine;
            mod.State.Value = new MorningState();
            Game1.timeOfDay = 3000;
            Game1.NewDay(0f);
            check(newDayCalls == 3 && mod.State.Value.DawnStarted,
                "At 6 AM, awake players must still be able to advance the day without going to bed.");
            check(!MorningState.CanSkipNight(Array.Empty<Farmer>(), Game1.Date.TotalDays), "An empty list cannot authorize an early night.");

            host.stamina = -8;
            host.exhausted.Value = true;
            mod.State.Value = new MorningState();
            mod.State.Value.PrepareNight(host, Game1.Date.TotalDays, true);
            host.dayupdate(3000);
            check(host.Stamina == -8 && host.exhausted.Value,
                "An awake dawn must preserve negative energy and exhaustion instead of granting free recovery.");
            host.stamina = 18;
            host.exhausted.Value = false;
            host.buffs.AppliedBuffIds.Add("statue_of_blessings_2");
            mod.State.Value = new MorningState();
            mod.State.Value.PrepareNight(host, Game1.Date.TotalDays, true);
            host.dayupdate(3000);
            check(host.Stamina == 18, "The no-energy-loss blessing must not block restoring an awake player's saved energy.");
            host.buffs.AppliedBuffIds.Clear();

            host.modData[SalePolicy.PassOutDayKey] = Game1.Date.TotalDays.ToString(System.Globalization.CultureInfo.InvariantCulture);
            mod.State.Value = new MorningState();
            mod.State.Value.PrepareNight(host, Game1.Date.TotalDays, true);
            check(!mod.State.Value.DawnStarted && mod.State.Value.AwakeVitals is null
                && !host.modData.ContainsKey(MorningState.PositionKey),
                "A real exhaustion pass-out must retain native rescue and recovery rather than be treated as an awake dawn.");
            host.modData.Clear();

            mod.State.Value = new MorningState();
            mod.Config.EnableMod = false;
            Game1.timeOfDay = 2500;
            Game1.NewDay(0f);
            check(newDayCalls == 4 && !mod.State.Value.NightPrepared,
                "Disabling the mod must restore the native new-day entry point.");
            mod.Config.EnableMod = true;
            mod.State.Value = new MorningState();
            Game1.dayOfMonth = 0;
            Game1.NewDay(0f);
            check(newDayCalls == 5 && !mod.State.Value.NightPrepared,
                "Creating the initial day of a new save must bypass the all-nighter rules.");
        }
        finally
        {
            patches.UnpatchAll(patches.Id);
            fixture.UnpatchAll(fixture.Id);
            AccessTools.Field(typeof(ModEntry), "<Instance>k__BackingField").SetValue(null, previousMod);
            Game1.game1 = previousGame;
            SetLocal(previousPlayer);
            Game1.netWorldState = previousWorld;
            Game1.dayOfMonth = previousDay;
            Game1.year = previousYear;
            Game1.timeOfDay = previousTime;
            Game1.multiplayerMode = previousMode;
            MineShaft.activeMines.Clear();
            MineShaft.activeMines.AddRange(previousMines);
        }
    }

    private static GameLocation? shadowTown;
    private static bool ShadowTown(string name, ref GameLocation? __result)
    {
        if (name != "Town")
            return true;
        __result = shadowTown;
        return false;
    }

    private static void SetLocal(Farmer? farmer) => AccessTools.Field(typeof(Game1), "_player").SetValue(null, farmer);
    private static bool SkipSprite() => false;
    private static bool IsMultiplayer(ref bool __result) { __result = true; return false; }
    private static bool NoDedicatedHost(ref bool __result) { __result = false; return false; }
    private static bool OnlineFarmers(ref IEnumerable<Farmer> __result) { __result = online; return false; }
    private static void RecordNewDayCall() { newDayCalls++; sawBedFade = Game1.player.isInBed.Value && !Game1.player.passedOut; }
    private static IEnumerable<CodeInstruction> RecordNewDay(IEnumerable<CodeInstruction> instructions)
        => new[] { new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(MultiplayerNightChecks), nameof(RecordNewDayCall))), new CodeInstruction(OpCodes.Ret) };

    private static IEnumerable<CodeInstruction> OnlyNativeRecovery(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> code = instructions.ToList();
        int start = code.FindIndex(i => i.Calls(AccessTools.PropertyGetter(typeof(Farmer), nameof(Farmer.Stamina)))) - 1;
        int end = code.FindIndex(start, i => i.StoresField(AccessTools.Field(typeof(Farmer), nameof(Farmer.health))));
        if (start < 0 || end < start)
            throw new InvalidOperationException("The installed game's overnight recovery block changed.");
        return code.Skip(start).Take(end - start + 1).Concat(new[] { new CodeInstruction(OpCodes.Ret) });
    }

    private static Farmer MakeFarmer(long id)
    {
        Farmer farmer = (Farmer)RuntimeHelpers.GetUninitializedObject(typeof(Farmer));
        AccessTools.Field(typeof(Farmer), nameof(Farmer.uniqueMultiplayerID)).SetValue(farmer, new NetLong(id));
        AccessTools.Field(typeof(Farmer), nameof(Farmer.timeWentToBed)).SetValue(farmer, new NetInt());
        AccessTools.Field(typeof(Farmer), nameof(Farmer.isInBed)).SetValue(farmer, new NetBool());
        AccessTools.Field(typeof(Farmer), nameof(Farmer.netMount)).SetValue(farmer, new NetRef<StardewValley.Characters.Horse>());
        AccessTools.Field(typeof(Farmer), nameof(Farmer.exhausted)).SetValue(farmer, new NetBool());
        AccessTools.Field(typeof(Farmer), "netStamina").SetValue(farmer, new NetFloat(270));
        AccessTools.Field(typeof(Farmer), nameof(Farmer.maxStamina)).SetValue(farmer, new NetInt(270));
        AccessTools.Field(typeof(Farmer), nameof(Farmer.lastSleepLocation)).SetValue(farmer, new NetString());
        AccessTools.Field(typeof(Farmer), nameof(Farmer.lastSleepPoint)).SetValue(farmer, new NetPoint());
        AccessTools.Field(typeof(Farmer), nameof(Farmer.buffs)).SetValue(farmer, new BuffManager { Dirty = false });
        AccessTools.Field(typeof(Character), "<modData>k__BackingField").SetValue(farmer, new StardewValley.Mods.ModDataDictionary());
        AccessTools.Field(typeof(Character), "currentLocationRef").SetValue(farmer, new NetLocationRef());
        AccessTools.Field(typeof(Character), nameof(Character.position)).SetValue(farmer, new NetPosition());
        AccessTools.Field(typeof(Character), nameof(Character.facingDirection)).SetValue(farmer, new NetDirection(2));
        AccessTools.Field(typeof(Character), nameof(Character.sprite)).SetValue(farmer,
            new NetRef<AnimatedSprite>((AnimatedSprite)RuntimeHelpers.GetUninitializedObject(typeof(AnimatedSprite))));
        AccessTools.Field(typeof(Character), "simpleNonVillagerNPC").SetValue(farmer, new NetBool());
        farmer.maxHealth = 100;
        farmer.health = 100;
        return farmer;
    }

    private static T MakeLocation<T>(string name) where T : GameLocation
    {
        T location = (T)RuntimeHelpers.GetUninitializedObject(typeof(T));
        AccessTools.Field(typeof(GameLocation), nameof(GameLocation.name)).SetValue(location, new NetString(name));
        AccessTools.Field(typeof(GameLocation), nameof(GameLocation.uniqueName)).SetValue(location, new NetString());
        AccessTools.Field(typeof(GameLocation), nameof(GameLocation.isStructure)).SetValue(location, new NetBool());
        return location;
    }
}
