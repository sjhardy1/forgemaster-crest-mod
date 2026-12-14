using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForgemasterCrest;

/// <summary>
/// The scenery added to the Chapel of the Forgemaster and around its doors. It's all made from
/// sprites that the room has somewhere already.
/// </summary>
internal static class ChapelDecor
{
    /// <param name="sprite">The name of a sprite used in the room, or "solid" for a 1x1 square.</param>
    /// <param name="z">Hornet is at 0. Higher is further back.</param>
    internal readonly struct Piece(
        string sprite, float x, float y, float z, float scaleX, float scaleY, float angle, string colour)
    {
        internal readonly string Sprite = sprite;
        internal readonly Vector3 Position = new(x, y, z);
        internal readonly Vector3 Scale = new(scaleX, scaleY, 1f);
        internal readonly float Angle = angle;
        internal readonly string Colour = colour;
    }

    private const string Solid = "solid";

    internal const string Light = "light_effect_v02";

    /// <summary>The room with the altar. The floor is at y = 29, and the middle at x = 17.5.</summary>
    internal static readonly Piece[] Room =
    [
        // Light behind the altar.
        new("light_effect_v02", 17.5f, 33.6f, 2.6f, 3.4f, 2.4f, 0f, "#FF5A1450"),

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

    /// <summary>Over the door that the room used to have on the right.</summary>
    internal static readonly Piece[] RoomCover =
    [
        new("solid", 81.9f, 34f, 0f, 100f, 80f, 0f, "#000000FF"),
    ];

    internal static readonly Piece[] RoomWall =
    [
        new("dock_steam_door_0000_2", 31.4f, 32.1f, 0f, -0.6f, 0.62f, 0f, "#FFFFFFFF"),
    ];

    /// <summary>Over the rest of the arena's original room, which goes on to the right and below.</summary>
    internal static readonly Piece[] ArenaCover =
    [
        new("solid", 107f, 25f, 0f, 100f, 90f, 0f, "#000000FF"),
        new("solid", 40f, -6.8f, 0f, 140f, 45f, 0f, "#000000FF"),
        new("solid", 55f, 13.5f, 0f, 8f, 7.2f, 0f, "#000000FF"),
    ];

    internal static readonly Piece[] ArenaWall =
    [
        new("brass__0028_dock_arch_side", 56.2f, 21.3f, 0f, -0.55f, 0.62f, 0f, "#FFFFFFFF"),
    ];

    /// <summary>The way into the chapel. From here on, (0, 0) is the floor in the middle of the doorway.</summary>
    internal static readonly Piece[] Entrance =
    [
        new("solid", 0f, 2.15f, 0.9f, 2.3f, 4.3f, 0f, "#050304FF"),
        new("dock_pipe__0012_window_small", 0f, 2.4f, 0.8f, 0.8f, 0.66f, 0f, "#FFFFFFFF"),
        new("dock_pipe__0024_1", -1.7f, 2.2f, 0.7f, 0.6f, 0.66f, 0f, "#FFFFFFFF"),
        new("dock_pipe__0024_1", 1.7f, 2.2f, 0.7f, -0.6f, 0.66f, 0f, "#FFFFFFFF"),
    ];

    /// <summary>Only there while the entrance is open.</summary>
    internal static readonly Piece[] EntranceLight =
    [
        new("light_effect_v02", 0f, 1.6f, 0.87f, 0.9f, 1.1f, 0f, "#FF5A14A0"),
    ];

    /// <summary>One half of the double doors. <see cref="ChapelGate"/> moves them sideways.</summary>
    internal static readonly Piece LeftDoor =
        new("dock_pipe_back_door", -0.48f, 2.15f, 0.84f, 1.4f, 0.91f, 0f, "#FFFFFFFF");

    internal static readonly Piece RightDoor =
        new("dock_pipe_back_door", 0.48f, 2.15f, 0.84f, -1.4f, 0.91f, 0f, "#FFFFFFFF");

    /// <summary>The way from the arena to the altar.</summary>
    internal static readonly Piece[] InnerDoor =
    [
        // Wide enough to end behind the solid parts of the frame.
        new("solid", 0f, 2.15f, 0.9f, 4.5f, 4.3f, 0f, "#050304FF"),
        new("solid", 0f, 4.6f, 0.9f, 3.0f, 0.8f, 0f, "#050304FF"),
        new("light_effect_v02", 0f, 1.6f, 0.87f, 0.8f, 1.0f, 0f, "#FF5A14A0"),
        new("SC_0046_sc_door_smaller", -1.75f, 2.35f, 0.8f, 0.72f, 0.72f, 0f, "#FFFFFFFF"),
        new("SC_0046_sc_door_smaller", 1.75f, 2.35f, 0.8f, -0.72f, 0.72f, 0f, "#FFFFFFFF"),
        new("brass__0029_dock_arch_top_01", 0f, 4.75f, 0.7f, 0.48f, 0.48f, 0f, "#FFFFFFFF"),
    ];

    private static Sprite? _solid;

    /// <summary>Adds scenery to a room, with positions relative to the origin.</summary>
    internal static SpriteRenderer[] Add(Scene scene, Vector2 origin, params Piece[] pieces)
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
        parent.transform.position = origin;
        List<SpriteRenderer> added = [];
        foreach (Piece piece in pieces)
        {
            bool isSolid = piece.Sprite == Solid;
            if (!sources.TryGetValue(isSolid ? "black_fader_moon" : piece.Sprite, out SpriteRenderer source))
            {
                ForgemasterCrestPlugin.Log.LogWarning($"{scene.name} doesn't have the sprite {piece.Sprite}.");
                continue;
            }

            GameObject decor = new(piece.Sprite);
            decor.transform.SetParent(parent.transform, worldPositionStays: false);
            decor.transform.SetLocalPositionAndRotation(piece.Position, Quaternion.Euler(0f, 0f, piece.Angle));
            decor.transform.localScale = piece.Scale;
            SpriteRenderer renderer = decor.AddComponent<SpriteRenderer>();
            renderer.sprite = isSolid ? GetSolid() : source.sprite;
            renderer.sharedMaterial = source.sharedMaterial;
            if (ColorUtility.TryParseHtmlString(piece.Colour, out Color colour))
                renderer.color = colour;
            added.Add(renderer);
        }
        return [.. added];
    }

    private static Sprite GetSolid()
    {
        if (!_solid)
        {
            Texture2D white = Texture2D.whiteTexture;
            _solid = Sprite.Create(
                white, new Rect(0, 0, white.width, white.height), new Vector2(0.5f, 0.5f), white.width);
        }
        return _solid!;
    }
}
