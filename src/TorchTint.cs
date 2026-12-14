using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ForgemasterCrest;

/// <summary>
/// Turns one of Volt Filament's electric effects into a fiery one for as long as it's Torch
/// Filament, and back again afterwards.
/// </summary>
internal sealed class TorchTint : MonoBehaviour
{
    private const float FlamesPerSecond = 50f;

    private static readonly int ColourProperty = Shader.PropertyToID("_Color");

    private readonly List<(Material material, Color original)> _materials = [];
    private readonly List<(tk2dSprite sprite, Color original)> _tk2dSprites = [];
    private readonly List<AudioSource> _crackles = [];
    private readonly List<Renderer> _flameSources = [];

    private bool _isFire;
    private float _pending;

    internal static void Refresh(GameObject target)
    {
        if (!target)
            return;
        if (!target.TryGetComponent(out TorchTint tint))
        {
            if (!Tools.TorchFilament)
                return; // never been on fire, so there's nothing to undo
            tint = target.AddComponent<TorchTint>();
            tint.Collect();
        }
        tint.SetFire(Tools.TorchFilament);
    }

    private void Collect()
    {
        foreach (Renderer renderer in GetComponentsInChildren<Renderer>(includeInactive: true))
        {
            // Parts that are Hornet herself, or that darken the screen.
            if (Contains(renderer, "character") || Contains(renderer, "Vignette"))
                continue;

            if (renderer.TryGetComponent(out tk2dSprite sprite))
            {
                _tk2dSprites.Add((sprite, sprite.color));
                _flameSources.Add(renderer);
            }
            else if (renderer is SpriteRenderer or ParticleSystemRenderer)
            {
                // Through the material, because animations control the renderers' own colours.
                Material material = renderer.material;
                if (material && material.HasProperty(ColourProperty))
                    _materials.Add((material, material.color));
                if (renderer is SpriteRenderer && !Contains(renderer, "Bloom"))
                    _flameSources.Add(renderer);
            }
        }

        foreach (AudioSource audio in GetComponentsInChildren<AudioSource>(includeInactive: true))
        {
            if (Contains(audio, "zap"))
                _crackles.Add(audio);
        }
    }

    private static bool Contains(Component component, string text) =>
        component.name.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0;

    private void SetFire(bool isFire)
    {
        _isFire = isFire;
        foreach ((Material material, Color original) in _materials)
        {
            if (material)
                material.color = isFire ? original * Recolour.FireTint : original;
        }
        foreach ((tk2dSprite sprite, Color original) in _tk2dSprites)
        {
            if (sprite)
                sprite.color = isFire ? original * Recolour.FireTint : original;
        }
        foreach (AudioSource audio in _crackles)
        {
            if (audio)
                audio.mute = isFire;
        }
    }

    private void OnDestroy()
    {
        foreach ((Material material, _) in _materials)
            Destroy(material);
    }

    private void LateUpdate()
    {
        if (!_isFire || _flameSources.Count == 0)
            return;

        for (_pending += FlamesPerSecond * Time.deltaTime; _pending >= 1f; _pending--)
        {
            Renderer source = _flameSources[Random.Range(0, _flameSources.Count)];
            if (!source || !source.enabled || !source.gameObject.activeInHierarchy
                || (source is SpriteRenderer sprite && sprite.color.a < 0.15f))
            {
                continue;
            }
            // An ellipse, since most of these effects are round.
            Bounds bounds = source.bounds;
            Vector2 offset = Vector2.Scale(Random.insideUnitCircle, bounds.extents) * 0.85f;
            FlameFx.Emit(
                (Vector2)bounds.center + offset,
                new Vector2(Random.Range(-1f, 1f), Random.Range(1f, 4f)), 0.6f, 0.35f);
        }
    }
}
