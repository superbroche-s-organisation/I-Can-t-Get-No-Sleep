using System.Reflection;
using System.Runtime.Loader;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;

namespace ICGNS.Tests;

internal static class ConfigMenuChecks
{
    internal static void Run(string gamePath, Action<bool, string> check)
    {
        ModConfig config = new();
        bool saved = false;
        int changed = 0;
        ConfigMenuIntegration.Register(null, null!, () => config, () => config = new(), () => saved = true, key => key);
        check(!saved && config.EnableSunrise, "GMCM must remain optional.");
        FakeApi api = new();
        ConfigMenuIntegration.Register(api, null!, () => config, () => config = new(), () => saved = true,
            key => "translated " + key, () => changed++);
        check(!api.TitleScreenOnly && api.FieldIds.SequenceEqual(new[]
            { "EnableMod", "EnableSunrise", "SellAt6AM", "EnableFatigue", "ShowFatigueBar", "ShowFatigueCountdown", "EnableClockWarning", "ClockWarningTime" }),
            "The master toggle must remain first, with the warning toggle and time together after fatigue options.");
        var enabled = api.Options[0];
        var sunrise = api.Options[1];
        var shipping = api.Options[2];
        var fatigue = api.Options[3];
        var fatigueBar = api.Options[4];
        var countdown = api.Options[5];
        var warning = api.Options[6];
        var warningTime = api.Number!;
        check(enabled.Get() && sunrise.Get() && !shipping.Get() && fatigue.Get() && fatigueBar.Get() && countdown.Get() && !warning.Get(),
            "Dawn shipping and clock warnings must default off; the remaining checkboxes must default on.");
        check(warningTime.Get() == 28 * 60 && warningTime.Min == 360 && warningTime.Max == 1790 && warningTime.Interval == 10,
            "The clock warning slider must default to 4 AM and cover one game day in ten-minute increments.");
        check(warningTime.Format(360) == "06:00" && warningTime.Format(1430) == "23:50"
            && warningTime.Format(1440) == "00:00" && warningTime.Format(1680) == "04:00" && warningTime.Format(1790) == "05:50",
            "The slider must display readable 24-hour times across midnight.");
        check(warningTime.Name().StartsWith("translated config.") && warningTime.Tooltip().StartsWith("translated config."),
            "The time slider must have a translated label and tooltip.");
        foreach (var option in api.Options)
            check(option.Name().StartsWith("translated config.") && option.Tooltip().StartsWith("translated config."),
                "Every checkbox must use translated names and tooltips.");
        enabled.Set(false);
        shipping.Set(true);
        fatigue.Set(false);
        check(!config.EnableMod && config.SellAt6AM && !config.EnableFatigue && changed == 3,
            "Gameplay changes, including fatigue activation, must publish host settings.");
        fatigueBar.Set(false);
        countdown.Set(false);
        check(!config.ShowFatigueBar && !config.ShowFatigueCountdown && changed == 3,
            "The gauge and countdown must be personal display options, without publishing host gameplay settings.");
        warning.Set(true);
        warningTime.Set(27 * 60 + 30);
        check(config.EnableClockWarning && config.ClockWarningTime == 2730 && warningTime.Get() == 1650 && changed == 3,
            "Clock warning changes must apply immediately as personal settings, without publishing host gameplay settings.");
        enabled.Set(true);
        sunrise.Set(false);
        check(!config.EnableSunrise && !sunrise.Get(), "Unchecking sunrise must change the active config immediately.");
        int originalTime = Game1.timeOfDay;
        Color originalLight = Game1.outdoorLight;
        try
        {
            Game1.timeOfDay = 2900;
            Game1.outdoorLight = new Color(65, 40, 30);
            Sunrise.UpdateLighting(config);
            check(Game1.outdoorLight == new Color(65, 40, 30), "Disabled sunrise must leave the current lighting untouched.");
        }
        finally
        {
            Game1.timeOfDay = originalTime;
            Game1.outdoorLight = originalLight;
        }
        api.Save!();
        check(saved, "GMCM Save must invoke configuration persistence.");
        api.Reset!();
        check(config.EnableMod && sunrise.Get() && !shipping.Get() && fatigue.Get() && fatigueBar.Get() && countdown.Get()
            && !warning.Get() && warningTime.Get() == 1680,
            "Reset must restore defaults through the replacement config instance.");
        sunrise.Set(false);
        shipping.Set(true);
        fatigue.Set(false);
        fatigueBar.Set(false);
        countdown.Set(false);
        warning.Set(true);
        warningTime.Set(23 * 60 + 50);
        check(!config.EnableSunrise && config.SellAt6AM && !config.EnableFatigue && !config.ShowFatigueBar && !config.ShowFatigueCountdown,
            "All callbacks must still edit the live config after Reset.");
        check(config.EnableClockWarning && config.ClockWarningTime == 2350 && warningTime.Get() == 1430,
            "The new clock callbacks must edit the replacement config after Reset.");
        config.ClockWarningTime = 430;
        check(warningTime.Get() == 1710, "The slider must also read ordinary 04:30 notation from a manually edited config.");
        config.ClockWarningTime = 2960;
        check(warningTime.Get() == 1680, "An invalid manual time must fall back to 4 AM without breaking GMCM.");

        string path = Path.Combine(gamePath, "Mods", "GenericModConfigMenu", "GenericModConfigMenu.dll");
        if (!File.Exists(path))
            return;
        Assembly assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
        Type actualApi = assembly.GetType("GenericModConfigMenu.IGenericModConfigMenuApi", throwOnError: true)!;
        foreach (MethodInfo method in typeof(IGenericModConfigMenuApi).GetMethods())
        {
            MethodInfo? actual = actualApi.GetMethod(method.Name, method.GetParameters().Select(parameter => parameter.ParameterType).ToArray());
            check(actual?.ReturnType == method.ReturnType, $"Installed GMCM must support the exact {method.Name} API signature.");
        }
    }

    private sealed record Option(Func<bool> Get, Action<bool> Set, Func<string> Name, Func<string> Tooltip, string Id);
    private sealed record NumberOption(Func<int> Get, Action<int> Set, Func<string> Name, Func<string> Tooltip,
        int? Min, int? Max, int? Interval, Func<int, string> Format);

    private sealed class FakeApi : IGenericModConfigMenuApi
    {
        internal Action? Reset, Save;
        internal List<Option> Options = new();
        internal List<string> FieldIds = new();
        internal NumberOption? Number;
        internal bool TitleScreenOnly;

        public void Register(IManifest mod, Action reset, Action save, bool titleScreenOnly = false)
            => (Reset, Save, TitleScreenOnly) = (reset, save, titleScreenOnly);

        public void AddBoolOption(IManifest mod, Func<bool> getValue, Action<bool> setValue,
            Func<string> name, Func<string>? tooltip = null, string? fieldId = null)
        {
            Options.Add(new Option(getValue, setValue, name, tooltip!, fieldId!));
            FieldIds.Add(fieldId!);
        }

        public void AddNumberOption(IManifest mod, Func<int> getValue, Action<int> setValue,
            Func<string> name, Func<string>? tooltip = null, int? min = null, int? max = null,
            int? interval = null, Func<int, string>? formatValue = null, string? fieldId = null)
        {
            Number = new NumberOption(getValue, setValue, name, tooltip!, min, max, interval, formatValue!);
            FieldIds.Add(fieldId!);
        }
    }
}
