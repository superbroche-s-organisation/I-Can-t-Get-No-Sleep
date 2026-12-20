using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace ICGNS.Tests;

internal static class ClockWarningChecks
{
    internal static void Run(Action<bool, string> check)
    {
        foreach (int time in new[] { 600, 1200, 2350, 2400, 2730, 2800, 2950 })
            check(ClockWarning.NormalizeTime(time) == time, "Valid game-day warning times must remain unchanged.");
        foreach (int time in new[] { 0, 10, 400, 550 })
            check(ClockWarning.NormalizeTime(time) == time + 2400, "Ordinary times after midnight must map to the extended game clock.");
        foreach (int time in new[] { -1, int.MinValue, 660, 2360, 2801, 2955, 2960, 3000, int.MaxValue })
            check(ClockWarning.NormalizeTime(time) == 2800, "Invalid manual times must safely fall back to 4 AM.");
        CheckRenderer(AccessTools.Method(typeof(DayTimeMoneyBox), nameof(DayTimeMoneyBox.draw), new[] { typeof(SpriteBatch) }), check);
    }

    internal static void CheckRenderer(MethodInfo renderer, Action<bool, string> check)
    {
        ModEntry? previous = ModEntry.Instance;
        int previousTime = Game1.timeOfDay;
        Color previousColor = Game1.textColor;
        try
        {
            ModEntry mod = new();
            AccessTools.Field(typeof(ModEntry), "<Instance>k__BackingField").SetValue(null, mod);
            Game1.textColor = new Color(86, 22, 12);
            Func<Color> drawColor = CompileColorComparison(renderer, check);
            Color At(int time) { Game1.timeOfDay = time; return drawColor(); }

            check(At(2400) == Game1.textColor && At(2800) == Game1.textColor && At(2950) == Game1.textColor,
                "A disabled warning must leave the time in its normal color throughout the extended night.");
            mod.Config.EnableClockWarning = true;
            check(At(2750) == Game1.textColor && At(2800) == Color.Red && At(2950) == Color.Red,
                "Enabling the warning must turn the native clock red starting exactly at 4 AM.");
            check(At(600) == Game1.textColor, "Starting the next day must clear the red warning.");
            mod.Config.ClockWarningTime = 2330;
            check(At(2320) == Game1.textColor && At(2330) == Color.Red && At(2400) == Color.Red,
                "A custom evening warning must start before midnight and continue into the night.");
            mod.Config.ClockWarningTime = 430;
            check(At(2820) == Game1.textColor && At(2830) == Color.Red,
                "Custom 04:30 notation must change the threshold immediately, without restarting.");
            mod.Config.ClockWarningTime = 2950;
            check(At(2940) == Game1.textColor && At(2950) == Color.Red,
                "The last available ten-minute interval must be selectable.");
            mod.Config.EnableClockWarning = false;
            check(At(2950) == Game1.textColor, "Unchecking the warning must remove red immediately.");
            mod.Config.EnableMod = false;
            check(At(2350) == Game1.textColor && At(2400) == Color.Red,
                "Disabling the mod must restore vanilla's midnight warning regardless of personal settings.");
            mod.Config.EnableClockWarning = true;
            check(At(2400) == Color.Red, "The master switch must override a custom late warning threshold.");
        }
        finally
        {
            AccessTools.Field(typeof(ModEntry), "<Instance>k__BackingField").SetValue(null, previous);
            Game1.timeOfDay = previousTime;
            Game1.textColor = previousColor;
        }
    }

    private static Func<Color> CompileColorComparison(MethodInfo renderer, Action<bool, string> check)
    {
        // Execute the actual renderer's patched color comparison without loading a
        // save or drawing a full HUD. Harmony separately compiles the full method.
        List<CodeInstruction> original = PatchProcessor.GetOriginalInstructions(renderer).ToList();
        List<CodeInstruction> code = GamePatches.NormalClockColor(PatchProcessor.GetOriginalInstructions(renderer)).ToList();
        MethodInfo red = AccessTools.PropertyGetter(typeof(Color), nameof(Color.Red));
        int redIndex = code.FindIndex(instruction => instruction.Calls(red));
        int threshold = code.FindIndex(instruction => instruction.Calls(AccessTools.Method(typeof(GamePatches), nameof(GamePatches.ClockWarningStartTime))));
        check(code.Count(instruction => instruction.LoadsConstant(2400)) == original.Count(instruction => instruction.LoadsConstant(2400)) - 1,
            "Only the color threshold may change; native AM/PM formatting must remain intact.");
        DynamicMethod method = new("PatchedClockColor", typeof(Color), Type.EmptyTypes, typeof(ClockWarningChecks).Module, true);
        ILGenerator il = method.GetILGenerator();
        Label normal = il.DefineLabel();
        Label warning = il.DefineLabel();
        bool branchToRed = code[redIndex].labels.Contains((Label)code[threshold + 1].operand);
        il.Emit(code[threshold - 1].opcode, (FieldInfo)code[threshold - 1].operand);
        il.Emit(code[threshold].opcode, (MethodInfo)code[threshold].operand);
        il.Emit(code[threshold + 1].opcode, branchToRed ? warning : normal);
        il.Emit(OpCodes.Br, branchToRed ? normal : warning);
        il.MarkLabel(normal);
        il.Emit(OpCodes.Ldsfld, AccessTools.Field(typeof(Game1), nameof(Game1.textColor)));
        il.Emit(OpCodes.Ret);
        il.MarkLabel(warning);
        il.Emit(OpCodes.Call, red);
        il.Emit(OpCodes.Ret);
        return (Func<Color>)method.CreateDelegate(typeof(Func<Color>));
    }
}
