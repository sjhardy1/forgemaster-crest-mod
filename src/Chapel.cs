using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TeamCherry.Localization;
using TeamCherry.SharedUtils;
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
/// The Chapel of the Forgemaster, where the crest is found. It has two rooms that are copies of
/// others in the Deep Docks: an arena, and after it a cleared out sauna with the altar. The game
/// treats them as rooms of their own, so nothing that happens in them affects the originals.
/// </summary>
internal static class Chapel
{
    /// <param name="name">What the game and save files know it as.</param>
    /// <param name="template">The room that it's a copy of.</param>
    internal sealed class Room(string name, string template)
    {
        internal readonly string Name = name;
        internal readonly string Template = template;
    }

    private static readonly Room Arena = new("Dock_Forgemaster_Arena", "Dock_08");
    private static readonly Room Altar = new("Dock_Forgemaster", "Dock_10");

    /// <summary>The big room east of the Forge Daughter that the chapel's door is in.</summary>
    internal const string EntranceScene = "Dock_02";

    /// <summary>Where Hornet wakes up after having taken the crest.</summary>
    internal const string RespawnMarkerName = "Death Respawn Marker Forgemaster";

    // The game looks for directions like "left" in these, so they can't contain any.
    private const string EntranceDoor = "door_forgemaster";
    private const string AltarDoor = "door_forgemaster_shrine";

    private const string ArenaExit = "left2";
    private const string AltarExit = "left1";

    /// <summary>The floor in the middle of the doorways.</summary>
    private static readonly Vector2 EntrancePosition = new(105.4f, 50f);
    private static readonly Vector2 AltarDoorPosition = new(50f, 18f);

    private static readonly Vector2 RespawnPosition = new(100.5f, 51.2f);

    /// <summary>
    /// Where Hornet's cocoon goes if she dies inside, since the way back in might be shut and the
    /// game wouldn't find these rooms.
    /// </summary>
    private static readonly Vector2 CocoonPosition = new(99f, 52f);
    private static readonly Vector2 EntranceSceneSize = new(125f, 101f);

    private const int InteractLayer = 13;
    private const int HazardRespawnLayer = 2;

    /// <summary>What was where the entrance is.</summary>
    private static readonly HashSet<string> EntranceClutter =
    [
        "brk_barrel_04 (12)", "barrel_stacks_squat (24)", "Dock_Shelf_short",
        "Song Shrine Pillow Set (6)", "Song Shrine Small Pillow Set (10)",
    ];

    /// <summary>They only show up once the crest has been taken.</summary>
    private static readonly HashSet<string> EntranceEnemies = ["Dock Bomber", "Shield Dockworker (1)"];

    /// <summary>The mask shard and its shelf, where the door is, and the lever that opens the way on.</summary>
    private static readonly HashSet<string> ArenaClutter =
        ["Heart Piece", "Dock_Shelf_short", "Song_lever_side", "barrel_stacks_squat (56)"];

    /// <summary>Everything that makes it a sauna, and its second exit.</summary>
    private static readonly HashSet<string> AltarClutter =
    [
        "RestBench", "Forge_Friend", "Sauna Control", "waterways_particles", "Fog_BG (3)", "steam_haze",
        "right1", "dock_pressure_plate", "dock_pressure_plate (1)", "dock_pressure_plate_lock",
        "dock_steam_door (1)", "Audio Player Steam Valves", "Audio Player Steam Valves (1)",
        "fg_pipes_0000_1", "fg_pipes_0001_1", "fg_pipes_0001_1 (1)",
    ];

    private static readonly string[] AltarClutterPrefixes = ["Water Drip", "Wet"];

    private static bool _isPreparing;

    /// <summary>So that failing to load something doesn't keep the chapel from loading.</summary>
    private static bool _hasPrepared;

    /// <summary>The room of the chapel that Hornet is in, if any.</summary>
    internal static Room? Current { get; private set; }

    /// <summary>For finding the crest again, which includes having to fight for it.</summary>
    internal static void ForgetProgress() => SceneData.instance.PersistentBools.scenes.Remove(Arena.Name);

    internal static Room? Find(string? sceneName) =>
        sceneName == Arena.Name ? Arena : sceneName == Altar.Name ? Altar : null;

    internal static void Init()
    {
        SceneEvents.Loaded += OnSceneLoaded;
        SceneEvents.Unloaded += OnSceneUnloaded;
    }

    /// <returns>Whether to go on with the transition now.</returns>
    internal static bool OnTransitionStarting(GameManager gm, GameManager.SceneLoadInfo info)
    {
        gm.NextSceneWillActivate -= OnNextSceneWillActivate;
        gm.NextSceneWillActivate += OnNextSceneWillActivate;

        if (info.IsFirstLevelForPlayer)
            CrestReset.RunIfRequested();

        if (Find(info.SceneName) is not { } room)
            return true;

        if (!_hasPrepared && Prepare(room) is { } preparation)
        {
            // The door has faded the screen to black by now, so the wait isn't visible.
            if (!_isPreparing)
                gm.StartCoroutine(PrepareFirst(preparation, gm, info));
            return false;
        }

        _hasPrepared = false;
        info.SceneResourceLocation = FindScene(room.Template);
        return true;
    }

