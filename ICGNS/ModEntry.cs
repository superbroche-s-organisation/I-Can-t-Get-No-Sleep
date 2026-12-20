using HarmonyLib;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Objects;
using StardewValley.Tools;
using Microsoft.Xna.Framework.Graphics;

namespace ICGNS;

public sealed class ModEntry : Mod
{
    internal static ModEntry Instance { get; private set; } = null!;
    internal PerScreen<MorningState> State { get; } = new(() => new MorningState());
    internal PerScreen<Fatigue> Fatigue { get; } = new(() => new Fatigue());
    internal ModConfig Config { get; private set; } = new();

    public override void Entry(IModHelper helper)
    {
        Instance = this;
        Config = helper.ReadConfig<ModConfig>();
        Harmony harmony = new(ModManifest.UniqueID);
        try
        {
            ApplyPatches(harmony);
        }
        catch (Exception exception)
        {
            harmony.UnpatchAll(ModManifest.UniqueID);
            Monitor.Log(helper.Translation.Get("patch-error"), LogLevel.Error);
            Monitor.Log(exception.ToString(), LogLevel.Error);
            return;
        }

        helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
        helper.Events.GameLoop.Saving += OnSaving;
        helper.Events.GameLoop.Saved += OnSaved;
        helper.Events.GameLoop.SaveLoaded += OnSaveLoaded;
        helper.Events.GameLoop.DayStarted += OnDayStarted;
        helper.Events.GameLoop.TimeChanged += (_, _) => Fatigue.Value.Refresh();
        helper.Events.GameLoop.GameLaunched += (_, _) =>
        {
            IntegrateTimeDisplay(harmony);
            ConfigMenuIntegration.Register(helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu"),
                ModManifest, () => Config, () => { Config = new ModConfig(); ApplyGameplaySettings(); },
                () => { helper.WriteConfig(Config); ApplyGameplaySettings(); },
                key => helper.Translation.Get(key).ToString(), ApplyGameplaySettings);
        };
        helper.Events.GameLoop.ReturnedToTitle += (_, _) =>
        {
            foreach (var screen in State.GetActiveValues())
                screen.Value.Presentation.Dispose();
            State.ResetAllScreens();
            Fatigue.ResetAllScreens();
            LateNightPathfinding.Reset();
        };
        helper.Events.Multiplayer.PeerConnected += (_, _) => Monitor.Log(helper.Translation.Get("multiplayer"), LogLevel.Info);
        helper.Events.Player.Warped += (_, _) => LateNightPathfinding.Reset();
    }

    private void ApplyGameplaySettings()
    {
        GameplaySettings.Publish(Config);
        if (Context.IsWorldReady)
            Fatigue.Value.Refresh();
    }

    private static HarmonyMethod Patch(string name) => new(typeof(GamePatches), name);

