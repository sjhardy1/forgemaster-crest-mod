using HarmonyLib;

namespace ForgemasterCrest;

/// <summary>
/// Cold builds up more slowly with the crest, by as much as with Flintslate. The two stack,
/// the same way as vanilla's own sources of warmth.
/// </summary>
[HarmonyPatch(typeof(HeroController), nameof(HeroController.GetTotalFrostSpeed))]
internal static class ColdResistance
{
    private const float Multiplier = 0.7f;

    [HarmonyPostfix]
    private static void SlowCold(ref float __result)
    {
        // Negative near sources of heat, which should still warm Hornet up at full speed.
        if (__result > 0f && ForgemasterCrestPlugin.Crest.IsEquipped)
            __result *= Multiplier;
    }
}
