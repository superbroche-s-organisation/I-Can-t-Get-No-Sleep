using StardewModdingAPI;
using StardewValley;
using System.Globalization;

namespace ICGNS;

internal static class GameplaySettings
{
    private const string Prefix = SaveDataMigration.CurrentId + "/Settings/";
    private const string EnabledKey = Prefix + nameof(ModConfig.EnableMod);
    private const string ShippingKey = Prefix + nameof(ModConfig.SellAt6AM);
    private const string FatigueKey = Prefix + nameof(ModConfig.EnableFatigue);
    private const string FoodRecoveryKey = Prefix + nameof(ModConfig.EnableConsumableFatigueRecovery);
    private const string FoodRecoveryRateKey = Prefix + nameof(ModConfig.FatigueRecoveryMinutesPerEnergy);
    private const string FoodPenaltyKey = Prefix + nameof(ModConfig.EnableConsumableEnergyPenalty);
    private const string FoodLossKey = Prefix + nameof(ModConfig.ConsumableEnergyLossPerNight);
    private const string FoodMinimumKey = Prefix + nameof(ModConfig.MinimumConsumableEnergyPercent);

    private static bool ModEnabled => ReadHostSetting(EnabledKey, ModEntry.Instance?.Config.EnableMod ?? true);

    // Finish an already-started transition before returning control to vanilla.
    internal static bool Enabled => ModEnabled || ModEntry.Instance?.State.Value.DawnStarted == true;

    internal static bool SellAt6AM => ReadHostSetting(ShippingKey, ModEntry.Instance?.Config.SellAt6AM ?? false);

    internal static bool FatigueEnabled => ModEnabled && ReadHostSetting(FatigueKey, ModEntry.Instance?.Config.EnableFatigue ?? true);

    internal static bool ConsumableFatigueRecoveryEnabled => FatigueEnabled
        && ReadHostSetting(FoodRecoveryKey, ModEntry.Instance?.Config.EnableConsumableFatigueRecovery ?? true);

    internal static int FatigueRecoveryMinutesPerEnergy => Math.Clamp(ReadHostSetting(FoodRecoveryRateKey,
        ModEntry.Instance?.Config.FatigueRecoveryMinutesPerEnergy ?? FatigueProgress.RecoveryMinutesPerEnergy), 0, 60);

    internal static bool ConsumableEnergyPenaltyEnabled => FatigueEnabled
        && ReadHostSetting(FoodPenaltyKey, ModEntry.Instance?.Config.EnableConsumableEnergyPenalty ?? true);

    internal static int ConsumableEnergyLossPerNight => Math.Clamp(ReadHostSetting(FoodLossKey,
        ModEntry.Instance?.Config.ConsumableEnergyLossPerNight ?? 10), 0, 100);

    internal static int MinimumConsumableEnergyPercent => Math.Clamp(ReadHostSetting(FoodMinimumKey,
        ModEntry.Instance?.Config.MinimumConsumableEnergyPercent ?? 25), 1, 100);

    internal static int FoodEnergyPercent(FatigueProgress progress) => ConsumableEnergyPenaltyEnabled
        ? progress.GetFoodEnergyPercent(ConsumableEnergyLossPerNight, MinimumConsumableEnergyPercent) : 100;

    private static bool ReadHostSetting(string key, bool local)
    {
        if (!Context.IsWorldReady || !Context.IsMultiplayer || Context.IsMainPlayer)
            return local;
        return Game1.MasterPlayer.modData.TryGetValue(key, out string? value)
            && bool.TryParse(value, out bool host) ? host : local;
    }

    private static int ReadHostSetting(string key, int local)
    {
        if (!Context.IsWorldReady || !Context.IsMultiplayer || Context.IsMainPlayer)
            return local;
        return Game1.MasterPlayer.modData.TryGetValue(key, out string? value)
            && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int host) ? host : local;
    }

    internal static void Publish(ModConfig config)
    {
        if (!Context.IsWorldReady || !Context.IsMainPlayer)
            return;
        // Native modData synchronization also covers joining and split-screen players.
        Game1.MasterPlayer.modData[EnabledKey] = config.EnableMod.ToString();
        Game1.MasterPlayer.modData[ShippingKey] = config.SellAt6AM.ToString();
        Game1.MasterPlayer.modData[FatigueKey] = config.EnableFatigue.ToString();
        Game1.MasterPlayer.modData[FoodRecoveryKey] = config.EnableConsumableFatigueRecovery.ToString();
        Game1.MasterPlayer.modData[FoodRecoveryRateKey] = Math.Clamp(config.FatigueRecoveryMinutesPerEnergy, 0, 60).ToString(CultureInfo.InvariantCulture);
        Game1.MasterPlayer.modData[FoodPenaltyKey] = config.EnableConsumableEnergyPenalty.ToString();
        Game1.MasterPlayer.modData[FoodLossKey] = Math.Clamp(config.ConsumableEnergyLossPerNight, 0, 100).ToString(CultureInfo.InvariantCulture);
        Game1.MasterPlayer.modData[FoodMinimumKey] = Math.Clamp(config.MinimumConsumableEnergyPercent, 1, 100).ToString(CultureInfo.InvariantCulture);
    }
}
