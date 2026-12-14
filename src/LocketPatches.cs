using HarmonyLib;

namespace ForgemasterCrest;

/// <summary>Puts the extra memory lockets on sale. See <see cref="Lockets"/>.</summary>
[HarmonyPatch]
internal static class LocketPatches
{
    [HarmonyPatch(typeof(ShopOwner), nameof(ShopOwner.Stock), MethodType.Getter)]
    [HarmonyPostfix]
    private static void Stock(ShopOwner __instance, ref ShopItem[] __result)
    {
        if (__instance.stockList)
            __result = Lockets.AddTo(__instance.stockList.name, __result);
    }

    [HarmonyPatch(typeof(ShopItem), nameof(ShopItem.IsPurchased), MethodType.Getter)]
    [HarmonyPostfix]
    private static void IsPurchased(ShopItem __instance, ref bool __result) =>
        __result |= Lockets.IsBought(__instance);

    /// <summary>Merchants mention having nothing left once only their endless items remain.</summary>
    [HarmonyPatch(typeof(ShopItem), nameof(ShopItem.IsAvailableNotInfinite), MethodType.Getter)]
    [HarmonyPostfix]
    private static void IsAvailableNotInfinite(ShopItem __instance, ref bool __result) =>
        __result |= Lockets.IsLocket(__instance) && __instance.IsAvailable;

    [HarmonyPatch(typeof(ShopItem), nameof(ShopItem.SetPurchased))]
    [HarmonyPrefix]
    private static void SetPurchased(ShopItem __instance) => Lockets.MarkBought(__instance);
}
