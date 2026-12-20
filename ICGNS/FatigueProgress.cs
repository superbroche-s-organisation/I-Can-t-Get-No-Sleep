using System.Globalization;

namespace ICGNS;

/// <summary>Saved, per-player game-time clock; independent of rendering and real time.</summary>
internal readonly record struct FatigueProgress(long AwakeMinutes, long LastMinute, int SleeplessNights = 0)
{
    internal const int MinutesPerLevel = 12 * 60;
    internal const int RecoveryMinutesPerEnergy = 10;
    private const long MaximumMinutes = (long)int.MaxValue * MinutesPerLevel;

    internal int Level => (int)(AwakeMinutes / MinutesPerLevel);
    internal int? MinutesUntilNextLevel => Level == int.MaxValue ? null : MinutesPerLevel - (int)(AwakeMinutes % MinutesPerLevel);
    internal int EnergyReductionPercent => Math.Min(Level, 5) * 10;
    internal float SpeedPenalty => Math.Min(Math.Max(Level - 2, 0), 8) * 0.25f;
    internal int FoodEnergyPercent => GetFoodEnergyPercent();

    internal int GetFoodEnergyPercent(int lossPerNight = 10, int minimumPercent = 25)
    {
        int reduction = (int)Math.Min(100, (long)Math.Max(0, SleeplessNights) * Math.Clamp(lossPerNight, 0, 100));
        return Math.Max(Math.Clamp(minimumPercent, 1, 100), 100 - reduction);
    }

    internal int FoodEnergy(int energy, int lossPerNight = 10, int minimumPercent = 25)
        => energy <= 0 ? energy : Math.Max(1, (int)Math.Round((double)energy * GetFoodEnergyPercent(lossPerNight, minimumPercent) / 100, MidpointRounding.AwayFromZero));

    internal int EnergyPenalty(float normalMaximum)
        => (int)Math.Floor(Math.Max(0, normalMaximum) * EnergyReductionPercent / 100d);

    // The extended night uses 2400..3000 on the outgoing date. In particular,
    // day N at 3000 and day N+1 at 0600 must denote the very same minute.
    internal static long Minute(int day, int time)
        => (long)day * 24 * 60 + time / 100 * 60 + time % 100;

    internal FatigueProgress Advance(long now)
    {
        long elapsed = Math.Max(0, now - LastMinute);
        return this with { AwakeMinutes = AwakeMinutes + Math.Min(elapsed, MaximumMinutes - AwakeMinutes), LastMinute = now };
    }

    // Loading a save or rejoining must not charge time spent disconnected.
    internal FatigueProgress Rebase(long now) => this with { LastMinute = now };

    internal FatigueProgress Recover(int energy, int minutesPerEnergy = RecoveryMinutesPerEnergy)
        => this with { AwakeMinutes = Math.Max(0, AwakeMinutes - Math.Max(0L, energy) * Math.Max(0L, minutesPerEnergy)) };

    internal static FatigueProgress? FinishNight(FatigueProgress? previous, bool enabled, bool slept,
        bool reachedDawn, long nextDawn)
    {
        if (!enabled || slept)
            return null;
        if (!reachedDawn)
            return previous;
        return previous is { } clock
            ? clock.Advance(nextDawn) with { SleeplessNights = clock.SleeplessNights + (clock.SleeplessNights < int.MaxValue ? 1 : 0) }
            : new FatigueProgress(0, nextDawn, 1);
    }

    internal string Serialize()
        => string.Create(CultureInfo.InvariantCulture, $"{AwakeMinutes}|{LastMinute}|{SleeplessNights}");

    internal static FatigueProgress? Parse(string? value)
    {
        ReadOnlySpan<char> data = value.AsSpan();
        int separator = data.IndexOf('|');
        if (separator < 0)
            return null;
        ReadOnlySpan<char> remaining = data[(separator + 1)..];
        int nextSeparator = remaining.IndexOf('|');
        ReadOnlySpan<char> lastText = nextSeparator < 0 ? remaining : remaining[..nextSeparator];
        if (!long.TryParse(data[..separator], NumberStyles.None, CultureInfo.InvariantCulture, out long minutes)
            || !long.TryParse(lastText, NumberStyles.None, CultureInfo.InvariantCulture, out long last)
            || minutes > MaximumMinutes)
            return null;
        // Older saves recorded only net fatigue time. Estimate completed nights
        // from that debt once, then persist an independent counter going forward.
        int nights = (int)Math.Min(int.MaxValue, minutes / (24 * 60) + 1);
        if (nextSeparator >= 0
            && !int.TryParse(remaining[(nextSeparator + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out nights))
            return null;
        return new FatigueProgress(minutes, last, nights);
    }
}
