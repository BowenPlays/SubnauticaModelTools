using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SubnauticaModelTools.Editor
{
    internal sealed class ModelExportWindow : EditorWindow
    {
        private const string CataloguePreference = "SubnauticaModelTools.Catalogue";
        private const string OutputPreference = "SubnauticaModelTools.OutputFolder";
        private const string MappingPrefix = "SubnauticaModelTools.MeshSource.";
        private GameObject root;
        private string className = "ExportedModel";
        private string modelNamespace = "SubnauticaModelExports";
        [SerializeField] private string cataloguePath;
        private NativeCatalogue catalogue;
        private readonly List<Choice> choices = new List<Choice>();
        private bool scanned;
        private Vector2 scroll;
        private string error;

        private sealed class Choice
        {
            internal Mesh Asset;
            internal List<SourceCandidate> Candidates;
            internal string[] Labels;
            internal string Preference;
            internal int Index;
        }

        [MenuItem("Tools/Subnautica Models/Export C#")]
        private static void Open()
        {
            var window = GetWindow<ModelExportWindow>("Export Subnautica model");
            window.minSize = new Vector2(560, 320);
            window.SetRoot(Selection.activeGameObject);
            window.Show();
        }

        private void OnEnable()
        {
            cataloguePath = EditorPrefs.GetString(CataloguePreference, cataloguePath ?? "");
        }

        private void SetRoot(GameObject value)
        {
            root = value;
            if (root != null) className = CSharpModelWriter.DefaultClassName(root.name);
            choices.Clear();
            scanned = false;
            error = null;
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Compiled C# model export", EditorStyles.boldLabel);
            var selected = (GameObject)EditorGUILayout.ObjectField("Root", root, typeof(GameObject), true);
            if (selected != root) SetRoot(selected);
            className = EditorGUILayout.TextField("Class", className);
            modelNamespace = EditorGUILayout.TextField("Namespace", modelNamespace);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PrefixLabel("Catalogue");
                EditorGUI.BeginChangeCheck();
                string path = EditorGUILayout.TextField(cataloguePath ?? "");
                if (EditorGUI.EndChangeCheck()) SetCataloguePath(path);
                if (GUILayout.Button("Browse", GUILayout.Width(70)))
                {
                    EditorApplication.delayCall += Browse;
                }
            }
            EditorGUILayout.LabelField("Catalogue status", File.Exists(cataloguePath) ? "Selected: " + Path.GetFileName(cataloguePath) : "Select an existing JSON file");
            EditorGUILayout.HelpBox("Exports hierarchy, native visual references and box colliders. Runtime preserves native visual components on resolved objects, including identifiable effect children. Skinned meshes remain static bind-pose geometry.", MessageType.Info);
            using (new EditorGUI.DisabledScope(root == null || !File.Exists(cataloguePath)))
            {
                if (GUILayout.Button("Resolve native mesh sources")) Resolve();
            }

            if (!string.IsNullOrEmpty(error)) EditorGUILayout.HelpBox(error, MessageType.Error);
            if (!scanned) return;
            int unresolved = choices.Count(c => c.Index < 0 || c.Index >= c.Candidates.Count);
            EditorGUILayout.LabelField((choices.Count - unresolved) + " / " + choices.Count + " mesh assets resolved",
                EditorStyles.boldLabel);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var choice in choices)
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.LabelField(choice.Asset == null ? "Missing local mesh" : choice.Asset.name, EditorStyles.boldLabel);
                    if (choice.Asset != null)
                        EditorGUILayout.LabelField(AssetDatabase.GetAssetPath(choice.Asset), EditorStyles.miniLabel);
                    if (choice.Candidates.Count == 0)
                        EditorGUILayout.HelpBox("No matching native mesh in the catalogue.", MessageType.Error);
                    else
                    {
                        choice.Index = EditorGUILayout.Popup(choice.Index + 1, choice.Labels) - 1;
                        if (choice.Index >= 0)
                        {
                            var candidate = choice.Candidates[choice.Index];
                            EditorGUILayout.LabelField(candidate.Prefab.prefabPath, EditorStyles.wordWrappedMiniLabel);
                            EditorGUILayout.LabelField(candidate.Mesh.hierarchyPath, EditorStyles.wordWrappedMiniLabel);
                        }
                    }
                }
            }
            EditorGUILayout.EndScrollView();
            using (new EditorGUI.DisabledScope(unresolved != 0 || root == null ||
                !CSharpModelWriter.ValidNames(className, modelNamespace)))
            {
                if (GUILayout.Button("Export C# class")) Export();
            }
        }

        private void Browse()
        {
            if (this == null) return;
            try
            {
                var directory = string.IsNullOrEmpty(cataloguePath) ? "" : Path.GetDirectoryName(cataloguePath);
                var path = EditorUtility.OpenFilePanel("Select prefab-catalogue.json", directory, "json");
                if (!string.IsNullOrEmpty(path))
                {
                    SetCataloguePath(path);
                    Focus();
                }
            }
            catch (Exception e) { error = "Catalogue selection: " + e.Message; }
            Repaint();
        }

        private void SetCataloguePath(string path)
        {
            cataloguePath = path ?? "";
            EditorPrefs.SetString(CataloguePreference, cataloguePath);
            catalogue = null;
            choices.Clear();
            scanned = false;
            error = null;
            Repaint();
        }

        private void Resolve()
        {
            scanned = false;
            error = null;
            choices.Clear();
            try
            {
                catalogue = NativeCatalogue.Read(cataloguePath);
                foreach (var mesh in HierarchyCapture.Collect(root))
                {
                    var candidates = catalogue.Find(mesh);
                    var choice = new Choice
                    {
                        Asset = mesh, Candidates = candidates, Index = -1,
                        Labels = new[] { "Choose native source..." }.Concat(candidates.Select(c => c.Label)).ToArray()
                    };
                    if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(mesh, out string guid, out long localId))
                        choice.Preference = MappingPrefix + guid + "." + localId;
                    choices.Add(choice);
                }
                SelectNativeSources();
                scanned = true;
            }
            catch (Exception e)
            {
                error = e.Message;
                choices.Clear();
            }
        }

        private static IEnumerable<SourceCandidate> EligibleCandidates(Choice choice)
        {
            var exact = choice.Candidates.Where(c => c.Exact).ToArray();
            if (exact.Length > 0) return exact;
            return choice.Candidates;
        }

        private void SelectNativeSources()
        {
            var coverage = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var choice in choices)
            {
                foreach (var classId in EligibleCandidates(choice).Select(c => c.Prefab.classId).Distinct(StringComparer.Ordinal))
                {
                    coverage.TryGetValue(classId, out int count);
                    coverage[classId] = count + 1;
                }
            }

            foreach (var choice in choices)
            {
                string saved = string.IsNullOrEmpty(choice.Preference)
                    ? "" : EditorPrefs.GetString(choice.Preference, "");
                var best = EligibleCandidates(choice)
                    .OrderByDescending(c => coverage[c.Prefab.classId])
                    .ThenByDescending(c => c.AssetNameMatch)
                    .ThenByDescending(c => c.Key == saved)
                    .FirstOrDefault();
                choice.Index = best == null ? -1 : choice.Candidates.IndexOf(best);
            }
        }

        private void Export()
        {
            error = null;
            try
            {
                var current = HierarchyCapture.Collect(root);
                var selected = choices.ToDictionary(c => c.Asset, c => c.Candidates[c.Index]);
                if (current.Length != selected.Count || current.Any(m => !selected.ContainsKey(m)))
                    throw new InvalidOperationException("The hierarchy's meshes changed. Resolve native mesh sources again.");

                // Capture the current live scene, including unsaved transform edits.
                var data = HierarchyCapture.Capture(root.transform, selected);
                var path = EditorUtility.SaveFilePanel("Save compiled C# model",
                    EditorPrefs.GetString(OutputPreference, ""), className + ".cs", "cs");
                if (string.IsNullOrEmpty(path)) return;
                CSharpModelWriter.Write(path, className, modelNamespace, data);
                foreach (var choice in choices)
                    if (!string.IsNullOrEmpty(choice.Preference))
                        EditorPrefs.SetString(choice.Preference, choice.Candidates[choice.Index].Key);
                EditorPrefs.SetString(OutputPreference, Path.GetDirectoryName(path));
                Debug.Log("Exported " + modelNamespace + "." + className + " to " + path);
                AssetDatabase.Refresh();
            }
            catch (Exception e) { error = e.Message; Debug.LogError("Model export: " + e); }
        }
    }
}
