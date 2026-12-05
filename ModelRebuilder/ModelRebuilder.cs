using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UWE;

namespace SubnauticaModelTools
{
    public static class ModelRebuilder
    {
        // Output is null on failure. The rebuilt object owns prefab request leases
        // for as long as it uses their shared meshes and materials.
        public static IEnumerator BuildAsync(ModelNode data, Action<GameObject> output)
        {
            var requests = new List<IPrefabRequest>();
            var prefabs = new Dictionary<string, GameObject>(StringComparer.Ordinal);
            GameObject root = null;
            bool success = false;
            try
            {
                string[] ids = null;
                try { ids = RequiredIds(data).ToArray(); }
                catch (Exception e) { Debug.LogError("ModelRebuilder: " + e); }
                if (ids == null) { output(null); yield break; }

                foreach (string id in ids)
                {
                    IPrefabRequest request = null;
                    try { request = PrefabDatabase.GetPrefabAsync(id); }
                    catch (Exception e) { Debug.LogError("ModelRebuilder source " + id + ": " + e); }
                    if (request == null) { output(null); yield break; }
                    requests.Add(request);
                    while (true)
                    {
                        bool waiting = false, failed = false;
                        try { waiting = request.MoveNext(); }
                        catch (Exception e)
                        {
                            Debug.LogError("ModelRebuilder source " + id + ": " + e);
                            failed = true;
                        }
                        if (failed) { output(null); yield break; }
                        if (!waiting) break;
                        yield return null;
                    }
                    GameObject prefab = null;
                    try { request.TryGetPrefab(out prefab); }
                    catch (Exception e) { Debug.LogError("ModelRebuilder source " + id + ": " + e); }
                    if (prefab == null)
                    {
                        Debug.LogError("ModelRebuilder: missing source prefab " + id);
                        output(null);
                        yield break;
                    }
                    prefabs.Add(id, prefab);
                }

                try
                {
                    root = new GameObject("ModelRebuilder staging");
                    root.SetActive(false);
                    var rebuilt = Populate(root.transform, data, prefabs, null);
                    rebuilt.SetActive(false);
                    rebuilt.transform.SetParent(null, false);
                    UnityEngine.Object.Destroy(root);
                    root = rebuilt;
                    root.AddComponent<PrefabLeases>().Take(requests);
                    requests.Clear();
                    root.SetActive(data.active);
                    success = true;
                }
                catch (Exception e)
                {
                    Debug.LogError("ModelRebuilder: " + e);
                }
                output(success ? root : null);
            }
            finally
            {
                if (!success && root != null) UnityEngine.Object.Destroy(root);
                foreach (var request in requests)
                    Release(request);
            }
        }

        private static IEnumerable<string> RequiredIds(ModelNode root)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var stack = new Stack<ModelNode>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                var node = stack.Pop();
                if (node == null) throw new InvalidOperationException("Null model node.");
                if (node.mesh != null)
                {
                    if (string.IsNullOrWhiteSpace(node.mesh.classId))
                        throw new InvalidOperationException("Missing source ClassID on " + node.name);
                    if (seen.Add(node.mesh.classId)) yield return node.mesh.classId;
                }
                foreach (var child in node.children) stack.Push(child);
            }
        }

        private static GameObject Populate(Transform parent, ModelNode data,
            Dictionary<string, GameObject> prefabs, Transform inferred)
        {
            Transform native = NativeVisualObjects.Resolve(data, prefabs, inferred);
            GameObject obj = native != null
                ? NativeVisualObjects.CloneNode(native, parent, data)
                : new GameObject(data.name);
            obj.transform.SetParent(parent, false);
            obj.name = data.name;
            obj.transform.localPosition = data.position;
            obj.transform.localRotation = data.rotation;
            obj.transform.localScale = data.scale;

            foreach (var box in data.boxes)
            {
                var collider = obj.AddComponent<BoxCollider>();
                collider.center = box.center;
                collider.size = box.size;
                collider.isTrigger = box.isTrigger;
                collider.enabled = box.enabled;
            }

            foreach (var child in data.children)
                Populate(obj.transform, child, prefabs, NativeVisualObjects.FindChild(native, child.name));
            obj.SetActive(data.active);
            return obj;
        }

        internal static void Release(IPrefabRequest request)
        {
            try { request.Release(); }
            catch (Exception e) { Debug.LogWarning("ModelRebuilder release: " + e.Message); }
        }
    }

    public sealed class PrefabLeases : MonoBehaviour
    {
        private readonly List<IPrefabRequest> requests = new List<IPrefabRequest>();
        internal void Take(List<IPrefabRequest> source) { requests.AddRange(source); }
        private void OnDestroy()
        {
            foreach (var request in requests) ModelRebuilder.Release(request);
            requests.Clear();
        }
    }
}
