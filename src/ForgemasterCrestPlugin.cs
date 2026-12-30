using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Needleforge;
using Needleforge.Data;
using TeamCherry.Localization;
using UnityEngine;

namespace ForgemasterCrest;

[BepInAutoPlugin(id: "io.github.sjhardy1.forgemastercrest")]
[BepInDependency("io.github.needleforge", "0.10.0")]
[BepInDependency("org.silksong-modding.fsmutil", "0.3.17")]
[BepInDependency("org.silksong-modding.prepatcher", "1.4.0")]
[BepInDependency("org.silksong-modding.i18n", "1.1.1")]
// Not needed, but loading after it lets this patch it if it's there: see MultiplayerCrestPatch.
[BepInDependency(MultiplayerCrestPatch.PluginId, BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency(CrestWheelCompat.PluginId, BepInDependency.DependencyFlags.SoftDependency)]
public partial class ForgemasterCrestPlugin : BaseUnityPlugin
{
    /// <summary>Internal crest name. Written to save files, so don't change it after release.</summary>
    internal const string CrestName = "Forgemaster";

    internal static CrestData Crest { get; private set; } = null!;

    internal static ManualLogSource Log { get; private set; } = null!;

    private void Awake()
    {
        Log = Logger;

        Settings.Init(Config);

        // Needleforge requires crests to be registered during Awake.
        // Anything not set here falls back to the Hunter crest.
        Crest = NeedleforgePlugin.AddCrest(
            name: CrestName,
            displayName: new LocalisedString($"Mods.{Id}", "CREST_NAME"),
            description: new LocalisedString($"Mods.{Id}", "CREST_DESC"),
            RealSprite: Art.LoadSprite("crest_line", 100),
            Silhouette: Art.LoadSprite("crest_fill", 100),
            CrestGlow: Art.LoadSprite("crest_glow", 100)
        );

        // It's found in the Chapel of the Forgemaster.
        Crest.UnlockedAtStart = false;

        // Needleforge hides crests from Eva otherwise. Her rewards need fixed numbers of slots, so
        // having more of them never puts one out of reach.
        Crest.slotsCountForEvaQuest = true;

        AddToolSlots();
        ForgeHudFrame.Setup(Crest);
        FlameMoveset.Setup(Crest);

        // Binding heals nothing by itself; completing it raises the shield instead.
        Crest.BindEvent += (healPerBind, numBinds, secondsPerBind, _) =>
        {
            healPerBind.Value = 0;
            numBinds.Value = 1;
            secondsPerBind.Value = Tools.Multibinder ? Settings.MultibinderBindTime.Value : Settings.BindTime.Value;
        };
        Crest.BindCompleteEvent += ForgeShield.Raise;

        Chapel.Init();
        ArchitectLocket.Init();

        Harmony harmony = new(Id);
        Guarded.PatchAll(harmony, typeof(ForgemasterCrestPlugin).Assembly);
        CrestWheelCompat.Register();
        ShieldDamagePatch.Apply(harmony);

        Logger.LogInfo($"Plugin {Name} ({Id}) has loaded!");
    }

    /// <summary>The positions match the crest's design, Assets/crest_example.png.</summary>
    private static void AddToolSlots()
    {
        // Saves refer to slots by their order, so only ever add new ones to the end. Skills and
        // red tools share their bindings, so each of those needs a different one.
        Crest.AddBlueSlot(new Vector2(-1.57f, 0.5f), isLocked: false);
        Crest.AddRedSlot(AttackToolBinding.Up, new Vector2(0f, 2.5f), isLocked: false);

        // Unlocked with memory lockets.
        Crest.AddBlueSlot(new Vector2(-1.32f, -1.98f), isLocked: true);
        Crest.AddBlueSlot(new Vector2(1.32f, -1.98f), isLocked: true);
        Crest.AddRedSlot(AttackToolBinding.Down, new Vector2(0f, -2.85f), isLocked: true);

        Crest.AddSkillSlot(AttackToolBinding.Neutral, new Vector2(0f, -0.8f), isLocked: false);
        Crest.AddYellowSlot(new Vector2(1.57f, 0.5f), isLocked: false);

        Crest.ApplyAutoSlotNavigation(angleRange: 80f);
    }
}
