using GlobalSettings;
using UnityEngine;

namespace ForgemasterCrest;

/// <summary>
/// A column of flame that shoots up out of the ground in front of Hornet, like the down attack's
/// jet the other way around. It stays where it started instead of following her, and burns away
/// from the bottom once it has reached its full height.
/// </summary>
internal sealed class FlamePillar : MonoBehaviour
{
    private const float FadeTime = 0.2f;

    /// <summary>How far below Hornet's feet the ground can be. Otherwise it starts at her feet.</summary>
    private const float MaxDrop = 3f;

    private const float FlameSpeed = 12f;

    /// <summary>How far the pillar reaches into the ground, so that there's no gap on uneven floors.</summary>
    private const float Depth = 0.2f;

    /// <summary>Limits how slanted the bottom of the pillar can be.</summary>
    private const float MaxSlant = 1.2f;

    /// <summary>
    /// How much of the start is tapered and see-through without any ground there, and how much of
    /// the pillar's height that is once it has faded.
    /// </summary>
    private const float SoftStart = 1f, SoftStartFaded = 0.6f;

    private const int TerrainMask = 1 << 8;

    /// <summary>Long Needle makes it wider as well as taller, like the regular slashes.</summary>
    private static float HalfWidth =>
        Settings.PillarWidth.Value / 2f * FlameImbuement.LongNeedleMultiplier;

    /// <summary>The same in world units, since Flintslate makes the attack bigger.</summary>
    private float WorldHalfWidth => HalfWidth * transform.TransformVector(Vector3.up).magnitude;

    private readonly Vector2[] _area = new Vector2[4];

    private HeroController _hc = null!;
    private NailSlash _slash = null!;
    private PolygonCollider2D _hitbox = null!;
    private Renderer _vanillaRenderer = null!;
    private FlameTrail _trail = null!;
    private FlamePicture _picture = null!;

    private bool _burning, _extending, _grounded;
    private Vector3 _base;
    private Vector2 _normal;
    private float _height, _speed;
    private float _tip, _ceiling, _slant, _faded;

    internal void Setup(HeroController hc, NailSlash slash, FlameTrail trail)
    {
        _hc = hc;
        _slash = slash;
        _trail = trail;
        _hitbox = GetComponent<PolygonCollider2D>();
        _vanillaRenderer = GetComponent<MeshRenderer>();
        _picture = new FlamePicture("Forge Pillar", gameObject, hc, GetStart, GetEnd);
    }

    /// <param name="side">-1 if it should be to the left of Hornet, or 1 for the right.</param>
    internal void Erupt(int side)
    {
        _height = Settings.PillarHeight.Value * FlameImbuement.LongNeedleMultiplier;
        _speed = _height / Settings.PillarTravelTime.Value;
        if (_hc.IsUsingQuickening)
            _speed *= _hc.Config.QuickAttackSpeedMult;

        _slash.StartSlash();
        // The size is only right from here on, because starting the attack sets it.
        FindGround(side);
        Pin();
        FindCeiling();

        _trail.Aim(Vector2.up * FlameSpeed);
        _tip = _faded = 0f;
        _burning = _extending = true;
        Reshape();
    }

    private void FindGround(int side)
    {
        Vector2 hero = _hc.transform.position;
        float distance = Settings.PillarDistance.Value;
        float halfWidth = WorldHalfWidth;
        // Stays in front of walls.
        if (Helper.IsLineHittingNoTriggers(
            hero, hero + new Vector2(side * (distance + halfWidth), 0f), TerrainMask, null, out RaycastHit2D wall))
        {
            distance = Mathf.Max(wall.distance - halfWidth, 0f);
        }

        float feet = _hc.col2d.bounds.min.y;
        Vector2 above = new(hero.x + side * distance, hero.y);
        _grounded = Helper.IsLineHittingNoTriggers(
            above, new Vector2(above.x, feet - MaxDrop), TerrainMask, null, out RaycastHit2D ground);
        _normal = _grounded ? ground.normal : Vector2.up;
        _base = new Vector3(above.x, _grounded ? ground.point.y : feet, _hc.transform.position.z);
    }

