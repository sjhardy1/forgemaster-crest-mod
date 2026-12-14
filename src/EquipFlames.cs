using System;
using GlobalSettings;
using UnityEngine;

namespace ForgemasterCrest;

/// <summary>
/// Swaps the electric sparks and crackle of equipping a silk skill in the inventory for a burst
/// of flames, while Volt Filament is Torch Filament.
/// </summary>
internal sealed class EquipFlames : MonoBehaviour
{
    private static readonly Color RingColour = new(1f, 0.5f, 0.15f);

    private PlayRandomAudioEvent? _audio;
    private AudioEventRandom _crackle;
    private ParticleSystem[] _sparks = [];
    private ParticleSystem? _ring;
    private ParticleSystem.MinMaxGradient _ringOriginal;
    private GameObject _flames = null!;
    private bool? _isFire;

    /// <summary>Has to run before the effect is activated, since it plays by itself.</summary>
    internal static void Configure(GameObject effect, bool fire)
    {
        if (!effect.TryGetComponent(out EquipFlames flames))
        {
            if (!fire)
                return;
            flames = effect.AddComponent<EquipFlames>();
            flames.Collect();
        }
        flames.SetFire(fire);
    }

    private void Collect()
    {
        _audio = GetComponent<PlayRandomAudioEvent>();
        if (_audio)
            _crackle = _audio!.audioEvent;

        ParticleSystem[] all = GetComponentsInChildren<ParticleSystem>(includeInactive: true);
        _ring = Array.Find(all, particles => particles.name.Contains("ring"));
        if (_ring)
            _ringOriginal = _ring!.main.startColor;
        _sparks = Array.FindAll(all, particles => particles != _ring);
        _flames = FlameFx.CreateMenuBurst(transform, all.Length > 0 ? all[0].GetComponent<Renderer>() : null);
    }

    private void SetFire(bool fire)
    {
        if (_isFire == fire)
            return;
        _isFire = fire;

        // It stays active after it's finished, and would play again when its parts are swapped.
        gameObject.SetActive(false);
        foreach (ParticleSystem sparks in _sparks)
            sparks.gameObject.SetActive(!fire);
        _flames.SetActive(fire);

        if (_ring)
        {
            ParticleSystem.MainModule main = _ring!.main;
            Color colour = RingColour;
            colour.a = _ringOriginal.color.a;
            main.startColor = fire ? new ParticleSystem.MinMaxGradient(colour) : _ringOriginal;
        }
        if (_audio)
        {
            AudioEventRandom sound = _crackle;
            if (fire)
                sound.Clips = [Effects.FireNail.ExtraSlashAudio.Clip];
            _audio!.audioEvent = sound;
        }
    }
}
