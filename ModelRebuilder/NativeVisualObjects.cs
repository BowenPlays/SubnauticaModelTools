using System;
using System.Collections.Generic;
using UnityEngine;

namespace SubnauticaModelTools
{
    internal static class NativeVisualObjects
    {
        internal static Transform Resolve(ModelNode node, Dictionary<string, GameObject> prefabs, Transform inferred)
        {
            if (node.mesh != null)
            {
                var t = prefabs[node.mesh.classId].transform;
                foreach (int index in node.mesh.siblingPath)
                {
                    if (index < 0 || index >= t.childCount)
                        throw new InvalidOperationException("Invalid source path on " + node.name);
                    t = t.GetChild(index);
                }
                return t;
            }
            // A mesh-less parent can be identified by unanimous direct mesh-child
            // references and its exact native name. No global name-only lookup.
            Transform candidate = null;
            foreach (var child in node.children)
            {
                if (child.mesh == null) continue;
                var p = Resolve(child, prefabs, null).parent;
                if (p == null || p.name != node.name || (candidate != null && candidate != p))
                    return inferred;
                candidate = p;
            }
            return candidate != null ? candidate : inferred;
        }

        internal static Transform FindChild(Transform parent, string name)
        {
            if (parent == null) return null;
            Transform match = null;
            foreach (Transform child in parent)
            {
                if (child.name != name) continue;
                if (match != null) return null;
                match = child;
            }
            return match;
        }

        internal static GameObject CloneNode(Transform source, Transform parent, ModelNode data)
        {
            // DestroyImmediate is intentionally limited to fresh inactive clones.
            var obj = UnityEngine.Object.Instantiate(source.gameObject, parent, false);
            obj.SetActive(false);
            for (int i = obj.transform.childCount - 1; i >= 0; --i)
                UnityEngine.Object.DestroyImmediate(obj.transform.GetChild(i).gameObject);
            foreach (var c in obj.GetComponents<MonoBehaviour>())
                if (c == null || !KeepBehaviour(c))
                    if (c != null) UnityEngine.Object.DestroyImmediate(c);
            foreach (var c in obj.GetComponents<Component>())
                if (c != null && !Keep(c))
                    UnityEngine.Object.DestroyImmediate(c);
            foreach (var c in obj.GetComponents<Component>())
                if (c == null || !Keep(c))
                    throw new InvalidOperationException("Unexpected native component on " + data.name);

            if (data.mesh == null)
            {
                if (obj.GetComponent<MeshFilter>() != null || obj.GetComponent<SkinnedMeshRenderer>() != null)
                {
                    foreach (var behaviour in obj.GetComponents<MonoBehaviour>())
                        UnityEngine.Object.DestroyImmediate(behaviour);
                    foreach (var unwantedRenderer in obj.GetComponents<Renderer>())
                        if (!(unwantedRenderer is ParticleSystemRenderer)) UnityEngine.Object.DestroyImmediate(unwantedRenderer);
                    foreach (var filter in obj.GetComponents<MeshFilter>())
                        UnityEngine.Object.DestroyImmediate(filter);
                }
            }
            if (data.mesh != null)
            {
                Mesh mesh;
                if (data.mesh.rendererType == "SkinnedMeshRenderer")
                {
                    // Export has no bone bindings; preserve the established static bind pose.
                    var skin = obj.GetComponent<SkinnedMeshRenderer>();
                    if (skin == null) throw new InvalidOperationException("Missing native skin on " + data.name);
                    mesh = skin.sharedMesh;
                    var materials = skin.sharedMaterials;
                    UnityEngine.Object.DestroyImmediate(skin);
                    obj.AddComponent<MeshFilter>().sharedMesh = mesh;
                    obj.AddComponent<MeshRenderer>().sharedMaterials = materials;
                }
                else
                {
                    var filter = obj.GetComponent<MeshFilter>();
                    if (filter == null || obj.GetComponent<MeshRenderer>() == null)
                        throw new InvalidOperationException("Missing native renderer on " + data.name);
                    mesh = filter.sharedMesh;
                }
                if (mesh == null || mesh.name != data.mesh.meshName)
                    throw new InvalidOperationException("Source mesh identity mismatch on " + data.name);
                obj.GetComponent<Renderer>().enabled = data.mesh.enabled;
            }

            var original = source.GetComponent<Renderer>();
            var renderer = obj.GetComponent<Renderer>();
            if (original != null && renderer != null && original.GetType() == renderer.GetType())
            {
                var block = new MaterialPropertyBlock();
                original.GetPropertyBlock(block);
                renderer.SetPropertyBlock(block);
                for (int i = 0; i < original.sharedMaterials.Length; i++)
                {
                    block.Clear();
                    original.GetPropertyBlock(block, i);
                    if (!block.isEmpty) renderer.SetPropertyBlock(block, i);
                }
            }
            // Native animations can drive transparent shader values from zero.
            var animator = obj.GetComponent<VFXAnimator>();
            if (animator != null)
            {
                animator.initScale = data.scale;
                if (data.mesh != null)
                {
                    animator.PlayOnAwake = data.mesh.enabled;
                    animator.toggleRenderer = false;
                }
            }
            return obj;
        }

        private static bool KeepBehaviour(MonoBehaviour c)
        {
            // Explicitly reviewed local visual scripts; never keep all VFX-prefixed
            // scripts (some spawn gameplay objects, move bodies, or destroy owners).
            return c is VFXAnimator || c is VFXLerpColor || c is VFXLerpScale;
        }

        private static bool Keep(Component c)
        {
            return c is Transform || c is MeshFilter || c is Renderer ||
                c is Light || c is ParticleSystem || c is Animation ||
                c is Animator || (c is MonoBehaviour b && KeepBehaviour(b));
        }
    }
}
