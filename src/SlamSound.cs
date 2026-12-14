using System;
using UnityEngine;

namespace ForgemasterCrest;

/// <summary>The Pimpillo's explosion, for when the charged attack lands.</summary>
internal static class SlamSound
{
    private const string ClipName = "explosion_pimpilo";
    private const float Volume = 0.5f;

    private static AudioClip? _clip;

    internal static void Play(Vector3 position)
    {
        if (!_clip)
            return;
        new AudioEvent { Clip = _clip!, Volume = Volume, PitchMin = 0.96f, PitchMax = 1.04f }
            .SpawnAndPlayOneShot(position);
    }

    /// <summary>It's always in memory, because all tools are.</summary>
    internal static void Find()
    {
        if (_clip)
            return;
        _clip = Array.Find(Resources.FindObjectsOfTypeAll<AudioClip>(), clip => clip.name == ClipName);
        if (!_clip)
            ForgemasterCrestPlugin.Log.LogWarning("Couldn't find the Pimpillo's explosion sound.");
    }
}
