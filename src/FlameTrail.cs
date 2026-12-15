using UnityEngine;

namespace ForgemasterCrest;

/// <summary>Fills an attack's hitbox with flames for a moment each time it starts.</summary>
internal sealed class FlameTrail : MonoBehaviour
{
    private Vector2[] _area = [];
    private Vector2 _min, _max;
    private Vector2 _drift;
    private float _perSecond, _size, _duration;
    private float _timeLeft, _pending;
    private float _scale = 1f;

    /// <param name="drift">Flame velocity, with positive X being forwards.</param>
    internal void Configure(Vector2[] area, Vector2 drift, float perSecond, float size, float duration)
    {
        _drift = drift;
        _perSecond = perSecond;
        _size = size;
        _duration = duration;
        Reshape(area);
    }

    /// <param name="velocity">Which way the flames go from now on, in world space.</param>
    internal void Aim(Vector2 velocity)
    {
        float forwards = HeroController.instance.cState.facingRight ? 1f : -1f;
        _drift = new Vector2(velocity.x * forwards, velocity.y);
    }

    internal void Reshape(Vector2[] area)
    {
        _area = area;
        _min = _max = area[0];
        foreach (Vector2 point in area)
        {
            _min = Vector2.Min(_min, point);
            _max = Vector2.Max(_max, point);
        }
    }

    /// <param name="scale">How much bigger than usual the attack is.</param>
    internal void Ignite(float scale)
    {
        _scale = scale;
        _timeLeft = _duration;
        _pending = 1f;
    }

    internal void Extinguish() => _timeLeft = 0f;

    /// <summary>Carries on for a while longer, the same as before.</summary>
    internal void KeepBurning(float time) => _timeLeft = Mathf.Max(_timeLeft, time);

    private void OnDisable() => Extinguish();

    private void LateUpdate()
    {
        if (_timeLeft <= 0f || _area.Length < 3)
            return;

        _timeLeft -= Time.deltaTime;
        float forwards = HeroController.instance.cState.facingRight ? 1f : -1f;
        for (_pending += _perSecond * _scale * Time.deltaTime; _pending >= 1f; _pending--)
        {
            Vector2 velocity = new(_drift.x * forwards, _drift.y);
            FlameFx.Emit(
                transform.TransformPoint(RandomPoint()),
                velocity * Random.Range(0.4f, 1f) + Random.insideUnitCircle,
                _size * _scale, 0.3f);
        }
    }

    private Vector2 RandomPoint()
    {
        Vector2 point = default;
        for (int attempt = 0; attempt < 10; attempt++)
        {
            point = new Vector2(Random.Range(_min.x, _max.x), Random.Range(_min.y, _max.y));
            if (Contains(point))
                break;
        }
        return point;
    }

    private bool Contains(Vector2 p)
    {
        bool inside = false;
        for (int i = 0, j = _area.Length - 1; i < _area.Length; j = i++)
        {
            Vector2 a = _area[i], b = _area[j];
            if (a.y > p.y != b.y > p.y && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                inside = !inside;
        }
        return inside;
    }
}
