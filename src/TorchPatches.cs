using GlobalSettings;
using HarmonyLib;
using HutongGames.PlayMaker.Actions;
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

    /// <summary>State machines ask this before using electric effects.</summary>
    [HarmonyPatch(typeof(CheckIfToolEquipped), nameof(CheckIfToolEquipped.IsTrue), MethodType.Getter)]
    [HarmonyPostfix]
    private static void HideFromStateMachines(CheckIfToolEquipped __instance, ref bool __result)
    {
        if (__result && TorchFilament.Replaces(__instance.Tool.Value as ToolItem))
            __result = false;
    }

    /// <summary>The equivalent for effects that aren't controlled by a state machine.</summary>
    [HarmonyPatch(typeof(ToolEquipChecker), nameof(ToolEquipChecker.SendEvents))]
    [HarmonyPrefix]
    private static void HideFromCheckers(ToolEquipChecker __instance, ref bool isEquipped)
    {
        if (isEquipped && TorchFilament.Replaces(__instance.tool))
            isEquipped = false;
    }

    /// <summary>The glow around silk skills in the HUD.</summary>
    [HarmonyPatch(typeof(ToolHudIcon), nameof(ToolHudIcon.OnPreUpdateDisplay))]
    [HarmonyPostfix]
    private static void TintHudGlow(ToolHudIcon __instance)
    {
        if (__instance.skillZapIcon && __instance.isZap && Tools.ShowTorchFilament)
            __instance.skillZapIcon.color *= Recolour.FireTint;
    }

    /// <summary>Equipping a silk skill in the inventory sets it on fire too.</summary>
    [HarmonyPatch(typeof(InventoryItemToolBase), nameof(InventoryItemToolBase.UpdateGetIconColour))]
    [HarmonyPrefix]
    private static void SwapEquipEffect(InventoryItemToolBase __instance)
    {
        if (__instance.zapEquipEffect)
            EquipFlames.Configure(__instance.zapEquipEffect, Tools.ShowTorchFilament);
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
