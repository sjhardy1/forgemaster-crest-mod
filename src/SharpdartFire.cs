using UnityEngine;

namespace ForgemasterCrest;

/// <summary>
/// Sharpdart's white silk is drawn as part of Hornet herself (Volt Filament swaps in purple
/// frames), so with Torch Filament she's tinted like fire for the frames that are only silk.
/// </summary>
internal sealed class SharpdartFire : MonoBehaviour
{
    /// <summary>Clips whose frames show the silk with Hornet hidden inside.</summary>
    private static readonly string[] SilkClips = ["Silk Charge", "Silk Charge Recover"];

    private tk2dSpriteAnimator _animator = null!;
    private tk2dSprite _sprite = null!;
    private Color _original;
    private bool _isTinted;

    internal static void AddTo(HeroController hc)
    {
        if (!hc.TryGetComponent(out SharpdartFire _))
            hc.gameObject.AddComponent<SharpdartFire>();
    }

    private void Awake()
    {
        _animator = GetComponent<tk2dSpriteAnimator>();
        _sprite = GetComponent<tk2dSprite>();
    }

    private void LateUpdate()
    {
        bool burning = Tools.TorchFilament && IsSilkClip(_animator.CurrentClip);
        if (burning == _isTinted)
            return;

        _isTinted = burning;
        if (burning)
        {
            _original = _sprite.color;
            _sprite.color = _original * Recolour.FireTint;
        }
        else
        {
            _sprite.color = _original;
        }
    }

    private void OnDisable()
    {
        if (_isTinted)
        {
            _isTinted = false;
            _sprite.color = _original;
        }
    }

    private static bool IsSilkClip(tk2dSpriteAnimationClip? clip)
    {
        if (clip == null)
            return false;
        foreach (string name in SilkClips)
        {
            if (clip.name == name)
                return true;
        }
        return false;
    }
}
