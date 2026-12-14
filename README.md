# Forgemaster Crest

A Hollow Knight: Silksong mod that adds a new crest, the Forgemaster Crest.
Requires version 1.1 or newer of the game.

> Burn enemies with waves of flame. Bind to shield yourself from incoming blows.

- **Needle:** every attack is wreathed in flame, and repeated hits set enemies burning.
  - **Sideways:** a short, fast wave of flame.
  - **Up:** a wide, low wave overhead.
  - **Down:** a long, thin streak that also pushes Hornet upwards.
  - **Dash:** a flaming lance. Hornet bounces off enemies it hits.
  - **Charged:** a slam into the ground that erupts in flames. Enemies can't hurt Hornet
    during the dive.
- **Bind:** instead of healing straight away, Hornet is shielded for 9 seconds and recovers a
  mask every 3 seconds. The shield blocks one hit, which ends it early.
- **Tools:** 1 Silk Skill, 1 red, 1 blue and 1 yellow slot, plus 1 red and 2 blue unlocked with
  Memory Lockets.

Some tools work differently on this crest:

| Tool | Effect |
| --- | --- |
| Flintslate | Needle attacks are 35% larger, as well as the usual 50% stronger. |
| Multibinder | The shield lasts 10 seconds and heals every 2.5 seconds, for 4 masks in total. Binding takes 1.5 seconds instead of 1.2. |
| Warding Bell | The shield blocks two hits. It's tinted gold until the first one. |
| Wispfire Lantern | Costs no silk. |
| Magma Bell | Recharges in 3 seconds instead of 5. Hornet can stand on hot floors and cling to hot walls indefinitely, and swim in still lava for up to 3 seconds before it hurts. The swim time comes back on solid ground. |
| Volt Filament | Becomes Torch Filament, which replaces the electricity of Silk Skills with fire. A single hit sets enemies burning instead of shocking them. |

The crest is currently unlocked from the start.

## Building

Requires the .NET 10 SDK.

1. Create `SilksongPath.props` (not checked in) with
   `dotnet new install Silksong.Modding.Templates` and `dotnet new silksongpath`, then point
   `SilksongPluginsFolder` at your mod manager profile's `BepInEx/plugins` folder.
2. Run `dotnet build`.

The build copies the mod into that folder if it exists, and writes a Thunderstore package to
`thunderstore/dist`.

## Dependencies

- BepInExPack_Silksong
- Needleforge
- FsmUtil
- SilksongPrepatcher
- I18N
