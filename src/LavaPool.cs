using System;
using System.Collections.Generic;
using System.Linq;
using GlobalEnums;
using HarmonyLib;
using UnityEngine;

namespace ForgemasterCrest;

/// <summary>
/// Added to every pool of lava (but not lavafalls) to make it swimmable. Lava pools are built
/// to the same dimensions as water, so the game's own swimming code works in them.
/// </summary>
internal sealed class LavaPool : MonoBehaviour
{
    /// <summary>The swimming code keeps Hornet this far above the water object.</summary>
    private const float SwimHeight = 0.4f;

    /// <summary>
    /// How far the visible surface of most pools is above their hitbox, for any pool where it
    /// can't be found.
    /// </summary>
    private const float UsualSurface = 0.35f;

    /// <summary>The visible surface is never further from the hitbox than this.</summary>
    private const float MaxSurfaceDistance = 1.5f;

    /// <summary>How long rising or falling lava has to stay still before it counts as a pool.</summary>
    private const float SettleTime = 1f;

    private BoxCollider2D _box = null!;
    private LavaBox _lava = null!;
    private SurfaceWaterRegion? _surface;
    private MeshRenderer[]? _visibleLava;
    private float _surfaceOffset = UsualSurface;
    private float _lastY;
    private float _stillTime = SettleTime;

    internal bool IsStill => _stillTime >= SettleTime;

    internal Bounds Bounds => _box.bounds;

    /// <summary>
    /// Hornet's height while swimming. In water she's level with the visible surface, so do the
    /// same here.
    /// </summary>
    internal float FloatY => Bounds.max.y + _surfaceOffset;

    internal DamageHero Damager { get; private set; } = null!;

    /// <summary>Stand-in water for the swimming code, at the current height of the lava.</summary>
    internal SurfaceWaterRegion Surface
    {
        get
        {
            if (!_surface)
            {
                // Stays inactive, so that it never does anything by itself.
                GameObject go = new("Forgemaster Lava Surface");
                go.SetActive(false);
                go.transform.SetParent(transform);
                go.AddComponent<BoxCollider2D>();
                _surface = go.AddComponent<SurfaceWaterRegion>();
                _surface.color = new Color(1f, 0.45f, 0.1f);
            }
            _surface!.transform.SetPositionAndRotation(
                new Vector3(Bounds.center.x, FloatY - SwimHeight, transform.position.z), Quaternion.identity);
            return _surface;
        }
    }

    private void Awake()
    {
        _box = GetComponent<BoxCollider2D>();
        _lava = GetComponent<LavaBox>();
        Damager = GetComponent<DamageHero>();
        _lastY = transform.position.y;
        LavaHeat.Load();
    }

    internal static readonly List<LavaPool> All = [];

    private void OnEnable() => All.Add(this);

    private void OnDisable() => All.Remove(this);

    private void FixedUpdate()
    {
        float y = transform.position.y;
        _stillTime = Mathf.Abs(y - _lastY) < 0.001f ? _stillTime + Time.fixedDeltaTime : 0f;
        _lastY = y;
    }

    /// <summary>
    /// Works out where the surface of the lava appears to be. Pools have separate objects for
    /// their hitbox and their looks, which were lined up by hand, so it's different for each.
    /// </summary>
    internal void FindSurface(Vector3 hero)
    {
        _visibleLava ??= FindVisibleLava("LavaBase");

        float hitboxTop = Bounds.max.y;
        float closest = float.MaxValue;
        _surfaceOffset = UsualSurface;
        foreach (MeshRenderer lava in _visibleLava)
        {
            if (!lava || !lava.enabled || !lava.gameObject.activeInHierarchy)
                continue;
            Bounds bounds = lava.bounds;
            // Lavafalls use the same objects, but reach far above the pool.
            if (hero.x < bounds.min.x - 1f || hero.x > bounds.max.x + 1f
                || Mathf.Abs(bounds.max.y - hitboxTop) > MaxSurfaceDistance)
            {
                continue;
            }

            // Pools are made of several layers. Hornet's legs are hidden by the nearest one in
            // front of her, so prefer that to any behind her.
            float depth = bounds.center.z - hero.z;
            float distance = depth > 0.1f ? depth + 2f : -depth;
            if (distance >= closest)
                continue;
            closest = distance;
            _surfaceOffset = Mathf.Clamp(
                AlignDepth(bounds.max.y, bounds.center.z, hero.z) - hitboxTop, -0.6f, MaxSurfaceDistance);
        }
    }