    private void FindCeiling()
    {
        Vector2 side = ((Vector2)transform.TransformVector(Vector3.up)).normalized;
        _slant = _normal.y > 0.01f
            ? Mathf.Clamp(-Vector2.Dot(side, _normal) / _normal.y, -MaxSlant, MaxSlant)
            : 0f;

        float size = transform.TransformVector(Vector3.right).magnitude;
        Vector2 start = _base + Vector3.up * 0.5f;
        _ceiling = Helper.IsLineHittingNoTriggers(
            start, start + Vector2.up * (_height * size), TerrainMask, null, out RaycastHit2D hit)
            ? (hit.distance + 0.5f) / size + Depth
            : float.PositiveInfinity;
    }

    /// <summary>
    /// Keeps the pillar in its place, since it's attached to Hornet like all of her attacks.
    /// Negative X is the direction of the attack.
    /// </summary>
    private void Pin()
    {
        transform.position = _base;
        // This points up no matter which way Hornet faces.
        transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
    }

    private void FixedUpdate()
    {
        if (!_burning)
            return;
        Pin();
        if (!_extending)
            return;

        if (_slash.IsDamagerActive)
        {
            _tip = Mathf.Min(_tip + _speed * Time.fixedDeltaTime, _height);
            Reshape();
            if (_grounded)
                SplashOffGround();
        }
        if (_tip >= _height || !_slash.IsDamagerActive)
        {
            _extending = false;
            _trail.Extinguish();
        }
    }

    // The flames around the pillar are placed in LateUpdate.
    private void Update()
    {
        if (_burning)
            Pin();
    }

    /// <summary>Follows the slope of the ground.</summary>
    private float GetStart(float y) => _grounded ? _slant * y - Depth : 0f;

    private float GetEnd(float y) => Mathf.Max(Mathf.Min(_tip, _ceiling), GetStart(y));

    /// <summary>Makes the hitbox and the flames match the current height.</summary>
    private void Reshape()
    {
        _area[0] = new Vector2(-GetStart(HalfWidth), HalfWidth);
        _area[1] = new Vector2(-GetStart(HalfWidth) - 0.4f, HalfWidth);
        _area[2] = new Vector2(-GetStart(-HalfWidth) - 0.4f, -HalfWidth);
        _area[3] = new Vector2(-GetStart(-HalfWidth), -HalfWidth);
        _area[1].x = Mathf.Min(_area[1].x, -GetEnd(HalfWidth));
        _area[2].x = Mathf.Min(_area[2].x, -GetEnd(-HalfWidth));
        _hitbox.points = _area;
        _trail.Reshape(_area);
    }

    private void SplashOffGround()
    {
        Vector2 along = new(_normal.y, -_normal.x);
        float halfWidth = WorldHalfWidth;
        for (int side = -1; side <= 1; side += 2)
        {
            FlameFx.Emit(
                (Vector2)_base + along * (side * Random.Range(0f, halfWidth)) + _normal * 0.2f,
                along * (side * Random.Range(2f, 9f)) + _normal * Random.Range(1f, 6f),
                size: 0.8f * FlameImbuement.FlameSize, lifetime: 0.3f);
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
        if (!_burning || _tip <= 0f)
        {
            _picture.Hide();
            return;
        }

        Pin();
        float visible = Mathf.Min(_tip, _ceiling);
        float soft = Mathf.Lerp(
            _grounded ? 0f : Mathf.Min(SoftStart, visible * SoftStartFaded), visible * SoftStartFaded, _faded);
        _picture.Draw(HalfWidth, _tip, _height, _faded, soft);
    }

    private void OnDisable()
    {
        _burning = _extending = false;
        _picture?.Hide();
    }

    private void OnDestroy() => _picture?.Destroy();
}
