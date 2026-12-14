using GlobalSettings;
using HarmonyLib;

namespace ForgemasterCrest;

/// <summary>
/// With Torch Filament, silk skills set enemies on fire with a single hit instead of shocking
/// them. It's the same burn that needle attacks cause after a few hits.
/// </summary>
[HarmonyPatch]
internal static class TorchBurn
{
    [HarmonyPatch(typeof(DamageEnemies), nameof(DamageEnemies.ZapDamageTicks), MethodType.Getter)]
    [HarmonyPostfix]
    private static void RemoveShock(ref int __result)
    {
        if (__result > 0 && Tools.TorchFilament)
            __result = 0;
    }

    /// <summary>Makes enemies that are killed by a skill go up in flames.</summary>
    [HarmonyPatch(typeof(HealthManager), nameof(HealthManager.Hit))]
    [HarmonyPrefix]
    private static void MarkAsFire(ref HitInstance hitInstance)
    {
        if (Tools.IsTorchHit(hitInstance))
            hitInstance.NailElement = NailElements.Fire;
    }

    /// <summary>The game calls this for every enemy that was hurt, imbued or not.</summary>
    [HarmonyPatch(typeof(DamageEnemies), nameof(DamageEnemies.DoEnemyDamageNailImbuement))]
    [HarmonyPostfix]
    private static void Ignite(HealthManager healthManager, HitInstance hitInstance)
    {
        HitInstance burn = hitInstance;
        if (!healthManager || !Tools.IsTorchHit(burn))
            return;

        NailImbuementConfig fire = Effects.FireNail;
        // Igniting an enemy again restarts the burn. Skills that hit very quickly would restart
        // it before it ever did any damage, so only their first hit does that.
        if (!burn.IsFirstHit && healthManager.runningSingleLagHits.ContainsKey(fire.LagHits.DamageType))
            return;

        burn.NailElement = NailElements.Fire;
        if (fire.StartHitEffect)
            fire.StartHitEffect.SpawnEffects(healthManager.transform, healthManager.EffectOrigin, burn);
        healthManager.DoLagHits(fire.LagHits, burn);
    }
}
