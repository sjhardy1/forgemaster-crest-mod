using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ForgemasterCrest;

/// <summary>
/// Draws a stream of flame that's attached to an attack, where negative X is its direction. All
/// distances are measured from the attack's position.
/// </summary>
internal sealed class FlamePicture
{
    /// <summary>The picture is wider than the hitbox, because its edges are soft.</summary>
    private const float Width = 1.55f;

    /// <summary>How thin the flame is once it has faded.</summary>
    private const float FadedWidth = 0.3f;

    /// <summary>The white middle would look grey where it's see-through.</summary>
    private static readonly Color StartColour = new(1f, 0.4f, 0.08f);

    /// <summary>How many pieces the soft start is made of. The rest of the flame is another one.</summary>
    private const int SoftPieces = 8;

    private const int Frames = 3;
    private const float FramesPerSecond = 24f;

    private static Material? _material;

    private readonly Vector3[] _vertices = new Vector3[(SoftPieces + 2) * 2];
    private readonly Vector2[] _uvs = new Vector2[(SoftPieces + 2) * 2];
    private readonly Color[] _colours = new Color[(SoftPieces + 2) * 2];
    private readonly Mesh _mesh;
    private readonly MeshRenderer _renderer;
    private readonly Func<float, float> _getStart, _getEnd;

    /// <param name="getStart">Where the flame starts at a distance from its middle.</param>
    /// <param name="getEnd">The same for where it ends.</param>
    internal FlamePicture(
        string name, GameObject attack, HeroController hc, Func<float, float> getStart, Func<float, float> getEnd)
    {
        _getStart = getStart;
        _getEnd = getEnd;
        if (!_material)
            _material = new Material(Shader.Find("Sprites/Default")) { mainTexture = Art.LoadTexture("jet") };

        GameObject go = new(name) { layer = attack.layer };
        go.transform.SetParent(attack.transform, worldPositionStays: false);
        // Behind Hornet.
        go.transform.localPosition = new Vector3(0f, 0f, 0.01f);

        _mesh = new Mesh { name = name };
        _mesh.MarkDynamic();
        _mesh.vertices = _vertices;
        _mesh.uv = _uvs;
        _mesh.colors = _colours;
        int[] triangles = new int[(SoftPieces + 1) * 6];
        for (int piece = 0; piece <= SoftPieces; piece++)
        {
            int corner = piece * 2, i = piece * 6;
            triangles[i] = corner;
            triangles[i + 1] = triangles[i + 4] = corner + 1;
            triangles[i + 2] = triangles[i + 3] = corner + 2;
            triangles[i + 5] = corner + 3;
        }
        _mesh.triangles = triangles;
        go.AddComponent<MeshFilter>().sharedMesh = _mesh;

        _renderer = go.AddComponent<MeshRenderer>();
        _renderer.sharedMaterial = _material;
        _renderer.enabled = false;
        if (hc.TryGetComponent(out MeshRenderer hero))
        {
            _renderer.sortingLayerID = hero.sortingLayerID;
            _renderer.sortingOrder = hero.sortingOrder;
        }
    }

    /// <summary>Where the picture is at the moment.</summary>
    internal Matrix4x4 Place => _renderer.transform.localToWorldMatrix;

    internal void Hide()
    {
        if (_renderer)
            _renderer.enabled = false;
    }

    internal void Destroy() => Object.Destroy(_mesh);

    /// <param name="halfWidth">Half the width of the hitbox.</param>
    /// <param name="tip">How far the flame has got, even if something is in the way.</param>
    /// <param name="length">How far it gets in the end.</param>
    /// <param name="faded">0 while it's burning, 1 once it's gone.</param>
    /// <param name="softStart">How much of the start is tapered and see-through.</param>
    /// <param name="place">Draws the flame there, instead of where the attack is.</param>
    internal void Draw(
        float halfWidth, float tip, float length, float faded, float softStart, Matrix4x4? place = null)
    {
        _renderer.enabled = true;
        int tick = (int)(Time.time * FramesPerSecond);
        float bottom = (float)(tick % Frames) / Frames, top = bottom + 1f / Frames;
        if (tick / Frames % 2 == 1)
            (bottom, top) = (top, bottom);

        // Thins quickly at first, while it's still bright.
        halfWidth *= Width * Mathf.Lerp(FadedWidth, 1f, (1f - faded) * (1f - faded));
        float alpha = 1f - faded * faded;
        for (int i = 0; i < _vertices.Length; i++)
        {
            int column = i / 2;
            bool upper = i % 2 == 0;
            // 0 at the very start of the flame, 1 where it has its full width.
            float along = Mathf.Min((float)column / SoftPieces, 1f);
            float y = halfWidth * Mathf.Sqrt(along * (2f - along)) * (upper ? 1f : -1f);
            float end = _getEnd(y);
            float distance = column > SoftPieces ? end : Mathf.Min(_getStart(y) + along * softStart, end);

            _vertices[i] = new Vector3(-distance, y);
            if (place is { } matrix)
                _vertices[i] = _renderer.transform.InverseTransformPoint(matrix.MultiplyPoint3x4(_vertices[i]));
            Color colour = Color.Lerp(StartColour, Color.white, along);
            colour.a = alpha * Mathf.SmoothStep(0f, 1f, along);
            _colours[i] = colour;
            // The flames move along with the tip, so they visibly stream out of the start.
            _uvs[i] = new Vector2(1f - (tip - distance) / length, upper ? top : bottom);
        }
        _mesh.vertices = _vertices;
        _mesh.uv = _uvs;
        _mesh.colors = _colours;
        _mesh.RecalculateBounds();
    }
}
