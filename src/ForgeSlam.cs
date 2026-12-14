using HutongGames.PlayMaker;
using UnityEngine;

namespace ForgemasterCrest;

/// <summary>
/// The charged attack: hang in the air for a moment, then dive into the ground and make it
/// erupt. Runs as a single state of the hero's "Nail Arts" FSM, so anything that interrupts
/// a vanilla charged attack (taking damage, leaving the room) also exits this cleanly.
/// </summary>
internal sealed class ForgeSlam : FsmStateAction
{
    private const float AnticTime = 0.25f;
    private const float RiseSpeed = 25f;
    private const float FallSpeed = 45f;
    private const float MaxFallTime = 3f;
    private const float LandTime = 0.32f;

    /// <summary>How long Hornet stays invincible after the slam has finished.</summary>
    private const float InvulnTail = 0.2f;

    private enum Phase { Antic, Fall, Land }

    private HeroController _hc = null!;
    private Phase _phase;
    private float _timer;
    private float _lastY;
    private float _lastFixedTime;
    private int _stuckSteps;

    private static GameObject Root => ForgemasterCrestPlugin.Crest.Moveset.ChargedSlash!.GameObject!;

    public override void OnEnter()
    {
        _hc = HeroController.instance;
        _hc.RelinquishControl();
        _hc.StopAnimationControl();
        _hc.AffectedByGravity(false);

        Root.SetActive(true);
        _hc.SpriteFlash.flashFocusHeal();
        Enter(Phase.Antic, ForgeAnimations.SlamAntic);
    }

    public override void OnUpdate()
    {
        _timer += Time.deltaTime;
        switch (_phase)
        {
            case Phase.Antic:
                // Drift upwards, slowing to a stop.
                _hc.rb2d.linearVelocity = new Vector2(0f, Mathf.Lerp(RiseSpeed, 0f, _timer / AnticTime));
                if (_timer >= AnticTime)
                    StartFall();
                break;

            case Phase.Fall:
                KeepInvulnerable();
                if (HasLanded())
                    Land();
                else if (_timer >= MaxFallTime)
                    Fsm.Event(FsmEvent.Finished);
                else
                    _hc.rb2d.linearVelocity = new Vector2(0f, -FallSpeed);
                break;

            case Phase.Land:
                KeepInvulnerable();
                _hc.rb2d.linearVelocity = Vector2.zero;
                if (_timer >= LandTime)
                    Fsm.Event(FsmEvent.Finished);
                break;
        }
    }

    public override void OnExit()
    {
        FlameMoveset.Plunge.EndAttack();
        FlameMoveset.Eruption.EndAttack();
        Root.SetActive(false);
        _hc.AffectedByGravity(true);
    }

    private void Enter(Phase phase, string clip)
    {
        _phase = phase;
        _timer = 0f;
        _hc.AnimCtrl.animator.Play(ForgeAnimations.Hornet.GetClipByName(clip));
    }

    private void StartFall()
    {
        Enter(Phase.Fall, ForgeAnimations.SlamFall);
        _lastY = _hc.rb2d.position.y;
        _lastFixedTime = Time.fixedTime;
        _stuckSteps = 0;

        KeepInvulnerable();
        _hc.rb2d.linearVelocity = new Vector2(0f, -FallSpeed);
        FlameMoveset.Plunge.StartAttack();
    }

    private void Land()
    {
        FlameMoveset.Plunge.EndAttack();
        Enter(Phase.Land, ForgeAnimations.SlamLand);
        _hc.rb2d.linearVelocity = Vector2.zero;

        FlameMoveset.Eruption.StartAttack();
        SlamSound.Play(_hc.transform.position);
        Vector2 feet = new(_hc.transform.position.x, _hc.col2d.bounds.min.y);
        float size = FlameImbuement.SizeMultiplier;
        FlameFx.Eruption(feet, halfWidth: 5f * size, count: Mathf.RoundToInt(90 * size));
    }

    /// <summary>On the ground, or resting on something solid that doesn't count as ground.</summary>
    private bool HasLanded()
    {
        if (Time.fixedTime <= _lastFixedTime)
            return false; // physics hasn't moved Hornet since the last check

        float y = _hc.rb2d.position.y;
        _stuckSteps = _lastY - y < 0.01f ? _stuckSteps + 1 : 0;
        _lastY = y;
        _lastFixedTime = Time.fixedTime;
        return _hc.CheckTouchingGround() || _stuckSteps >= 3;
    }

    /// <summary>
    /// The same invincibility as a parry: enemies can't hurt Hornet, but spikes and lava can.
    /// </summary>
    private void KeepInvulnerable()
    {
        _hc.parryInvulnTimer = Mathf.Max(_hc.parryInvulnTimer, InvulnTail);
    }
}
