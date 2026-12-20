using StardewModdingAPI;
using StardewValley;

namespace ICGNS;

internal static class ConfigMenuIntegration
{
    internal static void Register(IGenericModConfigMenuApi? api, IManifest manifest, Func<ModConfig> config,
        Action reset, Action save, Func<string, string> translate, Action? changed = null)
    {
        if (api is null)
            return;
        api.Register(manifest, reset, save);
        api.AddBoolOption(manifest, () => config().EnableMod, value => { config().EnableMod = value; changed?.Invoke(); },
            () => translate("config.enabled.name"), () => translate("config.enabled.tooltip"), nameof(ModConfig.EnableMod));
        api.AddBoolOption(manifest, () => config().EnableSunrise, value => config().EnableSunrise = value,
            () => translate("config.sunrise.name"), () => translate("config.sunrise.tooltip"), nameof(ModConfig.EnableSunrise));
        api.AddBoolOption(manifest, () => config().SellAt6AM, value => { config().SellAt6AM = value; changed?.Invoke(); },
            () => translate("config.shipping.name"), () => translate("config.shipping.tooltip"), nameof(ModConfig.SellAt6AM));
        api.AddBoolOption(manifest, () => config().EnableFatigue, value => { config().EnableFatigue = value; changed?.Invoke(); },
            () => translate("config.fatigue.name"), () => translate("config.fatigue.tooltip"), nameof(ModConfig.EnableFatigue));
        api.AddBoolOption(manifest, () => config().EnableConsumableFatigueRecovery,
            value => { config().EnableConsumableFatigueRecovery = value; changed?.Invoke(); },
            () => translate("config.food-recovery.name"), () => translate("config.food-recovery.tooltip"), nameof(ModConfig.EnableConsumableFatigueRecovery));
        api.AddNumberOption(manifest, () => Math.Clamp(config().FatigueRecoveryMinutesPerEnergy, 0, 60),
            value => { config().FatigueRecoveryMinutesPerEnergy = Math.Clamp(value, 0, 60); changed?.Invoke(); },
            () => translate("config.food-recovery-rate.name"), () => translate("config.food-recovery-rate.tooltip"),
            min: 0, max: 60, interval: 1, formatValue: value => $"{value} min", fieldId: nameof(ModConfig.FatigueRecoveryMinutesPerEnergy));
        api.AddBoolOption(manifest, () => config().EnableConsumableEnergyPenalty,
            value => { config().EnableConsumableEnergyPenalty = value; changed?.Invoke(); },
            () => translate("config.food-penalty.name"), () => translate("config.food-penalty.tooltip"), nameof(ModConfig.EnableConsumableEnergyPenalty));
        api.AddNumberOption(manifest, () => Math.Clamp(config().ConsumableEnergyLossPerNight, 0, 100),
            value => { config().ConsumableEnergyLossPerNight = Math.Clamp(value, 0, 100); changed?.Invoke(); },
            () => translate("config.food-loss.name"), () => translate("config.food-loss.tooltip"),
            min: 0, max: 100, interval: 1, formatValue: value => $"{value}%", fieldId: nameof(ModConfig.ConsumableEnergyLossPerNight));
        api.AddNumberOption(manifest, () => Math.Clamp(config().MinimumConsumableEnergyPercent, 1, 100),
            value => { config().MinimumConsumableEnergyPercent = Math.Clamp(value, 1, 100); changed?.Invoke(); },
            () => translate("config.food-minimum.name"), () => translate("config.food-minimum.tooltip"),
            min: 1, max: 100, interval: 1, formatValue: value => $"{value}%", fieldId: nameof(ModConfig.MinimumConsumableEnergyPercent));
        api.AddBoolOption(manifest, () => config().ShowFatigueBar, value => config().ShowFatigueBar = value,
            () => translate("config.fatigue-bar.name"), () => translate("config.fatigue-bar.tooltip"), nameof(ModConfig.ShowFatigueBar));
        api.AddBoolOption(manifest, () => config().ShowFatigueCountdown, value => config().ShowFatigueCountdown = value,
            () => translate("config.fatigue-countdown.name"), () => translate("config.fatigue-countdown.tooltip"), nameof(ModConfig.ShowFatigueCountdown));
        api.AddBoolOption(manifest, () => config().EnableClockWarning, value => config().EnableClockWarning = value,
            () => translate("config.clock-warning.name"), () => translate("config.clock-warning.tooltip"), nameof(ModConfig.EnableClockWarning));
        api.AddNumberOption(manifest, () => Utility.ConvertTimeToMinutes(ClockWarning.NormalizeTime(config().ClockWarningTime)),
            value => config().ClockWarningTime = Utility.ConvertMinutesToTime(value),
            () => translate("config.clock-warning-time.name"), () => translate("config.clock-warning-time.tooltip"),
            min: 6 * 60, max: 29 * 60 + 50, interval: 10,
            formatValue: minutes => $"{minutes / 60 % 24:00}:{minutes % 60:00}", fieldId: nameof(ModConfig.ClockWarningTime));
    }
}
