using UnityEditor;
using UnityEngine;

// Keep mobile character textures bounded while preserving the UI artwork.
public static class MobileAssetSettings
{
    [MenuItem("Chibi Realms/Apply mobile asset settings")]
    public static void Apply()
    {
        const string rigs = "Assets/_Project/Resources/Models/Tripo/Rigged";
        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { rigs }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var model = AssetImporter.GetAtPath(path) as ModelImporter;
            if (model == null) continue;
            if (model.meshCompression != ModelImporterMeshCompression.Low ||
                model.animationCompression != ModelImporterAnimationCompression.Optimal ||
                model.importCameras || model.importLights)
            {
                model.meshCompression = ModelImporterMeshCompression.Low;
                model.animationCompression = ModelImporterAnimationCompression.Optimal;
                model.importCameras = false;
                model.importLights = false;
                model.SaveAndReimport();
            }
            long triangles = 0;
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is Mesh mesh)
                    for (int i = 0; i < mesh.subMeshCount; i++)
                        triangles += (long)mesh.GetIndexCount(i) / 3;
            Debug.Log($"Mobile mesh {path}: {triangles} triangles");
        }
        string[] roots = { "Assets/_Project/Resources/Models/Tripo", "Assets/_Project/Resources/Art" };
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", roots))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            bool artwork = path.Contains("/Resources/Art/");
            bool changed = false;
            foreach (string platform in new[] { "Android", "iPhone" })
            {
                var settings = importer.GetPlatformTextureSettings(platform);
                var format = artwork ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6;
                int maxSize = artwork ? 2048 : 1024;
                if (settings.overridden && settings.format == format && settings.maxTextureSize == maxSize)
                    continue;
                settings.name = platform;
                settings.overridden = true;
                settings.format = format;
                settings.maxTextureSize = maxSize;
                importer.SetPlatformTextureSettings(settings);
                changed = true;
            }
            if (changed) importer.SaveAndReimport();
        }
    }
}
