using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForgemasterCrest;

/// <summary>Closes off the parts of the rooms that don't belong to the chapel.</summary>
internal static class ChapelWall
{
    private const int TerrainLayer = 8;

    /// <summary>Everything in the rooms is at 0, no matter how close to the camera it is.</summary>
    private const int CoverOrder = 10;

    /// <param name="x">Where Hornet can't go any further to the right.</param>
    /// <param name="cover">What hides everything outside.</param>
    /// <param name="face">The side of the wall that can be seen.</param>
    internal static void Add(
        Scene scene, float x, float bottom, float top, ChapelDecor.Piece[] cover, ChapelDecor.Piece[] face)
    {
        foreach (SpriteRenderer renderer in ChapelDecor.Add(scene, Vector2.zero, cover))
            renderer.sortingOrder = CoverOrder;
        foreach (SpriteRenderer renderer in ChapelDecor.Add(scene, Vector2.zero, face))
            renderer.sortingOrder = CoverOrder + 1;

        const float thickness = 4f;
        GameObject wall = new("Chapel Wall") { layer = TerrainLayer };
        SceneManager.MoveGameObjectToScene(wall, scene);
        wall.transform.position = new Vector3(x + thickness / 2f, (bottom + top) / 2f);
        wall.AddComponent<BoxCollider2D>().size = new Vector2(thickness, top - bottom);
    }
}
