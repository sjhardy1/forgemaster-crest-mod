using System;
using System.Collections.Generic;
using System.Linq;
using GlobalSettings;
using HarmonyLib;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Silksong.FsmUtil;
using TeamCherry.Localization;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ForgemasterCrest;

/// <summary>
/// Volt Filament becomes Torch Filament on this crest: silk skills burn enemies instead of
/// shocking them (for the same damage), and look the part.
/// </summary>
internal static class TorchFilament
{
    // Hues of the purples in Volt Filament's icon, without the dark blue metal.
    private const float MinHue = 0.76f, MaxHue = 1f;

    /// <summary>Names of the prefabs that skills spawn while Volt Filament is equipped.</summary>
    private static readonly string[] SkillEffects =
    [
        "Weaver Bomb Blast Zap", "bomb_cast_sonar_zap", "Hornet_parry_stab_cross_slash_zap", "Hornet Finger Blade",
    ];

    private static readonly Dictionary<GameObject, bool> IsSkillEffect = [];

    private static DamageTag? _burn;

    internal static LocalisedString Name { get; } = new($"Mods.{ForgemasterCrestPlugin.Id}", "TORCH_NAME");

    internal static LocalisedString Description { get; } = new($"Mods.{ForgemasterCrestPlugin.Id}", "TORCH_DESC");

    /// <summary>Whether a tool is Volt Filament and currently turned into Torch Filament.</summary>
    internal static bool Replaces(ToolItem tool) => tool == Gameplay.ZapImbuementTool && Tools.ShowTorchFilament;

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

    /// <summary>A copy of the electric damage over time that looks and counts as fire.</summary>
    internal static DamageTag Burn(DamageTag shock)
    {
        if (_burn)
            return _burn!;

        NailImbuementConfig fire = Effects.FireNail;
        _burn = Object.Instantiate(shock);
        _burn.name = "Forgemaster Burn";
        _burn.specialDamageType = DamageTag.SpecialDamageTypes.None;
        _burn.nailElement = NailElements.Fire;
        _burn.spawnHitEffect = null;
        _burn.flashConfig = fire.LagHits.EnemyHitFlash;
        _burn.corpseBurnEffect = GlobalSettings.Corpse.FireBurnEffect;
        if (fire.LagHits.HitMarkedEffect)
            _burn.tagLoopEffect = fire.LagHits.HitMarkedEffect.gameObject;

        // Newer versions of the game only play sounds from a list, which this method fills from
        // the single sound.
        _burn.startEffect = null;
        _burn.deathBurstEffects = [];
        _burn.hitSound = fire.LagHits.HitSound;
        AccessTools.Method(typeof(DamageTag), "OnValidate")?.Invoke(_burn, null);
        return _burn;
    }

    /// <summary>Runs every time a save is loaded.</summary>
    internal static void Setup(HeroController hc)
    {
        EventRegister.GetRegisterGuaranteed(hc.gameObject, "TOOL EQUIPS CHANGED").ReceivedEvent += () => RefreshHero(hc);
        RefreshHero(hc);

        PlayMakerFSM skills = hc.silkSpecialFSM;
        AudioClip flameSound = Effects.FireNail.ExtraSlashAudio.Clip;
        foreach (FsmState state in skills.FsmStates)
        {
            // Sounds of electricity.
            if (state.Name.Contains("Zap FX"))
            {
                foreach (PlayAudioEvent action in state.Actions.OfType<PlayAudioEvent>().ToArray())
                {
                    Object electricity = action.audioClip.Value;
                    action.InsertMethodBefore(() =>
                        action.audioClip.Value = Tools.TorchFilament ? flameSound : electricity);
                }
            }

            // Purple animations of Hornet. Use the regular ones.
            foreach (ConvertBoolToString action in state.Actions.OfType<ConvertBoolToString>().ToArray())
            {
                if (action.trueString.Value?.EndsWith(" Zap", StringComparison.Ordinal) != true)
                    continue;
                action.InsertMethodAfter(() =>
                {
                    if (Tools.TorchFilament)
                        action.stringVariable.Value = action.falseString.Value;
                });
            }
        }

        // Created by the state machine itself, so it isn't covered by RefreshHero or OnSpawned.
        FsmGameObject crossSlash = skills.FsmVariables.GetFsmGameObject("Parry Cross Slash Zap Animator");
        skills.GetState("Parry Cross Slash")?.InsertMethod(0, () => TorchTint.Refresh(crossSlash.Value));
    }

    internal static void OnSpawned(GameObject prefab, GameObject spawned)
    {
        if (!prefab || !spawned)
            return;
        if (!IsSkillEffect.TryGetValue(prefab, out bool isSkillEffect))
        {
            string name = prefab.name;
            isSkillEffect = SkillEffects.Any(effect => name.StartsWith(effect, StringComparison.Ordinal));
            IsSkillEffect[prefab] = isSkillEffect;
        }
        if (isSkillEffect)
            TorchTint.Refresh(spawned);
    }

    private static void RefreshHero(HeroController hc)
    {
        if (hc)
            RefreshChildren(hc.transform);
    }

    /// <summary>Electric effects that are always part of Hornet have "zap" in their name.</summary>
    private static void RefreshChildren(Transform parent)
    {
        foreach (Transform child in parent)
        {
            if (child.name.IndexOf("zap", StringComparison.OrdinalIgnoreCase) >= 0)
                TorchTint.Refresh(child.gameObject);
            else
                RefreshChildren(child);
        }
    }
}
