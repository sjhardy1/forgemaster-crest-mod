using System;
using GlobalEnums;
using HarmonyLib;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Silksong.FsmUtil;
using UnityEngine;

namespace ForgemasterCrest;

/// <summary>
/// The dash attack while up is held: Hornet flips away backwards, and a pillar of flame erupts in
/// front of her. Runs as a single state of her "Sprint" FSM, so anything that interrupts a vanilla
/// dash attack also exits this cleanly.
/// </summary>
internal sealed class PillarBackflip : GuardedAction
{
    private const string StateName = "Forgemaster Backflip", EventName = "FORGEMASTER BACKFLIP";

    private HeroController _hc = null!;
    private float _timer;
    private int _side;

    /// <summary>Makes dash attacks branch off into this one if up is held.</summary>
    internal static void AddTo(PlayMakerFSM fsm)
    {
        if (!fsm.Fsm.preprocessed)
            fsm.Preprocess();

        // All kinds of dash attacks start here, and the first check is for which kind it is.
        FsmState start = fsm.GetState("Start Attack")!;
        int firstCheck = Array.FindIndex(start.Actions, action => action is CheckIfCrestEquipped);
        if (firstCheck < 0)
            throw new InvalidOperationException("The dash attack has changed.");

        FsmState backflip = fsm.AddState(StateName);
        backflip.AddAction(new PillarBackflip());
        backflip.AddTransition(FsmEvent.Finished.Name, "Regain Control Normal");
        start.AddTransition(EventName, StateName);
        // If that can't be told, it's a plain dash attack.
        start.InsertMethod(firstCheck, () =>
        {
            bool backflip = false;
            Guarded.Run(() => backflip = ForgemasterCrestPlugin.Crest.IsEquipped && InputHandler.Instance.inputActions.Up.IsPressed,
                "checking for the backflip");
            if (backflip)
                fsm.SendEvent(EventName);
        });
    }

    protected override void Begin()
    {
        _hc = HeroController.instance;
        _timer = 0f;
        _side = _hc.cState.facingRight ? 1 : -1;

        // Otherwise the game would give Hornet the rest of her sprinting speed afterwards.
        if (Fsm.Variables.FindFsmVector2("Extra Velocity") is { } extraVelocity)
            extraVelocity.Value = Vector2.zero;
        _hc.AffectedByGravity(false);
        _hc.heroBox.HeroBoxNormal();
        Move();

        _hc.AnimCtrl.animator.Play(ForgeAnimations.Hornet.GetClipByName(ForgeAnimations.Backflip));
        _hc.attackAudioTable.SpawnAndPlayOneShot(_hc.transform.position);
        _hc.AudioCtrl.PlaySound(HeroSounds.WALLJUMP, playVibration: true);
        if (_hc.backflipPuffPrefab)
        {
            _hc.backflipPuffPrefab.SetActive(false);
            _hc.backflipPuffPrefab.SetActive(true);
        }

        FlamePillar? pillar = FlameMoveset.Pillar.GameObject
            ? FlameMoveset.Pillar.GameObject!.GetComponent<FlamePillar>()
            : null;
        if (pillar)
            pillar!.Erupt(_side);
    }

    protected override void Step()
    {
        _timer += Time.deltaTime;
        bool falling = _timer > Settings.BackflipTime.Value / 2f;
        if (falling && _hc.CheckTouchingGround())
        {
            _hc.rb2d.linearVelocity = Vector2.zero;
            Fsm.Event(FsmEvent.Finished);
        }
        else if (_timer >= Settings.BackflipTime.Value)
        {
            Fsm.Event(FsmEvent.Finished);
        }
        else
        {
            Move();
        }
    }

    protected override void End() => _hc.AffectedByGravity(true);

    /// <summary>An arc that takes Hornet back to the height where she started.</summary>
    private void Move()
    {
        float time = Settings.BackflipTime.Value;
        float jumpSpeed = 4f * Settings.BackflipHeight.Value / time;
        _hc.rb2d.linearVelocity = new Vector2(
            -_side * Settings.BackflipDistance.Value / time,
            jumpSpeed * (1f - 2f * _timer / time));
    }
}

[HarmonyPatch(typeof(HeroController), nameof(HeroController.Start))]
internal static class PillarBackflipPatch
{
    [HarmonyPrefix]
    private static void AddBackflip(HeroController __instance)
    {
        try
        {
            PillarBackflip.AddTo(__instance.sprintFSM);
        }
        catch (Exception e)
        {
            // Only the backflip is missing without this.
            ForgemasterCrestPlugin.Log.LogError($"Couldn't add the backflip attack: {e}");
        }
    }
}