    internal static void ApplyPatches(Harmony harmony)
    {
        harmony.Patch(GamePatches.FindClockBody(), transpiler: Patch(nameof(GamePatches.ExtendClock)));
        harmony.Patch(AccessTools.Method(typeof(Game1), nameof(Game1.UpdateOther)), transpiler: Patch(nameof(GamePatches.RemoveTimedPassOut)));
        harmony.Patch(AccessTools.Method(typeof(Game1), nameof(Game1.NewDay)),
            prefix: Patch(nameof(GamePatches.BeforeNewDay)), postfix: Patch(nameof(GamePatches.AfterNewDay)));
        harmony.Patch(AccessTools.Method(typeof(Farmer), nameof(Farmer.Update)), transpiler: Patch(nameof(GamePatches.KeepCombatDefeat)));
        harmony.Patch(AccessTools.Method(typeof(FishingRod), nameof(FishingRod.DoFunction)), transpiler: Patch(nameof(GamePatches.KeepPondFishing)));
        harmony.Patch(AccessTools.Method(typeof(Farmer), nameof(Farmer.passOutFromTired)), prefix: Patch(nameof(GamePatches.RecordPassOut)));
        harmony.Patch(AccessTools.Method(typeof(Farmer), nameof(Farmer.doneEating)),
            transpiler: Patch(nameof(GamePatches.RecoverFatigueFromFood)));
        harmony.Patch(AccessTools.EnumeratorMoveNext(AccessTools.Method(typeof(Game1), "_newDayAfterFade")),
            transpiler: Patch(nameof(GamePatches.ChangeSettlement)));
        harmony.Patch(AccessTools.Method(typeof(Farmer), nameof(Farmer.dayupdate)),
            prefix: Patch(nameof(GamePatches.PreserveEnergyBeforeDayUpdate)), postfix: Patch(nameof(GamePatches.PreserveEnergyAfterDayUpdate)));
        harmony.Patch(AccessTools.Method(typeof(GameLocation), nameof(GameLocation.CanWakeUpHere)), prefix: Patch(nameof(GamePatches.AllowAwakeLocation)));
        harmony.Patch(AccessTools.Method(typeof(BedFurniture), nameof(BedFurniture.ApplyWakeUpPosition)), prefix: Patch(nameof(GamePatches.BeforeWakeUp)));
        harmony.Patch(AccessTools.Method(typeof(DayTimeMoneyBox), nameof(DayTimeMoneyBox.draw), new[] { typeof(SpriteBatch) }),
            prefix: Patch(nameof(GamePatches.BeforeClockDraw)), transpiler: Patch(nameof(GamePatches.NormalClockColor)));
        harmony.Patch(AccessTools.Method(typeof(Game1), nameof(Game1.UpdateGameClock)),
            postfix: new HarmonyMethod(typeof(Sunrise), nameof(Sunrise.AfterClockUpdate)));
        harmony.Patch(AccessTools.Method(typeof(Game1), "_draw"), prefix: Patch(nameof(GamePatches.DrawAwakeTransition)));
        harmony.Patch(AccessTools.Method(typeof(Game1), nameof(Game1.ShouldDrawOnBuffer)),
            postfix: Patch(nameof(GamePatches.KeepDawnOnBuffer)));
        harmony.Patch(AccessTools.Method(typeof(Game1), nameof(Game1.playMorningSong)),
            prefix: new HarmonyMethod(typeof(MorningMusic), nameof(MorningMusic.BeforePlayMorningSong)));
        harmony.Patch(AccessTools.Method(typeof(Game1), "drawHUD"),
            postfix: new HarmonyMethod(typeof(FatigueBar), nameof(FatigueBar.AfterDrawHud)));
        harmony.Patch(AccessTools.Method(typeof(StardewValley.Pathfinding.PathFindController), "findPath"),
            prefix: new HarmonyMethod(typeof(LateNightPathfinding), nameof(LateNightPathfinding.BeforeFindPath)),
            postfix: new HarmonyMethod(typeof(LateNightPathfinding), nameof(LateNightPathfinding.AfterFindPath)));
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (Context.IsWorldReady)
            GamePatches.ResumePendingSleep();
        // Also react to config and food/Stardrop changes while the clock is paused.
        if (e.IsMultipleOf(60))
            Fatigue.Value.Refresh();
        // DayStarted can occur when the save menu closes, before the native morning fade finishes.
        // Keep the scene visible until the fade callback has completed to avoid a final black flash.
        if (State.Value.DayHasStarted && State.Value.CanFinishPresentation(Game1.globalFade, Game1.fadeToBlackAlpha, Game1.newDay))
        {
            State.Value.Presentation.Dispose();
            State.Value = new MorningState();
        }
        if (!GameplaySettings.Enabled || !Context.IsWorldReady || Game1.timeOfDay < 3000 || Game1.newDay || State.Value.DawnStarted
            || Game1.player.passedOut || Game1.player.timeWentToBed.Value > 0 || Game1.eventUp
            || Game1.locationRequest is not null || Game1.currentMinigame is not null || Game1.killScreen
            || Game1.player.FarmerSprite.isPassingOut())
            return;

        Farmer farmer = Game1.player;
        PrepareLocalNight();
        farmer.mount?.dismount();
        if (farmer.IsSitting())
            farmer.StopSitting(animate: false);
        farmer.completelyStopAnimatingOrDoingAction();
        if (Game1.activeClickableMenu is not null)
        {
            Game1.activeClickableMenu.emergencyShutDown();
            Game1.exitActiveMenu();
        }
        farmer.lastSleepLocation.Value = farmer.currentLocation.NameOrUniqueName;
        farmer.lastSleepPoint.Value = farmer.TilePoint;
        farmer.CanMove = false;
        // This flag activates the native day/save fade without invoking the costly pass-out/rescue routines.
        farmer.passedOut = true;
        Monitor.Log("6 h : passage au lendemain sans sommeil.", LogLevel.Trace);
        if (Game1.IsMultiplayer)
            Game1.activeClickableMenu = new ReadyCheckDialog("sleep", allowCancel: false, _ => BeginAwakeNewDay(State.Value.UseShippingScreen));
        else
            BeginAwakeNewDay(State.Value.UseShippingScreen);
    }

