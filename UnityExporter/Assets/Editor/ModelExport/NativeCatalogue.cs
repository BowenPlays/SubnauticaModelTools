using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SubnauticaModelTools.Editor
{
    // Editor-only metadata. The exported model never depends on this JSON.
    [Serializable]
    public sealed class NativeCatalogue
    {
        public int formatVersion;
        public string gameVersion;
        public int totalPrefabs;
        public int failedPrefabs;
        public CataloguePrefab[] prefabs;

        internal static NativeCatalogue Read(string path)
        {
            var result = JsonUtility.FromJson<NativeCatalogue>(File.ReadAllText(path));
            if (result == null || result.formatVersion != 1 || result.prefabs == null ||
                result.prefabs.Length != result.totalPrefabs || result.totalPrefabs == 0)
                throw new InvalidDataException("Invalid or incomplete native prefab catalogue. Regenerate it with PrefabCatalogue.");
            if (result.prefabs.Any(p => p == null || p.meshes == null))
                throw new InvalidDataException("Catalogue contains missing prefab or mesh arrays.");
            return result;
        }

        internal List<SourceCandidate> Find(Mesh mesh)
        {
            var assetName = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(mesh));
            var result = new List<SourceCandidate>();
            foreach (var prefab in prefabs)
            {
                // Subnautica native ClassIDs are GUIDs. Do not resolve meshes through
                // named custom mod prefabs (which could depend on this same model).
                if (!string.IsNullOrEmpty(prefab.error) || !Guid.TryParse(prefab.classId, out _))
                    continue;
                foreach (var source in prefab.meshes)
                {
                    if (source == null || source.siblingPath == null ||
                        string.IsNullOrEmpty(source.meshName)) continue;
                    bool exact = source.meshName == mesh.name;
                    string leaf = (source.hierarchyPath ?? "").Split('/').Last();
                    if (!exact && leaf != mesh.name) continue;
                    result.Add(new SourceCandidate
                    {
                        Prefab = prefab, Mesh = source, Exact = exact,
                        AssetNameMatch = string.Equals(assetName, prefab.prefabName, StringComparison.OrdinalIgnoreCase)
                    });
                }
            }
            return result.OrderByDescending(c => c.AssetNameMatch)
                .ThenByDescending(c => c.Exact)
                .ThenBy(c => c.Prefab.prefabName, StringComparer.Ordinal)
                .ThenBy(c => c.Mesh.hierarchyPath, StringComparer.Ordinal)
                .ThenBy(c => c.Key, StringComparer.Ordinal).ToList();
        }
    }

    [Serializable]
    public sealed class CataloguePrefab
    {
        public string classId;
        public string prefabPath;
        public string prefabName;
        public string error;
        public CatalogueMesh[] meshes;
    }

    [Serializable]
    public sealed class CatalogueMesh
    {
        public string meshName;
        public string hierarchyPath;
        public string rendererType;
        public int[] siblingPath;
        public int vertexCount;
        public int subMeshCount;
    }

    internal sealed class SourceCandidate
    {
        internal CataloguePrefab Prefab;
        internal CatalogueMesh Mesh;
        internal bool Exact, AssetNameMatch;
        internal string Key => Prefab.classId + "|" + Mesh.rendererType + "|" +
            string.Join(".", Mesh.siblingPath.Select(i => i.ToString()).ToArray()) + "|" + Mesh.meshName;
        internal string Label => Prefab.prefabName + " / " + Mesh.hierarchyPath +
            " [" + string.Join(".", Mesh.siblingPath.Select(i => i.ToString()).ToArray()) +
            "; " + Mesh.vertexCount + " verts; " + Prefab.classId + "]" +
            (Exact ? "" : " (renamed native mesh: " + Mesh.meshName + ")");

        internal MeshSource Reference(bool enabled)
        {
            return new MeshSource
            {
                classId = Prefab.classId,
                siblingPath = (int[])Mesh.siblingPath.Clone(),
                meshName = Mesh.meshName,
                rendererType = Mesh.rendererType,
                enabled = enabled
            };
        }
    }
}
