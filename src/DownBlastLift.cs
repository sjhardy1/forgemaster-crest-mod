using UnityEngine;

namespace ForgemasterCrest;

/// <summary>
/// The upwards push from the down attack's jet of flame. Each one after the first is weaker until
/// Hornet lands, clings to a wall or bounces off something, so it can't be used to hover.
/// </summary>
internal sealed class DownBlastLift : MonoBehaviour
{
    private HeroController _hc = null!;
    private float _strength = 1f;
    private float _speed;

    private void Awake() => _hc = GetComponent<HeroController>();

    private void Update()
    {
        HeroControllerStates state = _hc.cState;
        if (state.onGround || state.wallSliding || state.downSpikeBouncing)
            _strength = 1f;
    }

    internal void Begin()
    {
        _speed = Settings.JetPushSpeed.Value * _strength;
        _strength *= Settings.JetPushFalloff.Value;
    }

    /// <summary>Has to be called in every physics step of the push.</summary>
    internal void Push()
    {
        Rigidbody2D body = _hc.rb2d;
        if (body.linearVelocity.y < _speed)
            body.linearVelocity = new Vector2(body.linearVelocity.x, _speed);
    }
}