    /// <returns>Loads what the room needs from others, if anything.</returns>
    private static IEnumerator? Prepare(Room room)
    {
        if (room == Altar)
            return ChapelShrine.IsNeeded && !ChapelShrine.IsLoaded ? ChapelShrine.Load() : null;
        return !ChapelGauntlet.IsBeaten(Arena.Name) && !ChapelGauntlet.IsLoaded ? ChapelGauntlet.Load() : null;
    }

    private static IEnumerator PrepareFirst(IEnumerator preparation, GameManager gm, GameManager.SceneLoadInfo info)
    {
        _isPreparing = true;
        yield return preparation;
        _isPreparing = false;
        _hasPrepared = true;
        gm.BeginSceneTransition(info);
    }

    private static void OnNextSceneWillActivate()
    {
        GameManager gm = GameManager.instance;
        Room? next = Find(gm.LastSceneLoad?.TargetSceneName);
        if (next == Current)
            return;
        Current = next;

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
            {
                SetUpEntrance(scene);
                ForgemasterCrestPlugin.Log.LogInfo(
                    $"Set up the Chapel of the Forgemaster's entrance, {(ChapelShrine.IsCrestTaken ? "shut" : "open")}.");
            }
            else if (Current != null && scene.name == Current.Template)
                SetUpRoom(scene);
        }
        catch (Exception e)
        {
            ForgemasterCrestPlugin.Log.LogError($"Couldn't set up the Chapel of the Forgemaster: {e}");
        }
    }

    private static void OnSceneUnloaded(Scene scene)
    {
        if (scene.name == Altar.Template && Current != Altar)
            ChapelShrine.Release();
        else if (scene.name == Arena.Template && Current != Arena)
            ChapelGauntlet.Release();
    }

    private static void SetUpEntrance(Scene scene)
    {
        Remove(scene, t => EntranceClutter.Contains(t.name)
            && Mathf.Abs(t.position.x - EntrancePosition.x) < 4f
            && t.position.y - EntrancePosition.y is > -2f and < 6f);

        GameObject respawn = new(RespawnMarkerName);
        respawn.SetActive(false);
        SceneManager.MoveGameObjectToScene(respawn, scene);
        respawn.transform.position = RespawnPosition;
        RespawnMarker marker = respawn.AddComponent<RespawnMarker>();
        marker.customFadeDuration ??= new OverrideFloat();
        marker.overrideMapZone ??= new OverrideMapZone();
        respawn.SetActive(true);

        bool isShut = ChapelShrine.IsCrestTaken;
        bool isLeaving = GameManager.instance.LastSceneLoad?.SceneLoadInfo is { } load
            && load.SceneName == EntranceScene && load.EntryGateName == EntranceDoor;

        // Not yet either when she's just coming out with the crest, or they'd be in her face.
        if (!isShut || isLeaving)
            Remove(scene, t => EntranceEnemies.Contains(t.name));

        SpriteRenderer[] doorway = ChapelDecor.Add(scene, EntrancePosition, ChapelDecor.Entrance);
        SpriteRenderer[] light = !isShut || isLeaving
            ? ChapelDecor.Add(scene, EntrancePosition, ChapelDecor.EntranceLight)
            : [];
        if (!isShut || isLeaving)
            AddDoor(scene, EntranceDoor, EntrancePosition, Arena, ArenaExit, isInactive: isShut);
        if (!isShut)
            return;

        SpriteRenderer[] doors =
            ChapelDecor.Add(scene, EntrancePosition, ChapelDecor.LeftDoor, ChapelDecor.RightDoor);
        if (doors.Length < 2 || doorway.Length == 0)
            return;
        ChapelGate gate = doors[0].transform.parent.gameObject.AddComponent<ChapelGate>();
        gate.Init(doors[0].transform, doors[1].transform, light);
        if (isLeaving)
            gate.CloseBehindHero();
    }

    /// <param name="isInactive">For when it can only be come out of.</param>
    private static void AddDoor(
        Scene scene, string name, Vector2 floor, Room target, string entryPoint, bool isInactive = false)
    {
        GameObject door = new(name) { layer = InteractLayer };
        door.SetActive(false);
        SceneManager.MoveGameObjectToScene(door, scene);
        door.transform.position = new Vector3(floor.x, floor.y + 0.7f, 0.2f);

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
        transition.isInactive = isInactive;
        transition.alwaysEnterLeft = true;
        transition.targetScene = target.Name;
        transition.entryPoint = entryPoint;
        transition.skipSceneMapCheck = true;
        transition.respawnMarker = respawn.AddComponent<HazardRespawnMarker>();
        transition.PromptMarker = prompt.transform;
        transition.OnDoorEnter ??= new UnityEvent();

        door.SetActive(true);
        transition.InteractLabel = InteractableBase.PromptLabels.Enter;
    }

    private static void SetUpRoom(Scene scene)
    {
        if (Current == Arena)
            SetUpArena(scene);
        else
            SetUpAltar(scene);
    }

    private static void SetUpArena(Scene scene)
    {
        Remove(scene, t => ArenaClutter.Contains(t.name));

        // The Deep Docks' own title.
        foreach (AreaTitleController title in InScene<AreaTitleController>(scene))
            Object.DestroyImmediate(title.gameObject);

        Connect(scene, ArenaExit, EntranceScene, EntranceDoor);
        ChapelDecor.Add(scene, AltarDoorPosition, ChapelDecor.InnerDoor);
        ChapelWall.Add(scene, 56.5f, 16f, 32f, ChapelDecor.ArenaCover, ChapelDecor.ArenaWall);
        AddDoor(scene, AltarDoor, AltarDoorPosition, Altar, AltarExit);
        AddAreaTitle(scene);
        if (!ChapelGauntlet.IsBeaten(Arena.Name))
            ChapelGauntlet.Place(scene);
    }

    private static void SetUpAltar(Scene scene)
    {
        Remove(scene, t => AltarClutter.Contains(t.name)
            || AltarClutterPrefixes.Any(prefix => t.name.StartsWith(prefix, StringComparison.Ordinal))
            || IsTowel(t));

        // The door on the right stays shut.
        foreach (TempGate gate in InScene<TempGate>(scene))
        {
            if (gate.TryGetComponent(out Animator animator))
                animator.enabled = false;
            Object.DestroyImmediate(gate);
        }

        foreach (EnviroRegion region in InScene<EnviroRegion>(scene))
            Object.DestroyImmediate(region);

        Connect(scene, AltarExit, Arena.Name, AltarDoor);
        ChapelDecor.Add(scene, Vector2.zero, ChapelDecor.Room);
        ChapelWall.Add(scene, 31.5f, 28f, 42f, ChapelDecor.RoomCover, ChapelDecor.RoomWall);
        ChapelShrine.Place(scene);
        if (ChapelShrine.IsCrestTaken)
            ChapelLights.PutOut(scene);
    }

    private static void Connect(Scene scene, string exitName, string targetScene, string entryPoint)
    {
        TransitionPoint? exit = InScene<TransitionPoint>(scene).FirstOrDefault(point => point.name == exitName);
        if (!exit)
            return;
        exit!.targetScene = targetScene;
        exit.entryPoint = entryPoint;
        exit.skipSceneMapCheck = true;
    }

    /// <summary>Runs right after the game has saved where Hornet died.</summary>
    internal static void SendCocoonOutside()
    {
        PlayerData save = PlayerData.instance;
        if (Find(save.HeroCorpseScene) == null)
            return;
        save.HeroCorpseScene = EntranceScene;
        save.HeroCorpseMarkerGuid = null;
        save.HeroDeathScenePos = CocoonPosition;
        save.HeroDeathSceneSize = EntranceSceneSize;
    }

    /// <summary>Dying or quitting after this returns to right outside of the chapel.</summary>
    internal static void RespawnOutside() =>
        PlayerData.instance.SetBenchRespawn(RespawnMarkerName, EntranceScene, spawnType: 0, facingRight: false);

    /// <summary>The game starts over from the first room if it doesn't know the place to respawn at.</summary>
    internal static void RegisterRespawnPoint()
    {
        if (SceneTeleportMap.GetTeleportMap().TryGetValue(EntranceScene, out SceneTeleportMap.SceneInfo info)
            && !info.RespawnPoints.Contains(RespawnMarkerName))
            info.RespawnPoints.Add(RespawnMarkerName);
    }

    private static void AddAreaTitle(Scene scene)
    {
        const string ours = "CHAPEL_FORGEMASTER";
        if (!Language._currentEntrySheets.TryGetValue("Titles", out Dictionary<string, string> titles))
            return;
        // Languages split the title differently (some have nothing above the main line, some
        // continue below it), so the translation holds all three lines: "upper|main|lower".
        string[] lines = ((string)new LocalisedString($"Mods.{ForgemasterCrestPlugin.Id}", "CHAPEL_TITLE")).Split('|');
        titles[$"{ours}_SUPER"] = lines.Length > 1 ? lines[0].Trim() : "";
        titles[$"{ours}_MAIN"] = (lines.Length > 1 ? lines[1] : lines[0]).Trim();
        titles[$"{ours}_SUB"] = lines.Length > 2 ? lines[2].Trim() : "";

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

    private static void Remove(Scene scene, Predicate<Transform> match)
    {
        foreach (GameObject found in FindAll(scene, match))
            Object.DestroyImmediate(found);
    }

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
