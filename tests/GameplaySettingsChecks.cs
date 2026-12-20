using System.Runtime.CompilerServices;
using HarmonyLib;
using StardewModdingAPI;
using StardewValley;

namespace ICGNS.Tests;

internal static class GameplaySettingsChecks
{
    private static Farmer host = null!;
    private static bool mainPlayer;

    internal static void Run(Action<bool, string> check)
    {
        ModEntry? previous = ModEntry.Instance;
        bool previousReady = Context.IsWorldReady;
        Harmony fixture = new("Tom.ICGNS.HostSettingsChecks");
        const string prefix = "Tom.ICGNS/Settings/";
        try
        {
            // Exercise the real modData publication and readers without a save,
            // supplying only the SMAPI host/client context and master-player lookup.
            AccessTools.PropertySetter(typeof(Context), nameof(Context.IsWorldReady)).Invoke(null, new object[] { true });
            fixture.Patch(AccessTools.PropertyGetter(typeof(Context), nameof(Context.IsMultiplayer)),
                prefix: new HarmonyMethod(typeof(GameplaySettingsChecks), nameof(True)));
            fixture.Patch(AccessTools.PropertyGetter(typeof(Context), nameof(Context.IsMainPlayer)),
                prefix: new HarmonyMethod(typeof(GameplaySettingsChecks), nameof(IsMainPlayer)));
            fixture.Patch(AccessTools.PropertyGetter(typeof(Game1), nameof(Game1.MasterPlayer)),
                prefix: new HarmonyMethod(typeof(GameplaySettingsChecks), nameof(MasterPlayer)));
            host = (Farmer)RuntimeHelpers.GetUninitializedObject(typeof(Farmer));
            AccessTools.Field(typeof(Character), "<modData>k__BackingField").SetValue(host, new StardewValley.Mods.ModDataDictionary());
            ModEntry mod = new();
            AccessTools.Field(typeof(ModEntry), "<Instance>k__BackingField").SetValue(null, mod);
            mod.Config.EnableConsumableFatigueRecovery = false;
            mod.Config.FatigueRecoveryMinutesPerEnergy = 5;
            mod.Config.ConsumableEnergyLossPerNight = 20;
            mod.Config.MinimumConsumableEnergyPercent = 40;
            mainPlayer = true;
            GameplaySettings.Publish(mod.Config);
            check(host.modData[prefix + nameof(ModConfig.EnableConsumableFatigueRecovery)] == "False"
                && host.modData[prefix + nameof(ModConfig.FatigueRecoveryMinutesPerEnergy)] == "5"
                && host.modData[prefix + nameof(ModConfig.EnableConsumableEnergyPenalty)] == "True"
                && host.modData[prefix + nameof(ModConfig.ConsumableEnergyLossPerNight)] == "20"
                && host.modData[prefix + nameof(ModConfig.MinimumConsumableEnergyPercent)] == "40",
                "The host must publish all five consumable settings through native synchronized modData.");

            mainPlayer = false;
            mod.Config.EnableConsumableFatigueRecovery = true;
            mod.Config.FatigueRecoveryMinutesPerEnergy = 60;
            mod.Config.EnableConsumableEnergyPenalty = false;
            mod.Config.ConsumableEnergyLossPerNight = 1;
            mod.Config.MinimumConsumableEnergyPercent = 99;
            check(!GameplaySettings.ConsumableFatigueRecoveryEnabled && GameplaySettings.FatigueRecoveryMinutesPerEnergy == 5
                && GameplaySettings.ConsumableEnergyPenaltyEnabled && GameplaySettings.ConsumableEnergyLossPerNight == 20
                && GameplaySettings.MinimumConsumableEnergyPercent == 40,
                $"Farmhands must apply host settings: ready={Context.IsWorldReady}, multiplayer={Context.IsMultiplayer}, main={Context.IsMainPlayer}, "
                + $"recovery={GameplaySettings.ConsumableFatigueRecoveryEnabled}/{GameplaySettings.FatigueRecoveryMinutesPerEnergy}, "
                + $"penalty={GameplaySettings.ConsumableEnergyPenaltyEnabled}/{GameplaySettings.ConsumableEnergyLossPerNight}/{GameplaySettings.MinimumConsumableEnergyPercent}.");
            GameplaySettings.Publish(mod.Config);
            check(host.modData[prefix + nameof(ModConfig.FatigueRecoveryMinutesPerEnergy)] == "5",
                "A farmhand must not overwrite the host's settings when saving local preferences.");
            host.modData[prefix + nameof(ModConfig.EnableConsumableFatigueRecovery)] = "True";
            host.modData[prefix + nameof(ModConfig.FatigueRecoveryMinutesPerEnergy)] = "12";
            check(GameplaySettings.ConsumableFatigueRecoveryEnabled && GameplaySettings.FatigueRecoveryMinutesPerEnergy == 12
                && GameplaySettings.FoodEnergyPercent(new FatigueProgress(0, 0, 3)) == 40,
                "A received host setting change must take effect immediately without resetting the player's fatigue.");
            host.modData[prefix + nameof(ModConfig.FatigueRecoveryMinutesPerEnergy)] = "-50";
            host.modData[prefix + nameof(ModConfig.ConsumableEnergyLossPerNight)] = "999";
            host.modData[prefix + nameof(ModConfig.MinimumConsumableEnergyPercent)] = "0";
            check(GameplaySettings.FatigueRecoveryMinutesPerEnergy == 0 && GameplaySettings.ConsumableEnergyLossPerNight == 100
                && GameplaySettings.MinimumConsumableEnergyPercent == 1,
                "Out-of-range synchronized values must be safely clamped on farmhands too.");
            host.modData[prefix + nameof(ModConfig.FatigueRecoveryMinutesPerEnergy)] = "invalid";
            check(GameplaySettings.FatigueRecoveryMinutesPerEnergy == 60,
                "An invalid host value must fall back to a safe local preference without throwing.");
            host.modData[prefix + nameof(ModConfig.EnableFatigue)] = "False";
            check(!GameplaySettings.ConsumableFatigueRecoveryEnabled && !GameplaySettings.ConsumableEnergyPenaltyEnabled,
                "The host's parent fatigue switch must disable both consumable features.");
        }
        finally
        {
            fixture.UnpatchAll(fixture.Id);
            AccessTools.PropertySetter(typeof(Context), nameof(Context.IsWorldReady)).Invoke(null, new object[] { previousReady });
            AccessTools.Field(typeof(ModEntry), "<Instance>k__BackingField").SetValue(null, previous);
        }
    }

    private static bool True(ref bool __result) { __result = true; return false; }
    private static bool IsMainPlayer(ref bool __result) { __result = mainPlayer; return false; }
    private static bool MasterPlayer(ref Farmer __result) { __result = host; return false; }
}
