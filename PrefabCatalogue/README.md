# Prefab Catalogue 1.0.1

Standalone BepInEx 5 development utility for Subnautica. Build with Build.cmd (requires the .NET SDK), copy bin/Release/net472/PrefabCatalogue.dll into BepInEx/plugins/PrefabCatalogue, load a save and press F9. The hotkey is configurable in BepInEx/config/incomingfire.prefabcatalogue.cfg.

Output: BepInEx/plugins/PrefabCatalogue/prefab-catalogue.json. In-game progress displays the real completed count, percentage, failures and final result. Progress and individual failures are also logged to BepInEx/LogOutput.log. The scan uses a snapshot of the native PrefabDatabase, loads one prefab at a time, never instantiates a prefab, releases each request, and unloads unused assets every 100 entries. Do not quit or switch saves during export. Only a completed scan with validated serialized prefab and mesh counts replaces the previous catalogue. Version 1.0.0 output omitted the prefab list; regenerate with this release.

The catalogue contains ClassIDs, native prefab paths and names, mesh names, relative hierarchy paths (empty for a root renderer), sibling-index paths, renderer types, vertex and submesh counts, and failures. Duplicate names are preserved rather than guessed. No native asset geometry is exported. The catalogue is an editor resource only, not the runtime model format.

The API was checked against the locally exported game source (PrefabDatabase, IPrefabRequest and LoadingPrefabRequest). Build and in-game execution are required to validate the installed version.
