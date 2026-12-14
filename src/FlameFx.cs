using UnityEngine;

namespace ForgemasterCrest;

/// <summary>One shared, world-space particle system that draws every flame in the mod.</summary>
internal static class FlameFx
{
    private static ParticleSystem? _system;

    private static ParticleSystem Flames => _system ? _system! : _system = Create();

    internal static void Emit(Vector2 position, Vector2 velocity, float size, float lifetime)
    {
        Flames.Emit(
            new ParticleSystem.EmitParams
            {
                position = new Vector3(position.x, position.y, -0.01f),
                velocity = velocity,
                startSize = size * Random.Range(0.7f, 1.3f),
                startLifetime = lifetime * Random.Range(0.7f, 1.3f),
                rotation = Random.Range(-25f, 25f),
            },
            count: 1);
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
        main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.9f);
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
        main.startRotation = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);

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
}