    internal void PrepareLocalNight()
    {
        MorningState state = State.Value;
        if (state.NightPrepared)
            return;
        state.UseShippingScreen = GameplaySettings.SellAt6AM;
        state.PrepareNight(Game1.player, Game1.Date.TotalDays, GameplaySettings.Enabled);
        if (!state.DawnStarted)
            return;
        try
        {
            if (!state.UseShippingScreen)
                state.Presentation.Capture(Game1.game1);
        }
        catch (Exception exception)
        {
            Monitor.Log($"Impossible de conserver la scène à 6 h ; transition native utilisée. {exception.Message}", LogLevel.Warn);
        }
    }

    internal static void BeginAwakeNewDay(bool useShippingScreen)
    {
        if (!useShippingScreen)
        {
            Game1.NewDay(0f);
            return;
        }
        // Ask vanilla for the gradual bed fade instead of its instant pass-out
        // fade. This temporary flag never records sleep or moves the player.
        Farmer farmer = Game1.player;
        bool wasInBed = farmer.isInBed.Value;
        farmer.passedOut = false;
        farmer.isInBed.Value = true;
        try { Game1.NewDay(0f); }
        finally { farmer.isInBed.Value = wasInBed; }
    }

    private void OnSaving(object? sender, SavingEventArgs e)
    {
        if (Context.IsMainPlayer)
            ShippingStorage.StoreBeforeSave();
    }

    private void OnSaved(object? sender, SavedEventArgs e)
    {
        if (Context.IsMainPlayer)
            ShippingStorage.RestoreAfterSaveOrLoad();
    }

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        GameplaySettings.Publish(Config);
        LateNightPathfinding.Reset();
        SaveDataMigration.MigrateFarmerData(Game1.player);
        Game1.player.modData.Remove(SalePolicy.PassOutDayKey);
        if (Context.IsMainPlayer)
            ShippingStorage.RestoreAfterSaveOrLoad();
        if (GameplaySettings.Enabled)
            MorningState.ApplyPosition(Game1.player, loadingSave: true);
        Fatigue.Value.OnLoaded();
        if (Context.IsMultiplayer)
            Monitor.Log(Helper.Translation.Get("multiplayer"), LogLevel.Info);
    }

    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        GameplaySettings.Publish(Config);
        LateNightPathfinding.Reset();
        Game1.player.modData.Remove(SalePolicy.PassOutDayKey);
        if (Context.IsMainPlayer)
            ShippingStorage.RestoreAfterSaveOrLoad();
        if (State.Value.DawnStarted)
        {
            Game1.addHUDMessage(new HUDMessage(Helper.Translation.Get("dawn"), HUDMessage.newQuest_type));
            State.Value.DayHasStarted = true;
        }
        else
        {
            State.Value.Presentation.Dispose();
            State.Value = new MorningState();
        }
        // The awake-transition guard can now refresh both the buff and its HUD
        // snapshot before the first playable frame of the new day.
        Fatigue.Value.Refresh();
    }

    private void IntegrateTimeDisplay(Harmony harmony)
    {
        // ItsStardewTime redraws the clock after vanilla, so apply the same color rule to its renderer.
        const string name = "ItsStardewTime.Patches.TimeDisplayPatches.DayTimeMoneyBoxPatches";
        Type? type = AppDomain.CurrentDomain.GetAssemblies().Select(assembly => assembly.GetType(name)).FirstOrDefault(type => type is not null);
        if (type is null)
            return;
        try
        {
            harmony.Patch(AccessTools.Method(type, "HandleClock"), transpiler: Patch(nameof(GamePatches.NormalClockColor)));
        }
        catch (Exception exception)
        {
            Monitor.Log($"Impossible d'adapter l'affichage de l'horloge ItsStardewTime : {exception.Message}", LogLevel.Warn);
        }
    }
}
