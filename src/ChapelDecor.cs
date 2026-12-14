using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForgemasterCrest;

/// <summary>
/// The scenery added to the Chapel of the Forgemaster and around its door. It's all made from
/// sprites that the room has somewhere already, other than the ones of the crest itself.
/// </summary>
internal static class ChapelDecor
{
    /// <param name="sprite">The name of a sprite used in the room, or of an image in Assets/.</param>
    /// <param name="z">Hornet is at 0. Higher is further back.</param>
    private readonly struct Piece(
        string sprite, float x, float y, float z, float scaleX, float scaleY, float angle, string colour)
    {
        internal readonly string Sprite = sprite;
        internal readonly Vector3 Position = new(x, y, z);
        internal readonly Vector3 Scale = new(scaleX, scaleY, 1f);
        internal readonly float Angle = angle;
        internal readonly string Colour = colour;
    }

    private const string Emblem = "crest_line";
    private const string EmblemGlow = "crest_glow";

    /// <summary>The floor is at y = 29, and the middle of the room at x = 17.5.</summary>
    private static readonly Piece[] Room =
    [
        // The crest's emblem, lit from below.
        new("light_effect_v02", 17.5f, 35.6f, 2.6f, 3.4f, 3.0f, 0f, "#FF5A1466"),
        new("crest_glow", 17.5f, 35.9f, 2.5f, 1.0f, 1.0f, 0f, "#FF6A1EB0"),
        new("crest_line", 17.5f, 35.9f, 2.4f, 1.0f, 1.0f, 0f, "#FFB45AFF"),

        // What the altar stands in front of.
        new("sauna_pipe_0000_1", 17.5f, 30.3f, 1.2f, 1.25f, 0.9f, 0f, "#FFFFFFFF"),

        // Braziers.
        new("dock_fg_pipe_piece_peg", 11.4f, 30.2f, 0.6f, 0.9f, 0.95f, 0f, "#FFFFFFFF"),
        new("lava_rocks_glow_0001_Color-Balance-1", 11.4f, 31.75f, 0.55f, 0.36f, 0.36f, 0f, "#FFFFFFFF"),
        new("light_effect_v02", 11.4f, 32.3f, 0.5f, 1.1f, 1.1f, 0f, "#FF7A2880"),
        new("dock_fg_pipe_piece_peg", 23.6f, 30.2f, 0.6f, 0.9f, 0.95f, 0f, "#FFFFFFFF"),
        new("lava_rocks_glow_0001_Color-Balance-1", 23.6f, 31.75f, 0.55f, -0.36f, 0.36f, 0f, "#FFFFFFFF"),
        new("light_effect_v02", 23.6f, 32.3f, 0.5f, 1.1f, 1.1f, 0f, "#FF7A2880"),
    ];

    /// <summary>The floor is at y = 39, and the doorway at x = <see cref="Chapel.DoorX"/>.</summary>
    private static readonly Piece[] Door =
    [
        new("msk_generic", 8.6f, 41.0f, 0.9f, 1.15f, 2.2f, 0f, "#000000FF"),
        new("light_effect_v02", 8.6f, 40.6f, 0.85f, 0.9f, 1.1f, 0f, "#FF5A14A0"),
        new("dock_pipe__0012_window_small", 8.6f, 41.4f, 0.8f, 0.8f, 0.66f, 0f, "#FFFFFFFF"),
        new("dock_pipe__0024_1", 6.9f, 41.2f, 0.7f, 0.6f, 0.66f, 0f, "#FFFFFFFF"),
        new("dock_pipe__0024_1", 10.3f, 41.2f, 0.7f, -0.6f, 0.66f, 0f, "#FFFFFFFF"),
        new("crest_glow", 8.6f, 44.2f, 0.65f, 0.26f, 0.26f, 0f, "#FF6A1EB0"),
        new("crest_line", 8.6f, 44.2f, 0.6f, 0.26f, 0.26f, 0f, "#FFB45AFF"),
    ];

    internal static void AddToRoom(Scene scene) => Add(scene, Room);

    internal static void AddToDoor(Scene scene) => Add(scene, Door);

    private static void Add(Scene scene, Piece[] pieces)
    {
        Dictionary<string, SpriteRenderer> sources = [];
        foreach (SpriteRenderer renderer in scene.GetRootGameObjects()
                     .SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(includeInactive: true)))
        {
            // Lights are also used to cut holes in the darkness around Hornet, with another layer.
            if (renderer.sprite && renderer.sortingLayerID == 0)
                sources.TryAdd(renderer.sprite.name, renderer);
        }

        GameObject parent = new("Chapel of the Forgemaster Decor");
        SceneManager.MoveGameObjectToScene(parent, scene);
        foreach (Piece piece in pieces)
        {
            bool isCrest = piece.Sprite is Emblem or EmblemGlow;
            if (!sources.TryGetValue(isCrest ? "light_effect_v02" : piece.Sprite, out SpriteRenderer source))
            {
                ForgemasterCrestPlugin.Log.LogWarning($"{scene.name} doesn't have the sprite {piece.Sprite}.");
                continue;
            }

            GameObject decor = new(piece.Sprite);
            decor.transform.SetParent(parent.transform, worldPositionStays: false);
            decor.transform.SetLocalPositionAndRotation(piece.Position, Quaternion.Euler(0f, 0f, piece.Angle));
            decor.transform.localScale = piece.Scale;
            SpriteRenderer added = decor.AddComponent<SpriteRenderer>();
            added.sprite = isCrest ? Sprites.Get(piece.Sprite) : source.sprite;
            added.sharedMaterial = source.sharedMaterial;
            if (ColorUtility.TryParseHtmlString(piece.Colour, out Color colour))
                added.color = colour;
        }
    }

    /// <summary>The crest's sprites, shared with the inventory's once loaded.</summary>
    private static class Sprites
    {
        private static readonly Dictionary<string, Sprite> Loaded = [];

        internal static Sprite Get(string name)
        {
            if (!Loaded.TryGetValue(name, out Sprite sprite) || !sprite)
                Loaded[name] = sprite = Art.LoadSprite(name, 100);
            return sprite;
        }
    }
}
