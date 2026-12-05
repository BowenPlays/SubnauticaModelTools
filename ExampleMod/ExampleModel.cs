using UnityEngine;

namespace SubnauticaModelTools.Example
{
    // A single native visual reference from an existing exported corridor model.
    // No mesh geometry or textures are included.
    public static class ExampleModel
    {
        public static readonly ModelNode Data = new ModelNode
        {
            name = "ExampleModel",
            children = new[]
            {
                new ModelNode
                {
                    name = "precursor_gun_ControlRoom_doorway_01",
                    scale = Vector3.one * .22f,
                    mesh = new MeshSource
                    {
                        classId = "963fa3a3-9192-4912-8c8d-d0d98f22ed13",
                        siblingPath = new[] { 1, 85, 0 },
                        meshName = "precursor_gun_ControlRoom_doorway_01",
                        rendererType = "MeshRenderer"
                    }
                }
            }
        };
    }
}
