using System;
using System.Collections.Generic;
using System.Linq;
using GlobalSettings;
using HutongGames.PlayMaker;
using Silksong.FsmUtil;
using TeamCherry.Localization;
using UnityEngine;

namespace ForgemasterCrest;

/// <summary>
/// Volt Filament becomes Torch Filament on this crest. Silk skills are told that Volt Filament
/// isn't equipped, so they use none of their electric effects; the regular ones are set on fire
/// instead. See <see cref="TorchBurn"/> for what it does to enemies.
/// </summary>
internal static class TorchFilament
{
    // Hues of the purples in Volt Filament's icon, without the dark blue metal.
    private const float MinHue = 0.76f, MaxHue = 1f;

    /// <summary>Skill effects that are always part of Hornet.</summary>
    private static readonly string[] HeroEffects =
    [
        "Special Attacks/Sphere Flash", "Special Attacks/Sphere Ball", "Special Attacks/Needle Throw",
        "Special Attacks/Parry Stance Flash", "Special Attacks/Parry Clash Effect", "Special Attacks/Parry Thread",
        "Special Attacks/Parry DashBurst", "Special Attacks/Silk Charge Damager",
        "Special Attacks/Silk Charge DashBurst", "Special Attacks/attack_bomb_cast_antic_thread",
        "Effects/Hornet_finger_blade_cast_silk", "Effects/Silk Charge Particles",
    ];

    /// <summary>Names of the prefabs that skills spawn.</summary>
    private static readonly string[] SpawnedEffects =
    [
        "Weaver Bomb Blast", "Weaver Bomb cast effect", "bomb_cast_sonar", "bomb_cast_ping",
        "Hornet_parry_stab_cross_slash", "Hornet Finger Blade",
    ];

    private static readonly Dictionary<GameObject, bool> IsSkillEffect = [];

    internal static LocalisedString Name { get; } = new($"Mods.{ForgemasterCrestPlugin.Id}", "TORCH_NAME");

    internal static LocalisedString Description { get; } = new($"Mods.{ForgemasterCrestPlugin.Id}", "TORCH_DESC");

    /// <summary>
    /// Whether a tool is Volt Filament and currently turned into Torch Filament, which it is
    /// for as long as the crest is equipped, even if the tool itself isn't.
    /// </summary>
    internal static bool Replaces(ToolBase? tool) =>
        tool is ToolItem item && item == Gameplay.ZapImbuementTool && ForgemasterCrestPlugin.Crest.IsEquipped;

    internal static Sprite Icon(Sprite original)
    {
        try
        {
            return Recolour.Shift(original, MinHue, MaxHue);
        }
        catch (Exception e)
        {
            ForgemasterCrestPlugin.Log.LogError($"Couldn't recolour Volt Filament: {e}");
            return original;
        }
    }

    /// <summary>Runs every time a save is loaded.</summary>
    internal static void Setup(HeroController hc)
    {
        List<GameObject> effects = [];
        foreach (string path in HeroEffects)
        {
            Transform effect = hc.transform.Find(path);
            if (effect)
                effects.Add(effect.gameObject);
            else
                ForgemasterCrestPlugin.Log.LogWarning($"Torch Filament can't find \"{path}\".");
        }

        SharpdartFire.AddTo(hc);

        void Refresh() => effects.ForEach(effect => SkillFire.Refresh(effect));
        EventRegister.GetRegisterGuaranteed(hc.gameObject, "TOOL EQUIPS CHANGED").ReceivedEvent += Refresh;
        Refresh();

        // Created by the state machine itself, so it isn't covered by OnSpawned.
        PlayMakerFSM skills = hc.silkSpecialFSM;
        FsmGameObject[] crossSlashes = skills.FsmVariables.GameObjectVariables
            .Where(variable => variable.Name.Contains("Cross Slash")).ToArray();
        skills.GetState("Parry Cross Slash")?.InsertMethod(0, () => Guarded.Run(() =>
        {
            foreach (FsmGameObject crossSlash in crossSlashes)
                SkillFire.Refresh(crossSlash.Value);
        }, "setting Cross Stitch alight"));
    }

    internal static void OnSpawned(GameObject prefab, GameObject spawned)
    {
        if (!prefab || !spawned)
            return;
        if (!IsSkillEffect.TryGetValue(prefab, out bool isSkillEffect))
        {
            string name = prefab.name;
            isSkillEffect = SpawnedEffects.Any(effect => name.StartsWith(effect, StringComparison.Ordinal))
                // This one belongs to a boss.
                && !name.EndsWith("firstweaver", StringComparison.Ordinal);
            IsSkillEffect[prefab] = isSkillEffect;
        }
        if (!isSkillEffect)
            return;

        string prefabName = prefab.name;
        if (prefabName.StartsWith("Hornet Finger Blade", StringComparison.Ordinal))
            // Several at once that last a while, close to Hornet.
            SkillFire.Refresh(spawned, density: 0.3f, soundChance: 0.35f);
        else if (prefabName.StartsWith("Weaver Bomb", StringComparison.Ordinal)
            || prefabName.StartsWith("bomb_cast", StringComparison.Ordinal))
            // Rune Rage sets off many blasts.
            SkillFire.Refresh(spawned, soundChance: 0.15f);
        else
            SkillFire.Refresh(spawned);
    }
}
