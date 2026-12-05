using System.Collections;
using BepInEx;
using SubnauticaModelTools;
using UnityEngine;

namespace SubnauticaModelTools.Example
{
    [BepInPlugin("incomingfire.subnauticamodeltools.example", "Subnautica Model Tools Example", "1.0.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        private GameObject model;
        private bool building;
        private void Update()
        {
            if (!Input.GetKeyDown(KeyCode.F8) || building || !Player.main) return;
            if (model) { Destroy(model); model = null; return; }
            StartCoroutine(Create());
        }
        private IEnumerator Create()
        {
            building = true;
            try
            {
                yield return ModelRebuilder.BuildAsync(ExampleModel.Data, result => model = result);
                if (!model) { Logger.LogError("Model reconstruction failed. Check the native prefab references."); yield break; }
                if (!Player.main) { Destroy(model); model = null; yield break; }
                model.transform.position = Player.main.transform.position + Player.main.transform.forward * 5f;
                ModelLighting.Register(model, Skies.Auto, true);
                Logger.LogInfo("Example model rebuilt. Press F8 again to remove it.");
            }
            finally { building = false; }
        }
        private void OnDestroy() { if (model) Destroy(model); }
    }
}
