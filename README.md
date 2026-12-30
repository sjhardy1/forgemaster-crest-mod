# Forgemaster Crest

A Hollow Knight: Silksong mod that adds a new crest, the Forgemaster Crest.
Requires version 1.1 or newer of the game.

> Burn enemies with waves of flame. Bind to shield yourself from incoming blows.

## Moveset

Every needle attack is wreathed in flame, and repeated hits set enemies burning.

### Sideways

A short, fast wave of flame.

![Side slash](https://raw.githubusercontent.com/sjhardy1/forgemaster-crest-mod/master/media/sideslash-forgemaster.gif)

### Up

A wide, low wave overhead.

![Up slash](https://raw.githubusercontent.com/sjhardy1/forgemaster-crest-mod/master/media/upslash-forgemaster.gif)

### Down

A jet of flame. Hold left or
right as well to aim it diagonally.

![Down slash flame jet](https://raw.githubusercontent.com/sjhardy1/forgemaster-crest-mod/master/media/downslash-forgemaster.gif)

### Dash

A flaming lance. Hornet bounces off enemies it hits.

![Dash attack](https://raw.githubusercontent.com/sjhardy1/forgemaster-crest-mod/master/media/dashattack-forgemaster.gif)

Hold up as well to flip away backwards instead, while a pillar of flame erupts in front of her.

![Backflip with a flame pillar](https://raw.githubusercontent.com/sjhardy1/forgemaster-crest-mod/master/media/dashattack-alt-forgemaster.gif)

### Charged

A slam into the ground that erupts in flames. Enemies can't hurt Hornet during the dive.

![Charged slam](https://raw.githubusercontent.com/sjhardy1/forgemaster-crest-mod/master/media/needlestrike-forgemaster.gif)

### Bind

Instead of healing straight away, Hornet is shielded for 9 seconds and recovers a mask every 3
seconds. The shield blocks one hit, which ends it early.

![Shield bind](https://raw.githubusercontent.com/sjhardy1/forgemaster-crest-mod/master/media/bind-forgemaster.gif)

### Other

- **Passive:** cold builds up 30% slower on Mount Fay.
- **Tools:** 1 Silk Skill, 1 red, 1 blue and 1 yellow slot, plus 1 red and 2 blue unlocked with
  Memory Lockets.

## Tools

Some tools work differently on this crest:

| Tool | Effect |
| --- | --- |
| Flintslate | Needle attacks are 35% larger, as well as the usual 50% stronger. |
| Multibinder | The shield lasts 10 seconds and heals every 2.5 seconds, for 4 masks in total. Binding takes 1.5 seconds instead of 1.2. |
| Warding Bell | The shield blocks two hits. Its bells are gold until the first one. |
| Wispfire Lantern | Costs no silk. |
| Magma Bell | Recharges in 3 seconds instead of 5. Hornet can stand on hot floors and cling to hot walls indefinitely, and swim in still lava for up to 3 seconds before it hurts. The swim time comes back on solid ground. |
| Volt Filament | Becomes Torch Filament, which replaces the electricity of Silk Skills with fire. A single hit sets enemies burning instead of shocking them. |

## Settings

Damage, sizes, speeds, timings, tool effects and prices can all be changed, one attack or tool at
a time. Start the game once with the mod, then edit
`BepInEx/config/io.github.sjhardy1.forgemastercrest.cfg`, or use the config editor of your mod
manager. Every setting comes with an explanation, its default and the values it accepts.

Changes to the file take effect the next time a save is loaded, so quitting to the main menu and
continuing is enough. The numbers on this page are the defaults.

## Finding the crest

The crest is bound at the altar in the Chapel of the Forgemaster, which is past an arena that
has to be cleared first. The way in is in the Deep Docks, in the dead end room in the middle of the zone to the right of the locked simple door.

![Location](https://raw.githubusercontent.com/sjhardy1/forgemaster-crest-mod/master/media/forgemaster-location.png)

Anything lost by dying in the chapel can be picked up outside of its doors.

Rest at a bench before removing the mod if the crest was the last thing you got. The game would
otherwise put Hornet back where it begins, since it doesn't know that respawn point.

Three more Memory Lockets are for sale, so there are enough to open all of its slots:

| Merchant | Price |
| --- | --- |
| Forge Daughter | 240 Rosaries |
| Twelfth Architect | 500 Rosaries |
| Jubilana | 550 Rosaries |

If the Twelfth Architect is already gone, its Memory Locket lies on the floor in front of its chair
instead, for free.

If your save file already has the crest from an earlier version and you'd like to find it
properly, turn on `LockCrestOnNextLoad` in the mod's config file. It locks the crest again the
next time a save file is loaded, reopens the chapel, gives back the lockets that were used on it,
and turns itself off.

## Languages

English, French, German, Italian, Spanish, Brazilian Portuguese, Russian, Japanese, Korean,
Simplified Chinese and Traditional Chinese, following the game's language setting. The
translations haven't been checked by native speakers, so corrections are welcome. The
text is in `languages/` next to the mod's `.dll`, one file per language (`zh_tw.json` is
Traditional Chinese).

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

## Compatibility with other mods

### Silksong Multiplayer (SSMP)

The crest works with [SSMP](https://thunderstore.io/c/hollow-knight-silksong/p/SSMP/SSMP/), with
some limits that can't be fixed from this mod:

- SSMP only knows the game's own crests, so other players see you wearing the Hunter crest.
- Other players don't see the Forgemaster Crest's own attacks and effects. When an attack shares a
  name with a vanilla one, they see Hunter's version instead.
- In PvP, your hits on other players are Hunter's attacks, not the Forgemaster Crest's.

### Crest Wheel

With [Crest Wheel](https://thunderstore.io/c/hollow-knight-silksong/p/BatAtVideoGames/CrestWheel/)
1.1.4 or later, the Forgemaster Crest gets its own place on the wheel. Older versions of Crest Wheel
only know the game's own crests, so the wheel won't open while you wear the Forgemaster Crest.

### Other mods

If another mod throws an error, this mod logs it and carries on. A move that runs into an error
ends early, and Hornet gets control back. If something still goes wrong, please send your
`BepInEx/LogOutput.log`. Setting `UnityLogListening = true` in `BepInEx/config/BepInEx.cfg`
adds other mods' errors to that log.

## Feedback

Feel free to contact me on discord @greatbabyred

## Credits

Thank you to u/SeventhSunV7 for creating the crest icon.