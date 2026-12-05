using UnityEngine;

namespace SubnauticaModelTools
{
    public static class ModelLighting
    {
        public static void Register(GameObject model, Skies mode, bool dynamic = false)
        {
            var sky = model.GetComponent<SkyApplier>();
            if (!sky) sky = model.AddComponent<SkyApplier>();
            sky.renderers = model.GetComponentsInChildren<Renderer>(true);
            sky.anchorSky = mode;
            sky.dynamic = dynamic;
            sky.emissiveFromPower = false;
        }
    }
}
