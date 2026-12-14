using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using GlobalSettings;
using HarmonyLib;
using UnityEngine;

namespace ForgemasterCrest;

/// <summary>Wispfire Lantern costs no silk on this crest, and Magma Bell recharges faster.</summary>
[HarmonyPatch]
internal static class ToolPatches
{
    private const float MagmaBellCooldown = 3f;

    [HarmonyPatch(typeof(HeroController), nameof(HeroController.TakeSilk), typeof(int), typeof(SilkSpool.SilkTakeSource))]
    [HarmonyPrefix]
    private static bool FreeWisps(SilkSpool.SilkTakeSource source) =>
        source != SilkSpool.SilkTakeSource.Wisp || !Tools.WispfireLantern;

    [HarmonyPatch(typeof(Gameplay), nameof(Gameplay.LavaBellCooldownTime), MethodType.Getter)]
    [HarmonyPostfix]
    private static void ShortenMagmaBellCooldown(ref float __result)
    {
        if (Tools.MagmaBell)
            __result = Mathf.Min(__result, MagmaBellCooldown);
    }
}

/// <summary>Wispfire Lantern normally refuses to work while the spool is empty.</summary>
[HarmonyPatch(typeof(HeroWispLantern))]
internal static class EmptySpoolPatch
{
    // The reference assemblies have no method bodies, so the analyzer can't find the enumerator.
#pragma warning disable HARMONIZE004
    private static MethodBase TargetMethod() => AccessTools.EnumeratorMoveNext(
        AccessTools.Method(typeof(HeroWispLantern), nameof(HeroWispLantern.SpawnWispsRoutine)));
#pragma warning restore HARMONIZE004

    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> AllowEmptySpool(IEnumerable<CodeInstruction> instructions)
    {
        bool found = false;
        string? lastString = null;
        foreach (CodeInstruction instruction in instructions)
        {
            yield return instruction;

            // Silksong Prepatcher turns every "playerData.silk" into "playerData.GetInt("silk")".
            bool readsSilk = instruction.LoadsField(AccessTools.Field(typeof(PlayerData), nameof(PlayerData.silk)))
                || (lastString == nameof(PlayerData.silk) && instruction.operand is MethodInfo { Name: nameof(PlayerData.GetInt) });
            lastString = instruction.opcode == OpCodes.Ldstr ? (string)instruction.operand : null;
            if (!readsSilk)
                continue;
            found = true;
            yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Tools), nameof(Tools.SilkForWisps)));
        }
        if (!found)
            ForgemasterCrestPlugin.Log.LogWarning("Wispfire Lantern will still need a spool that isn't empty.");
    }
}
