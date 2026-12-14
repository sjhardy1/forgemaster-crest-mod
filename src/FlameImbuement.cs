using System.Reflection;
using GlobalSettings;
using HarmonyLib;
using UnityEngine;

namespace ForgemasterCrest;

/// <summary>
/// Permanently applies the game's own fire imbuement (the one Flintslate grants) to the
/// crest's attacks, so burning enemies follows exactly the vanilla rules: a burn starts
/// after 3-4 hits on the same enemy, or 2-5 on a lucky roll.
/// </summary>
internal static class FlameImbuement
{
    private static readonly Color EmberTint = new(1f, 0.6f, 0.25f);

    private const float FlintslateSize = 1.35f;

    // The game's field has a different name in the version this project compiles against.
    private static readonly FieldInfo? ElementField =
        AccessTools.Field(typeof(HeroNailImbuement), "primaryElement");

    /// <summary>
    /// Attacks already burn without Flintslate, so it makes them bigger as well as stronger.
    /// </summary>
    internal static float SizeMultiplier => FlintslateActive ? FlintslateSize : 1f;

    private static bool FlintslateActive
    {
        get
        {
            HeroNailImbuement imbuement = HeroController.instance.NailImbuement;
            return imbuement.imbuementTimeLeft > 0f && ElementField?.GetValue(imbuement) is NailElements.Fire;
        }
    }

    /// <summary>
    /// Must run each time an attack starts, because the game clears imbuements whenever
    /// an attack ends.
    /// </summary>
    internal static void Apply(NailAttackBase attack)
    {
        DamageEnemies damager = attack.EnemyDamager;

        // While Flintslate or a poison is active, the game has already applied it.
        if (HeroController.instance.NailImbuement.imbuementTimeLeft > 0f)
        {
            damager.DamageMultiplier = 1f;
            return;
        }

        NailImbuementConfig fire = Effects.FireNail;
        attack.SetNailImbuement(fire, NailElements.Fire);

        // Flintslate also multiplies needle damage by 1.5. Having that all the time would
        // make the crest unbalanced and Flintslate pointless, so take the bonus back out.
        // The game adds damage bonuses together instead of multiplying them.
        damager.DamageMultiplier = 2f - fire.NailDamageMultiplier;

        if (attack.TryGetComponent(out tk2dSprite sprite))
            sprite.color = EmberTint;
    }
}
