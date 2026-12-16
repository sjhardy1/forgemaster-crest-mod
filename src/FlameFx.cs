using UnityEngine;

namespace ForgemasterCrest;

/// <summary>
/// One shared, world-space particle system that draws every flame in the mod. Each flame is one
/// of the five wisps of smoke in the game's own "wispy_smoke_particle_effect" texture (the wisps
/// off the ends of the updrafts in the Far Fields), coloured like fire and drawn out along the
/// way it moves. Without that texture, the mod's own teardrop is used instead.
/// </summary>
internal static class FlameFx
{
    private const string WispTextureName = "wispy_smoke_particle_effect";
    private const int WispFrames = 5;

    /// <summary>The wisps are faint smoke, so fire needs them much more solid.</summary>
    private const float WispOpacity = 2.2f;

    /// <summary>The colours of the wisps' thinnest edges, their middles and their thickest parts.</summary>
    private static readonly Color Cold = new(0.75f, 0.16f, 0.04f), Warm = new(1f, 0.5f, 0.12f), Hot = new(1f, 0.93f, 0.65f);

    private static ParticleSystem? _system;
    private static Texture2D? _wisps;
    private static bool _triedWisps;

    private static ParticleSystem Flames => _system ? _system! : _system = Create();

    /// <summary>Null if the game's texture couldn't be found.</summary>
    private static Texture2D? Wisps
    {
        get
        {
            if (_wisps || _triedWisps)
                return _wisps;
            _triedWisps = true;
            try
            {
                _wisps = CreateWisps();
            }
            catch (System.Exception e)
            {
                ForgemasterCrestPlugin.Log.LogWarning($"Couldn't colour the game's wisps: {e.Message}");
            }
            if (!_wisps)
                ForgemasterCrestPlugin.Log.LogWarning($"Couldn't find the game's {WispTextureName} texture, so flames are teardrops.");
            return _wisps;
        }
    }

    internal static void Emit(Vector2 position, Vector2 velocity, float size, float lifetime)
    {
        ParticleSystem flames = Flames;
        size *= Random.Range(0.7f, 1.3f);
        bool wisps = _wisps;
        flames.Emit(
            new ParticleSystem.EmitParams
            {
                position = new Vector3(position.x, position.y, -0.01f),
                velocity = velocity,
                // The wisps are wide, so lying along the way they move they're drawn out into
                // tongues of flame. The flames' sizes were made for the teardrop, which fills
                // more of its picture.
                startSize3D = wisps ? new Vector3(size * 1.9f, size * 1.2f, 1f) : new Vector3(size, size, 1f),
                startLifetime = lifetime * Random.Range(0.7f, 1.3f),
                rotation = wisps ? WispRotation(velocity) : Random.Range(-25f, 25f),
            },
            count: 1);
    }

    /// <summary>Along the way it moves, or any way at all if it hardly moves.</summary>
    /// <remarks>Particles turn the other way round from the angle of a vector.</remarks>
    private static float WispRotation(Vector2 velocity) => velocity.sqrMagnitude > 0.25f
        ? -Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg + Random.Range(-10f, 10f)
        : Random.Range(0f, 360f);

    /// <summary>
    /// A copy of the game's wisps, more solid and coloured by how thick the smoke is: pale yellow
    /// where it's thickest, through orange to red at its thinnest edges.
    /// </summary>
    private static Texture2D? CreateWisps()
    {
        Texture2D? smoke = Art.FindGameTexture(WispTextureName);
        if (!smoke)
            return null;
        Texture2D copy = Recolour.CopyRegion(smoke!, Vector2.zero, Vector2.one);
        Color[] pixels = copy.GetPixels();
        for (int i = 0; i < pixels.Length; i++)
        {
            Color pixel = pixels[i];
            float alpha = Mathf.Clamp01(pixel.a * WispOpacity);
            float heat = Mathf.Clamp01(alpha * 0.9f + pixel.r * alpha * 0.6f);
            Color colour = heat < 0.5f ? Color.Lerp(Cold, Warm, heat * 2f) : Color.Lerp(Warm, Hot, heat * 2f - 1f);
            colour.a = alpha;
            pixels[i] = colour;
        }
        Object.Destroy(copy);

        Texture2D wisps = new(smoke!.width, smoke.height, TextureFormat.RGBA32, mipChain: true)
        {
            name = "Forgemaster Flame Wisps",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear,
        };
        wisps.SetPixels(pixels);
        wisps.Apply(updateMipmaps: true, makeNoLongerReadable: true);
        return wisps;
    }

