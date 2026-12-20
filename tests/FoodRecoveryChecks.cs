using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Netcode;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Buffs;
using StardewValley.GameData.Objects;
using StardewValley.ItemTypeDefinitions;
using StardewValley.Menus;
using StardewValley.Network;

namespace ICGNS.Tests;

internal static class FoodRecoveryChecks
{
    internal static void Run(string gamePath, Action<bool, string> check)
    {
        ModEntry? previousMod = ModEntry.Instance;
        Game1? previousGame = Game1.game1;
        Farmer? previousPlayer = Game1.player;
        var previousWorld = Game1.netWorldState;
        var previousContent = Game1.content;
        var previousData = Game1.objectData;
        var previousBuffDisplay = Game1.buffsDisplay;
        int previousDay = Game1.dayOfMonth, previousYear = Game1.year, previousTime = Game1.timeOfDay;
        byte previousMode = Game1.multiplayerMode;
        bool previousReady = Context.IsWorldReady, previousNewDay = Game1.newDay;
        Harmony fixture = new("Tom.ICGNS.FoodFixture");
        bool registeredObjects = ItemRegistry.GetTypeDefinition("(O)") is null;
        using LocalizedContentManager content = new(new EmptyServices(), Path.Combine(gamePath, "Content"));
        try
        {
            // No save or game loop is loaded. Supply the actual item data and the
            // existing mod's translation boundary, keeping recovery and buffs real.
            Game1.game1 = (Game1)RuntimeHelpers.GetUninitializedObject(typeof(Game1));
            Game1.netWorldState = new NetRoot<NetWorldState>(new NetWorldState());
            Game1.dayOfMonth = 1;
            Game1.year = 1;
            Game1.timeOfDay = 1800;
            Game1.newDay = false;
            Game1.multiplayerMode = 0;
            fixture.Patch(AccessTools.PropertyGetter(typeof(Context), nameof(Context.IsMultiplayer)),
                prefix: new HarmonyMethod(typeof(FoodRecoveryChecks), nameof(SoloContext)));
            Game1.content = content;
            Game1.objectData = content.Load<Dictionary<string, ObjectData>>("Data/Objects");
            if (registeredObjects)
                ItemRegistry.AddTypeDefinition(new ObjectDataDefinition());
            Game1.buffsDisplay = (BuffsDisplay)RuntimeHelpers.GetUninitializedObject(typeof(BuffsDisplay));
            AccessTools.Field(typeof(BuffsDisplay), "updatedIDs").SetValue(Game1.buffsDisplay, new HashSet<string>());
            AccessTools.PropertySetter(typeof(Context), nameof(Context.IsWorldReady)).Invoke(null, new object[] { true });
            ModEntry mod = new();
            AccessTools.Field(typeof(ModEntry), "<Instance>k__BackingField").SetValue(null, mod);
            AccessTools.PropertySetter(typeof(Mod), nameof(Mod.Helper)).Invoke(mod,
                new object[] { DispatchProxy.Create<IModHelper, ServiceProxy>() });
            Farmer local = MakeFarmer(1), remote = MakeFarmer(2);
            AccessTools.Field(typeof(Game1), "_player").SetValue(null, local);
            long now = FatigueProgress.Minute(Game1.Date.TotalDays, Game1.timeOfDay);

            StardewValley.Object Food(string id, int quality = 0) => new()
                { ItemId = id, Edibility = Game1.objectData[id].Edibility, Quality = quality };
            void SetDebt(long minutes, int nights = 1)
            {
                local.modData[Fatigue.ProgressKey] = new FatigueProgress(minutes, now, nights).Serialize();
                mod.Fatigue.Value = new Fatigue();
                mod.Fatigue.Value.Refresh();
            }
            StardewValley.Object coffee = Food("395"), espresso = Food("253");
            check(coffee.staminaRecoveredOnConsumption() == 3 && espresso.staminaRecoveredOnConsumption() == 8,
                "Installed game data must give coffee 3 energy and triple-shot espresso 8 energy.");
            SetDebt(1460);
            local.stamina = local.MaxStamina;
            float previousStamina = local.Stamina;
            FatigueProgress before = Fatigue.Read(local)!.Value;
            check(coffee.staminaRecoveredOnConsumption() == 3 && Fatigue.Read(local) == before,
                "Querying a food tooltip's energy must not give fatigue recovery.");
            check(GamePatches.ConsumeFoodEnergy(coffee, local) == 3,
                "The consumption hook must preserve the native energy recovery value.");
            check(Fatigue.Read(local)?.AwakeMinutes == 1430 && mod.Fatigue.Value.Progress?.Level == 1,
                "A completed coffee must remove thirty fatigue minutes even at full energy.");
            check(local.MaxStamina == 243 && local.Stamina == previousStamina,
                "Crossing down to level one must restore the energy cap immediately without granting extra energy.");
            check(local.buffs.AppliedBuffs[Fatigue.BuffId].effects.MaxStamina.Value == -27,
                "Food recovery must immediately replace the fatigue buff with the lower penalty.");
            check(GamePatches.ConsumeFoodEnergy(espresso, local) == 7 && Fatigue.Read(local)?.AwakeMinutes == 1350,
                "After one all-nighter, espresso must give seven energy while retaining its full eighty-minute fatigue relief.");
            SetDebt(720);
            GamePatches.ConsumeFoodEnergy(coffee, local);
            check(mod.Fatigue.Value.Progress?.Level == 0 && !local.buffs.AppliedBuffs.ContainsKey(Fatigue.BuffId)
                && !FatigueBar.IsVisible(true, mod.Fatigue.Value.Progress),
                "Recovery below the first threshold must remove the buff and hide the gauge immediately.");
            SetDebt(2170);
            GamePatches.ConsumeFoodEnergy(coffee, local);
            check(mod.Fatigue.Value.Progress?.Level == 2 && local.buffs.Speed == 0,
                "Recovering from level three must remove the fatigue speed penalty immediately.");

            SetDebt(3600);
            StardewValley.Object normal = Food("24"), gold = Food("24", 2);
            int normalEnergy = normal.staminaRecoveredOnConsumption(), goldEnergy = gold.staminaRecoveredOnConsumption();
            check(goldEnergy > normalEnergy, "A real quality food must restore more energy than its ordinary version.");
            GamePatches.ConsumeFoodEnergy(gold, local);
            check(Fatigue.Read(local)?.AwakeMinutes == 3600 - goldEnergy * 10,
                "Fatigue relief must use the consumed item's native quality-adjusted energy.");
            FatigueProgress saved = Fatigue.Read(local)!.Value;
            remote.modData[Fatigue.ProgressKey] = new FatigueProgress(4000, now).Serialize();
            GamePatches.ConsumeFoodEnergy(coffee, remote);
            check(Fatigue.Read(local) == saved && Fatigue.Read(remote)?.AwakeMinutes == 4000,
                "Another farmer's consumption must not modify either player's debt on this screen.");
            GamePatches.ConsumeFoodEnergy(Food("773"), local);
            check(Fatigue.Read(local) == saved, "A health-only consumable such as Life Elixir must not reduce fatigue.");
            GamePatches.ConsumeFoodEnergy(new StardewValley.Object { ItemId = "92", Edibility = -2 }, local);
            check(Fatigue.Read(local) == saved, "Negative-energy food must leave fatigue unchanged.");

            mod.Config.EnableFatigue = false;
            GamePatches.ConsumeFoodEnergy(coffee, local);
            check(Fatigue.Read(local)?.AwakeMinutes == saved.AwakeMinutes,
                "Consuming food with fatigue disabled must not reduce the paused debt.");
            mod.Config.EnableFatigue = true;
            mod.Config.EnableMod = false;
            GamePatches.ConsumeFoodEnergy(coffee, local);
            check(Fatigue.Read(local)?.AwakeMinutes == saved.AwakeMinutes,
                "The master switch must also disable consumable fatigue recovery.");
            mod.Config.EnableMod = true;
            local.modData.Remove(Fatigue.ProgressKey);
            GamePatches.ConsumeFoodEnergy(coffee, local);
            check(Fatigue.Read(local) is null && mod.Fatigue.Value.Progress is null,
                "Eating before the first all-nighter must not start a fatigue clock.");
            SetDebt(20);
            GamePatches.ConsumeFoodEnergy(coffee, local);
            check(Fatigue.Read(local)?.AwakeMinutes == 0 && Fatigue.Read(local)?.LastMinute == now,
                "Recovery must clamp at zero while keeping the active clock for subsequent progression.");
            SetDebt(3600, 8);
            int reliefEnergy = gold.staminaRecoveredOnConsumption();
            check(GamePatches.ConsumeFoodEnergy(gold, local) == (int)Math.Round(reliefEnergy * 0.25, MidpointRounding.AwayFromZero)
                && Fatigue.Read(local)?.AwakeMinutes == 3600 - reliefEnergy * 10 && Fatigue.Read(local)?.SleeplessNights == 8,
                "A quality food must give reduced energy while keeping full fatigue relief and the accumulated night count.");
            SetDebt(20, 8);
            check(GamePatches.ConsumeFoodEnergy(coffee, local) == 1 && Fatigue.Read(local)?.AwakeMinutes == 0
                && GamePatches.ConsumeFoodEnergy(espresso, local) == 2,
                "Clearing the fatigue gauge with coffee must not restore food efficiency before real sleep.");
            local.stamina = 10;
            GamePatches.ApplyTonicRefill(local, local.MaxStamina);
            check(local.Stamina == 10 && GamePatches.ConsumeFoodEnergy(Food("349"), local) == 125,
                "Energy Tonic must use reduced native energy rather than bypassing the penalty with an unconditional full refill.");
            mod.Config.EnableFatigue = false;
            check(GamePatches.ConsumeFoodEnergy(espresso, local) == 8,
                "Disabling fatigue must restore the full native food energy.");
            GamePatches.ApplyTonicRefill(local, local.MaxStamina);
            check(local.Stamina == local.MaxStamina, "Disabled fatigue must retain Energy Tonic's native full refill.");
            mod.Config.EnableFatigue = true;
            mod.Config.EnableMod = false;
            check(GamePatches.ConsumeFoodEnergy(espresso, local) == 8,
                "Disabling the whole mod must restore native food energy too.");
            mod.Config.EnableMod = true;
            local.modData.Remove(Fatigue.ProgressKey); // Real sleep clears this record before the new day.
            check(GamePatches.ConsumeFoodEnergy(espresso, local) == 8 && Fatigue.Read(local) is null,
                "A rested player must regain full food efficiency without starting a new fatigue clock.");

            // Execute the installed game's full meal-completion method. Only the
            // animation controls and floating HUD messages need a running screen.
            foreach (string method in new[] { nameof(Farmer.completelyStopAnimatingOrDoingAction), nameof(Farmer.forceCanMove) })
                fixture.Patch(AccessTools.Method(typeof(Farmer), method),
                    prefix: new HarmonyMethod(typeof(FoodRecoveryChecks), nameof(SkipVisuals)));
            fixture.Patch(AccessTools.Method(typeof(Game1), nameof(Game1.addHUDMessage)),
                prefix: new HarmonyMethod(typeof(FoodRecoveryChecks), nameof(SkipVisuals)));
            fixture.Patch(AccessTools.Method(typeof(Farmer), nameof(Farmer.doneEating)),
                transpiler: new HarmonyMethod(typeof(GamePatches), nameof(GamePatches.RecoverFatigueFromFood)));
            void Eat(Farmer farmer, StardewValley.Object food)
            {
                farmer.itemToEat = food;
                farmer.mostRecentlyGrabbedItem = food;
                farmer.doneEating();
            }
            SetDebt(0, 8);
            local.stamina = 10;
            local.health = 50;
            Eat(local, gold);
            check(local.Stamina == 10 + (int)Math.Round(goldEnergy * 0.25, MidpointRounding.AwayFromZero),
                "Native meal completion must actually apply the reduced quality-adjusted energy to stamina.");
            check(local.health == 50 + gold.healthRecoveredOnConsumption(),
                "The food energy penalty must preserve the native health recovery amount.");
            local.stamina = 10;
            Eat(local, Food("349"));
            check(local.Stamina == 135, "The full native Energy Tonic path must give 125 energy without an unconditional refill.");
            FatigueProgress localBeforeRemote = Fatigue.Read(local)!.Value;
            Eat(remote, espresso);
            check(Fatigue.Read(local) == localBeforeRemote,
                "The native remote-farmer guard must prevent another player's meal from reducing local fatigue.");
            local.timeWentToBed.Value = 2300;
            Fatigue.FinishNight(local, reachedDawn: false);
            local.timeWentToBed.Value = 0;
            local.stamina = 10;
            Eat(local, gold);
            check(Fatigue.Read(local) is null && local.Stamina == 10 + goldEnergy,
                "A real sleeper must regain full native food energy on the next meal, independently of another player's debt.");

            SetDebt(1460, 3);
            mod.Config.EnableConsumableFatigueRecovery = false;
            local.stamina = 10;
            Eat(local, gold);
            check(Fatigue.Read(local)?.AwakeMinutes == 1460 && Fatigue.Read(local)?.SleeplessNights == 3
                && local.Stamina == 10 + (int)Math.Round((double)goldEnergy * 70 / 100, MidpointRounding.AwayFromZero),
                "Disabling fatigue relief must leave the independent energy penalty active in native consumption.");
            mod.Config.EnableConsumableFatigueRecovery = true;
            mod.Config.FatigueRecoveryMinutesPerEnergy = 5;
            mod.Config.EnableConsumableEnergyPenalty = false;
            local.stamina = 10;
            Eat(local, gold);
            check(Fatigue.Read(local)?.AwakeMinutes == 1460 - goldEnergy * 5 && local.Stamina == 10 + goldEnergy
                && GameplaySettings.FoodEnergyPercent(Fatigue.Read(local)!.Value) == 100,
                "A custom relief rate must apply immediately while disabling energy loss restores native gains and tooltips.");
            mod.Config.EnableConsumableEnergyPenalty = true;
            mod.Config.ConsumableEnergyLossPerNight = 20;
            mod.Config.MinimumConsumableEnergyPercent = 50;
            check(GamePatches.ConsumeFoodEnergy(espresso, local) == 4 && Fatigue.Read(local)?.SleeplessNights == 3
                && GameplaySettings.FoodEnergyPercent(Fatigue.Read(local)!.Value) == 50,
                "Re-enabling energy loss must use retained nights and custom loss/minimum settings without resetting progress.");
            mod.Config.FatigueRecoveryMinutesPerEnergy = 0;
            FatigueProgress zeroRate = Fatigue.Read(local)!.Value;
            GamePatches.ConsumeFoodEnergy(coffee, local);
            check(Fatigue.Read(local) == zeroRate, "A zero relief rate must preserve fatigue debt even with the checkbox enabled.");
            foreach (bool zeroLoss in new[] { true, false })
            {
                mod.Config.ConsumableEnergyLossPerNight = zeroLoss ? 0 : 20;
                mod.Config.MinimumConsumableEnergyPercent = zeroLoss ? 25 : 100;
                local.stamina = 10;
                Eat(local, Food("349"));
                check(local.Stamina == local.MaxStamina && GamePatches.ConsumeFoodEnergy(espresso, local) == 8,
                    "Zero loss or a one-hundred-percent floor must restore Energy Tonic's native refill and full food gains.");
            }
            mod.Config.EnableConsumableEnergyPenalty = false;
            local.stamina = 10;
            Eat(local, Food("349"));
            check(local.Stamina == local.MaxStamina, "Disabling only the energy penalty must restore the native tonic refill.");
            mod.Config.FatigueRecoveryMinutesPerEnergy = int.MaxValue;
            mod.Config.ConsumableEnergyLossPerNight = -1;
            mod.Config.MinimumConsumableEnergyPercent = int.MaxValue;
            check(GameplaySettings.FatigueRecoveryMinutesPerEnergy == 60 && GameplaySettings.ConsumableEnergyLossPerNight == 0
                && GameplaySettings.MinimumConsumableEnergyPercent == 100,
                "Runtime configuration reads must safely clamp invalid manual numeric values.");
        }
        finally
        {
            fixture.UnpatchAll(fixture.Id);
            if (registeredObjects)
            {
                ItemRegistry.ItemTypes.RemoveAll(definition => definition.Identifier == "(O)");
                ((IDictionary<string, IItemDataDefinition>)AccessTools.Field(typeof(ItemRegistry), "IdentifierLookup").GetValue(null)!).Remove("(O)");
                ItemRegistry.ResetCache();
            }
            AccessTools.PropertySetter(typeof(Context), nameof(Context.IsWorldReady)).Invoke(null, new object[] { previousReady });
            AccessTools.Field(typeof(ModEntry), "<Instance>k__BackingField").SetValue(null, previousMod);
            AccessTools.Field(typeof(Game1), "_player").SetValue(null, previousPlayer);
            Game1.content = previousContent;
            Game1.objectData = previousData;
            Game1.buffsDisplay = previousBuffDisplay;
            Game1.netWorldState = previousWorld;
            Game1.dayOfMonth = previousDay;
            Game1.year = previousYear;
            Game1.timeOfDay = previousTime;
            Game1.multiplayerMode = previousMode;
            Game1.newDay = previousNewDay;
            Game1.game1 = previousGame;
        }
    }

