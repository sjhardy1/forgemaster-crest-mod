using System;
using GlobalSettings;

namespace ForgemasterCrest;

/// <summary>Which tools with a special effect on this crest are currently equipped to it.</summary>
internal static class Tools
{
    private static ToolItem? _wardingBell;

    internal static bool Multibinder => Active(Gameplay.MultibindTool);

    internal static bool WispfireLantern => Active(Gameplay.WispLanternTool);

    internal static bool MagmaBell => Active(Gameplay.LavaBellTool);

    internal static bool WardingBell
    {
        get
        {
            if (!_wardingBell)
                _wardingBell = ToolItemManager.GetToolByName("Bell Bind");
            return Active(_wardingBell);
        }
    }

    /// <summary>Volt Filament, which turns into Torch Filament on this crest.</summary>
    internal static bool TorchFilament => Active(Gameplay.ZapImbuementTool);

    /// <summary>Whether a hit comes from a silk skill that Torch Filament sets on fire.</summary>
    internal static bool IsTorchHit(HitInstance hit) =>
        hit.RepresentingTool && hit.RepresentingTool.Type == ToolItemType.Skill && TorchFilament;

    /// <summary>The same as <see cref="TorchFilament"/>, but for menus, where tools can be inactive.</summary>
    internal static bool ShowTorchFilament =>
        ForgemasterCrestPlugin.Crest.IsEquipped && Gameplay.ZapImbuementTool.IsEquippedHud;

    /// <summary>The amount of silk that Wispfire Lantern thinks there is.</summary>
    internal static int SilkForWisps(int silk) => WispfireLantern ? Math.Max(silk, 1) : silk;

    private static bool Active(ToolItem? tool) =>
        tool && ForgemasterCrestPlugin.Crest.IsEquipped && tool!.IsEquipped;
}
