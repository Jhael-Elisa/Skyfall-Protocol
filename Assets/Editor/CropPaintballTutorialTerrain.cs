using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Skyfall.Editor
{
    public static class CropPaintballTutorialTerrain
    {
        private const string ScenePath = "Assets/00_Scenes/Tutorial de Paintball.unity";
        private const string OutputPath = "Assets/00_Scenes/Tutorial de Paintball/TutorialTerrain.asset";
        private const string SourcePath = "Assets/FantasyEnvironments/Environments/Terrain 1.asset";
        private const int HeightResolution = 513;
        private const int TextureResolution = 256;
        private const int DetailResolution = 256;
        private const float Margin = 65f;

        [MenuItem("Skyfall/Optimization/Crop Tutorial Terrain")]
        public static void Crop()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                Debug.LogError("Open Tutorial de Paintball before cropping its terrain.");
                return;
            }

            Terrain terrain = Object.FindAnyObjectByType<Terrain>();
            GameObject volumeObject = GameObject.Find("TutorialOcclusionArea");
            OcclusionArea volume = volumeObject != null ? volumeObject.GetComponent<OcclusionArea>() : null;
            if (terrain == null || terrain.gameObject.scene != scene || volume == null)
            {
                Debug.LogError("The tutorial terrain or its training-area bounds could not be found.");
                return;
            }

            TerrainData source = AssetDatabase.LoadAssetAtPath<TerrainData>(SourcePath);
            if (source == null)
            {
                Debug.LogError("The original shared terrain asset could not be found.");
                return;
            }

            Vector3 center = volume.transform.position + volume.center;
            // The shared source terrain starts at world origin in the tutorial and valley scenes.
            Vector3 sourceOrigin = Vector3.zero;
            float minX = Mathf.Max(sourceOrigin.x, center.x - volume.size.x * 0.5f - Margin);
            float maxX = Mathf.Min(sourceOrigin.x + source.size.x, center.x + volume.size.x * 0.5f + Margin);
            float minZ = Mathf.Max(sourceOrigin.z, center.z - volume.size.z * 0.5f - Margin);
            float maxZ = Mathf.Min(sourceOrigin.z + source.size.z, center.z + volume.size.z * 0.5f + Margin);
            float width = maxX - minX;
            float depth = maxZ - minZ;
            if (width < 20f || depth < 20f || source.size.y <= 0f)
            {
                Debug.LogError("The crop bounds are outside the original terrain.");
                return;
            }

            var cropped = new TerrainData
            {
                heightmapResolution = HeightResolution,
                alphamapResolution = TextureResolution,
                baseMapResolution = TextureResolution,
                size = new Vector3(width, source.size.y, depth),
                terrainLayers = source.terrainLayers,
                treePrototypes = source.treePrototypes,
                detailPrototypes = source.detailPrototypes,
                wavingGrassTint = source.wavingGrassTint,
                wavingGrassAmount = source.wavingGrassAmount,
                wavingGrassSpeed = source.wavingGrassSpeed,
                wavingGrassStrength = source.wavingGrassStrength
            };

            var heights = new float[HeightResolution, HeightResolution];
            for (int z = 0; z < HeightResolution; z++)
            for (int x = 0; x < HeightResolution; x++)
            {
                float worldX = Mathf.Lerp(minX, maxX, x / (float)(HeightResolution - 1));
                float worldZ = Mathf.Lerp(minZ, maxZ, z / (float)(HeightResolution - 1));
                heights[z, x] = source.GetInterpolatedHeight(
                    (worldX - sourceOrigin.x) / source.size.x,
                    (worldZ - sourceOrigin.z) / source.size.z) / source.size.y;
            }
            cropped.SetHeights(0, 0, heights);

            int layers = source.alphamapLayers;
            if (layers > 0)
            {
                float[,,] original = source.GetAlphamaps(0, 0, source.alphamapWidth, source.alphamapHeight);
                var paint = new float[TextureResolution, TextureResolution, layers];
                for (int z = 0; z < TextureResolution; z++)
                for (int x = 0; x < TextureResolution; x++)
                {
                    float worldX = minX + width * (x + 0.5f) / TextureResolution;
                    float worldZ = minZ + depth * (z + 0.5f) / TextureResolution;
                    int sx = Mathf.Clamp(Mathf.RoundToInt((worldX - sourceOrigin.x) / source.size.x *
                        (source.alphamapWidth - 1)), 0, source.alphamapWidth - 1);
                    int sz = Mathf.Clamp(Mathf.RoundToInt((worldZ - sourceOrigin.z) / source.size.z *
                        (source.alphamapHeight - 1)), 0, source.alphamapHeight - 1);
                    for (int layer = 0; layer < layers; layer++) paint[z, x, layer] = original[sz, sx, layer];
                }
                cropped.SetAlphamaps(0, 0, paint);
            }

            cropped.SetDetailResolution(DetailResolution, 8);
            for (int layer = 0; layer < source.detailPrototypes.Length; layer++)
            {
                int[,] original = source.GetDetailLayer(0, 0, source.detailWidth, source.detailHeight, layer);
                var details = new int[DetailResolution, DetailResolution];
                for (int z = 0; z < DetailResolution; z++)
                for (int x = 0; x < DetailResolution; x++)
                {
                    float worldX = minX + width * (x + 0.5f) / DetailResolution;
                    float worldZ = minZ + depth * (z + 0.5f) / DetailResolution;
                    int sx = Mathf.Clamp(Mathf.FloorToInt((worldX - sourceOrigin.x) / source.size.x *
                        source.detailWidth), 0, source.detailWidth - 1);
                    int sz = Mathf.Clamp(Mathf.FloorToInt((worldZ - sourceOrigin.z) / source.size.z *
                        source.detailHeight), 0, source.detailHeight - 1);
                    details[z, x] = original[sz, sx];
                }
                cropped.SetDetailLayer(0, 0, layer, details);
            }

            var trees = new List<TreeInstance>();
            foreach (TreeInstance tree in source.treeInstances)
            {
                Vector3 position = tree.position;
                float worldX = sourceOrigin.x + position.x * source.size.x;
                float worldZ = sourceOrigin.z + position.z * source.size.z;
                if (worldX < minX || worldX > maxX || worldZ < minZ || worldZ > maxZ) continue;
                position.x = (worldX - minX) / width;
                position.z = (worldZ - minZ) / depth;
                TreeInstance remapped = tree;
                remapped.position = position;
                trees.Add(remapped);
            }
            cropped.SetTreeInstances(trees.ToArray(), false);

            int originalHoles = source.holesResolution;
            if (originalHoles > 0)
            {
                bool[,] holes = source.GetHoles(0, 0, originalHoles, originalHoles);
                int resolution = cropped.holesResolution;
                var croppedHoles = new bool[resolution, resolution];
                for (int z = 0; z < resolution; z++)
                for (int x = 0; x < resolution; x++)
                {
                    float worldX = minX + width * (x + 0.5f) / resolution;
                    float worldZ = minZ + depth * (z + 0.5f) / resolution;
                    int sx = Mathf.Clamp(Mathf.FloorToInt((worldX - sourceOrigin.x) / source.size.x *
                        originalHoles), 0, originalHoles - 1);
                    int sz = Mathf.Clamp(Mathf.FloorToInt((worldZ - sourceOrigin.z) / source.size.z *
                        originalHoles), 0, originalHoles - 1);
                    croppedHoles[z, x] = holes[sz, sx];
                }
                cropped.SetHoles(0, 0, croppedHoles);
            }

            TerrainData target = AssetDatabase.LoadAssetAtPath<TerrainData>(OutputPath);
            if (target == null)
            {
                AssetDatabase.CreateAsset(cropped, OutputPath);
                target = cropped;
            }
            else
            {
                EditorUtility.CopySerialized(cropped, target);
                EditorUtility.SetDirty(target);
                Object.DestroyImmediate(cropped);
            }
            terrain.terrainData = target;
            TerrainCollider terrainCollider = terrain.GetComponent<TerrainCollider>();
            if (terrainCollider != null) terrainCollider.terrainData = target;
            terrain.transform.position = new Vector3(minX, sourceOrigin.y, minZ);
            terrain.Flush();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"Tutorial terrain cropped to {width:F1} x {depth:F1} m; retained {trees.Count} trees.");
            BakePaintballOcclusion.Bake();
        }
    }
}
