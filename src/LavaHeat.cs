using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.ResourceProviders;
using Object = UnityEngine.Object;

namespace ForgemasterCrest;

/// <summary>
/// The glow, sparks, smoke and sizzle of standing on hot coals with Magma Bell. They aren't
/// available in every room with lava, so they have to be loaded from the game's files.
/// </summary>
internal static class LavaHeat
{
    /// <summary>A room with hot coals. The effects are in some of the bundles it needs.</summary>
    private const string CoalScene = "Scenes/Bone_East_03";

    private const string ShieldPath = "Assets/Prefabs/Items/Lava Bell Coal_Region_Shield.prefab";
    private const string SizzlePath = "Assets/Audio/SFX/Props/hot_coal_loop.wav";

    /// <summary>The bundle each asset is in comes first, followed by the ones with its textures.</summary>
    private static readonly string[] ShieldBundles =
    [
        "localpoolprefabs_assets_lava.bundle", "materials_assets_shared.bundle", "shaders_assets_all.bundle",
        "textures_assets_shared.bundle", "textures_assets_areadustareawisp.bundle", "textures_assets_.bundle",
        "bind_bell.spriteatlas.bundle", "core_glows.spriteatlas.bundle",
        "_unitybuiltinassets.bundle", "_monoscripts.bundle",
    ];

    private static readonly string[] SizzleBundles = ["sfxstatic_assets_areadocks.bundle"];

    private static bool _requested;

    internal static GameObject? Shield { get; private set; }

    internal static AudioClip? Sizzle { get; private set; }

    internal static void Load()
    {
        if (_requested)
            return;
        _requested = true;
        try
        {
            IList<IResourceLocation> bundles = FindBundles();
            Load<GameObject>(ShieldPath, ShieldBundles, bundles, shield => Shield = shield);
            Load<AudioClip>(SizzlePath, SizzleBundles, bundles, sizzle => Sizzle = sizzle);
        }
        catch (Exception e)
        {
            ForgemasterCrestPlugin.Log.LogWarning($"Swimming in lava won't have its sizzling effects: {e}");
        }
    }

    private static IList<IResourceLocation> FindBundles()
    {
        foreach (IResourceLocator locator in Addressables.ResourceLocators)
        {
            if (locator.Locate(CoalScene, typeof(SceneInstance), out IList<IResourceLocation> scenes))
                return scenes[0].Dependencies;
        }
        throw new KeyNotFoundException($"{CoalScene} isn't in the catalog.");
    }

    /// <summary>
    /// Goes through the game's own asset system rather than opening the bundles directly, which
    /// would fail if the game was using them and stop it from using them later if it wasn't.
    /// </summary>
    private static void Load<T>(
        string path, string[] bundleNames, IList<IResourceLocation> bundles, Action<T> onLoaded) where T : Object
    {
        IResourceLocation[] needed = bundleNames
            .Select(name => bundles.First(bundle =>
                Path.GetFileName(bundle.InternalId.Replace('\\', '/')).EndsWith(name, StringComparison.OrdinalIgnoreCase)
                && (name[0] == '_' || string.Equals(
                    Path.GetFileName(bundle.InternalId.Replace('\\', '/')), name, StringComparison.OrdinalIgnoreCase))))
            .ToArray();
        ResourceLocationBase location = new(path, path, typeof(BundledAssetProvider).FullName, typeof(T), needed);
        Addressables.LoadAssetAsync<T>(location).Completed += handle =>
        {
            if (handle.Status == AsyncOperationStatus.Succeeded && handle.Result)
                onLoaded(handle.Result);
            else
                ForgemasterCrestPlugin.Log.LogWarning($"Couldn't load {path}: {handle.OperationException}");
        };
    }
}
