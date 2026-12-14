using System;
using System.Linq;
using BepInEx.Configuration;

namespace ForgemasterCrest;

/// <summary>
/// Takes the crest away again, to be able to find it in its chapel with a save file that already
/// has it.
/// </summary>
internal static class CrestReset
{
    private const string LocketName = "Crest Socket Unlocker";

    private static ConfigEntry<bool> _requested = null!;

    internal static void Init(ConfigFile config) => _requested = config.Bind(
        "Testing", "LockCrestOnNextLoad", false,
        "Locks the Forgemaster crest again in the next save file that's loaded, so that it can be "
        + "found in the Chapel of the Forgemaster. Memory lockets used on it are given back. Turns "
        + "itself off afterwards.");

    internal static void RunIfRequested()
    {
        if (!_requested.Value)
            return;
        _requested.Value = false;
        try
        {
            Run();
        }
        catch (Exception e)
        {
            ForgemasterCrestPlugin.Log.LogError($"Couldn't lock the crest again: {e}");
        }
    }

    private static void Run()
    {
        Chapel.ForgetProgress();
        PlayerData save = PlayerData.instance;
        ToolCrestsData.Data crest = save.ToolEquips.GetData(ForgemasterCrestPlugin.CrestName);
        if (!crest.IsUnlocked)
            return;

        if (save.CurrentCrestID == ForgemasterCrestPlugin.CrestName)
            ToolItemManager.SetEquippedCrest(OtherCrest(save));
        if (save.PreviousCrestID == ForgemasterCrestPlugin.CrestName)
            save.PreviousCrestID = save.CurrentCrestID;

        // Data of the crest itself, which knows the slots that started out locked.
        ToolCrest? definition = ForgemasterCrestPlugin.Crest.ToolCrest;
        int usedLockets = definition && crest.Slots != null
            ? definition!.Slots.Zip(crest.Slots, (slot, saved) => slot.IsLocked && saved.IsUnlocked).Count(used => used)
            : 0;
        if (usedLockets > 0)
        {
            CollectableItemsData.Data lockets = save.Collectables.GetData(LocketName);
            lockets.Amount += usedLockets;
            save.Collectables.SetData(LocketName, lockets);
        }

        save.ToolEquips.SetData(ForgemasterCrestPlugin.CrestName, default);
        ForgemasterCrestPlugin.Log.LogInfo($"Locked the crest again and gave back {usedLockets} memory lockets.");
    }

    private static string OtherCrest(PlayerData save)
    {
        string previous = save.PreviousCrestID;
        if (!string.IsNullOrEmpty(previous) && previous != ForgemasterCrestPlugin.CrestName
            && save.ToolEquips.GetData(previous).IsUnlocked)
            return previous;
        return ToolItemManager.GetAllCrests()
            .FirstOrDefault(crest => crest.name != ForgemasterCrestPlugin.CrestName && crest.IsVisible)?.name ?? "Hunter";
    }
}
