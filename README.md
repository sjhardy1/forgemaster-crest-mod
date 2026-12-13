# Forgemaster Crest

A Hollow Knight: Silksong mod that adds a new crest, the Forgemaster Crest.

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
