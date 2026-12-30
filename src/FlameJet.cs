using System.Collections.Generic;
using GlobalSettings;
using HarmonyLib;
using UnityEngine;

namespace ForgemasterCrest;

/// <summary>
/// The down attack: a jet of flame with the same width all the way along, which goes straight
/// down, or diagonally if left or right is held as well. It shoots out of
/// Hornet at a constant speed, and pushes her the other way for exactly as long as it takes to
/// reach its full length. It stays where it started instead of following her, and then burns away
/// from its start at the same speed.
/// <para>
/// If the attack gets cancelled, the jet starts burning away at once, but its end keeps going, so
/// that it flies on like a projectile. That part still hurts enemies, but never bounces Hornet.
/// </para>
/// </summary>
internal sealed class FlameJet : MonoBehaviour
{
    /// <summary>How long the jet can keep hitting things after Hornet bounced off something.</summary>
    private const float HitTimeAfterBounce = 0.1f;

    /// <summary>
    /// How much the stick has to lean to the side compared to down for a diagonal jet. This is
    /// halfway between the two directions.
    /// </summary>
    private const float DiagonalThreshold = 0.41f;

    private const float FlameSpeed = 8f;

    /// <summary>Limits how slanted the end of the jet can be.</summary>
    private const float MaxSlant = 1.2f;

    /// <summary>
    /// How much of the jet's start is tapered and see-through. Hornet covers that at first, but not
    /// once she has moved away from it, or once it burns away.
    /// </summary>
    private const float SoftStart = 0.5f, SoftStartBehind = 1.2f;

    /// <summary>The same, but compared to how long the visible part of the jet is.</summary>
    private const float MaxSoftStart = 0.7f;

    private const int TerrainMask = 1 << 8;

    /// <summary>Long Needle makes it wider as well as longer, like the regular slashes.</summary>
    private static float HalfWidth =>
        Settings.JetWidth.Value / 2f * FlameImbuement.LongNeedleMultiplier;

    private readonly Vector2[] _area = new Vector2[4];
    private readonly HashSet<Collider2D> _touched = [];

    /// <summary>What the jet has hurt during this attack, so that the rest of it doesn't hurt them again.</summary>
    private readonly HashSet<Collider2D> _hurt = [];

    private static FlameJet? _instance;

    private HeroController _hc = null!;
    private NailSlash _slash = null!;
    private HeroDownAttack _bounce = null!;
    private PolygonCollider2D _hitbox = null!;
    private Renderer _vanillaRenderer = null!;
    private FlameTrail _trail = null!;
    private DownBlastLift _lift = null!;

    private FlamePicture _picture = null!;

    private bool _burning, _extending, _bounced;

    /// <summary>Whether the attack was cancelled, and the rest of the jet flies on by itself.</summary>
    private bool _leftOver;

    private float _length, _speed;

    /// <summary>How far the end and the start of the jet have got.</summary>
    private float _tip, _start;

    private float _visibleTip;

    /// <summary>Where the jet goes, in world space.</summary>
    private Vector2 _aim = Vector2.down;

    /// <summary>Where the jet started in the world, and where it is on Hornet otherwise.</summary>
    private Vector3 _origin, _home;

    /// <summary>
    /// How far away the terrain is along the middle of the jet, and how much further that gets
    /// towards the positive Y side.
    /// </summary>
    private float _surface, _slant;
    private Vector2 _surfaceNormal;

    private float _endHitsIn;

    internal void Setup(HeroController hc, NailSlash slash, FlameTrail trail, DownBlastLift lift)
    {
        _instance = this;
        _hc = hc;
        _slash = slash;
        _trail = trail;
        _lift = lift;
        _home = transform.localPosition;
        _bounce = GetComponent<HeroDownAttack>();
        _hitbox = GetComponent<PolygonCollider2D>();
        _vanillaRenderer = GetComponent<MeshRenderer>();
        _picture = new FlamePicture("Forge Jet", gameObject, hc, getStart: _ => _start, getEnd: y => GetEnd(y));
        slash.AttackStarting += Ignite;
        slash.EnemyDamager.WillDamageEnemyCollider += hurt => _hurt.Add(hurt);
    }

