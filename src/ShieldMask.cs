using System.Collections.Generic;
using UnityEngine;

namespace ForgemasterCrest;

/// <summary>A bell drawn over a single HUD mask, which is made invisible in the meantime.</summary>
internal sealed class ShieldMask : MonoBehaviour
{
    private const float PopTime = 0.2f;
    private const float FadeTime = 0.18f;

    /// <summary>The masks' idle animation is a still image followed by this many frames of glimmer.</summary>
    private const int GlimmerFrames = 4;

    private readonly List<(tk2dSprite sprite, Color colour)> _hidden = [];

    private SpriteRenderer _renderer = null!;
    private MeshRenderer? _maskRenderer;
    private Transform? _maskIdle;
    private tk2dSpriteAnimator? _maskAnimator;
    private int? _number;
    private bool _wasFull;
    private bool _dismissed;
    private float _pop;
    private float _fade;

    /// <param name="number">Which mask this is, counting from 1; null for a lifeblood mask.</param>
    internal void Attach(GameObject mask, int? number)
    {
        _number = number;
        // A lifeblood mask's renderer is on a child object rather than the mask itself.
        Transform? lifeblood = mask.transform.Find("Sprite");
        _maskRenderer = mask.GetComponent<MeshRenderer>();
        if (!_maskRenderer && lifeblood)
            _maskRenderer = lifeblood!.GetComponent<MeshRenderer>();
        _maskIdle = mask.transform.Find("Idle");
        if (_maskIdle)
            _maskAnimator = _maskIdle!.GetComponent<tk2dSpriteAnimator>();

        _renderer = gameObject.AddComponent<SpriteRenderer>();
        if (_maskRenderer)
        {
            _renderer.sortingLayerID = _maskRenderer!.sortingLayerID;
            _renderer.sortingOrder = _maskRenderer.sortingOrder;
        }

        // The HUD constantly toggles the masks' renderers, so hide them through their colour
        // instead.
        HideSprite(mask.transform);
        HideSprite(lifeblood);
        HideSprite(_maskIdle);
        HideSprite(mask.transform.Find("Idle Hive"));

        _wasFull = IsFull();
        _pop = 1f;
        Refresh();
    }

    internal void Dismiss()
    {
        _dismissed = true;
        RestoreSprites();

        // Update doesn't run while the HUD is hidden, so there'd be nothing to fade out.
        if (!isActiveAndEnabled)
            Destroy(gameObject);
    }

    private void OnDestroy() => RestoreSprites();

    private void LateUpdate()
    {
        if (!_dismissed)
        {
            _pop = Mathf.Max(0f, _pop - Time.unscaledDeltaTime / PopTime);
            Refresh();
            KeepHidden();
            return;
        }

        _fade += Time.unscaledDeltaTime / FadeTime;
        if (_fade >= 1f)
        {
            Destroy(gameObject);
            return;
        }
        Color colour = _renderer.color;
        colour.a = 1f - _fade;
        _renderer.color = colour;
        transform.localScale = Vector3.one * (1f + 0.35f * _fade);
    }

    private void Refresh()
    {
        bool full = IsFull();
        if (full && !_wasFull)
            _pop = 1f;
        _wasFull = full;

        _renderer.enabled = _number == null ? full : _number <= PlayerData.instance.CurrentMaxHealth;
        _renderer.sprite = full
            ? ShieldHud.Full(isLifeblood: _number == null, ForgeShield.IsReinforced, GetGlimmer())
            : ShieldHud.Empty;
        transform.localScale = Vector3.one * (1f + 0.4f * _pop);
    }

    /// <summary>
    /// The hidden mask keeps animating, so following it makes the light run along the row of bells
    /// just as it does with the masks.
    /// </summary>
    private int GetGlimmer()
    {
        if (!_maskAnimator || !_maskAnimator!.isActiveAndEnabled)
            return 0;
        tk2dSpriteAnimationClip? clip = _maskAnimator.CurrentClip;
        if (clip == null || clip.name != "Health Idle" || clip.frames.Length <= GlimmerFrames)
            return 0;
        return Mathf.Clamp(_maskAnimator.CurrentFrame - (clip.frames.Length - GlimmerFrames) + 1, 0, GlimmerFrames);
    }

    private bool IsFull()
    {
        if (_number != null)
            return _number <= PlayerData.instance.health;
        return (_maskRenderer && _maskRenderer!.enabled) || (_maskIdle && _maskIdle!.gameObject.activeSelf);
    }

    private void HideSprite(Transform? target)
    {
        if (!target || !target!.TryGetComponent(out tk2dSprite sprite))
            return;
        Color colour = sprite.color;
        _hidden.Add((sprite, colour));
        sprite.color = new Color(colour.r, colour.g, colour.b, 0f);
    }

    /// <summary>Lifeblood masks get recoloured by poison effects, which would reveal them.</summary>
    private void KeepHidden()
    {
        for (int i = 0; i < _hidden.Count; i++)
        {
            tk2dSprite sprite = _hidden[i].sprite;
            if (!sprite || sprite.color.a == 0f)
                continue;
            Color colour = sprite.color;
            _hidden[i] = (sprite, colour);
            sprite.color = new Color(colour.r, colour.g, colour.b, 0f);
        }
    }

    /// <summary>Makes the original mask visible again.</summary>
    internal void RestoreSprites()
    {
        foreach ((tk2dSprite sprite, Color colour) in _hidden)
        {
            if (sprite)
                sprite.color = colour;
        }
        _hidden.Clear();
    }
}
