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
    // How high the water surface object, and Hornet when floating, are above the pool's hitbox.
    private const float SurfaceOffset = 1f;
    internal const float FloatOffset = SurfaceOffset + 0.4f;

    /// <summary>How long rising or falling lava has to stay still before it counts as a pool.</summary>
    private const float SettleTime = 1f;

    private BoxCollider2D _box = null!;
    private LavaBox _lava = null!;
    private SurfaceWaterRegion? _surface;
    private float _lastY;
    private float _stillTime = SettleTime;

    internal bool IsStill => _stillTime >= SettleTime;

    internal Bounds Bounds => _box.bounds;

    internal float FloatY => Bounds.max.y + FloatOffset;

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
                new Vector3(Bounds.center.x, Bounds.max.y + SurfaceOffset, transform.position.z), Quaternion.identity);
            return _surface;
        }
    }

    private void Awake()
    {
        _box = GetComponent<BoxCollider2D>();
        _lava = GetComponent<LavaBox>();
        Damager = GetComponent<DamageHero>();
        _lastY = transform.position.y;
    }

    private void FixedUpdate()
    {
        float y = transform.position.y;
        _stillTime = Mathf.Abs(y - _lastY) < 0.001f ? _stillTime + Time.fixedDeltaTime : 0f;
        _lastY = y;
    }

    internal void Splash(float x)
    {
        if (_lava.lavaSplashSmallPrefab)
            _lava.lavaSplashSmallPrefab.Spawn(new Vector3(x, Bounds.max.y + 0.5f, 0.003f));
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
