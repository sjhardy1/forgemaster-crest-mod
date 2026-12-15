using System.Collections.Generic;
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
    private const float WarningTime = 1f;
    private const float WarningInterval = 0.25f;
    private const float FadeInTime = 0.2f, FadeOutTime = 0.4f;

    // Doesn't exist in the version this project compiles against.
    private static readonly FieldInfo? RegionField =
        AccessTools.Field(typeof(HeroWaterController), "insideRegion");

    private static LavaSwim? _instance;

    private HeroController _hc = null!;
    private HeroWaterController _water = null!;
    private LavaPool? _pool;
    private LavaPool? _measuredPool;
    private GameObject? _shield;
    private AudioSource _sizzle = null!;
    private float _sizzleVolume;
    private bool _isHot;
    private float _timeLeft = Settings.MagmaBellSwimTime.Value;
    private float _measuredX;
    private float _nextWarning;
    private float _pendingFlames;

    private const int TerrainMask = 1 << 8;

    /// <summary>Ground that Hornet doesn't collide with at the moment, because it's hidden in lava.</summary>
    private readonly HashSet<Collider2D> _sunkThrough = [];
    private readonly Dictionary<Collider2D, bool> _hiddenGround = [];
    private float _sinkingTop = float.NegativeInfinity;

    private void Awake()
    {
        _instance = this;
        _hc = GetComponent<HeroController>();
        _water = GetComponent<HeroWaterController>();

        GameObject audio = new("Forgemaster Lava Sizzle");
        audio.transform.SetParent(transform, worldPositionStays: false);
        _sizzle = audio.AddComponent<AudioSource>();
        _sizzle.playOnAwake = false;
        _sizzle.loop = true;
        _sizzle.volume = 0f;
        if (_water.normalSwimAudio)
            _sizzle.outputAudioMixerGroup = _water.normalSwimAudio.outputAudioMixerGroup;
        audio.AddComponent<AudioSourceGamePause>();
    }

    private void Update()
    {
        SetHot(_pool);

        // The same fades as hot coals.
        _sizzleVolume = Mathf.MoveTowards(
            _sizzleVolume, _isHot ? 1f : 0f, Time.deltaTime / (_isHot ? FadeInTime : FadeOutTime));
        _sizzle.volume = _sizzleVolume;
        if (_sizzleVolume <= 0f && _sizzle.isPlaying && !_isHot)
            _sizzle.Stop();
    }

    /// <summary>Starts or stops the effects of standing on hot coals with Magma Bell.</summary>
    private void SetHot(bool isHot)
    {
        if (isHot == _isHot)
            return;
        _isHot = isHot;
        EventRegister.SendEvent(isHot ? "LAVA BELL SIZZLE START" : "LAVA BELL SIZZLE STOP");

        if (isHot && LavaHeat.Sizzle)
        {
            _sizzle.clip = LavaHeat.Sizzle;
            _sizzle.Play();
        }
        if (isHot && !_shield && LavaHeat.Shield)
        {
            _shield = Instantiate(LavaHeat.Shield!, transform.position, Quaternion.identity, transform);
            _shield.SetActive(false);
        }
        if (!_shield || !_shield!.TryGetComponent(out LavaBellCoalRegionShield shield))
            return;
        if (isHot)
        {
            _shield.SetActive(true);
            shield.Begin();
        }
        else
        {
            shield.End();
        }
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
        if (!CanSwim() || !pool.IsStill)
            return false;

        // The hitbox can reach above or below what looks like the surface. Above it, let Hornet
        // pass unharmed, both on the way in and when she jumps out again.
        if (_measuredPool != pool || !IsNear(pool))
        {
            pool.FindSurface(transform.position);
            _measuredPool = pool;
            _measuredX = transform.position.x;
        }
        if (transform.position.y > pool.FloatY + 0.05f)
            return true;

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

    private bool CanSwim()
    {
        HeroControllerStates state = _hc.cState;
        return _timeLeft > 0f && Tools.MagmaBell && _hc.IsLavaBellActive()
            && !state.dead && !state.hazardDeath && !state.hazardRespawning && !state.transitioning;
    }

    /// <summary>
    /// Some pools have ground in them that's hidden by the lava, just above where it hurts.
    /// Hornet sinks through that while she can swim, instead of standing in the lava. Only the
    /// scene's own terrain counts, not platforms such as the ones that sink into the lava.
    /// </summary>
    private void SinkThroughGround()
    {
        Bounds body = _hc.col2d.bounds;
        LavaPool? pool = _pool ? _pool : FindPoolAround(body);
        _sinkingTop = pool && CanSwim() && pool!.IsStill ? pool.GetVisibleTop(body.center.x) : float.NegativeInfinity;
        if (body.min.y > _sinkingTop + 0.1f)
        {
            StopSinking();
            return;
        }

        // Right below her, and either side of her while she swims along.
        SinkThrough(pool!, body.center.x);
        SinkThrough(pool!, body.min.x - 0.3f);
        SinkThrough(pool!, body.max.x + 0.3f);
    }

    private static LavaPool? FindPoolAround(Bounds body)
    {
        foreach (LavaPool pool in LavaPool.All)
        {
            Bounds bounds = pool.Bounds;
            if (pool && body.center.x > bounds.min.x && body.center.x < bounds.max.x
                && body.min.y > bounds.max.y - 1f && body.min.y < bounds.max.y + 2f)
            {
                return pool;
            }
        }
        return null;
    }

    private void SinkThrough(LavaPool pool, float x)
    {
        Bounds bounds = pool.Bounds;
        if (x < bounds.min.x || x > bounds.max.x)
            return;
        float top = pool.GetVisibleTop(x);
        if (!Helper.IsLineHittingNoTriggers(
            new Vector2(x, top + 0.5f), new Vector2(x, bounds.max.y), TerrainMask, null, out RaycastHit2D hit))
        {
            return;
        }
        Collider2D ground = hit.collider;
        if (hit.point.y > bounds.max.y + 0.02f && hit.point.y <= top && IsHiddenGround(ground, pool, top)
            && _sunkThrough.Add(ground))
        {
            Physics2D.IgnoreCollision(_hc.col2d, ground, ignore: true);
        }
    }

    /// <summary>
    /// Whether this is part of the scene's terrain, and it's all low enough that ignoring it can't
    /// let Hornet into a wall next to the lava.
    /// </summary>
    private bool IsHiddenGround(Collider2D ground, LavaPool pool, float top)
    {
        if (_hiddenGround.TryGetValue(ground, out bool hidden))
            return hidden;

        // The scene's terrain is made of tiles, in chunks.
        hidden = ground.name.StartsWith("Chunk ", System.StringComparison.Ordinal);
        Vector2[] points = ground switch
        {
            EdgeCollider2D edge => edge.points,
            PolygonCollider2D polygon => polygon.points,
            _ => [],
        };
        Bounds bounds = pool.Bounds;
        foreach (Vector2 point in points)
        {
            Vector2 world = ground.transform.TransformPoint(point + ground.offset);
            if (world.x > bounds.min.x && world.x < bounds.max.x && world.y > top + 0.05f && world.y < top + 4f)
                hidden = false;
        }
        if (_hiddenGround.Count > 100)
            _hiddenGround.Clear();
        _hiddenGround[ground] = hidden;
        return hidden;
    }

    /// <summary>Lets Hornet stand on the ground again, once she's no longer inside it.</summary>
    private void StopSinking()
    {
        _sunkThrough.RemoveWhere(ground =>
        {
            if (!ground)
                return true;
            if (_hc.col2d.Distance(ground).distance < 0.05f)
                return false;
            Physics2D.IgnoreCollision(_hc.col2d, ground, ignore: false);
            return true;
        });
    }

    /// <summary>
    /// The game checks for ground below Hornet itself, which would still find what she sinks
    /// through.
    /// </summary>
    internal static bool IsSinking(HeroController hc) =>
        _instance && _instance!._hc == hc && _instance._sunkThrough.Count > 0
        && hc.col2d.bounds.min.y <= _instance._sinkingTop + 0.1f;

    /// <summary>False once Hornet has moved on to some actual water.</summary>
    private bool IsInside(LavaPool pool) =>
        RegionField == null || (SurfaceWaterRegion?)RegionField.GetValue(_water) == pool.Surface;

    private bool IsNear(LavaPool pool) =>
        Mathf.Abs(transform.position.x - _measuredX) < 2f && pool.IsStill;

    private void FixedUpdate()
    {
        SinkThroughGround();
        if (!_pool)
        {
            _pool = null;
            if (_hc.cState.onGround && !_hc.cState.hazardDeath)
                _timeLeft = Settings.MagmaBellSwimTime.Value;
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
