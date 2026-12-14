using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForgemasterCrest;

/// <summary>The room with the altar goes dark for good once the crest is taken.</summary>
internal static class ChapelLights
{
    /// <summary>How much of its brightness the room keeps.</summary>
    private const float Dimmed = 0.42f;

    /// <summary>Leaves next to nothing of the glow, so that the coals look burnt out.</summary>
    private static readonly Color Cold = new(0.07f, 0.1f, 0.14f);

    internal static void PutOut(Scene scene)
    {
        foreach (SpriteRenderer renderer in Chapel.InScene<SpriteRenderer>(scene))
        {
            // The other layers have the masks that make up the darkness around Hornet.
            if (!renderer.sprite || renderer.gameObject.layer != 0)
                continue;

            if (renderer.sprite.name == ChapelDecor.Light || Is(renderer.name, "hazey_glower"))
            {
                renderer.enabled = false;
            }
            else
            {
                Color colour = Is(renderer.sprite.name, "lava_rocks_glow") ? Cold : renderer.color * Dimmed;
                colour.a = renderer.color.a;
                renderer.color = colour;
            }
        }
    }

    private static bool Is(string name, string prefix) => name.StartsWith(prefix, StringComparison.Ordinal);
}