    private static MeshRenderer[] FindVisibleLava(params string[] names) =>
        [.. FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
            .Where(renderer => names.Any(name => renderer.name.StartsWith(name, StringComparison.Ordinal)))];

    /// <summary>
    /// How high the lava appears to reach at a place, counting every layer of it, including the
    /// ones in front of Hornet. Anything below that looks like it's in the lava. The "LavaTop"
    /// layers don't count: they're a glow that fades out well below the top of their bounds, so
    /// ground they reach over (like the block in Dock_04) still looks like it's above the lava.
    /// </summary>
    internal float GetVisibleTop(float x)
    {
        _visibleLava ??= FindVisibleLava("LavaBase");
        float hitboxTop = Bounds.max.y;
        float top = hitboxTop + UsualSurface;
        foreach (MeshRenderer lava in _visibleLava)
        {
            if (!lava || !lava.enabled || !lava.gameObject.activeInHierarchy)
                continue;
            Bounds bounds = lava.bounds;
            if (x >= bounds.min.x && x <= bounds.max.x && Mathf.Abs(bounds.max.y - hitboxTop) <= MaxSurfaceDistance)
                top = Mathf.Max(top, bounds.max.y);
        }
        return top;
    }

    /// <summary>
    /// The camera has perspective, so something at another depth appears at a different height.
    /// </summary>
    private static float AlignDepth(float y, float z, float targetZ)
    {
        Camera camera = Camera.main;
        if (!camera || camera.orthographic)
            return y;
        Vector3 eye = camera.transform.position;
        float depth = z - eye.z, targetDepth = targetZ - eye.z;
        return depth > 1f && targetDepth > 1f ? eye.y + (y - eye.y) * targetDepth / depth : y;
    }

    internal void Splash(float x)
    {
        if (_lava.lavaSplashSmallPrefab)
            _lava.lavaSplashSmallPrefab.Spawn(new Vector3(x, FloatY, 0.003f));
    }
}

[HarmonyPatch]
internal static class LavaPatches
{
    [HarmonyPatch(typeof(LavaBox), nameof(LavaBox.Awake))]
    [HarmonyPostfix]
    private static void AddPool(LavaBox __instance)
    {
        if (!__instance.isLavaFall
            && __instance.GetComponent<BoxCollider2D>()
            && __instance.GetComponent<DamageHero>()
            && Mathf.Abs(Mathf.DeltaAngle(__instance.transform.eulerAngles.z, 0f)) < 1f)
        {
            __instance.gameObject.AddComponent<LavaPool>();
        }
    }

    [HarmonyPatch(typeof(HeroController), nameof(HeroController.CheckTouchingGround), typeof(bool))]
    [HarmonyPostfix]
    private static void NotWhileSinking(HeroController __instance, ref bool __result)
    {
        if (__result && LavaSwim.IsSinking(__instance))
            __result = false;
    }

    /// <summary>Touching lava with a charged Magma Bell starts a swim instead of hurting.</summary>
    [HarmonyPatch(typeof(HeroController), nameof(HeroController.TakeDamage))]
    [HarmonyPrefix]
    private static bool SwimInstead(GameObject go, HazardType hazardType)
    {
        return hazardType != HazardType.LAVA
            || !go
            || !go.TryGetComponent(out LavaPool pool)
            || !LavaSwim.TryStart(pool);
    }
}