    /// <summary>
    /// Every change to the hitbox can make the game think that it touches things anew, so this
    /// tells whether it's really the first time during this attack.
    /// </summary>
    internal bool IsFirstTouch(Collider2D other) => _touched.Add(other);

    /// <summary>
    /// Whether it's one of Hornet's own hitboxes, which go with her wherever she goes. The game's
    /// down attacks bounce off anything that's an attack, and the jet starts inside Hornet: the
    /// spikes that the Sawtooth Circlet puts around her on a double jump would bounce her every
    /// time, which also gives back her double jump, so she could climb forever.
    /// </summary>
    internal bool IsHornets(Collider2D other) => other.transform.IsChildOf(_hc.transform);

    /// <summary>Whether this is the rest of a cancelled jet, which mustn't bounce Hornet.</summary>
    internal bool IsLeftOver => _burning && _leftOver;

    internal static bool IsLeftOverJet(GameObject? source) =>
        source && source.TryGetComponent(out FlameJet jet) && jet.IsLeftOver;

    private void Ignite()
    {
        _length = Settings.JetLength.Value * FlameImbuement.LongNeedleMultiplier;
        _speed = _length / Settings.JetTravelTime.Value;
        if (_hc.IsUsingQuickening)
            _speed *= _hc.Config.QuickAttackSpeedMult;

        float angle = GetSide() * Settings.JetAngle.Value * Mathf.Deg2Rad;
        _aim = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
        transform.localPosition = _home;
        _origin = transform.position;
        Point();
        _trail.Aim(_aim * FlameSpeed);

        _touched.Clear();
        _hurt.Clear();
        _tip = _start = 0f;
        _burning = _extending = true;
        _bounced = _leftOver = false;
        Reshape();
        _lift.Begin(_aim);
    }

    /// <summary>Stops the jet where it is, for example because Hornet bounced off what it hit.</summary>
    internal void LeaveBehind()
    {
        // Hornet can bounce more than once for the same jet.
        if (!_burning || _leftOver || !_extending)
            return;
        _extending = false;
        _trail.Extinguish();
    }

    internal static void OnBounce(HeroController hc)
    {
        if (_instance && _instance!._hc == hc)
            _instance.LeaveBehind();
    }

    /// <summary>
    /// Called after the game has cancelled the attack, which also switches off its hitbox.
    /// </summary>
    internal void OnCancelled(NailElements element, NailImbuementConfig? imbuement)
    {
        if (!_burning)
            return;
        if (_extending && !_leftOver)
        {
            if (_bounce.bounceQueued)
            {
                LeaveBehind();
                return;
            }
            _leftOver = true;
        }
        if (_leftOver)
            KeepHitting(element, imbuement);
    }

    /// <summary>The jet flies on by itself, because Hornet stopped attacking somehow.</summary>
    private void FlyOn()
    {
        _leftOver = true;
        DamageEnemies damager = _slash.EnemyDamager;
        KeepHitting(damager.NailElement, damager.NailImbuement);
    }

    private void KeepHitting(NailElements element, NailImbuementConfig? imbuement)
    {
        // The game only bounces Hornet while this is set.
        _slash.IsDamagerActive = false;
        _hitbox.enabled = true;
        if (_slash.clashTinkPoly && _slash.clashTinkPoly != _hitbox)
            _slash.clashTinkPoly.enabled = false;

        DamageEnemies damager = _slash.EnemyDamager;
        damager.StartDamage();
        damager.NailElement = element;
        damager.NailImbuement = imbuement;
        // Cancelling forgets what has been hit.
        foreach (Collider2D hurt in _hurt)
        {
            if (hurt)
                damager.PreventDamage(hurt);
        }
        if (_extending)
            _trail.KeepBurning((_length - _tip) / _speed);
    }

