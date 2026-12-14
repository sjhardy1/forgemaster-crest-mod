using System.IO;
using System.Reflection;
using UnityEngine;

namespace ForgemasterCrest;

/// <summary>Loads the PNGs in Assets/, which are embedded in the DLL.</summary>
internal static class Art
{
    internal static Texture2D LoadTexture(string name)
    {
        using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream($"{name}.png")
            ?? throw new FileNotFoundException($"Embedded image {name}.png is missing.");
        using MemoryStream bytes = new();
        stream.CopyTo(bytes);

        Texture2D tex = new(2, 2, TextureFormat.RGBA32, mipChain: false)
        {
            name = name,
            wrapMode = TextureWrapMode.Clamp,
        };
        tex.LoadImage(bytes.ToArray());
        return tex;
    }

    internal static Sprite LoadSprite(string name, float pixelsPerUnit)
    {
        Texture2D tex = LoadTexture(name);
        Sprite sprite = Sprite.Create(
            tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), pixelsPerUnit);
        sprite.name = name;
        return sprite;
    }
}
