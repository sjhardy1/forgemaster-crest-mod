using System.Collections.Generic;
using UnityEngine;

namespace ForgemasterCrest;

/// <summary>Makes fire-coloured versions of vanilla sprites and colours.</summary>
internal static class Recolour
{
    /// <summary>Multiplied with the pale purples and whites of electric effects.</summary>
    internal static readonly Color FireTint = new(1f, 0.55f, 0.18f);

    private const float FireHue = 0.07f;

    private static readonly Dictionary<Sprite, Sprite> Sprites = [];
    private static readonly HashSet<Sprite> Results = [];

    /// <summary>Changes the hue to orange if it's within the range, keeping the brightness.</summary>
    internal static Color Shift(Color colour, float minHue, float maxHue)
    {
        Color.RGBToHSV(colour, out float hue, out float saturation, out float value);
        if (saturation < 0.08f || hue < minHue || hue > maxHue)
            return colour;
        Color shifted = Color.HSVToRGB(FireHue, Mathf.Clamp01(saturation * 1.4f), value);
        shifted.a = colour.a;
        return shifted;
    }

    /// <summary>
    /// The same for a whole sprite. Vanilla sprites are packed into atlases that can't be read
    /// directly, so this copies the sprite's part of the atlas out through the GPU first.
    /// </summary>
    internal static Sprite Shift(Sprite source, float minHue, float maxHue)
    {
        if (!source || Results.Contains(source))
            return source!;
        if (Sprites.TryGetValue(source, out Sprite result) && result)
            return result;

        result = Create(source, minHue, maxHue);
        Sprites[source] = result;
        Results.Add(result);
        return result;
    }

    private static Sprite Create(Sprite source, float minHue, float maxHue)
    {
        Vector2[] vertices = source.vertices;
        Vector2[] uvs = source.uv;
        ushort[] triangles = source.triangles;
        Rect rect = source.rect;
        Vector2 pivot = source.pivot;
        float pixelsPerUnit = source.pixelsPerUnit;

        Vector2 uvMin = uvs[0], uvMax = uvs[0];
        foreach (Vector2 uv in uvs)
        {
            uvMin = Vector2.Min(uvMin, uv);
            uvMax = Vector2.Max(uvMax, uv);
        }
        Vector2 uvSize = uvMax - uvMin;
        Texture2D region = CopyRegion(source.texture, uvMin, uvSize);

        // Redraw the sprite's triangles one by one, because atlases can rotate sprites and
        // place their neighbours inside the same rectangle.
        int width = Mathf.CeilToInt(rect.width), height = Mathf.CeilToInt(rect.height);
        Color[] pixels = new Color[width * height];
        for (int i = 0; i < triangles.Length; i += 3)
        {
            int ia = triangles[i], ib = triangles[i + 1], ic = triangles[i + 2];
            Vector2 a = vertices[ia] * pixelsPerUnit + pivot;
            Vector2 b = vertices[ib] * pixelsPerUnit + pivot;
            Vector2 c = vertices[ic] * pixelsPerUnit + pivot;
            float area = Cross(b - a, c - a);
            if (Mathf.Abs(area) < 0.0001f)
                continue;

            Vector2 min = Vector2.Min(a, Vector2.Min(b, c)), max = Vector2.Max(a, Vector2.Max(b, c));
            for (int y = Mathf.Max(0, (int)min.y); y < Mathf.Min(height, max.y); y++)
            {
                for (int x = Mathf.Max(0, (int)min.x); x < Mathf.Min(width, max.x); x++)
                {
                    Vector2 p = new(x + 0.5f, y + 0.5f);
                    float wb = Cross(p - a, c - a) / area;
                    float wc = Cross(b - a, p - a) / area;
                    float wa = 1f - wb - wc;
                    if (wa < -0.001f || wb < -0.001f || wc < -0.001f)
                        continue;
                    Vector2 uv = wa * uvs[ia] + wb * uvs[ib] + wc * uvs[ic] - uvMin;
                    pixels[y * width + x] = Shift(
                        region.GetPixelBilinear(uv.x / uvSize.x, uv.y / uvSize.y), minHue, maxHue);
                }
            }
        }
        Object.Destroy(region);

        Texture2D tex = new(width, height, TextureFormat.RGBA32, mipChain: false) { wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels(pixels);
        tex.Apply();
        Sprite sprite = Sprite.Create(
            tex, new Rect(0, 0, width, height), new Vector2(pivot.x / width, pivot.y / height), pixelsPerUnit);
        sprite.name = $"{source.name} (Forgemaster)";
        return sprite;
    }

    private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

    /// <summary>A readable copy of part of a texture, which the game's own usually aren't.</summary>
    internal static Texture2D CopyRegion(Texture2D atlas, Vector2 uvMin, Vector2 uvSize)
    {
        int width = Mathf.Max(1, Mathf.RoundToInt(uvSize.x * atlas.width));
        int height = Mathf.Max(1, Mathf.RoundToInt(uvSize.y * atlas.height));
        RenderTexture target = RenderTexture.GetTemporary(
            width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        RenderTexture previous = RenderTexture.active;
        Graphics.Blit(atlas, target, uvSize, uvMin);
        RenderTexture.active = target;
        Texture2D copy = new(width, height, TextureFormat.RGBA32, mipChain: false) { wrapMode = TextureWrapMode.Clamp };
        copy.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        copy.Apply();
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(target);
        return copy;
    }
}
