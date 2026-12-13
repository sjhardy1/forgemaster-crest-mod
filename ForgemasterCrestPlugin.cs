using BepInEx;
using Needleforge;
using Needleforge.Data;
using TeamCherry.Localization;

namespace ForgemasterCrest;

[BepInAutoPlugin(id: "io.github.greatbabyred.forgemastercrest")]
[BepInDependency("io.github.needleforge", "0.10.0")]
[BepInDependency("org.silksong-modding.fsmutil", "0.3.17")]
[BepInDependency("org.silksong-modding.prepatcher", "1.4.0")]
[BepInDependency("org.silksong-modding.i18n", "1.1.1")]
public partial class ForgemasterCrestPlugin : BaseUnityPlugin
{
    /// <summary>Internal crest name. Written to save files, so don't change it after release.</summary>
    internal const string CrestName = "Forgemaster";

    internal static CrestData Crest { get; private set; } = null!;

    private void Awake()
    {
        // Needleforge requires crests to be registered during Awake.
        // Anything not set here (sprites, moveset, HUD) falls back to the Hunter crest.
        Crest = NeedleforgePlugin.AddCrest(
            name: CrestName,
            displayName: new LocalisedString($"Mods.{Id}", "CREST_NAME"),
            description: new LocalisedString($"Mods.{Id}", "CREST_DESC")
        );

        Logger.LogInfo($"Plugin {Name} ({Id}) has loaded!");
    }
}
