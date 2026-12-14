using System;
using System.Collections.Generic;
using GlobalEnums;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ForgemasterCrest;

/// <summary>Replaces the masks in the HUD with steel shields while the player is shielded.</summary>
internal static class ShieldHud
{
    private static readonly List<ShieldMask> Masks = [];

    private static Sprite? _full, _empty;

    internal static Sprite Full => _full ? _full! : _full = Art.LoadSprite("mask_shield", 128);

    internal static Sprite Empty => _empty ? _empty! : _empty = Art.LoadSprite("mask_shield_empty", 128);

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
