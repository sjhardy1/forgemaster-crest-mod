using System;
using System.Collections.Generic;
using GlobalEnums;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ForgemasterCrest;

/// <summary>Replaces the masks in the HUD with bells while the player is shielded.</summary>
internal static class ShieldHud
{
    private static readonly List<ShieldMask> Masks = [];

    private static readonly Dictionary<string, Sprite> Sprites = [];

    internal static Sprite Empty => Load("mask_bell_empty");

    /// <param name="isReinforced">Whether the shield can take a hit without breaking, from Warding Bell.</param>
    /// <param name="glimmer">Frame of the light passing over the bell, from 1, or 0 for none. Like the
    /// masks they replace, lifeblood bells don't have it.</param>
    internal static Sprite Full(bool isLifeblood, bool isReinforced, int glimmer)
    {
        if (isLifeblood)
            return Load(isReinforced ? "mask_bell_blue_gold" : "mask_bell_blue");

        string name = isReinforced ? "mask_bell_gold" : "mask_bell";
        return Load(glimmer > 0 ? $"{name}_glimmer{glimmer}" : name);
    }

    private static Sprite Load(string name)
    {
        if (!Sprites.TryGetValue(name, out Sprite sprite) || !sprite)
            Sprites[name] = sprite = Art.LoadSprite(name, 128, mipmaps: true);
        return sprite;
    }

    internal static void Show()
    {
        Hide(animate: false);
        if (!GameCameras.instance)
            return;

        foreach (PlayMakerFSM fsm in GameCameras.instance.GetComponentsInChildren<PlayMakerFSM>(includeInactive: true))
        {
            bool isLifeblood = fsm.FsmName.StartsWith("blue_health_display", StringComparison.Ordinal);
            if (!isLifeblood && fsm.FsmName != "health_display")
                continue;

            GameObject go = new("Forgemaster Shield") { layer = (int)PhysLayers.UI };
            go.transform.SetParent(fsm.transform, worldPositionStays: false);
            go.transform.localPosition = new Vector3(0f, 0.08f, -0.35f);

            ShieldMask mask = go.AddComponent<ShieldMask>();
            mask.Attach(fsm.gameObject, isLifeblood ? null : fsm.FsmVariables.GetFsmInt("Health Number").Value);
            Masks.Add(mask);
        }
    }

    internal static void Hide(bool animate)
    {
        foreach (ShieldMask mask in Masks)
        {
            if (!mask)
                continue;
            if (animate)
            {
                mask.Dismiss();
                continue;
            }
            // Not left to OnDestroy, which Unity skips if the HUD was hidden the whole time.
            mask.RestoreSprites();
            Object.DestroyImmediate(mask.gameObject);
        }
        Masks.Clear();
    }
}
