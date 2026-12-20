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
