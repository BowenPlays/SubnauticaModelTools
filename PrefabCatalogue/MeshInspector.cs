using System.Collections.Generic;
using UnityEngine;

namespace PrefabCatalogue
{
    internal static class MeshInspector
    {
        internal static List<MeshEntry> Inspect(GameObject prefab)
        {
            var entries = new List<MeshEntry>();
            foreach (var filter in prefab.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh != null && filter.GetComponent<MeshRenderer>() != null)
                    entries.Add(Create(prefab.transform, filter.transform, filter.sharedMesh, "MeshRenderer"));
            foreach (var renderer in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (renderer.sharedMesh != null)
                    entries.Add(Create(prefab.transform, renderer.transform, renderer.sharedMesh, "SkinnedMeshRenderer"));
            return entries;
        }

        private static MeshEntry Create(Transform root, Transform node, Mesh mesh, string rendererType)
        {
            var names = new List<string>();
            var indices = new List<int>();
            for (var t = node; t != root; t = t.parent)
            {
                names.Add(t.name);
                indices.Add(t.GetSiblingIndex());
            }
            names.Reverse();
            indices.Reverse();
            return new MeshEntry
            {
                meshName = mesh.name,
                hierarchyPath = string.Join("/", names),
                siblingPath = indices.ToArray(),
                rendererType = rendererType,
                vertexCount = mesh.vertexCount,
                subMeshCount = mesh.subMeshCount
            };
        }
    }
}