    /// <summary>Flames bursting outwards in every direction.</summary>
    internal static void Burst(Vector2 centre, int count, float speed, float size)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 dir = Random.insideUnitCircle;
            Emit(centre + dir * 0.6f, dir * speed + Vector2.up * 2f, size, 0.45f);
        }
    }

    /// <summary>A wall of flame erupting from the ground, tallest in the middle.</summary>
    internal static void Eruption(Vector2 ground, float halfWidth, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float x = Random.Range(-1f, 1f);
            float height = Mathf.Lerp(14f, 4f, Mathf.Abs(x));
            Emit(
                ground + new Vector2(x * halfWidth, Random.Range(0f, 0.4f)),
                new Vector2(x * 3f, Random.Range(0.3f, 1f) * height),
                1.5f, 0.5f);
        }
    }

    private static ParticleSystem Create()
    {
        GameObject go = new("Forgemaster Flames");
        Object.DontDestroyOnLoad(go);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = false;
        main.loop = true;
        main.startSpeed = 0;
        main.startSize3D = true;
        main.maxParticles = 1500;

        // Particles only ever come from Emit().
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.enabled = false;
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = false;

        ParticleSystemRenderer renderer = AddFlameLook(ps);

        // Draw on the same layer as Hornet.
        if (HeroController.instance && HeroController.instance.TryGetComponent(out MeshRenderer hero))
        {
            renderer.sortingLayerID = hero.sortingLayerID;
            renderer.sortingOrder = hero.sortingOrder;
        }

        ps.Play();
        return ps;
    }

    /// <summary>
    /// A burst of flames that plays whenever it's activated, even while the game is paused.
    /// </summary>
    /// <param name="template">Something to draw the flames in front of.</param>
    internal static GameObject CreateMenuBurst(Transform parent, Renderer? template)
    {
        GameObject go = new("Forgemaster Equip Flames") { layer = parent.gameObject.layer };
        go.SetActive(false);
        go.transform.SetParent(parent, worldPositionStays: false);
        go.transform.localPosition = new Vector3(0f, -0.15f, -0.4f);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.useUnscaledTime = true;
        main.playOnAwake = true;
        main.loop = false;
        main.duration = 0.35f;
        main.startSpeed = 0.5f;
        // The wisps fill less of their picture than the teardrop.
        main.startSize = Wisps ? new ParticleSystem.MinMaxCurve(0.65f, 1.3f) : new ParticleSystem.MinMaxCurve(0.45f, 0.9f);
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
        // In radians. Wisps rise upwards, the way that they're drawn out.
        main.startRotation = Wisps
            ? new ParticleSystem.MinMaxCurve(-Mathf.PI / 2f - 0.3f, -Mathf.PI / 2f + 0.3f)
            : new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 60f;
        emission.SetBursts([new ParticleSystem.Burst(0f, 22)]);

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.6f;

        ParticleSystem.VelocityOverLifetimeModule rise = ps.velocityOverLifetime;
        rise.enabled = true;
        rise.space = ParticleSystemSimulationSpace.Local;
        rise.x = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
        rise.y = new ParticleSystem.MinMaxCurve(1f, 2.6f);
        rise.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        ParticleSystemRenderer renderer = AddFlameLook(ps);
        if (template)
        {
            renderer.sortingLayerID = template!.sortingLayerID;
            renderer.sortingOrder = template.sortingOrder + 1;
        }
        return go;
    }

    private static ParticleSystemRenderer AddFlameLook(ParticleSystem ps)
    {
        Texture2D? wisps = Wisps;
        if (wisps)
            return AddWispLook(ps, wisps!);

        Gradient heat = new();
        heat.SetKeys(
            [
                new GradientColorKey(new Color(1f, 0.95f, 0.65f), 0f),
                new GradientColorKey(new Color(1f, 0.62f, 0.15f), 0.3f),
                new GradientColorKey(new Color(0.85f, 0.2f, 0.05f), 0.75f),
                new GradientColorKey(new Color(0.25f, 0.06f, 0.05f), 1f),
            ],
            [
                new GradientAlphaKey(0.9f, 0f),
                new GradientAlphaKey(0.75f, 0.5f),
                new GradientAlphaKey(0f, 1f),
            ]);
        ParticleSystem.ColorOverLifetimeModule colour = ps.colorOverLifetime;
        colour.enabled = true;
        colour.color = heat;

        ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.25f));

        ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.material = new Material(Shader.Find("Sprites/Default")) { mainTexture = Art.LoadTexture("flame") };
        return renderer;
    }

    private static ParticleSystemRenderer AddWispLook(ParticleSystem ps, Texture2D wisps)
    {
        // Each is one of the wisps, picked at random, for its whole life.
        ParticleSystem.TextureSheetAnimationModule sheet = ps.textureSheetAnimation;
        sheet.enabled = true;
        sheet.mode = ParticleSystemAnimationMode.Grid;
        sheet.numTilesX = 1;
        sheet.numTilesY = WispFrames;
        sheet.animation = ParticleSystemAnimationType.WholeSheet;
        sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f, 0.999f);

        // The texture has the colours of fire already; this only cools them down with age.
        Gradient cooling = new();
        cooling.SetKeys(
            [
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(new Color(1f, 0.8f, 0.6f), 0.45f),
                new GradientColorKey(new Color(0.6f, 0.25f, 0.2f), 1f),
            ],
            [
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 0.12f),
                new GradientAlphaKey(0.8f, 0.55f),
                new GradientAlphaKey(0f, 1f),
            ]);
        ParticleSystem.ColorOverLifetimeModule colour = ps.colorOverLifetime;
        colour.enabled = true;
        colour.color = cooling;

        // Billowing out a little, and drawing back in as they die down.
        ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(
            1f, new AnimationCurve(new Keyframe(0f, 0.85f), new Keyframe(0.6f, 1.15f), new Keyframe(1f, 0.85f)));

        ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.material = new Material(Shader.Find("Sprites/Default")) { mainTexture = wisps };
        return renderer;
    }
}
