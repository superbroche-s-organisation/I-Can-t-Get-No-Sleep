using StardewModdingAPI;
using StardewValley;
using StardewValley.Buffs;

namespace ICGNS;

internal sealed class Fatigue
{
    internal const string ProgressKey = SaveDataMigration.CurrentId + "/Fatigue";
    internal const string BuffId = SaveDataMigration.CurrentId + "/Fatigue";
    private int? displayedLevel;
    private bool? wasEnabled;
    internal FatigueProgress? Progress { get; private set; }
    private static bool CanRefresh => Context.IsWorldReady && !Game1.newDay
        && (!ModEntry.Instance.State.Value.DawnStarted || ModEntry.Instance.State.Value.DayHasStarted);

    internal static FatigueProgress? Read(Farmer farmer)
        => FatigueProgress.Parse(farmer.modData.TryGetValue(ProgressKey, out string? value) ? value : null);

    private static void Write(Farmer farmer, FatigueProgress? progress)
    {
        if (progress is { } clock)
        {
            string value = clock.Serialize();
            if (!farmer.modData.TryGetValue(ProgressKey, out string? old) || old != value)
                farmer.modData[ProgressKey] = value;
        }
        else
            farmer.modData.Remove(ProgressKey);
    }

    internal static void FinishNight(Farmer farmer, bool reachedDawn)
    {
        // Run before vanilla clears sleep flags, changes the date and saves.
        // Shipping preferences and the synthetic 6 AM passedOut flag aren't sleep.
        FatigueProgress? progress = FatigueProgress.FinishNight(Read(farmer), GameplaySettings.FatigueEnabled,
            SalePolicy.HasSlept(farmer, Game1.Date.TotalDays), reachedDawn,
            FatigueProgress.Minute(Game1.Date.TotalDays, 3000));
        Write(farmer, progress);
        // A real sleeper must recover energy against their normal maximum.
        if (progress is null)
            farmer.buffs.Remove(BuffId);
    }

    internal void OnLoaded()
    {
        Farmer farmer = Game1.player;
        Write(farmer, Read(farmer)?.Rebase(FatigueProgress.Minute(Game1.Date.TotalDays, Game1.timeOfDay)));
        displayedLevel = null;
        wasEnabled = null;
        Refresh();
    }

    internal int ConsumeFoodEnergy(int energy)
    {
        if (energy <= 0 || !CanRefresh)
            return energy;
        // Fatigue relief still uses the item's full value. Only stamina gains
        // decrease; eating never resets the consecutive-night counter.
        Refresh(energy);
        return Progress is { } progress && GameplaySettings.ConsumableEnergyPenaltyEnabled
            ? progress.FoodEnergy(energy, GameplaySettings.ConsumableEnergyLossPerNight, GameplaySettings.MinimumConsumableEnergyPercent) : energy;
    }

    internal void Refresh(int consumedEnergy = 0)
    {
        if (!CanRefresh)
            return;

        Farmer farmer = Game1.player;
        bool enabled = GameplaySettings.FatigueEnabled;
        long now = FatigueProgress.Minute(Game1.Date.TotalDays, Game1.timeOfDay);
        bool hasSavedProgress = farmer.modData.TryGetValue(ProgressKey, out string? saved);
        FatigueProgress? previousProgress = FatigueProgress.Parse(saved);
        FatigueProgress? progress = enabled && wasEnabled != false ? previousProgress?.Advance(now) : previousProgress?.Rebase(now);
        if (consumedEnergy > 0 && GameplaySettings.ConsumableFatigueRecoveryEnabled)
            progress = progress?.Recover(consumedEnergy, GameplaySettings.FatigueRecoveryMinutesPerEnergy);
        if (progress != previousProgress || hasSavedProgress && previousProgress is null)
            Write(farmer, progress);
        wasEnabled = enabled;
        Progress = enabled ? progress : null;
        if (Progress is not { Level: > 0 } clock)
        {
            farmer.buffs.Remove(BuffId);
            displayedLevel = enabled ? 0 : null;
            return;
        }

        int level = clock.Level;
        farmer.buffs.AppliedBuffs.TryGetValue(BuffId, out Buff? current);
        // Add back only our own penalty before recalculating: repeated updates
        // must never compound it, and food/Stardrop bonuses must stay independent.
        float normalMaximum = farmer.MaxStamina - (current?.effects.MaxStamina.Value ?? 0);
        int energyPenalty = clock.EnergyPenalty(normalMaximum);
        float speedPenalty = clock.SpeedPenalty;
        string name = ModEntry.Instance.Helper.Translation.Get("fatigue.name", new { level });
        string description = ModEntry.Instance.Helper.Translation.Get("fatigue.description",
            new { energyPercent = clock.EnergyReductionPercent, speed = speedPenalty, foodEnergyPercent = GameplaySettings.FoodEnergyPercent(clock),
                recoveryMinutes = GameplaySettings.ConsumableFatigueRecoveryEnabled ? GameplaySettings.FatigueRecoveryMinutesPerEnergy : 0 });
        if (current is null || current.effects.MaxStamina.Value != -energyPenalty
            || current.effects.Speed.Value != -speedPenalty || current.displayName != name || current.description != description)
        {
            farmer.buffs.Remove(BuffId);
            farmer.applyBuff(new Buff(
                id: BuffId,
                displayName: name,
                description: description,
                duration: Buff.ENDLESS,
                iconTexture: Game1.buffsIcons,
                iconSheetIndex: 7,
                effects: new BuffEffects
                {
                    MaxStamina = { -energyPenalty },
                    Speed = { -speedPenalty }
                }));
        }

        // Lowering the cap cannot grant energy or erase negative exhaustion.
        if (farmer.Stamina > farmer.MaxStamina)
            farmer.Stamina = farmer.MaxStamina;
        if (displayedLevel is { } previous && level > previous)
            Game1.addHUDMessage(new HUDMessage(ModEntry.Instance.Helper.Translation.Get("fatigue.increased", new { level })));
        displayedLevel = level;
    }
}
