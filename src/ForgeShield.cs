using System;
using UnityEngine;

namespace ForgemasterCrest;

/// <summary>
/// The shielded state granted by binding. It restores a mask at regular intervals and blocks
/// a hit, which ends it early. Multibinder makes it heal more, and Warding Bell makes it block
/// a second hit.
/// </summary>
internal sealed class ForgeShield : MonoBehaviour
{
    private const int Heals = 3, MultibinderHeals = 4;
    private const float HealInterval = 3f, MultibinderHealInterval = 2.5f;
    private const int Blocks = 1, WardingBellBlocks = 2;

    private static ForgeShield? _instance;

    private HeroController _hc = null!;
    private SpriteFlash.FlashHandle _glow;
    private float _timer;
    private float _interval;
    private int _healsLeft;
    private int _blocksLeft;
    private GameObject? _hitEffect;

    internal static bool IsActive { get; private set; }

    /// <summary>Whether the shield will survive the next hit.</summary>
    internal static bool IsReinforced => IsActive && _instance && _instance!._blocksLeft > 1;

    /// <summary>Starts the shielded state, or restarts it if it's already running.</summary>
    internal static void Raise()
    {
        if (_instance)
            _instance!.StartShield();
    }

    /// <summary>Blocks a hit, which uses up the shield unless it's reinforced.</summary>
    internal static void Block()
    {
        if (_instance)
            _instance!.BlockHit();
    }

    private void Awake()
    {
        _instance = this;
        _hc = GetComponent<HeroController>();
        IsActive = false;
    }

    private void OnDestroy()
    {
        if (_instance != this)
            return;
        _instance = null;
        IsActive = false;
        ShieldHud.Hide(animate: false);
    }

    private void Update()
    {
        if (!IsActive)
            return;

        if (_hc.cState.dead || !ForgemasterCrestPlugin.Crest.IsEquipped)
        {
            StopShield();
            return;
        }

        _timer += Time.deltaTime;
        if (_timer < _interval)
            return;

        _timer -= _interval;
        _healsLeft--;
        _hc.AddHealth(1);
        _hc.SpriteFlash.flashFocusHeal();
        FlameFx.Burst(transform.position, count: 14, speed: 4f, size: 0.5f);

        if (_healsLeft <= 0)
            StopShield();
    }

    private void StartShield()
    {
        StopGlow();
        IsActive = true;
        _timer = 0f;
        _interval = Tools.Multibinder ? MultibinderHealInterval : HealInterval;
        _healsLeft = Tools.Multibinder ? MultibinderHeals : Heals;
        _blocksLeft = Tools.WardingBell ? WardingBellBlocks : Blocks;

        _glow = _hc.SpriteFlash.Flash(
            new Color(0.75f, 0.85f, 1f), amount: 0.45f, timeUp: 0.4f, stayTime: 0.1f, timeDown: 0.5f,
            stayDownTime: 0.2f, repeating: true, repeatTimes: 0, repeatingPriority: 1);
        FlameFx.Burst(transform.position, count: 30, speed: 7f, size: 0.8f);
        try
        {
            ShieldHud.Show();
        }
        catch (Exception e)
        {
            // This runs inside the bind, which would never finish if an exception escaped.
            ForgemasterCrestPlugin.Log.LogError($"Couldn't show the shields in the HUD: {e}");
            ShieldHud.Hide(animate: false);
        }
    }

    private void BlockHit()
    {
        _blocksLeft--;
        if (_blocksLeft <= 0)
            StopShield();
        FlameFx.Burst(transform.position, count: 40, speed: 10f, size: 0.8f);

        if (!_hitEffect)
            _hitEffect = ShieldHitEffect.Create(_hc);
        if (_hitEffect)
        {
            _hitEffect!.SetActive(false);
            _hitEffect.SetActive(true);
        }
    }

    private void StopShield()
    {
        IsActive = false;
        StopGlow();
        ShieldHud.Hide(animate: true);
    }

    private void StopGlow()
    {
        if (_glow.ID != 0)
            _hc.SpriteFlash.CancelRepeatingFlash(_glow);
        _glow = default;
    }
}
