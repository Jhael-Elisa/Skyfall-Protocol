using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Skyfall.Editor
{
    public static class BuildTutorialForestBackdrop
    {
        private const string ScenePath = "Assets/00_Scenes/Tutorial de Paintball.unity";
        private const string Folder = "Assets/00_Scenes/Tutorial de Paintball";
        private const string PanoramaPath = Folder + "/ForestHorizon.png";
        private const string SkyMaterialPath = Folder + "/ForestHorizonSky.mat";
        private const string GroundMaterialPath = Folder + "/ForestBackdropGround.mat";

        [MenuItem("Skyfall/Optimization/Build Tutorial Forest Backdrop")]
        public static void Build()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath || EditorApplication.isPlaying)
            {
                Debug.LogError("Open Tutorial de Paintball in Edit Mode before building the forest backdrop.");
                return;
            }

            Terrain terrain = Object.FindAnyObjectByType<Terrain>();
            Texture2D panorama = AssetDatabase.LoadAssetAtPath<Texture2D>(PanoramaPath);
            Shader skyShader = Shader.Find("Skyfall/Forest Horizon");
            Shader groundShader = Shader.Find("Universal Render Pipeline/Lit");
            if (terrain == null || terrain.gameObject.scene != scene || panorama == null ||
                skyShader == null || groundShader == null)
            {
                Debug.LogError("Terrain, panorama or shaders are missing.");
                return;
            }

            var importer = AssetImporter.GetAtPath(PanoramaPath) as TextureImporter;
            if (importer != null && (importer.wrapMode != TextureWrapMode.Repeat ||
                importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed))
            {
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 4096;
                importer.SaveAndReimport();
                panorama = AssetDatabase.LoadAssetAtPath<Texture2D>(PanoramaPath);
            }

            Material sky = AssetDatabase.LoadAssetAtPath<Material>(SkyMaterialPath);
            if (sky == null)
            {
                sky = new Material(skyShader) { name = "ForestHorizonSky" };
                AssetDatabase.CreateAsset(sky, SkyMaterialPath);
            }
            sky.shader = skyShader;
            sky.SetTexture("_MainTex", panorama);
            sky.SetFloat("_Exposure", 1f);
            sky.SetFloat("_VerticalOffset", -0.2f);
            sky.SetFloat("_Sharpness", 0.55f);
            RenderSettings.skybox = sky;
            EditorUtility.SetDirty(sky);

            Material ground = AssetDatabase.LoadAssetAtPath<Material>(GroundMaterialPath);
            if (ground == null)
            {
                ground = new Material(groundShader) { name = "ForestBackdropGround" };
                AssetDatabase.CreateAsset(ground, GroundMaterialPath);
            }
            ground.shader = groundShader;
            Texture2D grass = terrain.terrainData.terrainLayers.Length > 0
                ? terrain.terrainData.terrainLayers[0].diffuseTexture : null;
            if (grass != null) ground.SetTexture("_BaseMap", grass);
            ground.SetColor("_BaseColor", new Color(0.72f, 0.79f, 0.68f, 1f));
            EditorUtility.SetDirty(ground);

            GameObject oldRoot = GameObject.Find("DistantForestBackdrop");
            if (oldRoot != null) Object.DestroyImmediate(oldRoot);
            var root = new GameObject("DistantForestBackdrop");

            Bounds bounds = new Bounds(terrain.transform.position + terrain.terrainData.size * 0.5f,
                terrain.terrainData.size);
            var skirt = new GameObject("ForestGroundSkirt");
            skirt.transform.SetParent(root.transform, false);
            skirt.layer = LayerMask.NameToLayer("Ignore Raycast");
            skirt.AddComponent<MeshFilter>().sharedMesh = BuildSkirt(terrain, bounds);
            var skirtRenderer = skirt.AddComponent<MeshRenderer>();
            skirtRenderer.sharedMaterial = ground;
            skirtRenderer.shadowCastingMode = ShadowCastingMode.Off;
            skirtRenderer.receiveShadows = false;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Tutorial forest backdrop built as a sky illusion without additional trees.");
        }

        private static Mesh BuildSkirt(Terrain terrain, Bounds bounds)
        {
            const int segmentsPerSide = 36;
            const int rings = 4;
            int count = segmentsPerSide * 4;
            float[] offsets = { 0f, 35f, 100f, 230f };
            var vertices = new Vector3[count * rings];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[count * (rings - 1) * 6];

            for (int ring = 0; ring < rings; ring++)
            for (int i = 0; i < count; i++)
            {
                int side = i / segmentsPerSide;
                float t = (i % segmentsPerSide) / (float)segmentsPerSide;
                PerimeterPoint(bounds, side, t, offsets[ring], out float x, out float z);
                PerimeterPoint(bounds, side, t, 0f, out float edgeX, out float edgeZ);
                float y = terrain.SampleHeight(new Vector3(edgeX, 0f, edgeZ)) -
                    offsets[ring] * 0.035f - 0.15f;
                int index = ring * count + i;
                vertices[index] = new Vector3(x, y, z);
                uv[index] = new Vector2(x / 18f, z / 18f);
            }

            int cursor = 0;
            for (int ring = 0; ring < rings - 1; ring++)
            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;
                int a = ring * count + i;
                int b = ring * count + next;
                int c = (ring + 1) * count + i;
                int d = (ring + 1) * count + next;
                triangles[cursor++] = a;
                triangles[cursor++] = b;
                triangles[cursor++] = c;
                triangles[cursor++] = b;
                triangles[cursor++] = d;
                triangles[cursor++] = c;
            }

            var mesh = new Mesh { name = "ForestGroundSkirt" };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            string meshPath = Folder + "/ForestGroundSkirt.asset";
            Mesh previous = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (previous == null)
            {
                AssetDatabase.CreateAsset(mesh, meshPath);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, previous);
            EditorUtility.SetDirty(previous);
            Object.DestroyImmediate(mesh);
            return previous;
        }

        private static void PerimeterPoint(Bounds bounds, int side, float t, float offset,
            out float x, out float z)
        {
            switch (side)
            {
                case 0: x = Mathf.Lerp(bounds.min.x, bounds.max.x, t); z = bounds.min.z - offset; break;
                case 1: x = bounds.max.x + offset; z = Mathf.Lerp(bounds.min.z, bounds.max.z, t); break;
                case 2: x = Mathf.Lerp(bounds.max.x, bounds.min.x, t); z = bounds.max.z + offset; break;
                default: x = bounds.min.x - offset; z = Mathf.Lerp(bounds.max.z, bounds.min.z, t); break;
            }
        }
    }
}
