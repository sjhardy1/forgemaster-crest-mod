using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace ForgemasterCrest;

/// <summary>Loads the PNGs in Assets/, which are embedded in the DLL.</summary>
internal static class Art
{
    /// <param name="mipmaps">
    /// For images drawn at less than about half their size, which would otherwise look jagged.
    /// </param>
    internal static Texture2D LoadTexture(string name, bool mipmaps = false)
    {
        using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream($"{name}.png")
            ?? throw new FileNotFoundException($"Embedded image {name}.png is missing.");
        using MemoryStream bytes = new();
        stream.CopyTo(bytes);

        Texture2D tex = new(2, 2, TextureFormat.RGBA32, mipmaps)
        {
            name = name,
            wrapMode = TextureWrapMode.Clamp,
        };
        if (mipmaps)
        {
            tex.filterMode = FilterMode.Trilinear;
            tex.mipMapBias = -0.5f; // Without this they're blurrier than the game's own sprites.
            tex.ignoreMipmapLimit = true;
        }
        tex.LoadImage(bytes.ToArray());
        return tex;
    }

    /// <summary>
    /// One of the game's own textures, by name: from memory if something already uses it,
    /// otherwise from the asset bundles that the game has loaded.
    /// </summary>
    internal static Texture2D? FindGameTexture(string name)
    {
        Texture2D? texture = Resources.FindObjectsOfTypeAll<Texture2D>().FirstOrDefault(t => t.name == name);
        if (texture)
            return texture;
        string suffix = "/" + name + ".png";
        foreach (AssetBundle bundle in AssetBundle.GetAllLoadedAssetBundles())
        {
            if (!bundle || bundle.isStreamedSceneAssetBundle)
                continue;
            string[] names;
            try
            {
                names = bundle.GetAllAssetNames();
            }
            catch (Exception)
            {
                continue;
            }
            string? path = Array.Find(names, n => n.EndsWith(suffix, StringComparison.Ordinal));
            if (path != null && bundle.LoadAsset<Texture2D>(path) is Texture2D found && found)
                return found;
        }
        return null;
    }

    internal static Sprite LoadSprite(string name, float pixelsPerUnit, bool mipmaps = false)
    {
        Texture2D tex = LoadTexture(name, mipmaps);
        Sprite sprite = Sprite.Create(
            tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), pixelsPerUnit);
        sprite.name = name;
        return sprite;
    }
}
