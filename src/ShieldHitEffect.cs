using System;
using UnityEngine;

namespace ForgemasterCrest;

/// <summary>
/// An orange copy of the blue flash from Magnetite Dice, which plays when the shield blocks
/// a hit. It's a copy so that the dice themselves keep their own colour.
/// </summary>
internal sealed class ShieldHitEffect : MonoBehaviour
{
    private const float MinBlue = 0.4f, MaxBlue = 0.78f;

    private SpriteRenderer[] _sprites = [];

    internal static GameObject? Create(HeroController hc)
    {
        GameObject original = hc.spawnedLuckyDiceShieldEffect;
        if (!original)
            return null;

        GameObject copy = Instantiate(original, hc.transform);
        copy.name = "Forgemaster Shield Hit";
        copy.SetActive(false);
        copy.transform.localPosition = original.transform.localPosition;
        copy.AddComponent<ShieldHitEffect>().Initialize();
        return copy;
    }

    private void Initialize()
    {
        _sprites = GetComponentsInChildren<SpriteRenderer>(includeInactive: true);
        foreach (ParticleSystem particles in GetComponentsInChildren<ParticleSystem>(includeInactive: true))
        {
            ParticleSystem.MainModule main = particles.main;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.6f, 0.2f), new Color(1f, 0.8f, 0.4f));
        }
    }

    // After the animator, which may set both of these.
    private void LateUpdate()
    {
        foreach (SpriteRenderer sprite in _sprites)
        {
            sprite.color = Recolour.Shift(sprite.color, MinBlue, MaxBlue);
            if (sprite.sprite && sprite.sprite.name.StartsWith("dice_", StringComparison.Ordinal))
                sprite.sprite = Recolour.Shift(sprite.sprite, MinBlue, MaxBlue);
        }
    }
}
