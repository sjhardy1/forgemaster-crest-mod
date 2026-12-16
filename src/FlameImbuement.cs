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

    // The game's field has a different name in the version this project compiles against.
    private static readonly FieldInfo? ElementField =
        AccessTools.Field(typeof(HeroNailImbuement), "primaryElement");

    /// <summary>
    /// Attacks already burn without Flintslate, so it makes them bigger as well as stronger.
    /// </summary>
    internal static float SizeMultiplier => FlintslateActive ? Settings.FlintslateSize.Value : 1f;

    /// <summary>How much longer (and wider) Long Needle makes attacks, the same as in the game.</summary>
    internal static float LongNeedleMultiplier =>
        Gameplay.LongNeedleTool.IsEquipped ? Gameplay.LongNeedleMultiplier.x : 1f;

    /// <summary>How much bigger than usual the flames of attacks are, from both tools.</summary>
    internal static float FlameSize => SizeMultiplier * LongNeedleMultiplier;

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

/// <summary>
/// The game clears the colour when an attack gets cancelled, for example by turning around, but the
/// wave can stay visible until the end of its animation. Every attack sets its own colour when it
/// starts, so there's no need to clear it.
/// </summary>
[HarmonyPatch(typeof(NailAttackBase), nameof(NailAttackBase.OnCancelAttack))]
internal static class KeepFlameColourPatch
{
    [HarmonyPrefix]
    private static void Remember(NailAttackBase __instance, out Color? __state) =>
        __state = __instance.slashSprite && __instance.TryGetComponent(out FlameTrail _)
            ? __instance.slashSprite.color
            : null;

    [HarmonyPostfix]
    private static void Restore(NailAttackBase __instance, Color? __state)
    {
        if (__state is { } colour)
            __instance.slashSprite.color = colour;
    }
}
