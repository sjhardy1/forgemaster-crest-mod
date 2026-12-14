using System;
using HarmonyLib;
using UnityEngine;

namespace ForgemasterCrest;

/// <summary>
/// The game turns the sparks of fire attacks to face up or diagonally down, because vanilla's up
/// and down attacks aren't rotated themselves. The ones on this crest are, so the sparks already
/// face the right way and shouldn't be turned a second time.
/// </summary>
[HarmonyPatch(typeof(NailAttackBase), nameof(NailAttackBase.OnPlaySlash))]
internal static class SlashSparks
{
    [HarmonyPostfix]
    private static void Straighten(NailAttackBase __instance)
    {
        if (!__instance.isNailImbued || !__instance.nailImbuement || !__instance.nailImbuement.SlashEffect
            || !__instance.TryGetComponent(out FlameTrail _)
            || Quaternion.Angle(__instance.transform.localRotation, Quaternion.identity) < 1f)
        {
            return;
        }

        string name = __instance.nailImbuement.SlashEffect.name;
        foreach (Transform child in __instance.transform)
        {
            if (child.name.StartsWith(name, StringComparison.Ordinal))
                child.localRotation = Quaternion.identity;
        }
    }
}
