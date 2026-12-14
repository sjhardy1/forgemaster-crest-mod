using System;
using System.Collections.Generic;
using GlobalEnums;
using HarmonyLib;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ForgemasterCrest;

/// <summary>
/// What's seen when an attack hits an enemy or something solid. Shaman's waves make a blue
/// flash and send orbs of energy back; this is an orange copy of the flash, with flames
/// instead of the orbs.
/// </summary>
internal sealed class FireImpact : MonoBehaviour
{
    private const int Flames = 22;
    private const float Spread = 38f;

    /// <summary>The range of hues in the blue flash.</summary>
    private const float MinHue = 0.45f, MaxHue = 0.85f;

    private static readonly Color FlashColour = new(1f, 0.66f, 0.3f), GlowColour = new(0.5f, 0.21f, 0.06f);

    private static GameObject? _prefab;

    private bool _pending;

    /// <summary>Makes an attack use this effect for everything it hits.</summary>
    internal static void AddTo(NailAttackBase attack)
    {
        GameObject? prefab = GetPrefab();
        if (!prefab)
            return;

        // Attacks that travel already have the effect from Shaman.
        NailSlashTravel travel = attack.GetComponent<NailSlashTravel>();
        if (travel)
            travel.impactPrefab = prefab;
        if (travel && travel.enabled)
            return;

        HashSet<GameObject> alreadyHit = [];
        Collider2D hitbox = attack.GetComponent<Collider2D>();
        attack.AttackStarting += alreadyHit.Clear;
        attack.EnemyDamager.HitResponded += hit =>
        {
            if (ShouldShow(hit) && alreadyHit.Add(hit.Target))
                Spawn(prefab!, attack.transform, hitbox.ClosestPoint(hit.Target.transform.position));
        };
        NailSlashTerrainThunk terrain = attack.GetComponentInChildren<NailSlashTerrainThunk>(includeInactive: true);
        if (terrain)
            terrain.Thunked += position => Spawn(prefab!, attack.transform, position);
    }

    /// <summary>The same rules as for travelling attacks.</summary>
    private static bool ShouldShow(DamageEnemies.HitResponse hit)
    {
        if (!hit.Target
            || (hit.LayerOnHit != PhysLayers.TERRAIN && hit.LayerOnHit != PhysLayers.ENEMIES && !hit.HealthManager))
        {
            return false;
        }
        return hit.Responder is not (HitRigidbody2D or ChainAttackForce or ChainInteraction)
            && (hit.Responder is not IBreakerBreakable breakable || breakable.gameObject.CompareTag("Recoiler"));
    }

    private static void Spawn(GameObject prefab, Transform attack, Vector2 position)
    {
        GameObject impact = prefab.Spawn(new Vector3(position.x, position.y, attack.position.z), attack.rotation);
        Vector3 facing = attack.lossyScale;
        Vector3 scale = prefab.transform.localScale;
        impact.transform.localScale = new Vector3(-Mathf.Sign(facing.x) * scale.x, Mathf.Sign(facing.y) * scale.y, scale.z);
    }

    private static GameObject? GetPrefab()
    {
        if (_prefab)
            return _prefab;

        Transform shaman = HeroController.instance.transform.Find("Attacks/Shaman/Slash");
        GameObject? original = shaman && shaman.TryGetComponent(out NailSlashTravel travel) ? travel.impactPrefab : null;
        if (!original)
        {
            ForgemasterCrestPlugin.Log.LogWarning("Couldn't find Shaman's hit effect.");
            return null;
        }

        // Inside something inactive, so that it only comes alive once it's spawned.
        GameObject holder = new("Forgemaster Prefabs");
        holder.SetActive(false);
        DontDestroyOnLoad(holder);
        GameObject prefab = Instantiate(original!, holder.transform);
        prefab.name = "Forgemaster Fire Impact";

        foreach (ParticleSystem orbs in prefab.GetComponentsInChildren<ParticleSystem>(includeInactive: true))
            DestroyImmediate(orbs.gameObject);
        foreach (SpriteRenderer sprite in prefab.GetComponentsInChildren<SpriteRenderer>(includeInactive: true))
        {
            // One is a blue picture, and the other a white glow that's tinted blue.
            bool isGlow = sprite.name.EndsWith("(1)", StringComparison.Ordinal);
            sprite.color = isGlow ? GlowColour : FlashColour;
            if (isGlow)
                continue;
            try
            {
                sprite.sprite = Recolour.Shift(sprite.sprite, MinHue, MaxHue);
            }
            catch (Exception e)
            {
                ForgemasterCrestPlugin.Log.LogError($"Couldn't recolour Shaman's hit effect: {e}");
            }
        }
        prefab.AddComponent<FireImpact>();
        return _prefab = prefab;
    }

    private void OnEnable() => _pending = true;

    /// <summary>Not in OnEnable, because a new object can be enabled twice while it's spawned.</summary>
    private void LateUpdate()
    {
        if (!_pending)
            return;
        _pending = false;

        Vector2 position = transform.position;
        Vector2 toHero = (Vector2)HeroController.instance.transform.position - position;
        float angle = Mathf.Atan2(toHero.y, toHero.x) * Mathf.Rad2Deg;
        for (int i = 0; i < Flames; i++)
        {
            float direction = (angle + Random.Range(-Spread, Spread)) * Mathf.Deg2Rad;
            FlameFx.Emit(
                position + Random.insideUnitCircle * 0.3f,
                new Vector2(Mathf.Cos(direction), Mathf.Sin(direction)) * Random.Range(3f, 15f) + Vector2.up,
                size: 0.75f, lifetime: 0.4f);
        }
    }
}

/// <summary>The white sparks of hitting solid ground are orange as well for Forgemaster's attacks.</summary>
internal static class TerrainSparks
{
    private static readonly Color SparkColour = new(1f, 0.6f, 0.22f);

    /// <summary>Whether one of them is hitting something right now.</summary>
    internal static bool IsForgemaster { get; set; }

    internal static void OnSpawned(GameObject prefab, GameObject spawned)
    {
        // Enemies and other crests share these, so the colour has to be undone for them.
        if (prefab == GlobalSettings.Effects.EnemyNailTerrainThunk && spawned.TryGetComponent(out SpriteRenderer sparks))
            sparks.color = IsForgemaster ? SparkColour : Color.white;
    }
}

[HarmonyPatch(typeof(NailSlashTerrainThunk))]
internal static class TerrainSparksPatch
{
    [HarmonyPatch(nameof(NailSlashTerrainThunk.HandleCollision))]
    [HarmonyPrefix]
    private static void StartHit(NailSlashTerrainThunk __instance) =>
        TerrainSparks.IsForgemaster = __instance.GetComponentInParent<FlameTrail>();

    [HarmonyPatch(nameof(NailSlashTerrainThunk.HandleCollision))]
    [HarmonyPostfix]
    private static void EndHit() => TerrainSparks.IsForgemaster = false;

    [HarmonyPatch(nameof(NailSlashTerrainThunk.HandleQueuedCollision))]
    [HarmonyPrefix]
    private static void StartQueuedHit(NailSlashTerrainThunk __instance) =>
        TerrainSparks.IsForgemaster = __instance.GetComponentInParent<FlameTrail>();

    [HarmonyPatch(nameof(NailSlashTerrainThunk.HandleQueuedCollision))]
    [HarmonyPostfix]
    private static void EndQueuedHit() => TerrainSparks.IsForgemaster = false;
}
