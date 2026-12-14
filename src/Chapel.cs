using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TeamCherry.Localization;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.Events;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ForgemasterCrest;

/// <summary>
/// The Chapel of the Forgemaster, where the crest is found. It's a second copy of the sauna in
/// the Deep Docks, cleared out and redecorated. The game treats it as a room of its own, called
/// <see cref="SceneName"/>, so nothing that happens in it affects the sauna.
/// </summary>
internal static class Chapel
{
    internal const string SceneName = "Dock_Forgemaster";

    /// <summary>The sauna.</summary>
    internal const string TemplateScene = "Dock_10";

    /// <summary>The shaft in the lower Deep Docks that the chapel's door is in.</summary>
    internal const string EntranceScene = "Dock_15";

    /// <summary>The game looks for directions like "left" in this, so it can't contain any.</summary>
    private const string DoorName = "door_forgemaster";

    private const string ExitName = "left1";

    private const float DoorX = 8.6f;
    private const float DoorFloorY = 39f;

    private const int InteractLayer = 13;
    private const int HazardRespawnLayer = 2;

    /// <summary>The barrels that were where the door is.</summary>
    private static readonly HashSet<string> DoorClutter =
    [
        "brk_barrel_03", "brk_barrel_04", "barrel_stacks_0001_2",
        "Hornet_Core__0049_barrel_hornet_01", "Hornet_Core__0049_barrel_hornet_01 (1)",
    ];

    /// <summary>Everything that makes it a sauna, and its second exit.</summary>
    private static readonly HashSet<string> RoomClutter =
    [
        "RestBench", "Forge_Friend", "Sauna Control", "waterways_particles", "Fog_BG (3)", "steam_haze",
        "right1", "dock_pressure_plate", "dock_pressure_plate (1)", "dock_pressure_plate_lock",
        "dock_steam_door (1)", "Audio Player Steam Valves", "Audio Player Steam Valves (1)",
        "fg_pipes_0000_1", "fg_pipes_0001_1", "fg_pipes_0001_1 (1)",
    ];

    private static readonly string[] RoomClutterPrefixes = ["Water Drip", "Wet"];

    private static bool _waitingForShrine;

    /// <summary>So that failing to load it doesn't keep the chapel from loading.</summary>
    private static bool _triedShrine;

    /// <summary>Whether the room that looks like the sauna to the game is really the chapel.</summary>
    internal static bool IsActive { get; private set; }

    internal static void Init()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    /// <returns>Whether to go on with the transition now.</returns>
    internal static bool OnTransitionStarting(GameManager gm, GameManager.SceneLoadInfo info)
    {
        gm.NextSceneWillActivate -= OnNextSceneWillActivate;
        gm.NextSceneWillActivate += OnNextSceneWillActivate;

        if (info.IsFirstLevelForPlayer)
            CrestReset.RunIfRequested();

        if (info.SceneName != SceneName)
            return true;

        if (ChapelShrine.IsNeeded && !ChapelShrine.IsLoaded && !_triedShrine)
        {
            // The door has faded the screen to black by now, so the wait isn't visible.
            if (!_waitingForShrine)
                gm.StartCoroutine(LoadShrineFirst(gm, info));
            return false;
        }

        _triedShrine = false;
        info.SceneResourceLocation = FindScene(TemplateScene);
        return true;
    }

    private static IEnumerator LoadShrineFirst(GameManager gm, GameManager.SceneLoadInfo info)
    {
        _waitingForShrine = true;
        yield return ChapelShrine.Load();
        _waitingForShrine = false;
        _triedShrine = true;
        gm.BeginSceneTransition(info);
    }

    private static void OnNextSceneWillActivate()
    {
        GameManager gm = GameManager.instance;
        bool isNext = gm.LastSceneLoad?.TargetSceneName == SceneName;
        if (isNext == IsActive)
            return;
        IsActive = isNext;

        // It only looks at a room's name again if it changed, which it hasn't between these two.
        gm.rawSceneName = null;
    }

    internal static IResourceLocation FindScene(string sceneName)
    {
        foreach (IResourceLocator locator in Addressables.ResourceLocators)
        {
            if (locator.Locate($"Scenes/{sceneName}", typeof(SceneInstance), out IList<IResourceLocation> scenes))
                return scenes[0];
        }
        throw new KeyNotFoundException($"{sceneName} isn't in the catalog.");
    }