    /// <summary>-1 for a jet to the left, 1 for one to the right, or 0 for straight down.</summary>
    private static int GetSide()
    {
        // Left and right cancel each other out in this.
        Vector2 input = InputHandler.Instance.inputActions.MoveVector.Vector;
        if (Mathf.Abs(input.x) <= Mathf.Abs(input.y) * DiagonalThreshold)
            return 0;
        return input.x > 0f ? 1 : -1;
    }

    /// <summary>
    /// Keeps the jet where it started, pointing the same way. It's attached to Hornet like all of
    /// her attacks, and she can turn around in the meantime, which mirrors everything that's
    /// attached to her.
    /// </summary>
    private void Pin()
    {
        transform.position = _origin;
        Point();
    }

    private void Point()
    {
        float mirrored = Mathf.Sign(transform.parent.lossyScale.x);
        // Negative X is the direction of the attack.
        float angle = Mathf.Atan2(-_aim.y, -_aim.x * mirrored) * Mathf.Rad2Deg;
        transform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void FixedUpdate()
    {
        if (!_burning)
            return;
        Pin();

        if (_extending && !_leftOver)
        {
            if (_bounce.bounceQueued)
                // The bounce takes over from here.
                LeaveBehind();
            else if (!_slash.IsDamagerActive || _hc.cState.dashing || _hc.controlReqlinquished)
                FlyOn();
        }

        if (_extending)
        {
            _tip = Mathf.Min(_tip + _speed * Time.fixedDeltaTime, _length);
            if (!_leftOver)
                _lift.Push();
            if (_tip >= _length)
            {
                _extending = false;
                _trail.Extinguish();
            }
        }
        bool burningAway = _leftOver || !_extending;
        if (burningAway)
            _start += _speed * Time.fixedDeltaTime;

        Reshape();
        if (_extending && _visibleTip < _tip)
            SplashOffTerrain();
        if (burningAway && _start >= GetFurthestEnd())
            BurnOut();

        EndHitsAfterBounce();
    }

    private void BurnOut()
    {
        _burning = _extending = false;
        _trail.Extinguish();
        if (_leftOver)
        {
            _leftOver = false;
            _hitbox.enabled = false;
        }
        transform.localPosition = _home;
        _picture.Hide();
    }

    /// <summary>
    /// The game bounces Hornet when the jet hits something, and again once it stops hitting.
    /// Those shouldn't be too far apart, or the bounce gets too high.
    /// </summary>
    private void EndHitsAfterBounce()
    {
        if (!_slash.IsDamagerActive)
            return;
        if (!_bounced)
        {
            _bounced = _bounce.bounceQueued;
            _endHitsIn = HitTimeAfterBounce;
            return;
        }

        _endHitsIn -= Time.fixedDeltaTime;
        if (_endHitsIn > 0f)
            return;
        _slash.SetCollidersActive(false);
        _slash.IsDamagerActive = false;
        _slash.EnemyDamager.EndDamage();
    }

    /// <summary>Makes the hitbox and the flames match the current length.</summary>
    private void Reshape()
    {
        FindSurface();
        _visibleTip = GetEnd(0f);

        // Further in than what's visible, because this has to touch the ground to hit it.
        SetArea(HalfWidth, extra: 0.3f);
        _hitbox.points = _area;
        PolygonCollider2D tinker = _slash.clashTinkPoly;
        if (tinker && tinker != _hitbox)
        {
            SetArea(HalfWidth * 0.7f, extra: 0.3f);
            tinker.points = _area;
        }

        SetArea(HalfWidth, extra: 0f);
        _trail.Reshape(_area);
    }

    private void FindSurface()
    {
        _surface = float.PositiveInfinity;
        _slant = 0f;
        float size = transform.TransformVector(Vector3.right).magnitude;
        Vector2 nozzle = transform.position;
        // Looks ahead, because one side of a diagonal jet gets there before the middle.
        float range = (_tip + HalfWidth * MaxSlant) * size;
        if (size <= 0f || !Helper.IsLineHittingNoTriggers(
            nozzle, nozzle + _aim * range, TerrainMask, null, out RaycastHit2D hit))
        {
            return;
        }

        _surface = hit.distance / size;
        _surfaceNormal = hit.normal;
        float towards = Vector2.Dot(_aim, hit.normal);
        if (towards < -0.01f)
        {
            Vector2 side = ((Vector2)transform.TransformVector(Vector3.up)).normalized;
            _slant = Mathf.Clamp(-Vector2.Dot(side, hit.normal) / towards, -MaxSlant, MaxSlant);
        }
    }

    /// <summary>
    /// How far the jet reaches at a distance from its middle. That's slightly into the ground, so
    /// that there's no gap on uneven floors.
    /// </summary>
    private float GetEnd(float y, float extra = 0f) =>
        Mathf.Clamp(_surface + _slant * y + 0.2f + extra, 0f, _tip);

    private float GetFurthestEnd() =>
        Mathf.Max(GetEnd(0f), GetEnd(HalfWidth), GetEnd(-HalfWidth));

    /// <summary>Negative X is the direction of the attack.</summary>
    private void SetArea(float halfWidth, float extra)
    {
        // Reaches a bit behind the start while that's still at Hornet.
        float back = _start > 0f ? -_start : 0.2f;
        _area[0] = new Vector2(back, halfWidth);
        _area[1] = new Vector2(Mathf.Min(-GetEnd(halfWidth, extra), -0.4f, back - 0.1f), halfWidth);
        _area[2] = new Vector2(Mathf.Min(-GetEnd(-halfWidth, extra), -0.4f, back - 0.1f), -halfWidth);
        _area[3] = new Vector2(back, -halfWidth);
    }

    private void SplashOffTerrain()
    {
        Vector2 ground = transform.TransformPoint(new Vector3(-_visibleTip, 0f));
        Vector2 along = new(_surfaceNormal.y, -_surfaceNormal.x);
        // Most of a diagonal jet carries on in the same direction.
        float carry = Vector2.Dot(_aim, along) * FlameSpeed;
        // Widths are measured in the attack's own units, which Flintslate makes bigger.
        float halfWidth = HalfWidth * transform.TransformVector(Vector3.up).magnitude;
        for (int side = -1; side <= 1; side += 2)
        {
            FlameFx.Emit(
                ground + along * (side * Random.Range(0f, halfWidth)) + _surfaceNormal * 0.2f,
                along * (side * Random.Range(4f, 12f) + carry) + _surfaceNormal * Random.Range(0.5f, 4f),
                size: 0.7f * FlameImbuement.FlameSize, lifetime: 0.3f);
        }
    }

    // The flames around the jet are placed in LateUpdate.
    private void Update()
    {
        if (_burning)
            Pin();
    }

    private void LateUpdate()
    {
        // The sprite that the game animates is only there for its timing.
        _vanillaRenderer.forceRenderingOff = true;

        if (!_burning || _visibleTip <= _start)
        {
            _picture.Hide();
            return;
        }

        Pin();
        // Hornet stops covering the start once she has moved away from it.
        float size = transform.TransformVector(Vector3.right).magnitude;
        float moved = size > 0f ? Vector3.Distance(transform.parent.TransformPoint(_home), _origin) / size : 0f;
        float soft = Mathf.Clamp(SoftStart + moved + _start, SoftStart, SoftStartBehind);
        _picture.Draw(
            HalfWidth, _tip, _length, faded: 0f, Mathf.Min(soft, (_visibleTip - _start) * MaxSoftStart));
    }

    private void OnDisable()
    {
        _burning = _extending = _leftOver = false;
        transform.localPosition = _home;
        _picture?.Hide();
    }

    private void OnDestroy() => _picture?.Destroy();
}

[HarmonyPatch(typeof(HeroDownAttack), nameof(HeroDownAttack.OnTriggerEnter2D))]
internal static class FlameJetTouchPatch
{
    [HarmonyPrefix]
    private static bool OnlyOnce(HeroDownAttack __instance, Collider2D otherCollider) =>
        !__instance.TryGetComponent(out FlameJet jet) || (!jet.IsHornets(otherCollider) && jet.IsFirstTouch(otherCollider));
}

/// <summary>Every bounce off an enemy or a pod goes through this, right before Hornet moves.</summary>
[HarmonyPatch(typeof(HeroController), nameof(HeroController.DownspikeBounce))]
internal static class FlameJetBouncePatch
{
    [HarmonyPrefix]
    private static void StayInPlace(HeroController __instance) => FlameJet.OnBounce(__instance);
}

/// <summary>Lets the rest of the jet fly on when the attack gets cancelled.</summary>
[HarmonyPatch(typeof(NailSlash), nameof(NailSlash.CancelAttack), typeof(bool))]
internal static class FlameJetCancelPatch
{
    [HarmonyPrefix]
    private static void RememberFire(
        NailSlash __instance, out (NailElements Element, NailImbuementConfig? Imbuement) __state)
    {
        DamageEnemies damager = __instance.EnemyDamager;
        __state = damager ? (damager.NailElement, damager.NailImbuement) : (NailElements.None, null);
    }

