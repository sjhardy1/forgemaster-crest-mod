using System.Reflection;
using GlobalEnums;
using HarmonyLib;
using UnityEngine;

namespace ForgemasterCrest;

/// <summary>
/// Tracks how long Hornet can keep swimming in lava with Magma Bell. The time doesn't come
/// back until she stands on solid ground, so hopping in and out doesn't extend it. When it
/// runs out, the lava hurts as usual (including the bell's normal damage reduction).
/// </summary>
internal sealed class LavaSwim : MonoBehaviour
{
    private const float SwimTime = 3f;
    private const float WarningTime = 1f;
    private const float WarningInterval = 0.25f;

    // Doesn't exist in the version this project compiles against.
    private static readonly FieldInfo? RegionField =
        AccessTools.Field(typeof(HeroWaterController), "insideRegion");

    private static LavaSwim? _instance;

    private HeroController _hc = null!;
    private HeroWaterController _water = null!;
    private LavaPool? _pool;
    private float _timeLeft = SwimTime;
    private float _nextWarning;
    private float _pendingFlames;

    private void Awake()
    {
        _instance = this;
        _hc = GetComponent<HeroController>();
        _water = GetComponent<HeroWaterController>();
    }

    /// <returns>True if the lava shouldn't hurt Hornet.</returns>
    internal static bool TryStart(LavaPool pool) => _instance && _instance!.Enter(pool);

    private bool Enter(LavaPool pool)
    {
        if (_timeLeft <= 0f)
            return false;
        if (_pool == pool)
            return true;

        HeroControllerStates state = _hc.cState;
        if (!Tools.MagmaBell || !_hc.IsLavaBellActive() || !pool.IsStill
            || state.dead || state.hazardDeath || state.hazardRespawning || state.transitioning)
        {
            return false;
        }

        // Water holds Hornet above the surface until she's done binding, so do the same.
        if (state.isBinding)
        {
            _hc.rb2d.linearVelocity = new Vector2(_hc.rb2d.linearVelocity.x, 0f);
            transform.Translate(new Vector3(0f, 0.2f), Space.World);
            return true;
        }

        _pool = pool;
        _nextWarning = WarningTime;
        Vector3 position = transform.position;
        pool.Splash(position.x);
        FlameFx.Burst(position + Vector3.down, count: 20, speed: 6f, size: 0.7f);
        transform.position = new Vector3(position.x, pool.FloatY, position.z);

        _water.EnterWaterRegion(pool.Surface);
        _water.waterBounds = pool.Bounds;
        return true;
    }

    /// <summary>False once Hornet has moved on to some actual water.</summary>
    private bool IsInside(LavaPool pool) =>
        RegionField == null || (SurfaceWaterRegion?)RegionField.GetValue(_water) == pool.Surface;

    private void FixedUpdate()
    {
        if (!_pool)
        {
            _pool = null;
            if (_hc.cState.onGround && !_hc.cState.hazardDeath)
                _timeLeft = SwimTime;
            return;
        }

        // Knocked out of the lava, or left the room.
        if (!_water.IsInWater || !IsInside(_pool!))
        {
            _pool = null;
            return;
        }

        Vector3 position = transform.position;
        Bounds bounds = _pool.Bounds;
        bool floating = _water.CurrentState != HeroWaterController.States.Inactive;
        bool outside = position.x < bounds.min.x - 0.25f || position.x > bounds.max.x + 0.25f;
        if (outside || (!floating && position.y > _pool.FloatY + 0.15f))
        {
            _water.ExitWaterRegion(vibrate: false);
            _pool = null;
            return;
        }
        if (!floating)
            return;

        _timeLeft -= Time.fixedDeltaTime;
        if (_timeLeft <= 0f || !_pool.IsStill)
        {
            // Being hurt also ends the swim. This can be refused (by a recoil, for example), in
            // which case it's tried again next step.
            _timeLeft = 0f;
            _hc.heroBox.TakeDamageFromDamager(_pool.Damager, _pool.gameObject);
            return;
        }

        if (_timeLeft <= _nextWarning)
        {
            _nextWarning -= WarningInterval;
            _hc.SpriteFlash.Flash(
                new Color(1f, 0.45f, 0.1f), amount: 0.8f, timeUp: 0.04f, stayTime: 0.04f, timeDown: 0.1f,
                stayDownTime: 0f, repeating: false, repeatTimes: 0, repeatingPriority: 0);
        }
        for (_pendingFlames += 30f * Time.fixedDeltaTime; _pendingFlames >= 1f; _pendingFlames--)
        {
            FlameFx.Emit(
                new Vector2(position.x + Random.Range(-0.8f, 0.8f), position.y - 0.8f),
                new Vector2(Random.Range(-1f, 1f), Random.Range(2f, 5f)), 0.5f, 0.4f);
        }
    }
}
