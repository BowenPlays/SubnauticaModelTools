using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;
using UnityEngine;
using UWE;

namespace PrefabCatalogue
{
    internal sealed class CatalogueScanner
    {
        private readonly ManualLogSource log;
        private readonly ScanProgress progress;
        internal CatalogueScanner(ManualLogSource log, ScanProgress progress) { this.log = log; this.progress = progress; }

        internal IEnumerator Scan(string path)
        {
            var snapshot = PrefabDatabase.prefabFiles.OrderBy(p => p.Key, StringComparer.Ordinal).ToArray();
            var data = new CatalogueData
            {
                gameVersion = Application.version,
                generatedUtc = DateTime.UtcNow.ToString("O"),
                totalPrefabs = snapshot.Length
            };
            progress.Begin(snapshot.Length);
            log.LogInfo("Scanning " + snapshot.Length + " prefab IDs without instantiating them.");
            for (int i = 0; i < snapshot.Length; i++)
            {
                var entry = new PrefabEntry { classId = snapshot[i].Key, prefabPath = snapshot[i].Value };
                yield return InspectPrefab(entry);
                data.prefabs.Add(entry);
                if (!string.IsNullOrEmpty(entry.error)) data.failedPrefabs++;
                progress.Report(i + 1, data.failedPrefabs);
                if ((i + 1) % 100 == 0)
                {
                    log.LogInfo("Catalogue: " + (i + 1) + "/" + snapshot.Length + ", failures: " + data.failedPrefabs);
                    yield return PrefabDatabase.UnloadUnusedAssets();
                }
                yield return null;
            }
            progress.Saving();
            yield return PrefabDatabase.UnloadUnusedAssets();
            try
            {
                CatalogueWriter.Write(path, data);
                progress.Finish(true);
                log.LogInfo("Catalogue saved: " + path + " (" + data.totalPrefabs + " entries; " + data.failedPrefabs + " failures).");
            }
            catch (Exception e) { progress.Finish(false); log.LogError("Catalogue write failed: " + e); }
        }

        private IEnumerator InspectPrefab(PrefabEntry entry)
        {
            IPrefabRequest request = null;
            try
            {
                try { request = PrefabDatabase.GetPrefabAsync(entry.classId); }
                catch (Exception e) { entry.error = e.Message; }
                if (request == null)
                {
                    if (string.IsNullOrEmpty(entry.error)) entry.error = "Null prefab request.";
                    yield break;
                }
                // Advance the request explicitly so one failed load cannot abort the full scan.
                while (true)
                {
                    bool waiting = false;
                    try { waiting = request.MoveNext(); }
                    catch (Exception e) { entry.error = e.Message; }
                    if (!string.IsNullOrEmpty(entry.error) || !waiting) break;
                    yield return null;
                }
                if (!string.IsNullOrEmpty(entry.error)) yield break;
                try
                {
                    if (!request.TryGetPrefab(out var prefab) || prefab == null)
                    {
                        entry.error = "Prefab could not be loaded.";
                    }
                    else
                    {
                        entry.prefabName = prefab.name;
                        entry.meshes = MeshInspector.Inspect(prefab);
                    }
                }
                catch (Exception e) { entry.error = e.Message; }
            }
            finally
            {
                if (request != null)
                {
                    try { request.Release(); }
                    catch (Exception e)
                    {
                        entry.error = (entry.error ?? "") + " Release failed: " + e.Message;
                    }
                }
                if (!string.IsNullOrEmpty(entry.error))
                    log.LogWarning(entry.classId + ": " + entry.error);
            }
        }
    }
}