    [HarmonyPostfix]
    private static void FlyOn(NailSlash __instance, (NailElements Element, NailImbuementConfig? Imbuement) __state)
    {
        (NailElements element, NailImbuementConfig? imbuement) = __state;
        if (__instance.TryGetComponent(out FlameJet jet))
            jet.OnCancelled(element, imbuement);
    }
}

/// <summary>The rest of a cancelled jet doesn't clash with enemy attacks, which would bounce Hornet.</summary>
[HarmonyPatch(typeof(DamageHero), nameof(DamageHero.TryClashTinkCollider))]
internal static class FlameJetClashPatch
{
    [HarmonyPrefix]
    private static bool NotWhenLeftOver(Collider2D collision) =>
        !collision || !FlameJet.IsLeftOverJet(collision.gameObject);
}

/// <summary>
/// Pods pull Hornet towards them, so the rest of a cancelled jet passes through them. A jet that
/// does bounce her stops right there, before the game cancels the attack.
/// </summary>
[HarmonyPatch(typeof(BouncePod), nameof(BouncePod.Hit))]
internal static class FlameJetPodPatch
{
    [HarmonyPrefix]
    private static bool NotWhenLeftOver(ref HitInstance damageInstance, ref IHitResponder.HitResponse __result)
    {
        GameObject source = damageInstance.Source;
        if (!FlameJet.IsLeftOverJet(source))
            return true;
        __result = IHitResponder.Response.None;
        return false;
    }
}

[HarmonyPatch(typeof(BouncePod), nameof(BouncePod.DoBounce))]
internal static class FlameJetPodBouncePatch
{
    [HarmonyPrefix]
    private static void StopJet(BouncePod __instance)
    {
        GameObject source = __instance.lastHit.Source;
        if (source && source.TryGetComponent(out FlameJet jet))
            jet.LeaveBehind();
    }
}

[HarmonyPatch(typeof(BounceBalloon), nameof(BounceBalloon.Hit))]
internal static class FlameJetBalloonPatch
{
    [HarmonyPrefix]
    private static bool NotWhenLeftOver(ref HitInstance damageInstance, ref IHitResponder.HitResponse __result)
    {
        GameObject source = damageInstance.Source;
        if (!source || !source.TryGetComponent(out FlameJet jet))
            return true;
        if (!jet.IsLeftOver)
        {
            // This bounces Hornet right away, which cancels the attack.
            jet.LeaveBehind();
            return true;
        }
        __result = IHitResponder.Response.None;
        return false;
    }
}
