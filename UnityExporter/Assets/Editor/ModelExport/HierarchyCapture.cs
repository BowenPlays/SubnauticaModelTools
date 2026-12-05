using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SubnauticaModelTools.Editor
{
    internal static class HierarchyCapture
    {
        internal static Mesh[] Collect(GameObject root)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            var unique = new HashSet<Mesh>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.GetComponents<Collider>().Any(c => !(c is BoxCollider)))
                    throw new InvalidOperationException("Unsupported collider on " + t.name + ". Only box colliders are supported.");
                var mesh = Geometry(t, out _);
                if (mesh != null) unique.Add(mesh);
            }
            return unique.OrderBy(m => m.name, StringComparer.Ordinal).ToArray();
        }

        private static Mesh Geometry(Transform t, out bool enabled)
        {
            enabled = true;
            var filter = t.GetComponent<MeshFilter>();
            var renderer = t.GetComponent<MeshRenderer>();
            var skinned = t.GetComponents<SkinnedMeshRenderer>();
            if (skinned.Length > 1 || (skinned.Length == 1 && (filter != null || renderer != null)))
                throw new InvalidOperationException("Multiple mesh renderers on " + t.name);
            if (skinned.Length == 1)
            {
                enabled = skinned[0].enabled;
                return skinned[0].sharedMesh;
            }
            if (filter == null && renderer == null) return null;
            if (filter == null || renderer == null || filter.sharedMesh == null)
                throw new InvalidOperationException("Incomplete mesh renderer on " + t.name);
            enabled = renderer.enabled;
            return filter.sharedMesh;
        }

        internal static ModelNode Capture(Transform t, Dictionary<Mesh, SourceCandidate> sources)
        {
            var mesh = Geometry(t, out bool rendererEnabled);
            if (t.GetComponents<Collider>().Any(c => !(c is BoxCollider)))
                throw new InvalidOperationException("Unsupported collider on " + t.name);
            var node = new ModelNode
            {
                name = t.name,
                position = t.localPosition,
                rotation = t.localRotation,
                scale = t.localScale,
                active = t.gameObject.activeSelf,
                mesh = mesh == null ? null : sources[mesh].Reference(rendererEnabled),
                boxes = t.GetComponents<BoxCollider>().Select(b => new BoxData
                {
                    center = b.center, size = b.size, enabled = b.enabled, isTrigger = b.isTrigger
                }).ToArray(),
                children = new ModelNode[t.childCount]
            };
            for (int i = 0; i < t.childCount; i++)
                node.children[i] = Capture(t.GetChild(i), sources);
            return node;
        }
    }
}
