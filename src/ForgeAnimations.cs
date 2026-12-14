using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using WrapMode = tk2dSpriteAnimationClip.WrapMode;

namespace ForgemasterCrest;

/// <summary>
/// Animations assembled out of frames from vanilla crests. The libraries have to exist when
/// the crest is registered, but the vanilla frames are only available once a save is loaded,
/// so <see cref="Fill"/> adds the clips later.
/// </summary>
internal static class ForgeAnimations
{
    // Attack effects. Except for dash attacks, Needleforge expects two trigger frames that
    // turn the hitbox on and off.
    internal const string Wave = "Forge Wave";
    internal const string Jet = "Forge Jet";
    internal const string Pillar = "Forge Pillar";
    internal const string DashLance = "Forge Lance Dash";
    internal const string Plunge = "Forge Plunge";
    internal const string Shockwave = "Forge Shockwave";

    // Hornet's poses during attacks that control her movement.
    internal const string Backflip = "Forge Backflip";
    internal const string SlamAntic = "Forge Slam Antic";
    internal const string SlamFall = "Forge Slam Fall";
    internal const string SlamLand = "Forge Slam Land";

    internal static tk2dSpriteAnimation Effects { get; } = CreateLibrary("Forgemaster Effect Anims");

    internal static tk2dSpriteAnimation Hornet { get; } = CreateLibrary("Forgemaster Hornet Anims");

    internal static void Fill(tk2dSpriteAnimation hunter, tk2dSpriteAnimation shaman, tk2dSpriteAnimation wanderer)
    {
        SetClips(Effects,
            Clip(Wave, 36, Frames(shaman, "SlashEffect", 2, 3, 4, 5, 6, 7, 8, 9), triggers: [0, 6]),
            // Never seen, it just times the hitbox of FlameJet: slightly longer than the jet
            // takes to reach its full length.
            Clip(Jet, 8f / (Settings.JetTravelTime.Value + 0.047f), Frames(hunter, "DashStabEffect", 0, 1, 2, 3, 4, 5, 6, 6, 6), triggers: [0, 8]),
            Clip(Pillar, 8f / (Settings.PillarTravelTime.Value + 0.047f), Frames(hunter, "DashStabEffect", 0, 1, 2, 3, 4, 5, 6, 6, 6), triggers: [0, 8]),
            Clip(DashLance, 23, Frames(hunter, "DashStabEffect", 0, 1, 2, 3, 4, 5, 6)),
            // Only one trigger, so the hitbox stays on until the slam ends the attack.
            Clip(Plunge, 24, Frames(hunter, "DashStabEffect", 0, 1, 2, 3), triggers: [0], loopStart: 1),
            Clip(Shockwave, 24, Frames(shaman, "SlashEffect Dash", 2, 3, 4, 5, 6, 7, 8, 10), triggers: [0, 6]));

        SetClips(Hornet,
            // This name overrides Hornet's default pose for down attacks.
            Clip("DownSlash", 25, Frames(wanderer, "DownSlash", 0, 1, 2, 3, 4, 5, 6)),
            // A single turn. The vanilla one keeps spinning for as long as Hornet is in the air.
            Clip(Backflip, 8f / Settings.BackflipTime.Value, Frames(hunter, "Sprint Backflip", 0, 1, 3, 5, 7, 9, 15, 17)),
            Clip(SlamAntic, 14, Frames(shaman, "BindCharge Air", 0, 1, 2, 3)),
            Clip(SlamFall, 18, Frames(shaman, "BindCharge Ground Land", 2, 3, 4, 5, 6), loopStart: 0),
            Clip(SlamLand, 12,
                Frames(shaman, "BindCharge Ground Land", 0, 1).Concat(Frames(hunter, "HardLand", 6, 7))));
    }

    private static tk2dSpriteAnimation CreateLibrary(string name)
    {
        GameObject go = new(name);
        Object.DontDestroyOnLoad(go);
        tk2dSpriteAnimation library = go.AddComponent<tk2dSpriteAnimation>();
        library.clips = [];
        return library;
    }

    private static void SetClips(tk2dSpriteAnimation library, params tk2dSpriteAnimationClip[] clips)
    {
        library.clips = clips;
        library.isValid = false;
        library.ValidateLookup();
    }

    private static IEnumerable<tk2dSpriteAnimationFrame> Frames(tk2dSpriteAnimation library, string clip, params int[] indices)
    {
        tk2dSpriteAnimationFrame[] source = library.GetClipByName(clip).frames;
        return indices.Select(i => source[Mathf.Min(i, source.Length - 1)]);
    }

    private static tk2dSpriteAnimationClip Clip(
        string name, float fps, IEnumerable<tk2dSpriteAnimationFrame> frames, int[]? triggers = null, int? loopStart = null)
    {
        return new tk2dSpriteAnimationClip
        {
            name = name,
            fps = fps,
            wrapMode = loopStart == null ? WrapMode.Once : WrapMode.LoopSection,
            loopStart = loopStart ?? 0,
            // Copies, so that the triggers on the vanilla frames aren't changed.
            frames = [.. frames.Select((frame, i) => new tk2dSpriteAnimationFrame
            {
                spriteCollection = frame.spriteCollection,
                spriteId = frame.spriteId,
                triggerEvent = triggers != null && triggers.Contains(i),
            })],
        };
    }
}