    private static bool SoloContext(ref bool __result) { __result = false; return false; }
    private static bool SkipVisuals() => false;

    private static Farmer MakeFarmer(long id)
    {
        Farmer farmer = (Farmer)RuntimeHelpers.GetUninitializedObject(typeof(Farmer));
        AccessTools.Field(typeof(Farmer), nameof(Farmer.uniqueMultiplayerID)).SetValue(farmer, new NetLong(id));
        AccessTools.Field(typeof(Farmer), nameof(Farmer.netGender)).SetValue(farmer, new NetEnum<Gender>());
        AccessTools.Field(typeof(Farmer), nameof(Farmer.tempFoodItemTextureName)).SetValue(farmer, new NetString());
        AccessTools.Field(typeof(Farmer), nameof(Farmer.timeWentToBed)).SetValue(farmer, new NetInt());
        AccessTools.Field(typeof(Farmer), nameof(Farmer.maxStamina)).SetValue(farmer, new NetInt(270));
        AccessTools.Field(typeof(Farmer), "netStamina").SetValue(farmer, new NetFloat(100));
        AccessTools.Field(typeof(Character), "<modData>k__BackingField").SetValue(farmer, new StardewValley.Mods.ModDataDictionary());
        BuffManager buffs = new FixtureBuffs();
        buffs.SetOwner(farmer);
        AccessTools.Field(typeof(Farmer), nameof(Farmer.buffs)).SetValue(farmer, buffs);
        farmer.maxHealth = 100;
        farmer.health = 100;
        return farmer;
    }

    private sealed class FixtureBuffs : BuffManager
    {
        // Omit unrelated equipment/glow/UI updates in the asset-free farmer fixture.
        public override BuffEffects GetValues()
        {
            CombinedEffects.Clear();
            foreach (Buff buff in AppliedBuffs.Values)
                CombinedEffects.Add(buff.effects);
            Dirty = false;
            return CombinedEffects;
        }
    }

    public class ServiceProxy : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? method, object?[]? args)
            => method?.Name switch
            {
                "get_Translation" => Create<ITranslationHelper, ServiceProxy>(),
                "Get" => Activator.CreateInstance(typeof(Translation), BindingFlags.Instance | BindingFlags.NonPublic,
                    null, new object?[] { "en", args![0], args[0] }, null),
                _ => throw new NotSupportedException(method?.Name)
            };
    }

    private sealed class EmptyServices : IServiceProvider
    {
        public object? GetService(Type serviceType) => null;
    }
}
