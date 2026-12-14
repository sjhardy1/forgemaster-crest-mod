using System.Reflection;
using HarmonyLib;

namespace ForgemasterCrest;

/// <summary>Lets the shield absorb damage.</summary>
internal static class ShieldDamagePatch
{
    /// <summary>
    /// Patches a method that only exists in newer versions of the game than the assemblies
    /// this project compiles against, so it has to be looked up by name at runtime.
    /// </summary>
    internal static void Apply(Harmony harmony)
    {
        MethodInfo? target = AccessTools.Method(typeof(HeroController), "ApplyDeepPearl");
        if (target == null)
        {
            ForgemasterCrestPlugin.Log.LogError(
                "HeroController.ApplyDeepPearl is missing, so the shield can't block damage. " +
                "This mod needs version 1.1 or newer of the game.");
            return;
        }
        harmony.Patch(target, prefix: new HarmonyMethod(typeof(ShieldDamagePatch), nameof(BlockDamage)));
    }

    /// <summary>
    /// The game calls this right before health is lost, once it's sure the hit wasn't dodged,
    /// parried or otherwise ignored. With the damage at 0, knockback, invincibility frames and
    /// hazard respawns still happen as normal.
    /// </summary>
    private static bool BlockDamage(ref int damageAmount, ref bool didUse)
    {
        if (!ForgeShield.IsActive || damageAmount <= 0)
            return true;

        damageAmount = 0;
        didUse = false;
        ForgeShield.Block();
        return false;
    }
}
