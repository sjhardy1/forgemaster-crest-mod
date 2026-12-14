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
    /// <summary>How long the jet takes to disappear, and how thin it is by then.</summary>
    private const float FadeTime = 0.14f, FadedWidth = 0.3f;

    /// <summary>How long the jet can keep hitting things after Hornet bounced off something.</summary>
    private const float HitTimeAfterBounce = 0.1f;

    /// <summary>The picture is wider than the hitbox, because its edges are soft.</summary>
    private const float PictureWidth = 1.55f;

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

    /// <summary>The white middle would look grey where it's see-through.</summary>
    private static readonly Color StartColour = new(1f, 0.4f, 0.08f);

    /// <summary>How many pieces the soft start is made of. The rest of the jet is another one.</summary>
    private const int SoftPieces = 8;

    private const int Frames = 3;
    private const float FramesPerSecond = 24f;
    private const int TerrainMask = 1 << 8;

    private static float HalfWidth => Settings.JetWidth.Value / 2f;

    private readonly Vector2[] _area = new Vector2[4];
    private readonly Vector3[] _vertices = new Vector3[(SoftPieces + 2) * 2];
    private readonly Vector2[] _uvs = new Vector2[(SoftPieces + 2) * 2];
    private readonly Color[] _colours = new Color[(SoftPieces + 2) * 2];
    private readonly HashSet<Collider2D> _touched = [];

    private static FlameJet? _instance;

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
        _leftAt = _picture.transform.localToWorldMatrix;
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
        _picture.enabled = _burning && _visibleTip > 0f;
        if (_picture.enabled)
        {
            Point();
            DrawPicture();
        }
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
        int[] triangles = new int[(SoftPieces + 1) * 6];
        for (int piece = 0; piece <= SoftPieces; piece++)
        {
            int corner = piece * 2, i = piece * 6;
            triangles[i] = corner;
            triangles[i + 1] = triangles[i + 4] = corner + 1;
            triangles[i + 2] = triangles[i + 3] = corner + 2;
            triangles[i + 5] = corner + 3;
        }
        _mesh.triangles = triangles;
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
        float halfWidth = HalfWidth * PictureWidth * Mathf.Lerp(FadedWidth, 1f, (1f - _faded) * (1f - _faded));
        float alpha = 1f - _faded * _faded;
        float soft = _leftAt == null ? SoftStart : Mathf.Lerp(SoftStartBehind, SoftStartFaded, _faded);
        soft = Mathf.Min(soft, _visibleTip * MaxSoftStart);
        for (int i = 0; i < _vertices.Length; i++)
        {
            int column = i / 2;
            bool upper = i % 2 == 0;
            // 0 at the very start of the jet, 1 where it has its full width.
            float along = Mathf.Min((float)column / SoftPieces, 1f);
            float y = halfWidth * Mathf.Sqrt(along * (2f - along)) * (upper ? 1f : -1f);
            float end = GetEnd(y);
            float distance = column > SoftPieces ? end : Mathf.Min(along * soft, end);

            _vertices[i] = new Vector3(-distance, y);
            if (_leftAt is { } place)
                _vertices[i] = _picture.transform.InverseTransformPoint(place.MultiplyPoint3x4(_vertices[i]));
            Color colour = Color.Lerp(StartColour, Color.white, along);
            colour.a = alpha * Mathf.SmoothStep(0f, 1f, along);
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

/// <summary>Every bounce off an enemy or a pod goes through this, right before Hornet moves.</summary>
[HarmonyPatch(typeof(HeroController), nameof(HeroController.DownspikeBounce))]
internal static class FlameJetBouncePatch
{
    [HarmonyPrefix]
    private static void StayInPlace(HeroController __instance) => FlameJet.OnBounce(__instance);
}
