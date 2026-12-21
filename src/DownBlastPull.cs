using System.Collections;
using HarmonyLib;
using UnityEngine;

namespace ForgemasterCrest;

/// <summary>
/// Moves Hornet to the pod or balloon that the down attack's jet has hit, before she bounces off
/// it. The game always does that in 0.03 seconds, which looks like teleporting from as far away as
/// the jet reaches, especially since a diagonal one pushes her the other way first.
/// </summary>
internal static class DownBlastPull
{
    /// <summary>The game's duration, which is fine for short distances.</summary>
    private const float MinDuration = 0.03f;

    internal static bool IsFromJet(HitInstance hit, out FlameJet jet)
    {
        jet = null!;
        return !hit.IsHarpoon && hit.Source && hit.Source.TryGetComponent(out jet);
    }

    /// <summary>
    /// The same as BounceShared.BouncePull, except for how Hornet moves. It shares that one's
    /// fields, because the game uses them to clean up if this gets interrupted.
    /// </summary>
    internal static IEnumerator Pull(FlameJet jet, Transform target, Vector2 bouncePosition, HeroController hc)
    {
        Rigidbody2D body = hc.Body;
        Vector2 from = body.position;
        Vector2 to = GetDestination(from, new Vector2(target.position.x, bouncePosition.y), hc.cState.facingRight);
        float duration = Mathf.Max(Vector2.Distance(from, to) / Settings.JetPullSpeed.Value, MinDuration);

        jet.LeaveBehind();
        hc.RelinquishControl();
        BounceShared.animationVersion = hc.StopAnimationControlVersioned();
        hc.AffectedByGravity(gravityApplies: false);
        BounceShared.controlVersion = HeroController.ControlVersion;
        BounceShared.pullingCount++;

        // Hornet gets control back however this ends, even if something in it goes wrong.
        try
        {
            hc.AnimCtrl.animator.PlayFromFrame(hc.AnimCtrl.GetClip("Pod Bounce"), 0);
            WaitForFixedUpdate wait = new();
            float progress = 0f;
            // Something else can take control of Hornet in the meantime, for example if she gets hurt.
            while (progress < 1f && BounceShared.controlVersion == HeroController.ControlVersion)
            {
                progress = Mathf.Min(progress + Time.fixedDeltaTime / duration, 1f);
                // Starts at 1.5 times the average speed and ends at half of it.
                body.MovePosition(Vector2.Lerp(from, to, progress * (1.5f - 0.5f * progress)));
                // These would run out before she arrives.
                hc.StartDownspikeInvulnerability();
                GameCameras.instance.cameraTarget.ShorterDetach();
                yield return wait;
            }
        }
        finally
        {
            if (BounceShared.controlVersion == HeroController.ControlVersion)
                hc.RegainControl();
            hc.StartAnimationControl(BounceShared.animationVersion);
            hc.AffectedByGravity(gravityApplies: true);
            BounceShared.pullingCount--;
        }
    }

    /// <summary>The game never moves Hornet down or backwards for this.</summary>
    private static Vector2 GetDestination(Vector2 from, Vector2 to, bool facingRight) => new(
        facingRight ? Mathf.Max(from.x, to.x) : Mathf.Min(from.x, to.x),
        Mathf.Max(from.y, to.y));
}

[HarmonyPatch(typeof(BounceShared), nameof(BounceShared.BouncePull))]
internal static class DownBlastPullPatch
{
    [HarmonyPrefix]
    private static bool MoveSmoothly(
        Transform transform, Vector2 heroBouncePos, HeroController hc, HitInstance hit, ref IEnumerator __result)
    {
        if (!DownBlastPull.IsFromJet(hit, out FlameJet jet))
            return true;
        __result = DownBlastPull.Pull(jet, transform, heroBouncePos, hc);
        return false;
    }
}
