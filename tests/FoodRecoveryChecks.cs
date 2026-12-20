using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Netcode;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Buffs;
using StardewValley.GameData.Objects;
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
            void SetDebt(long minutes)
            {
                local.modData[Fatigue.ProgressKey] = new FatigueProgress(minutes, now).Serialize();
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
            check(GamePatches.ConsumeFoodEnergy(espresso, local) == 8 && Fatigue.Read(local)?.AwakeMinutes == 1350,
                "Espresso must remove eighty minutes and return its native eight energy points.");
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
        }
        finally
        {
            fixture.UnpatchAll(fixture.Id);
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

    private static Farmer MakeFarmer(long id)
    {
        Farmer farmer = (Farmer)RuntimeHelpers.GetUninitializedObject(typeof(Farmer));
        AccessTools.Field(typeof(Farmer), nameof(Farmer.uniqueMultiplayerID)).SetValue(farmer, new NetLong(id));
        AccessTools.Field(typeof(Farmer), nameof(Farmer.netGender)).SetValue(farmer, new NetEnum<Gender>());
        AccessTools.Field(typeof(Farmer), nameof(Farmer.maxStamina)).SetValue(farmer, new NetInt(270));
        AccessTools.Field(typeof(Farmer), "netStamina").SetValue(farmer, new NetFloat(100));
        AccessTools.Field(typeof(Character), "<modData>k__BackingField").SetValue(farmer, new StardewValley.Mods.ModDataDictionary());
        BuffManager buffs = new FixtureBuffs();
        buffs.SetOwner(farmer);
        AccessTools.Field(typeof(Farmer), nameof(Farmer.buffs)).SetValue(farmer, buffs);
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
