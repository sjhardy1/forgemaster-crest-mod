using TeamCherry.NestedFadeGroup;
using UnityEngine;

namespace ForgemasterCrest;

/// <summary>
/// The warm glow around Hornet while she's shielded: an orange copy of the rays that Reaper has
/// after binding, with a soft light behind her.
/// </summary>
internal sealed class ForgeGlow : MonoBehaviour
{
    private const float FadeInTime = 0.25f, FadeOutTime = 0.2f;
    private const float PulsesPerSecond = 0.8f;

    private static readonly Color RayColour = new(1f, 0.62f, 0.25f);
    private static readonly Color LightColour = new(1f, 0.5f, 0.14f);

    /// <summary>The sprite is 4.8 units wide, and Hornet about 2.5 units tall.</summary>
    private static readonly (float scale, float alpha)[] LightLayers = [(1.5f, 0.55f), (3f, 0.24f)];

    private NestedFadeGroupTimedFader _fader = null!;
    private SpriteRenderer[] _rays = [];
    private readonly SpriteRenderer[] _lights = new SpriteRenderer[LightLayers.Length];
    private float _strength;
    private float _time;
    private bool _fading;

    internal static ForgeGlow? Create(HeroController hc)
    {
        NestedFadeGroupTimedFader original = hc.reaperModeEffect;
        if (!original)
            return null;

        GameObject copy = Instantiate(original.gameObject, hc.transform);
        copy.name = "Forgemaster Glow";
        copy.SetActive(false);
        copy.transform.localPosition = Vector3.zero;
        ForgeGlow glow = copy.AddComponent<ForgeGlow>();
        glow.Initialize(hc);
        return glow;
    }

    /// <summary>Starts the glow, or restarts it.</summary>
    internal void Show()
    {
        gameObject.SetActive(false);
        _fading = false;
        _strength = _time = 0f;
        gameObject.SetActive(true);
    }

    internal void Hide()
    {
        if (_fading || !gameObject.activeSelf)
            return;
        _fading = true;
        if (gameObject.activeInHierarchy)
            _fader.Fade(); // deactivates this at the end
        else
            gameObject.SetActive(false);
    }

    private void Initialize(HeroController hc)
    {
        _fader = GetComponent<NestedFadeGroupTimedFader>();

        // Reaper's own sounds and camera shake.
        foreach (AudioSource sound in GetComponentsInChildren<AudioSource>(includeInactive: true))
            sound.mute = true;
        foreach (CameraControlAnimationEvents shake in GetComponentsInChildren<CameraControlAnimationEvents>(includeInactive: true))
            shake.IsActive = false;

        foreach (ParticleSystem particles in GetComponentsInChildren<ParticleSystem>(includeInactive: true))
        {
            ParticleSystem.MainModule main = particles.main;
            Color colour = main.startColor.color;
            main.startColor = new Color(RayColour.r, RayColour.g, RayColour.b, colour.a);
        }
        _rays = GetComponentsInChildren<SpriteRenderer>(includeInactive: true);

        Transform glow = transform.Find("glow");
        Sprite? soft = glow ? glow.GetComponent<SpriteRenderer>().sprite : null;
        if (!soft)
        {
            ForgemasterCrestPlugin.Log.LogWarning("Couldn't find the light for the shield's glow.");
            return;
        }

        MeshRenderer hero = hc.GetComponent<MeshRenderer>();
        for (int i = 0; i < _lights.Length; i++)
        {
            GameObject go = new("Forge Light") { layer = gameObject.layer };
            go.transform.SetParent(transform, worldPositionStays: false);
            go.transform.localPosition = new Vector3(0f, 0f, 0.02f); // behind Hornet
            go.transform.localScale = Vector3.one * LightLayers[i].scale;

            SpriteRenderer light = go.AddComponent<SpriteRenderer>();
            light.sprite = soft;
            light.sortingLayerID = hero.sortingLayerID;
            light.sortingOrder = hero.sortingOrder;
            light.color = Color.clear;
            _lights[i] = light;
        }
    }

    // After the animator and the fade, which set the alpha.
    private void LateUpdate()
    {
        foreach (SpriteRenderer ray in _rays)
            ray.color = new Color(RayColour.r, RayColour.g, RayColour.b, ray.color.a);

        _time += Time.deltaTime;
        _strength = Mathf.MoveTowards(
            _strength, _fading ? 0f : 1f, Time.deltaTime / (_fading ? FadeOutTime : FadeInTime));
        float pulse = 0.87f + 0.13f * Mathf.Cos(_time * PulsesPerSecond * 2f * Mathf.PI);
        for (int i = 0; i < _lights.Length; i++)
        {
            if (!_lights[i])
                continue;
            Color colour = LightColour;
            colour.a = Mathf.Clamp01(LightLayers[i].alpha * Settings.ShieldGlow.Value * _strength * pulse);
            _lights[i].color = colour;
        }
    }
}
