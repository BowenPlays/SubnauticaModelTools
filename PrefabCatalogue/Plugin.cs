using System.Collections;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;
using UWE;

namespace PrefabCatalogue
{
    [BepInPlugin("incomingfire.prefabcatalogue", "Prefab Catalogue", "1.0.1")]
    public sealed class Plugin : BaseUnityPlugin
    {
        private ConfigEntry<KeyboardShortcut> exportKey;
        private bool running;
        private readonly ScanProgress progress = new ScanProgress();

        private void OnGUI() { progress.Draw(); }

        private void Awake()
        {
            exportKey = Config.Bind("Export", "Key", new KeyboardShortcut(KeyCode.F9),
                "Generate the native prefab catalogue after loading a save.");
            Logger.LogInfo("Load a save, then press " + exportKey.Value + " to export the prefab catalogue.");
        }

        private void Update()
        {
            if (!exportKey.Value.IsDown() || running) return;
            if (PrefabDatabase.prefabFiles.Count == 0)
            {
                Logger.LogWarning("Prefab database is empty. Load a save before exporting.");
                return;
            }
            running = true;
            StartCoroutine(Export());
        }

        private IEnumerator Export()
        {
            try
            {
                var path = Path.Combine(Paths.PluginPath, "PrefabCatalogue", "prefab-catalogue.json");
                yield return new CatalogueScanner(Logger, progress).Scan(path);
            }
            finally { running = false; }
        }
    }
}
