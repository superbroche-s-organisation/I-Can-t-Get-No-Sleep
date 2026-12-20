namespace ICGNS;

internal sealed class ModConfig
{
    public bool EnableMod { get; set; } = true;
    public bool EnableSunrise { get; set; } = true;
    public bool SellAt6AM { get; set; }
    public bool EnableFatigue { get; set; } = true;
    public bool EnableConsumableFatigueRecovery { get; set; } = true;
    public int FatigueRecoveryMinutesPerEnergy { get; set; } = FatigueProgress.RecoveryMinutesPerEnergy;
    public bool EnableConsumableEnergyPenalty { get; set; } = true;
    public int ConsumableEnergyLossPerNight { get; set; } = 10;
    public int MinimumConsumableEnergyPercent { get; set; } = 25;
    public bool ShowFatigueBar { get; set; } = true;
    public bool ShowFatigueCountdown { get; set; } = true;
    public bool EnableClockWarning { get; set; }
    public int ClockWarningTime { get; set; } = ClockWarning.DefaultTime;
}
