using System.IO;
using System.Text;
using System;
using Newtonsoft.Json;

namespace PrefabCatalogue
{
    internal static class CatalogueWriter
    {
        internal static void Write(string path, CatalogueData data)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            string json = JsonConvert.SerializeObject(data, Formatting.Indented);
            var check = JsonConvert.DeserializeObject<CatalogueData>(json);
            if (check == null || check.prefabs == null || check.prefabs.Count != data.totalPrefabs)
                throw new InvalidDataException("Catalogue serialization omitted prefab entries.");
            for (int i = 0; i < data.prefabs.Count; i++)
            {
                var expected = data.prefabs[i];
                var actual = check.prefabs[i];
                if (actual.classId != expected.classId || actual.meshes == null ||
                    actual.meshes.Count != expected.meshes.Count)
                    throw new InvalidDataException("Catalogue serialization omitted mesh entries for " + expected.classId);
            }
            File.WriteAllText(temp, json, new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }
    }
}
