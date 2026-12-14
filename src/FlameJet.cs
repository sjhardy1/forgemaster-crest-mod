using System.Collections.Generic;
using GlobalSettings;
using HarmonyLib;
using UnityEngine;

namespace ForgemasterCrest;

/// <summary>
/// The down attack: a jet of flame with the same width all the way along. It shoots out of
/// Hornet at a constant speed, and pushes her upwards for exactly as long as it takes to reach
/// its full length. Then the whole jet thins out and fades at once.
/// </summary>
internal sealed class FlameJet : MonoBehaviour
{
    internal const float Length = 8.7f;
    internal const float HalfWidth = 0.55f;

    /// <summary>How long the jet takes to reach its full length.</summary>
    internal const float TravelTime = 0.22f;

    /// <summary>How long the jet takes to disappear, and how thin it is by then.</summary>
    private const float FadeTime = 0.14f, FadedWidth = 0.3f;

    /// <summary>How long the jet can keep hitting things after Hornet bounced off something.</summary>
    private const float HitTimeAfterBounce = 0.1f;

    /// <summary>The picture is a bit wider than the hitbox, because its edges are soft.</summary>
    private const float PictureHalfWidth = 0.85f;

    private const int Frames = 3;
    private const float FramesPerSecond = 24f;
    private const int TerrainMask = 1 << 8;

    private readonly Vector2[] _area = new Vector2[4];
    private readonly Vector3[] _vertices = new Vector3[4];
    private readonly Vector2[] _uvs = new Vector2[4];
    private readonly Color[] _colours = new Color[4];
    private readonly HashSet<Collider2D> _touched = [];

    private HeroController _hc = null!;
    private NailSlash _slash = null!;
    private HeroDownAttack _bounce = null!;
    private PolygonCollider2D _hitbox = null!;
    private Renderer _vanillaRenderer = null!;
    private FlameTrail _trail = null!;
    private DownBlastLift _lift = null!;

    private static Material? _material;
    private Mesh _mesh = null!;
    private MeshRenderer _picture = null!;

    private bool _burning, _extending, _bounced;
    private float _length, _speed;
    private float _tip, _visibleTip;
    private float _faded;
    private float _endHitsIn;

    internal void Setup(HeroController hc, NailSlash slash, FlameTrail trail, DownBlastLift lift)
    {
        _hc = hc;
        _slash = slash;
        _trail = trail;
        _lift = lift;
        _bounce = GetComponent<HeroDownAttack>();
        _hitbox = GetComponent<PolygonCollider2D>();
        _vanillaRenderer = GetComponent<MeshRenderer>();
        CreatePicture();
        slash.AttackStarting += Ignite;
    }

    /// <summary>
    /// Every change to the hitbox can make the game think that it touches things anew, so this
    /// tells whether it's really the first time during this attack.
    /// </summary>
    internal bool IsFirstTouch(Collider2D other) => _touched.Add(other);

    private void Ignite()
    {
        _length = Length;
        if (Gameplay.LongNeedleTool.IsEquipped)
            _length *= Gameplay.LongNeedleMultiplier.x;
        _speed = _length / TravelTime;
        if (_hc.IsUsingQuickening)
            _speed *= _hc.Config.QuickAttackSpeedMult;

        _touched.Clear();
        _tip = _faded = 0f;
        _burning = _extending = true;
        _bounced = false;
        Reshape();
        _lift.Begin();
    }

    private void FixedUpdate()
    {
        if (!_burning)
            return;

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
        float size = Mathf.Abs(transform.lossyScale.x);
        Vector2 nozzle = transform.position;
        _visibleTip = _tip;
        if (size > 0f && Helper.IsLineHittingNoTriggers(
            nozzle, nozzle + Vector2.down * (_tip * size), TerrainMask, null, out RaycastHit2D hit))
        {
            // Slightly into the ground, so that there's no gap on uneven floors.
            _visibleTip = Mathf.Min(_tip, hit.distance / size + 0.2f);
        }

        // Further in than that, because this has to touch the ground to hit it.
        float end = Mathf.Max(Mathf.Min(_tip, _visibleTip + 0.3f), 0.4f);
        SetArea(end, HalfWidth);
        _hitbox.points = _area;
        PolygonCollider2D tinker = _slash.clashTinkPoly;
        if (tinker)
        {
            SetArea(end, HalfWidth * 0.7f);
            tinker.points = _area;
        }

        SetArea(Mathf.Max(_visibleTip, 0.4f), HalfWidth);
        _trail.Reshape(_area);
    }

