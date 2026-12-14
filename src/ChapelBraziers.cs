using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForgemasterCrest;

/// <summary>The two fires beside the altar, which go out for good once the crest is taken.</summary>
internal static class ChapelBraziers
{
    /// <summary>Leaves next to nothing of the glow, so that the coals look burnt out.</summary>
    private static readonly Color Cold = new(0.07f, 0.1f, 0.14f);

    private static SpriteRenderer[] _coals = [];
    private static SpriteRenderer[] _light = [];

    internal static void Add(Scene scene, bool isLit)
    {
        ChapelDecor.Add(scene, Vector2.zero, ChapelDecor.Braziers);
        _coals = ChapelDecor.Add(scene, Vector2.zero, ChapelDecor.BrazierCoals);
        _light = ChapelDecor.Add(scene, Vector2.zero, ChapelDecor.BrazierLight);
        if (!isLit)
            PutOut();
    }

    internal static void PutOut()
    {
        foreach (SpriteRenderer coals in _coals)
        {
            if (coals)
                coals.color = Cold;
        }
        foreach (SpriteRenderer light in _light)
        {
            if (light)
                light.enabled = false;
        }
    }
}
