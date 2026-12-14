using GlobalSettings;
using HarmonyLib;
using TeamCherry.Localization;
using UnityEngine;

namespace ForgemasterCrest;

[HarmonyPatch]
internal static class TorchPatches
{
    [HarmonyPatch(typeof(ToolItemBasic), nameof(ToolItemBasic.DisplayName), MethodType.Getter)]
    [HarmonyPostfix]
    private static void Rename(ToolItemBasic __instance, ref LocalisedString __result)
    {
        if (TorchFilament.Replaces(__instance))
            __result = TorchFilament.Name;
    }

    [HarmonyPatch(typeof(ToolItemBasic), nameof(ToolItemBasic.Description), MethodType.Getter)]
    [HarmonyPostfix]
    private static void Redescribe(ToolItemBasic __instance, ref LocalisedString __result)
    {
        if (TorchFilament.Replaces(__instance))
            __result = TorchFilament.Description;
    }

    [HarmonyPatch(typeof(ToolItemBasic), nameof(ToolItemBasic.GetInventorySprite))]
    [HarmonyPostfix]
    private static void RecolourIcon(ToolItemBasic __instance, ref Sprite __result)
    {
        if (TorchFilament.Replaces(__instance))
            __result = TorchFilament.Icon(__result);
    }

    [HarmonyPatch(typeof(Gameplay), nameof(Gameplay.ZapDamageTag), MethodType.Getter)]
    [HarmonyPostfix]
    private static void BurnInsteadOfShock(ref DamageTag __result)
    {
        if (Tools.TorchFilament)
            __result = TorchFilament.Burn(__result);
    }

    [HarmonyPatch(typeof(GlobalSettings.Corpse), nameof(GlobalSettings.Corpse.ZapBurnEffect), MethodType.Getter)]
    [HarmonyPostfix]
    private static void BurnCorpses(ref ParticleEffectsLerpEmission __result)
    {
        if (Tools.TorchFilament)
            __result = GlobalSettings.Corpse.FireBurnEffect;
    }

    /// <summary>The glow around silk skills in the HUD.</summary>
    [HarmonyPatch(typeof(ToolHudIcon), nameof(ToolHudIcon.OnPreUpdateDisplay))]
    [HarmonyPostfix]
    private static void TintHudGlow(ToolHudIcon __instance)
    {
        if (__instance.skillZapIcon && __instance.isZap && Tools.ShowTorchFilament)
            __instance.skillZapIcon.color *= Recolour.FireTint;
    }

    /// <summary>The same glow in the inventory.</summary>
    [HarmonyPatch(typeof(InventoryItemToolBase), nameof(InventoryItemToolBase.UpdateGetIconColour))]
    [HarmonyPostfix]
    private static void TintInventoryGlow(InventoryItemToolBase __instance)
    {
        SpriteRenderer icon = __instance.zapIcon;
        if (icon && icon.sharedMaterial.HasProperty("_Color"))
            icon.material.color = __instance.wasZap && Tools.ShowTorchFilament ? Recolour.FireTint : Color.white;
    }
}

/// <summary>Catches the effects that silk skills take out of the object pool.</summary>
[HarmonyPatch(typeof(ObjectPool))]
internal static class SpawnPatch
{
    /// <summary>All the other overloads end up in this one.</summary>
    [HarmonyPatch(nameof(ObjectPool.Spawn),
        typeof(GameObject), typeof(Transform), typeof(Vector3), typeof(Quaternion), typeof(bool))]
    [HarmonyPostfix]
    private static void Postfix(GameObject prefab, GameObject __result) => TorchFilament.OnSpawned(prefab, __result);
}
