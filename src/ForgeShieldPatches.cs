using HarmonyLib;
using HutongGames.PlayMaker;
using Silksong.FsmUtil;

namespace ForgemasterCrest;

[HarmonyPatch(typeof(HeroController))]
internal static class ForgeShieldPatches
{
    /// <summary>
    /// The crest's bind already sets the heal amount to 0, but Plasmium raises it to 1 partway
    /// through the bind.
    /// </summary>
    [HarmonyPatch(nameof(HeroController.Start))]
    [HarmonyPostfix]
    private static void RemoveBindHeal(HeroController __instance)
    {
        PlayMakerFSM bind = __instance.gameObject.GetFsmPreprocessed("Bind")!;
        FsmInt healAmount = bind.GetIntVariable("Heal Amount")!;
        bind.GetState("Heal")!.InsertMethod(0, () =>
        {
            if (ForgemasterCrestPlugin.Crest.IsEquipped)
                healAmount.Value = 0;
        });
    }
}
