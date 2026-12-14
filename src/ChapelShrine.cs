using System;
using System.Collections;
using System.Linq;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Silksong.FsmUtil;
using TeamCherry.Localization;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ForgemasterCrest;

/// <summary>
/// The altar that Hornet binds the crest from. The game only has it inside of its own chapels,
/// so it's taken out of one of them.
/// </summary>
internal static class ChapelShrine
{
    /// <summary>The Chapel of the Reaper. Its altar is the one that needs the fewest changes.</summary>
    private const string DonorScene = "Greymoor_20c";

    private const string ShrineName = "Crest Get Shrine";

    /// <summary>A little above the floor, like in the other chapels.</summary>
    private static readonly Vector2 Position = new(17.5f, 30.19f);

    private static GameObject? _shrine;

    /// <summary>Keeps the shrine's textures and sounds loaded without the room it came from.</summary>
    private static AsyncOperationHandle<SceneInstance>? _assets;

    internal static bool IsNeeded => ForgemasterCrestPlugin.Crest.ToolCrest is { } crest && crest && !crest.IsUnlocked;

    internal static bool IsCrestTaken => ForgemasterCrestPlugin.Crest.ToolCrest is { } crest && crest && crest.IsUnlocked;

    internal static bool IsLoaded => _shrine;

    /// <summary>Logs and gives up on failure. The chapel is still usable, just without its altar.</summary>
    internal static IEnumerator Load()
    {
        Release();
        AsyncOperationHandle<SceneInstance> load = Addressables.LoadSceneAsync(
            $"Scenes/{DonorScene}", LoadSceneMode.Additive, activateOnLoad: false);
        yield return load;
        if (load.Status != AsyncOperationStatus.Succeeded)
        {
            ForgemasterCrestPlugin.Log.LogError($"Couldn't load the altar: {load.OperationException}");
            yield break;
        }

        // Unloading the room lets go of it once, and Release does so again.
        Addressables.ResourceManager.Acquire(load);
        _assets = load;

        SceneManager.sceneLoaded += TakeShrine;
        yield return load.Result.ActivateAsync();
        SceneManager.sceneLoaded -= TakeShrine;

        yield return SceneManager.UnloadSceneAsync(load.Result.Scene);
        if (!_shrine)
            ForgemasterCrestPlugin.Log.LogError("Couldn't find the altar.");
    }

    /// <summary>
    /// Removes the rest of the room straight away, before any of it starts, can touch Hornet or
    /// gets written to the save file.
    /// </summary>
    private static void TakeShrine(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != DonorScene)
            return;

        _shrine = Chapel.InScene<Transform>(scene).FirstOrDefault(t => t.name == ShrineName)?.gameObject;
        if (_shrine)
        {
            // It tries to move these out of itself while it's being turned on, which isn't
            // possible. The marker is for waking up inside of the chapel.
            foreach (string unused in (string[])["Active After Crest Get", "Death Respawn Marker"])
            {
                if (_shrine!.transform.Find(unused) is { } child && child)
                    Object.DestroyImmediate(child.gameObject);
            }

            _shrine!.SetActive(false);
            _shrine.transform.SetParent(null);
            Object.DontDestroyOnLoad(_shrine);
        }

        foreach (GameObject root in scene.GetRootGameObjects())
            Object.DestroyImmediate(root);
    }

    internal static void Place(Scene scene)
    {
        if (!_shrine)
            return;
        GameObject shrine = _shrine!;
        SceneManager.MoveGameObjectToScene(shrine, scene);
        shrine.transform.position = new Vector3(Position.x, Position.y, shrine.transform.position.z);
        try
        {
            MakeForgemaster(shrine);
        }
        catch (Exception e)
        {
            // Better without it than handing out the wrong crest or getting stuck.
            ForgemasterCrestPlugin.Log.LogError($"Couldn't change the altar's crest: {e}");
            Object.Destroy(shrine);
            return;
        }
        shrine.SetActive(true);
    }

    /// <summary>For when the chapel it's in has been unloaded.</summary>
    internal static void Release()
    {
        if (_shrine)
            Object.Destroy(_shrine);
        _shrine = null;
        if (_assets is { } assets && assets.IsValid())
            Addressables.Release(assets);
        _assets = null;
    }

    private static void MakeForgemaster(GameObject shrine)
    {
        ToolCrest crest = ForgemasterCrestPlugin.Crest.ToolCrest!;
        crest.itemNamePrefix = new LocalisedString("Tools", "UI_MSG_TITLE_CREST");
        crest.getPromptDesc = new LocalisedString($"Mods.{ForgemasterCrestPlugin.Id}", "CREST_DESC");
        crest.equipText = new LocalisedString("Tools", "UI_MSG_EQUIP_CREST");

        // What it says about the Reaper when playing the Needolin.
        if (shrine.TryGetComponent(out NeedolinTextOwner song))
            Object.DestroyImmediate(song);

        foreach (SpriteRenderer renderer in shrine.GetComponentsInChildren<SpriteRenderer>(includeInactive: true))
        {
            if (renderer.sprite && renderer.name.StartsWith("Crest__0004_reaper", StringComparison.Ordinal))
                ReplaceRune(renderer);
        }

        // The body of who had the crest before. The sequence still animates it, so it can't be removed.
        if (shrine.transform.Find("Crest Figure") is { } body && body)
            body.GetComponent<MeshRenderer>().enabled = false;

        PlayMakerFSM fsm = shrine.GetComponents<PlayMakerFSM>().First(fsm => fsm.FsmName == "Control");

        FsmState setCrest = fsm.MustGetState("Reaper");
        SetObjectValue crestObject = setCrest.Actions.OfType<SetObjectValue>().First();
        crestObject.objectValue.Value = crest;

        // It's normally finished by leaving for the crest's memory and coming back, which there
        // isn't one of. The screen is black at this point, so it just goes on with the ending.
        if (!fsm.ChangeTransition("State", "FINISHED", "Set Return"))
            throw new InvalidOperationException("The end of its sequence isn't where it's expected.");
        fsm.MustGetState("Take Control").RemoveActionsOfType<SetPlayerDataVariable>();

        // The doors are going to shut for good, so she has to wake up on the other side of them.
        fsm.MustGetState("Set Return").RemoveActionsOfType<SetDeathRespawnMarker>();

        // Hornet reappears where she is, which would've been the middle.
        fsm.MustGetState("Set Return").InsertMethod(0, _ =>
        {
            Transform hero = HeroController.instance.transform;
            hero.position = new Vector3(shrine.transform.position.x, hero.position.y, hero.position.z);
            Chapel.RespawnOutside();
        });

        // This is what the autosave would be called.
        foreach (SetEnumValue autoSave in fsm.MustGetState("Reaper 2").Actions.OfType<SetEnumValue>())
            autoSave.enumValue.Value = AutoSaveName.NONE;

        // Entering a room normally turns this back off.
        fsm.MustGetState("End 2").InsertMethod(0, _ => PlayerData.instance.isInvincible = false);
    }

    private static void ReplaceRune(SpriteRenderer renderer)
    {
        float height = renderer.sprite.bounds.size.y;
        Sprite rune = ForgemasterCrestPlugin.Crest.RealSprite!;
        renderer.sprite = rune;
        renderer.transform.localScale *= height / rune.bounds.size.y;
    }
}
