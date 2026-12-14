using System.Collections;
using System.Linq;
using UnityEngine;
using Camera = GlobalSettings.Camera;

namespace ForgemasterCrest;

/// <summary>
/// The double doors of the chapel, which shut for good once the crest has been taken. While
/// they're open, they're hidden behind the pillars.
/// </summary>
internal sealed class ChapelGate : MonoBehaviour
{
    private const float ClosedOffset = 0.48f;
    private const float OpenOffset = 1.7f;

    /// <summary>After Hornet has finished walking out.</summary>
    private const float Pause = 0.35f;
    private const float CloseTime = 0.55f;

    private const string MoveSound = "understore_big_plate_gate_move_1";
    private const string SlamSound = "ruins_big_lift_arrive";

    private Transform _left = null!;
    private Transform _right = null!;
    private SpriteRenderer[] _lights = [];

    internal void Init(Transform left, Transform right, SpriteRenderer[] lights)
    {
        _left = left;
        _right = right;
        _lights = lights;
        SetClosed(1f);
    }

    /// <summary>For when Hornet is about to walk out of them.</summary>
    internal void CloseBehindHero()
    {
        SetClosed(0f);
        StartCoroutine(Close());
    }

    private IEnumerator Close()
    {
        bool entered = false;
        GameManager gm = GameManager.instance;
        gm.OnFinishedEnteringScene += OnEntered;
        yield return new WaitUntil(() => entered);
        gm.OnFinishedEnteringScene -= OnEntered;
        yield return new WaitForSeconds(Pause);

        Play(MoveSound);
        for (float time = 0f; time < CloseTime; time += Time.deltaTime)
        {
            float progress = time / CloseTime;
            SetClosed(progress * progress);
            yield return null;
        }
        SetClosed(1f);
        Play(SlamSound);
        Camera.MainCameraShakeManager.DoShake(Camera.AverageShake, this);

        void OnEntered() => entered = true;
    }

    private void SetClosed(float amount)
    {
        float offset = Mathf.Lerp(OpenOffset, ClosedOffset, amount);
        Vector3 position = _left.localPosition;
        _left.localPosition = new Vector3(-offset, position.y, position.z);
        _right.localPosition = new Vector3(offset, position.y, position.z);
        foreach (SpriteRenderer glow in _lights)
            glow.enabled = amount < 1f;
    }

    /// <summary>Plays a sound that something else in the room uses.</summary>
    private void Play(string clipName)
    {
        AudioClip? clip = Resources.FindObjectsOfTypeAll<AudioClip>().FirstOrDefault(clip => clip.name == clipName);
        if (!clip)
            return;
        AudioEvent sound = AudioEvent.Default;
        sound.Clip = clip;
        sound.SpawnAndPlayOneShot(transform.position);
    }
}
