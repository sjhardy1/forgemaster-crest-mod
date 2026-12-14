using UnityEngine;

namespace ForgemasterCrest;

/// <summary>
/// The small upwards push from the down attack. Each push after the first is weaker until
/// Hornet lands, clings to a wall or bounces off something, so it can't be used to hover.
/// </summary>
internal sealed class DownBlastLift : MonoBehaviour
{
    private const float Speed = 11f;
    private const float Falloff = 0.6f;

    private HeroController _hc = null!;
    private float _strength = 1f;

    private void Awake() => _hc = GetComponent<HeroController>();

    private void Update()
    {
        HeroControllerStates state = _hc.cState;
        if (state.onGround || state.wallSliding || state.downSpikeBouncing)
            _strength = 1f;
    }

    internal void Push()
    {
        Rigidbody2D body = _hc.rb2d;
        float speed = Speed * _strength;
        if (body.linearVelocity.y < speed)
            body.linearVelocity = new Vector2(body.linearVelocity.x, speed);
        _strength *= Falloff;
    }
}
