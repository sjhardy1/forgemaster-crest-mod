using System.Collections.Generic;
using GlobalSettings;
using HarmonyLib;
using UnityEngine;

namespace ForgemasterCrest;

/// <summary>
/// The down attack: a jet of flame with the same width all the way along, which goes straight
/// down, or diagonally if left or right is held as well. It shoots out of
/// Hornet at a constant speed, and pushes her the other way for exactly as long as it takes to
/// reach its full length. Then the whole jet thins out and fades at once.
/// </summary>
internal sealed class FlameJet : MonoBehaviour
{
    /// <summary>How long the jet takes to disappear.</summary>
    private const float FadeTime = 0.14f;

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
    /// once she has left the jet behind. It burns away from there while it fades.
    /// </summary>
    private const float SoftStart = 0.5f, SoftStartBehind = 1.2f, SoftStartFaded = 3.5f;

    /// <summary>The same, but compared to how long the jet is.</summary>
    private const float MaxSoftStart = 0.7f;

    private const int TerrainMask = 1 << 8;

    private static float HalfWidth => Settings.JetWidth.Value / 2f;

    private readonly Vector2[] _area = new Vector2[4];
    private readonly HashSet<Collider2D> _touched = [];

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
    private float _length, _speed;
    private float _tip, _visibleTip;

    /// <summary>Where the jet goes, in world space.</summary>
    private Vector2 _aim = Vector2.down;

    /// <summary>
    /// How far away the terrain is along the middle of the jet, and how much further that gets
    /// towards the positive Y side.
    /// </summary>
    private float _surface, _slant;
    private Vector2 _surfaceNormal;

    /// <summary>Where the picture stays from now on, if it doesn't move along with Hornet anymore.</summary>
    private Matrix4x4? _leftAt;

    private float _faded;
    private float _endHitsIn;

    internal void Setup(HeroController hc, NailSlash slash, FlameTrail trail, DownBlastLift lift)
    {
        _instance = this;
        _hc = hc;
        _slash = slash;
        _trail = trail;
        _lift = lift;
        _bounce = GetComponent<HeroDownAttack>();
        _hitbox = GetComponent<PolygonCollider2D>();
        _vanillaRenderer = GetComponent<MeshRenderer>();
        _picture = new FlamePicture("Forge Jet", gameObject, hc, getStart: _ => 0f, getEnd: y => GetEnd(y));
        slash.AttackStarting += Ignite;
    }

    /// <summary>
    /// Every change to the hitbox can make the game think that it touches things anew, so this
    /// tells whether it's really the first time during this attack.
    /// </summary>
    internal bool IsFirstTouch(Collider2D other) => _touched.Add(other);

    private void Ignite()
    {
        _length = Settings.JetLength.Value;
        if (Gameplay.LongNeedleTool.IsEquipped)
            _length *= Gameplay.LongNeedleMultiplier.x;
        _speed = _length / Settings.JetTravelTime.Value;
        if (_hc.IsUsingQuickening)
            _speed *= _hc.Config.QuickAttackSpeedMult;

        float angle = GetSide() * Settings.JetAngle.Value * Mathf.Deg2Rad;
        _aim = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
        Point();
        _trail.Aim(_aim * FlameSpeed);

        _touched.Clear();
        _tip = _faded = 0f;
        _burning = _extending = true;
        _bounced = false;
        _leftAt = null;
        Reshape();
        _lift.Begin(_aim);
    }

    /// <summary>Ends the jet, and leaves what's still visible of it behind when Hornet moves.</summary>
    internal void LeaveBehind()
    {
        // Hornet can bounce more than once for the same jet.
        if (!_burning || _leftAt != null)
            return;
        _extending = false;
        _trail.Extinguish();
        Point();
        _leftAt = _picture.Place;
    }

    internal static void OnBounce(HeroController hc)
    {
        if (_instance && _instance!._hc == hc)
            _instance.LeaveBehind();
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
    /// Turns the attack in the direction of the jet. Hornet can turn around in the meantime, which
    /// mirrors everything that's attached to her.
    /// </summary>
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
        Point();

        if (_extending)
        {
            if (!_slash.IsDamagerActive || _hc.cState.dashing || _hc.controlReqlinquished)
            {
                _extending = false;
            }
            else if (_bounce.bounceQueued)
            {
                // The bounce takes over from here.
                _extending = false;
            }
            else
            {
                _tip = Mathf.Min(_tip + _speed * Time.fixedDeltaTime, _length);
                Reshape();
                _lift.Push();
                if (_visibleTip < _tip)
                    SplashOffTerrain();
                if (_tip >= _length)
                    _extending = false;
            }
        }
        else
        {
            _trail.Extinguish();
        }

        EndHitsAfterBounce();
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
        if (tinker)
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

    /// <summary>Negative X is the direction of the attack.</summary>
    private void SetArea(float halfWidth, float extra)
    {
        _area[0] = new Vector2(0.2f, halfWidth);
        _area[1] = new Vector2(-Mathf.Max(GetEnd(halfWidth, extra), 0.4f), halfWidth);
        _area[2] = new Vector2(-Mathf.Max(GetEnd(-halfWidth, extra), 0.4f), -halfWidth);
        _area[3] = new Vector2(0.2f, -halfWidth);
    }

    private void SplashOffTerrain()
    {
        Vector2 ground = transform.TransformPoint(new Vector3(-_visibleTip, 0f));
        Vector2 along = new(_surfaceNormal.y, -_surfaceNormal.x);
        // Most of a diagonal jet carries on in the same direction.
        float carry = Vector2.Dot(_aim, along) * FlameSpeed;
        for (int side = -1; side <= 1; side += 2)
        {
            FlameFx.Emit(
                ground + along * (side * Random.Range(0f, HalfWidth)) + _surfaceNormal * 0.2f,
                along * (side * Random.Range(4f, 12f) + carry) + _surfaceNormal * Random.Range(0.5f, 4f),
                size: 0.7f, lifetime: 0.3f);
        }
    }

    private void LateUpdate()
    {
        // The sprite that the game animates is only there for its timing.
        _vanillaRenderer.forceRenderingOff = true;

        if (_burning && !_extending)
        {
            _faded += Time.deltaTime / FadeTime;
            if (_faded >= 1f)
                _burning = false;
        }
        if (!_burning || _visibleTip <= 0f)
        {
            _picture.Hide();
            return;
        }

        Point();
        float soft = _leftAt == null ? SoftStart : Mathf.Lerp(SoftStartBehind, SoftStartFaded, _faded);
        _picture.Draw(
            HalfWidth, _tip, _length, _faded, Mathf.Min(soft, _visibleTip * MaxSoftStart), _leftAt);
    }

    private void OnDisable()
    {
        _burning = _extending = false;
        _picture?.Hide();
    }

    private void OnDestroy() => _picture?.Destroy();
}

[HarmonyPatch(typeof(HeroDownAttack), nameof(HeroDownAttack.OnTriggerEnter2D))]
internal static class FlameJetTouchPatch
{
    [HarmonyPrefix]
    private static bool OnlyOnce(HeroDownAttack __instance, Collider2D otherCollider) =>
        !__instance.TryGetComponent(out FlameJet jet) || jet.IsFirstTouch(otherCollider);
}

/// <summary>Every bounce off an enemy or a pod goes through this, right before Hornet moves.</summary>
[HarmonyPatch(typeof(HeroController), nameof(HeroController.DownspikeBounce))]
internal static class FlameJetBouncePatch
{
    [HarmonyPrefix]
    private static void StayInPlace(HeroController __instance) => FlameJet.OnBounce(__instance);
}
