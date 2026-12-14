using HarmonyLib;
using UnityEngine;

namespace ForgemasterCrest;

/// <summary>
/// The push from the down attack's jet of flame, in the opposite direction. The upwards part gets
/// weaker with each one after the first until Hornet lands, clings to a wall or bounces off
/// something, so it can't be used to hover.
/// </summary>
internal sealed class DownBlastLift : MonoBehaviour
{
    /// <summary>
    /// How long it takes after a sideways push until Hornet runs at full speed again. The player is
    /// still holding the other direction, so she would turn back abruptly without this.
    /// </summary>
    private const float RecoveryTime = 0.15f;

    private static DownBlastLift? _instance;

    private HeroController _hc = null!;
    private float _strength = 1f;
    private Vector2 _velocity;
    private float _sideways;

    private void Awake()
    {
        _instance = this;
        _hc = GetComponent<HeroController>();
    }

    private void Update()
    {
        HeroControllerStates state = _hc.cState;
        if (state.onGround || state.wallSliding || state.downSpikeBouncing)
            _strength = 1f;
        if (state.onGround || state.wallSliding || state.dashing || _hc.controlReqlinquished)
            _sideways = 0f;
    }

    /// <param name="aim">Where the jet goes.</param>
    internal void Begin(Vector2 aim)
    {
        _velocity = -aim * Settings.JetPushSpeed.Value;
        _velocity.y *= _strength;
        _strength *= Settings.JetPushFalloff.Value;
        _sideways = 0f;
    }

    /// <summary>Has to be called in every physics step of the push.</summary>
    internal void Push()
    {
        Rigidbody2D body = _hc.rb2d;
        if (body.linearVelocity.y < _velocity.y)
            body.linearVelocity = new Vector2(body.linearVelocity.x, _velocity.y);
        _sideways = 1f;
    }

    /// <summary>Replaces Hornet's running speed, which the game sets in every physics step.</summary>
    internal static void Steer(HeroController hc)
    {
        if (!_instance || _instance!._hc != hc || _instance._sideways <= 0f || _instance._velocity.x == 0f)
            return;

        Vector2 velocity = hc.rb2d.linearVelocity;
        velocity.x = Mathf.Lerp(velocity.x, _instance._velocity.x, _instance._sideways);
        hc.rb2d.linearVelocity = velocity;
        // Push() sets it back to 1 for as long as the jet is getting longer.
        _instance._sideways -= Time.fixedDeltaTime / RecoveryTime;
    }
}

[HarmonyPatch(typeof(HeroController), nameof(HeroController.Move))]
internal static class DownBlastSteerPatch
{
    [HarmonyPostfix]
    private static void PushSideways(HeroController __instance) => DownBlastLift.Steer(__instance);
}
