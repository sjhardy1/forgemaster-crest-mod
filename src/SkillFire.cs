using System.Collections.Generic;
using UnityEngine;
using GlobalSettings;

namespace ForgemasterCrest;

/// <summary>
/// Sets one of a silk skill's regular (not electric) effects on fire for as long as Torch
/// Filament is equipped, and puts it out again afterwards.
/// </summary>
internal sealed class SkillFire : MonoBehaviour
{
    private const float FlamesPerSecond = 90f;
    private const float FlameSize = 0.75f;

    /// <summary>
    /// Long skills keep roaring now and then, and skills with many parts don't all do it at once.
    /// </summary>
    private const float SoundInterval = 0.8f, MinSoundGap = 0.25f;

    private static readonly int ColourProperty = Shader.PropertyToID("_Color");
    private static float _lastSound;

    private readonly List<(Material material, Color original)> _materials = [];
    private readonly List<(tk2dSprite sprite, Color original)> _tk2dSprites = [];
    private readonly List<Renderer> _renderers = [];
    private readonly List<Collider2D> _hitboxes = [];
    private readonly List<Bounds> _burning = [];
    private readonly List<(ParticleSystem particles, ParticleSystem.MinMaxGradient original)> _particles = [];

    private float _density = 1f, _soundChance = 1f;
    private bool _hasRolled, _isSilent;

    private bool _isFire;
    private float _pending;
    private float _nextSound;

    /// <param name="density">How many flames it gives off, compared to the usual amount.</param>
    /// <param name="soundChance">
    /// How likely each one is to make sounds at all, for skills that make many of them at once.
    /// </param>
    internal static void Refresh(GameObject target, float density = 1f, float soundChance = 1f)
    {
        if (!target)
            return;
        if (!target.TryGetComponent(out SkillFire fire))
        {
            if (!Tools.TorchFilament)
                return; // never been on fire, so there's nothing to undo
            fire = target.AddComponent<SkillFire>();
            fire.Collect();
        }
        fire._density = density;
        fire._soundChance = soundChance;
        fire.SetFire(Tools.TorchFilament);
    }

    private void Collect()
    {
        foreach (Renderer renderer in GetComponentsInChildren<Renderer>(includeInactive: true))
        {
            // Parts that darken or light up the whole screen.
            if (renderer.name.StartsWith("Vignette", System.StringComparison.Ordinal))
                continue;

            if (renderer.TryGetComponent(out tk2dSprite sprite))
            {
                _tk2dSprites.Add((sprite, sprite.color));
                _renderers.Add(renderer);
            }
            else if (renderer is SpriteRenderer or ParticleSystemRenderer)
            {
                // Through the material, because animations control the renderers' own colours.
                Material material = renderer.material;
                if (material && material.HasProperty(ColourProperty))
                    _materials.Add((material, material.color));
                else if (renderer.TryGetComponent(out ParticleSystem particles))
                    _particles.Add((particles, particles.main.startColor));
                if (renderer is SpriteRenderer && !renderer.name.Contains("Bloom") && !renderer.name.Contains("Rune"))
                    _renderers.Add(renderer);
            }
        }
        foreach (DamageEnemies damager in GetComponentsInChildren<DamageEnemies>(includeInactive: true))
            _hitboxes.AddRange(damager.GetComponents<Collider2D>());
    }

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
        foreach ((ParticleSystem particles, ParticleSystem.MinMaxGradient original) in _particles)
        {
            if (particles)
            {
                ParticleSystem.MainModule main = particles.main;
                main.startColor = isFire ? Tint(original) : original;
            }
        }
    }

    private static ParticleSystem.MinMaxGradient Tint(ParticleSystem.MinMaxGradient colour)
    {
        Color tint = Recolour.FireTint;
        ParticleSystem.MinMaxGradient tinted = colour.mode switch
        {
            ParticleSystemGradientMode.Color => new(colour.color * tint),
            ParticleSystemGradientMode.TwoColors => new(colour.colorMin * tint, colour.colorMax * tint),
            ParticleSystemGradientMode.Gradient => new(Tint(colour.gradient)),
            _ => new(Tint(colour.gradientMin), Tint(colour.gradientMax)),
        };
        tinted.mode = colour.mode;
        return tinted;
    }

    private static Gradient Tint(Gradient gradient)
    {
        GradientColorKey[] keys = gradient.colorKeys;
        for (int i = 0; i < keys.Length; i++)
            keys[i].color *= Recolour.FireTint;
        Gradient tinted = new() { mode = gradient.mode };
        tinted.SetKeys(keys, gradient.alphaKeys);
        return tinted;
    }

    private void OnEnable()
    {
        _nextSound = 0f;
        _hasRolled = false;
    }

    private void OnDestroy()
    {
        foreach ((Material material, _) in _materials)
            Destroy(material);
    }

    private void LateUpdate()
    {
        if (!_isFire)
            return;

        FindBurningParts();
        if (_burning.Count == 0)
            return;

        if (!_hasRolled)
        {
            _hasRolled = true;
            _isSilent = Random.value >= _soundChance;
        }
        if (!_isSilent && Time.time >= _nextSound && Mathf.Abs(Time.time - _lastSound) >= MinSoundGap)
        {
            _lastSound = Time.time;
            _nextSound = Time.time + SoundInterval;
            Effects.FireNail.ExtraSlashAudio.SpawnAndPlayOneShot(transform.position);
        }

        for (_pending += FlamesPerSecond * _density * Time.deltaTime; _pending >= 1f; _pending--)
        {
            // An ellipse, since most of these effects are round.
            Bounds bounds = _burning[Random.Range(0, _burning.Count)];
            Vector2 offset = Vector2.Scale(Random.insideUnitCircle, bounds.extents) * 0.85f;
            FlameFx.Emit(
                (Vector2)bounds.center + offset,
                new Vector2(Random.Range(-1f, 1f), Random.Range(1.5f, 5f)), FlameSize, 0.4f);
        }
    }

    private void FindBurningParts()
    {
        _burning.Clear();
        foreach (Renderer renderer in _renderers)
        {
            if (renderer && renderer.enabled && renderer.gameObject.activeInHierarchy
                && (renderer is not SpriteRenderer sprite || (sprite.sprite && sprite.color.a >= 0.15f)))
            {
                _burning.Add(renderer.bounds);
            }
        }
        foreach (Collider2D hitbox in _hitboxes)
        {
            if (hitbox && hitbox.isActiveAndEnabled)
                _burning.Add(hitbox.bounds);
        }
    }
}