    /// <summary>Negative X is the direction of the attack.</summary>
    private void SetArea(float end, float halfWidth)
    {
        _area[0] = new Vector2(0.2f, halfWidth);
        _area[1] = new Vector2(-end, halfWidth);
        _area[2] = new Vector2(-end, -halfWidth);
        _area[3] = new Vector2(0.2f, -halfWidth);
    }

    private void SplashOffTerrain()
    {
        Vector2 ground = transform.TransformPoint(new Vector3(-_visibleTip, 0f));
        for (int side = -1; side <= 1; side += 2)
        {
            FlameFx.Emit(
                ground + new Vector2(side * Random.Range(0f, HalfWidth), 0.2f),
                new Vector2(side * Random.Range(4f, 12f), Random.Range(0.5f, 4f)),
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
        _picture.enabled = _burning && _visibleTip > 0f;
        if (_picture.enabled)
            DrawPicture();
    }

    private void OnDisable()
    {
        _burning = _extending = false;
        if (_picture)
            _picture.enabled = false;
    }

    private void OnDestroy() => Destroy(_mesh);

    private void CreatePicture()
    {
        if (!_material)
            _material = new Material(Shader.Find("Sprites/Default")) { mainTexture = Art.LoadTexture("jet") };

        GameObject go = new("Forge Jet") { layer = gameObject.layer };
        go.transform.SetParent(transform, worldPositionStays: false);
        // Behind Hornet.
        go.transform.localPosition = new Vector3(0f, 0f, 0.01f);

        _mesh = new Mesh { name = "Forge Jet" };
        _mesh.MarkDynamic();
        _mesh.vertices = _vertices;
        _mesh.uv = _uvs;
        _mesh.colors = _colours;
        _mesh.triangles = [0, 1, 2, 2, 1, 3];
        go.AddComponent<MeshFilter>().sharedMesh = _mesh;

        _picture = go.AddComponent<MeshRenderer>();
        _picture.sharedMaterial = _material;
        _picture.enabled = false;
        if (_hc.TryGetComponent(out MeshRenderer hero))
        {
            _picture.sortingLayerID = hero.sortingLayerID;
            _picture.sortingOrder = hero.sortingOrder;
        }
    }

    private void DrawPicture()
    {
        int tick = (int)(Time.time * FramesPerSecond);
        float bottom = (float)(tick % Frames) / Frames, top = bottom + 1f / Frames;
        if (tick / Frames % 2 == 1)
            (bottom, top) = (top, bottom);

        // Thins quickly at first, while it's still bright.
        float halfWidth = PictureHalfWidth * Mathf.Lerp(FadedWidth, 1f, (1f - _faded) * (1f - _faded));
        Color colour = new(1f, 1f, 1f, 1f - _faded * _faded);
        for (int i = 0; i < 4; i++)
        {
            float distance = i < 2 ? 0f : _visibleTip;
            bool upper = i % 2 == 0;
            _vertices[i] = new Vector3(-distance, upper ? halfWidth : -halfWidth);
            _colours[i] = colour;
            // The flames move along with the tip, so they visibly stream out of Hornet.
            _uvs[i] = new Vector2(1f - (_tip - distance) / _length, upper ? top : bottom);
        }
        _mesh.vertices = _vertices;
        _mesh.uv = _uvs;
        _mesh.colors = _colours;
        _mesh.RecalculateBounds();
    }
}

[HarmonyPatch(typeof(HeroDownAttack), nameof(HeroDownAttack.OnTriggerEnter2D))]
internal static class FlameJetTouchPatch
{
    [HarmonyPrefix]
    private static bool OnlyOnce(HeroDownAttack __instance, Collider2D otherCollider) =>
        !__instance.TryGetComponent(out FlameJet jet) || jet.IsFirstTouch(otherCollider);
}