    /// <summary>Runs after everything in the room has woken up, but before it has started.</summary>
    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        try
        {
            if (scene.name == EntranceScene)
                AddDoor(scene);
            else if (scene.name == TemplateScene && IsActive)
                SetUpRoom(scene);
        }
        catch (Exception e)
        {
            ForgemasterCrestPlugin.Log.LogError($"Couldn't set up the Chapel of the Forgemaster: {e}");
        }
    }

    private static void OnSceneUnloaded(Scene scene)
    {
        if (scene.name == TemplateScene && !IsActive)
            ChapelShrine.Release();
    }

    private static void AddDoor(Scene scene)
    {
        foreach (GameObject clutter in FindAll(scene, t =>
                     DoorClutter.Contains(t.name) && Mathf.Abs(t.position.x - DoorX) < 3f
                     && Mathf.Abs(t.position.y - DoorFloorY) < 5f))
            Object.DestroyImmediate(clutter);

        ChapelDecor.AddToDoor(scene);

        GameObject door = new(DoorName) { layer = InteractLayer };
        door.SetActive(false);
        SceneManager.MoveGameObjectToScene(door, scene);
        door.transform.position = new Vector3(DoorX, DoorFloorY + 0.7f, 0.2f);

        BoxCollider2D trigger = door.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.offset = new Vector2(0f, -0.59f);
        trigger.size = new Vector2(2.13f, 0.23f);

        GameObject respawn = new("Hazard Respawn Marker") { layer = HazardRespawnLayer };
        respawn.transform.SetParent(door.transform, worldPositionStays: false);
        respawn.transform.localPosition = new Vector3(0f, 1.2f, 0f);

        GameObject prompt = new("Prompt Marker");
        prompt.transform.SetParent(door.transform, worldPositionStays: false);
        prompt.transform.localPosition = new Vector3(0f, 4f, 0f);

        TransitionPoint transition = door.AddComponent<TransitionPoint>();
        transition.isADoor = true;
        transition.alwaysEnterRight = true;
        transition.targetScene = SceneName;
        transition.entryPoint = ExitName;
        transition.skipSceneMapCheck = true;
        transition.respawnMarker = respawn.AddComponent<HazardRespawnMarker>();
        transition.PromptMarker = prompt.transform;
        transition.OnDoorEnter ??= new UnityEvent();

        door.SetActive(true);
        transition.InteractLabel = InteractableBase.PromptLabels.Enter;
    }

    private static void SetUpRoom(Scene scene)
    {
        foreach (GameObject clutter in FindAll(scene, t =>
                     RoomClutter.Contains(t.name)
                     || RoomClutterPrefixes.Any(prefix => t.name.StartsWith(prefix, StringComparison.Ordinal))
                     || IsTowel(t)))
            Object.DestroyImmediate(clutter);

        // The door on the right stays shut.
        foreach (TempGate gate in InScene<TempGate>(scene))
        {
            if (gate.TryGetComponent(out Animator animator))
                animator.enabled = false;
            Object.DestroyImmediate(gate);
        }

        foreach (EnviroRegion region in InScene<EnviroRegion>(scene))
            Object.DestroyImmediate(region);

        TransitionPoint? exit = InScene<TransitionPoint>(scene).FirstOrDefault(point => point.name == ExitName);
        if (exit)
        {
            exit!.targetScene = EntranceScene;
            exit.entryPoint = DoorName;
            exit.skipSceneMapCheck = true;
        }

        ChapelDecor.AddToRoom(scene);
        ChapelShrine.Place(scene);
        AddAreaTitle(scene);
    }

    private static void AddAreaTitle(Scene scene)
    {
        const string vanilla = "CHAPEL_REAPER";
        const string ours = "CHAPEL_FORGEMASTER";
        if (!Language._currentEntrySheets.TryGetValue("Titles", out Dictionary<string, string> titles))
            return;
        titles[$"{ours}_SUPER"] = titles.TryGetValue($"{vanilla}_SUPER", out string super) ? super : "Chapel of the";
        titles[$"{ours}_MAIN"] = new LocalisedString($"Mods.{ForgemasterCrestPlugin.Id}", "CREST_NAME");
        titles[$"{ours}_SUB"] = "";

        GameObject title = new("Area Title Controller");
        title.SetActive(false);
        SceneManager.MoveGameObjectToScene(title, scene);
        AreaTitleController controller = title.AddComponent<AreaTitleController>();
        controller.orderedAreas =
        [
            new AreaTitleController.Area
            {
                Test = new PlayerDataTest(),
                Identifier = ours,
                IsSubArea = true,
                VisitedBool = "",
            },
        ];
        controller.displayRight = true;
        title.SetActive(true);
    }

    private static bool IsTowel(Transform transform) =>
        transform.TryGetComponent(out SpriteRenderer renderer) && renderer.sprite
        && renderer.sprite.name.StartsWith("sauna_towel", StringComparison.Ordinal);

    internal static IEnumerable<T> InScene<T>(Scene scene) where T : Component => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<T>(includeInactive: true)).ToArray();

    /// <summary>Leaves out anything whose parent already matches, since it'd be destroyed with it.</summary>
    private static List<GameObject> FindAll(Scene scene, Predicate<Transform> match)
    {
        List<GameObject> found = [];
        foreach (GameObject root in scene.GetRootGameObjects())
            Search(root.transform);
        return found;

        void Search(Transform transform)
        {
            if (match(transform))
            {
                found.Add(transform.gameObject);
                return;
            }
            foreach (Transform child in transform)
                Search(child);
        }
    }
}
