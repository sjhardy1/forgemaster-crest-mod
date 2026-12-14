using System;
using BepInEx.Configuration;

namespace ForgemasterCrest;

/// <summary>
/// Everything that can be changed in BepInEx/config/io.github.sjhardy1.forgemastercrest.cfg.
/// The names of sections and settings are how the file refers to them, so renaming one resets
/// it for everybody who has changed it.
/// </summary>
internal static class Settings
{
    private const string Needle = "Needle", Side = "Side Slash", Up = "Up Slash", Down = "Down Slash",
        Dash = "Dash Slash", Pillar = "Flame Pillar", Slam = "Forge Slam", Bind = "Bind", ToolsSection = "Tools", Other = "Other";

    private static ConfigFile _file = null!;

    internal static ConfigEntry<float> AttackCooldown = null!;
    internal static ConfigEntry<float> QuickAttackCooldown = null!;

    internal static ConfigEntry<float> SideDamage = null!;
    internal static ConfigEntry<float> SideSize = null!;
    internal static ConfigEntry<float> SideTravelDistance = null!;

    internal static ConfigEntry<float> UpDamage = null!;
    internal static ConfigEntry<float> UpSize = null!;

    internal static ConfigEntry<float> JetDamage = null!;
    internal static ConfigEntry<float> JetLength = null!;
    internal static ConfigEntry<float> JetWidth = null!;
    internal static ConfigEntry<float> JetAngle = null!;
    internal static ConfigEntry<float> JetTravelTime = null!;
    internal static ConfigEntry<float> JetPushSpeed = null!;
    internal static ConfigEntry<float> JetPushFalloff = null!;
    internal static ConfigEntry<float> JetPullSpeed = null!;

    internal static ConfigEntry<float> DashDamage = null!;
    internal static ConfigEntry<float> DashSize = null!;

    internal static ConfigEntry<float> PillarDamage = null!;
    internal static ConfigEntry<float> PillarHeight = null!;
    internal static ConfigEntry<float> PillarWidth = null!;
    internal static ConfigEntry<float> PillarDistance = null!;
    internal static ConfigEntry<float> PillarTravelTime = null!;
    internal static ConfigEntry<float> BackflipHeight = null!;
    internal static ConfigEntry<float> BackflipDistance = null!;
    internal static ConfigEntry<float> BackflipTime = null!;

    internal static ConfigEntry<float> SlamDiveDamage = null!;
    internal static ConfigEntry<float> SlamEruptionDamage = null!;
    internal static ConfigEntry<float> SlamEruptionSize = null!;
    internal static ConfigEntry<float> SlamHangTime = null!;
    internal static ConfigEntry<float> SlamRiseSpeed = null!;
    internal static ConfigEntry<float> SlamFallSpeed = null!;
    internal static ConfigEntry<float> SlamLandTime = null!;
    internal static ConfigEntry<float> SlamInvincibleTime = null!;
    internal static ConfigEntry<float> SlamExplosionVolume = null!;

    internal static ConfigEntry<float> BindTime = null!;
    internal static ConfigEntry<int> ShieldMasks = null!;
    internal static ConfigEntry<float> ShieldMaskInterval = null!;
    internal static ConfigEntry<int> ShieldHits = null!;
    internal static ConfigEntry<float> ShieldGlow = null!;

    internal static ConfigEntry<float> FlintslateSize = null!;
    internal static ConfigEntry<float> MultibinderBindTime = null!;
    internal static ConfigEntry<int> MultibinderMasks = null!;
    internal static ConfigEntry<float> MultibinderMaskInterval = null!;
    internal static ConfigEntry<int> WardingBellHits = null!;
    internal static ConfigEntry<float> MagmaBellCooldown = null!;
    internal static ConfigEntry<float> MagmaBellSwimTime = null!;

    internal static ConfigEntry<float> ColdReduction = null!;
    internal static ConfigEntry<int> ForgeDaughterPrice = null!;
    internal static ConfigEntry<int> TwelfthArchitectPrice = null!;
    internal static ConfigEntry<int> JubilanaPrice = null!;

