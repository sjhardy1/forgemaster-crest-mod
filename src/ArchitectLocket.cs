using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForgemasterCrest;

/// <summary>
/// The Twelfth Architect sells one of the extra memory lockets, but he's gone for good later in the
/// game, which happens before this mod is installed in some save files. Once he's gone, the locket
/// lies on the floor in front of his chair, beside what he leaves behind, until it's picked up.
/// Picking it up counts as buying it.
/// </summary>
internal static class ArchitectLocket
{
    private const string SceneName = "Under_17";

    /// <summary>What the game shows once he's gone, in place of him and his shop.</summary>
    private const string FinaleName = "Architect Final_Scene";

    /// <summary>The game's own item there, which the locket is a copy of.</summary>
    private const string PickupName = "Collectable Item Pickup";

    /// <summary>To the side of the game's item, so the two don't overlap.</summary>
    private const float Offset = -1.2f;

    internal static void Init() => SceneEvents.Loaded += OnSceneLoaded;

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != SceneName || !PlayerData.instance.ArchitectLeft || Lockets.IsBought(Lockets.ArchitectId))
            return;
        Guarded.Run(() => Place(scene), "leaving the Twelfth Architect's memory locket");
    }

    private static void Place(Scene scene)
    {
        Transform? finale = scene.GetRootGameObjects().FirstOrDefault(go => go.name == FinaleName)?.transform;
        Transform? template = finale ? finale!.Find(PickupName) : null;
        if (!template)
        {
            ForgemasterCrestPlugin.Log.LogWarning("Couldn't find where the Twelfth Architect was, so his memory locket is missing.");
            return;
        }
        CollectableItem? locket = CollectableItemManager.GetItemByName(Lockets.LocketName);
        if (!locket)
        {
            ForgemasterCrestPlugin.Log.LogWarning($"Couldn't find {Lockets.LocketName}, so the Twelfth Architect's is missing.");
            return;
        }

        // Made inside an inactive holder, so that it's set up before it wakes.
        GameObject holder = new("Forgemaster Locket Holder");
        holder.SetActive(false);
        SceneManager.MoveGameObjectToScene(holder, scene);
        GameObject copy = Object.Instantiate(template!.gameObject, holder.transform);
        copy.name = "Forgemaster Memory Locket";
        // The game's item turns itself off once it's been picked up.
        copy.SetActive(true);

        // Whether it's been picked up is this mod's to remember, along with whether it was bought.
        if (copy.TryGetComponent(out PersistentBoolItem persistent))
            Object.DestroyImmediate(persistent);
        CollectableItemPickup pickup = copy.GetComponent<CollectableItemPickup>();
        pickup.SetItem(locket, keepPersistence: true);
        // Only when it's actually picked up: OnPickedUp also runs for items already taken.
        pickup.OnPickup.AddListener(() => Lockets.MarkBought(Lockets.ArchitectId));

        copy.transform.SetParent(finale, worldPositionStays: false);
        copy.transform.position = template.position + new Vector3(Offset, 0f);
        Object.Destroy(holder);
        ForgemasterCrestPlugin.Log.LogInfo("Left the Twelfth Architect's memory locket where he was.");
    }
}
