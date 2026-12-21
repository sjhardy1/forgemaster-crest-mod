using System;
using HarmonyLib;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Silksong.FsmUtil;

namespace ForgemasterCrest;

/// <summary>
/// Lets Hornet touch hot floors and walls for as long as she likes with Magma Bell. Normally
/// the bell shields her from them for two seconds, then breaks.
/// </summary>
[HarmonyPatch(typeof(PlayMakerFSM), nameof(PlayMakerFSM.Start))]
internal static class HotCoals
{
    private const string ShieldedState = "No Sizzle";
    private const string ImmuneState = "Forgemaster Immune";
    private const string ImmuneEvent = "FORGEMASTER IMMUNE";

    [HarmonyPrefix]
    private static void AddImmunity(PlayMakerFSM __instance)
    {
        // Every hot surface has this component next to its state machine.
        if (!__instance.TryGetComponent(out EnemyCoalBurn _))
            return;
        try
        {
            FsmState? choice = __instance.GetState("Lava Bell?");
            if (choice == null || __instance.GetState(ShieldedState) == null || __instance.GetState(ImmuneState) != null)
                return;

            // The same as the vanilla shielded state, minus everything that ends it apart from
            // stepping off the surface.
            FsmState immune = __instance.CopyState(ShieldedState, ImmuneState);
            immune.RemoveActionsOfType<BoolTest>();
            immune.RemoveActionsOfType<FloatCompare>();
            immune.RemoveActionsOfType<Wait>();

            choice.AddTransition(ImmuneEvent, ImmuneState);
            // Goes after a check for cutscenes.
            choice.InsertMethod(1, () =>
            {
                bool immune = false;
                Guarded.Run(() => immune = Tools.MagmaBell, "checking for Magma Bell");
                if (immune)
                    __instance.SendEvent(ImmuneEvent);
            });
        }
        catch (Exception e)
        {
            ForgemasterCrestPlugin.Log.LogError($"Couldn't make Magma Bell protect from {__instance.name}: {e}");
        }
    }
}