    internal static void Init(ConfigFile file)
    {
        _file = file;
        bool saves = file.SaveOnConfigSet;
        file.SaveOnConfigSet = false; // otherwise it's written again for every single setting

        // Attacks take 0.28 seconds, or 0.187 with the quick ones.
        AttackCooldown = Number(Needle, "AttackCooldown", 0.37f, 0.28f, 2f,
            "Seconds between attacks. For comparison, Hunter's is 0.41 and Shaman's is 0.5.");
        QuickAttackCooldown = Number(Needle, "QuickAttackCooldown", 0.19f, 0.19f, 2f,
            "Seconds between attacks while Hornet attacks faster than usual, such as with Flea Brew.");

        SideDamage = Damage(Side, "Damage", 1f);
        SideSize = Size(Side, "Size", "the wave");
        SideTravelDistance = Number(Side, "TravelDistance", 2.6f, 0.1f, 15f,
            "How far the wave travels. Hornet is about 2.5 units tall, and Shaman's wave travels 4.4.");

        UpDamage = Damage(Up, "Damage", 1f);
        UpSize = Size(Up, "Size", "the wave");

        JetDamage = Damage(Down, "Damage", 1f);
        JetLength = Number(Down, "Length", 8.7f, 1f, 25f, "How far the jet of flame reaches.");
        JetWidth = Number(Down, "Width", 1.1f, 0.2f, 6f, "How wide the jet of flame is.");
        JetAngle = Number(Down, "DiagonalAngle", 45f, 0f, 80f,
            "How far the jet tilts to the side when left or right is held as well as down, in degrees. "
            + "With 0 it always goes straight down.");
        JetTravelTime = Number(Down, "TravelTime", 0.22f, 0.05f, 1f,
            "Seconds until the jet reaches its full length. Hornet is pushed away from it for exactly that long.");
        JetPushSpeed = Number(Down, "PushSpeed", 4f, 0f, 30f,
            "How fast the jet pushes Hornet in the opposite direction, in units per second. She runs at 8.25.");
        JetPushFalloff = Number(Down, "PushFalloff", 0.6f, 0f, 1f,
            "The upwards push gets multiplied by this with every jet in a row, until Hornet lands, clings to a wall "
            + "or bounces off something. With 1 it never gets weaker.");
        JetPullSpeed = Number(Down, "PullSpeed", 35f, 5f, 200f,
            "How fast Hornet moves to a pod or balloon that the jet hit, before she bounces off it, in units per second. "
            + "On other crests that takes 0.03 seconds from any distance.");

        DashDamage = Damage(Dash, "Damage", 1f);
        DashSize = Size(Dash, "Size", "the lance");

        PillarDamage = Damage(Pillar, "Damage", 1f);
        PillarHeight = Number(Pillar, "Height", 11.6f, 1f, 30f,
            "How tall the pillar of flame gets. The down attack's jet is 8.7 long.");
        PillarWidth = Number(Pillar, "Width", 1.95f, 0.2f, 8f,
            "How wide the pillar of flame is. The down attack's jet is 1.1 wide.");
        PillarDistance = Number(Pillar, "Distance", 3.5f, 0f, 10f,
            "How far in front of Hornet the pillar is, from where she starts the backflip.");
        PillarTravelTime = Number(Pillar, "TravelTime", 0.28f, 0.05f, 1f,
            "Seconds until the pillar reaches its full height.");
        BackflipHeight = Number(Pillar, "BackflipHeight", 1.8f, 0f, 8f,
            "How high Hornet jumps. She's about 2.5 units tall.");
        BackflipDistance = Number(Pillar, "BackflipDistance", 5f, 0f, 20f, "How far back Hornet jumps.");
        BackflipTime = Number(Pillar, "BackflipTime", 0.42f, 0.1f, 2f,
            "Seconds until Hornet is back at the height where she started, and can move again.");

        SlamDiveDamage = Damage(Slam, "DiveDamage", 0.8f);
        SlamEruptionDamage = Damage(Slam, "EruptionDamage", 2.5f);
        SlamEruptionSize = Size(Slam, "EruptionSize", "the eruption");
        SlamHangTime = Number(Slam, "HangTime", 0.25f, 0.05f, 2f, "Seconds that Hornet rises before the dive.");
        SlamRiseSpeed = Number(Slam, "RiseSpeed", 25f, 0f, 60f,
            "How fast Hornet rises before the dive. She slows to a stop by the end of it.");
        SlamFallSpeed = Number(Slam, "FallSpeed", 45f, 5f, 100f, "How fast Hornet dives.");
        SlamLandTime = Number(Slam, "LandTime", 0.32f, 0.05f, 2f,
            "Seconds after landing until Hornet can move again. The eruption ends by then as well.");
        SlamInvincibleTime = Number(Slam, "InvincibleTime", 0.2f, 0f, 5f,
            "Seconds that Hornet stays invincible after the slam is over.");
        SlamExplosionVolume = Number(Slam, "ExplosionVolume", 0.5f, 0f, 1f, "Volume of the explosion on landing.");

        BindTime = Number(Bind, "BindTime", 1.2f, 0.1f, 5f, "Seconds that binding takes.");
        ShieldMasks = Whole(Bind, "Masks", 3, 1, 20, "How many masks the shield restores before it runs out.");
        ShieldMaskInterval = Number(Bind, "MaskInterval", 3f, 0.1f, 60f,
            "Seconds until each mask. The shield lasts for this long times the number of masks.");
        ShieldHits = Whole(Bind, "BlockedHits", 1, 1, 20, "How many hits the shield blocks. The last one ends it.");
        ShieldGlow = Number(Bind, "Glow", 1f, 0f, 2f,
            "How bright the orange light around Hornet is while she's shielded. With 0 only the rays are left.");

        FlintslateSize = Number(ToolsSection, "FlintslateSize", 1.35f, 0.5f, 4f,
            "Needle attacks get this many times bigger with Flintslate.");
        MultibinderBindTime = Number(ToolsSection, "MultibinderBindTime", 1.5f, 0.1f, 5f,
            "The same as BindTime, but with Multibinder.");
        MultibinderMasks = Whole(ToolsSection, "MultibinderMasks", 4, 1, 20,
            "The same as Masks, but with Multibinder.");
        MultibinderMaskInterval = Number(ToolsSection, "MultibinderMaskInterval", 2.5f, 0.1f, 60f,
            "The same as MaskInterval, but with Multibinder.");
        WardingBellHits = Whole(ToolsSection, "WardingBellBlockedHits", 2, 1, 20,
            "The same as BlockedHits, but with Warding Bell.");
        MagmaBellCooldown = Number(ToolsSection, "MagmaBellCooldown", 3f, 0f, 5f,
            "Seconds that Magma Bell takes to recharge. It's 5 on other crests.");
        MagmaBellSwimTime = Number(ToolsSection, "MagmaBellSwimTime", 3f, 0f, 600f,
            "Seconds that Hornet can swim in still lava with Magma Bell before it hurts.");

        ColdReduction = Number(Other, "ColdReduction", 0.3f, 0f, 1f,
            "How much slower cold builds up. 0.3 is 30% slower, which is what Flintslate does, and with 1 "
            + "it never does.");
        ForgeDaughterPrice = Price("ForgeDaughterPrice", 240, "Forge Daughter");
        TwelfthArchitectPrice = Price("TwelfthArchitectPrice", 500, "Twelfth Architect");
        JubilanaPrice = Price("JubilanaPrice", 550, "Jubilana");

        CrestReset.Init(file);
        file.Save();
        file.SaveOnConfigSet = saves;
    }

    /// <summary>Picks up changes that were made to the file while the game was running.</summary>
    internal static void Reload()
    {
        try
        {
            _file.Reload();
        }
        catch (Exception e)
        {
            ForgemasterCrestPlugin.Log.LogWarning($"Couldn't read the settings again: {e.Message}");
        }
    }

    private static ConfigEntry<float> Damage(string section, string key, float value) => Number(
        section, key, value, 0f, 20f, "Damage, as a multiple of the needle's.");

    private static ConfigEntry<float> Size(string section, string key, string what) => Number(
        section, key, 1f, 0.25f, 4f, $"Makes {what} this many times bigger than usual.");

    private static ConfigEntry<int> Price(string key, int value, string merchant) => Whole(
        Other, key, value, 1, 9999, $"How many rosaries {merchant} wants for the memory locket.");

    private static ConfigEntry<float> Number(
        string section, string key, float value, float min, float max, string description) =>
        _file.Bind(section, key, value, new ConfigDescription(description, new AcceptableValueRange<float>(min, max)));

    private static ConfigEntry<int> Whole(
        string section, string key, int value, int min, int max, string description) =>
        _file.Bind(section, key, value, new ConfigDescription(description, new AcceptableValueRange<int>(min, max)));
}
