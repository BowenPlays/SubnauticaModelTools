using System;
using UnityEngine;

namespace SubnauticaModelTools
{
    // Compiled model data; no Unity asset GUIDs or external model files required.
    [Serializable]
    public sealed class ModelNode
    {
        public string name;
        public Vector3 position;
        public Quaternion rotation = Quaternion.identity;
        public Vector3 scale = Vector3.one;
        public bool active = true;
        public MeshSource mesh;
        public BoxData[] boxes = Array.Empty<BoxData>();
        public ModelNode[] children = Array.Empty<ModelNode>();
    }

    [Serializable]
    public sealed class MeshSource
    {
        public string classId;
        public int[] siblingPath = Array.Empty<int>();
        public string meshName;
        public string rendererType = "MeshRenderer";
        public bool enabled = true;
    }

    [Serializable]
    public sealed class BoxData
    {
        public Vector3 center;
        public Vector3 size = Vector3.one;
        public bool enabled = true;
        public bool isTrigger;
    }
}
