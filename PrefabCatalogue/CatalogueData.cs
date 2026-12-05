using System;
using System.Collections.Generic;

namespace PrefabCatalogue
{
    [Serializable]
    internal sealed class CatalogueData
    {
        public int formatVersion = 1;
        public string gameVersion;
        public string generatedUtc;
        public int totalPrefabs;
        public int failedPrefabs;
        public List<PrefabEntry> prefabs = new List<PrefabEntry>();
    }

    [Serializable]
    internal sealed class PrefabEntry
    {
        public string classId;
        public string prefabPath;
        public string prefabName;
        public string error;
        public List<MeshEntry> meshes = new List<MeshEntry>();
    }

    [Serializable]
    internal sealed class MeshEntry
    {
        public string meshName;
        public string hierarchyPath;
        public string rendererType;
        public int[] siblingPath;
        public int vertexCount;
        public int subMeshCount;
    }
}
