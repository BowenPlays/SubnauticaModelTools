# Subnautica Model Tools 1.0.0

Source toolkit for composing models from native Subnautica assets in Unity and reconstructing them at runtime in a mod. It exports C# model definitions, not meshes or textures. No dependency on the author's local workspace, AVA, or other mods.

## Requirements

- Subnautica (original game, not Subnautica 2), with BepInEx 5.
- Unity 2019.4.36f1 for authoring; the UnityExporter folder is a minimal Unity project.
- .NET SDK with C# 11 support (SDK 7 or newer) for building the example and catalogue generator; internet access for NuGet restore.
- A native prefab catalogue generated for the installed game version, and locally obtained native model assets for authoring. These game assets are not provided.

## 1. Generate the catalogue

Run PrefabCatalogue/Build.cmd, or execute dotnet build PrefabCatalogue/PrefabCatalogue.csproj -c Release. Copy the resulting PrefabCatalogue.dll from bin/Release/net472 into BepInEx/plugins/PrefabCatalogue. Load a save and press F9. Wait for the scan to complete. The output is BepInEx/plugins/PrefabCatalogue/prefab-catalogue.json.

The catalogue contains native asset identifiers, mesh names, relative paths and counts, not mesh data. You can also use an existing compatible catalogue. Regenerate after game updates when native references change. See PrefabCatalogue/README.md for details.

## 2. Author and export

Open UnityExporter using Unity Hub, or copy UnityExporter/Assets/Editor/ModelExport into an existing compatible Unity project's Assets/Editor folder. Import the native model assets you are entitled to use locally, assemble a hierarchy, and select its root.

Open Tools > Subnautica Models > Export C#. Browse to the generated catalogue, choose the class and namespace, and select Resolve native mesh sources. Resolve any ambiguous matches using prefab and hierarchy information. Export the C# class to your mod's source directory.

The exporter records local transforms, hierarchy, active state, box colliders and references to native meshes. It does not serialize arbitrary new meshes, arbitrary materials, animation rigs, custom behaviours or full prefab gameplay state. Skinned meshes are reconstructed in static bind pose. The catalogue is only needed during export.

## 3. Rebuild in a mod

Copy ModelRebuilder/*.cs into your mod project or link the files as shown in ExampleMod/ExampleMod.csproj. Compile against the game and Unity references. Include your generated C# model definition.

In a coroutine, call:

```csharp
GameObject model = null;
yield return ModelRebuilder.BuildAsync(MyExportedModel.Data, result => model = result);
if (model)
{
    model.transform.position = desiredPosition;
    ModelLighting.Register(model, Skies.Auto, true);
}
```

Import SubnauticaModelTools, UnityEngine and the namespace of your exported model. Choose the sky mode appropriate to the intended environment. Runtime resolution checks the native ClassID, sibling path and mesh identity; an invalid reference fails rather than silently using a different model. The rebuilt object's PrefabLeases component retains the native asset requests until destruction. Destroy the model when it is no longer needed.

## 4. Example

Run ExampleMod/Build.cmd or dotnet build ExampleMod/ExampleMod.csproj -c Release. Copy SubnauticaModelTools.Example.dll from ExampleMod/bin/Release/net472 into BepInEx/plugins/SubnauticaModelToolsExample. Load a save and press F8 to reconstruct a small native doorway visual in front of the player; press F8 again to remove it. This is a visual demonstration, not a registered buildable. The reference was taken from an existing exported model; if the installed game's hierarchy differs, regenerate the reference with the exporter.

## Distribution

Share the toolkit source and your generated C# references, not extracted native game assets. Recipients need their own game installation. See LICENSING.md for the source owner's licensing decision and third-party rights. The bundled generator retains its original version 1.0.1.

Initial packaging was verified by source readback; clean Unity import, compilation and in-game execution have not yet been tested for this standalone package.
