using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.ProBuilder.MeshOperations;
using UnityEngine.SceneManagement;

/// <summary>Improves only the refuge ground and floating earth fragments using project-local assets.</summary>
public static class SkyfallRefugeGroundEnhancer
{
    private const string BasePath = "Assets/Skyfall/IslaRefugio";
    private const string TexturePath = BasePath + "/Textures";
    private const int TextureSize = 1024;

    [MenuItem("Skyfall/Mejorar piso — Isla Refugio")]
    public static void Enhance()
    {
        var scene = SceneManager.GetActiveScene();
        var islandObject = GameObject.Find("IslaRefugio");
        if (!scene.IsValid() || islandObject == null)
        {
            EditorUtility.DisplayDialog("Piso Isla Refugio", "Abre la escena IslaRefugio antes de aplicar la mejora.", "Aceptar");
            return;
        }

        EnsureFolder(BasePath + "/Textures");
        EnsureFolder(BasePath + "/Meshes");
        var soil = CreateTexturePair("Bioma_Refugio", 1103, false);
        var rock = CreateTexturePair("Roca_Refugio", 2843, true);
        var soilMaterial = ConfigureMaterial("Tierra", soil.albedo, soil.normal, 0.12f, 0.28f);
        var rockMaterial = ConfigureMaterial("Roca", rock.albedo, rock.normal, 0.08f, 0.36f);

        var island = islandObject.transform;
        var ground = island.Find("Terreno/Superficie transitable — colinas suaves");
        if (ground == null)
            throw new InvalidOperationException("No se encontró la malla de superficie de IslaRefugio.");
        var groundMesh = RebuildAndProBuilderizeGround(ground.gameObject);
        ApplyUV(groundMesh, false);
        ground.GetComponent<MeshRenderer>().sharedMaterial = soilMaterial;
        var baseRock = island.Find("BaseRocosa/Masa rocosa suspendida — punta inferior");
        if (baseRock != null)
        {
            ApplyUV(baseRock.GetComponent<MeshFilter>().sharedMesh, true);
            baseRock.GetComponent<MeshRenderer>().sharedMaterial = rockMaterial;
        }

        CreateFloatingFragments(island.Find("BaseRocosa"), soilMaterial, rockMaterial);
        EditorUtility.SetDirty(groundMesh);
        if (baseRock != null) EditorUtility.SetDirty(baseRock.GetComponent<MeshFilter>().sharedMesh);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Isla Refugio: textura tileable de suelo y roca aplicada; fragmentos flotantes creados.");
    }

    private struct TexturePair { public Texture2D albedo; public Texture2D normal; }

    private static TexturePair CreateTexturePair(string prefix, int seed, bool isRock)
    {
        var albedoPath = TexturePath + "/" + prefix + "_Albedo.png";
        var normalPath = TexturePath + "/" + prefix + "_Normal.png";
        WriteTexture(albedoPath, BuildAlbedo(seed, isRock));
        WriteTexture(normalPath, BuildNormal(seed + 97));
        AssetDatabase.ImportAsset(albedoPath, ImportAssetOptions.ForceUpdate);
        AssetDatabase.ImportAsset(normalPath, ImportAssetOptions.ForceUpdate);
        ConfigureImporter(albedoPath, false);
        ConfigureImporter(normalPath, true);
        AssetDatabase.ImportAsset(albedoPath, ImportAssetOptions.ForceUpdate);
        AssetDatabase.ImportAsset(normalPath, ImportAssetOptions.ForceUpdate);
        return new TexturePair
        {
            albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath),
            normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath)
        };
    }

    private static Color32[] BuildAlbedo(int seed, bool isRock)
    {
        var pixels = new Color32[TextureSize * TextureSize];
        for (int y = 0; y < TextureSize; y++)
        for (int x = 0; x < TextureSize; x++)
        {
            float u = x / (float)TextureSize, v = y / (float)TextureSize;
            float broad = Fractal(u, v, seed, 5);
            float detail = Fractal(u, v, seed + 11, 7);
            float grain = Fractal(u, v, seed + 29, 8);
            Color color;
            if (isRock)
            {
                float strata = Fractal(u, v, seed + 41, 4) * 0.55f + detail * 0.3f + grain * 0.15f;
                float crack = Mathf.SmoothStep(0.40f, 0.47f, Fractal(u, v, seed + 73, 6));
                color = Color.Lerp(new Color(0.20f, 0.225f, 0.22f), new Color(0.48f, 0.46f, 0.40f), strata);
                color *= Mathf.Lerp(0.72f, 1.02f, crack);
            }
            else
            {
                float patch = PeriodicValue(u, v, 7, seed + 53) * 0.62f
                    + PeriodicValue(u, v, 15, seed + 79) * 0.26f
                    + PeriodicValue(u, v, 31, seed + 101) * 0.12f;
                float earth = 1f - Mathf.SmoothStep(0.33f, 0.43f, patch);
                float greenVariation = Mathf.Lerp(0.72f, 1.22f, detail);
                Color meadow = Color.Lerp(new Color(0.16f, 0.25f, 0.09f), new Color(0.48f, 0.55f, 0.25f), broad);
                Color loam = Color.Lerp(new Color(0.30f, 0.20f, 0.105f), new Color(0.60f, 0.42f, 0.22f), detail);
                color = Color.Lerp(meadow * greenVariation, loam, earth * 0.90f);
                float moss = Mathf.SmoothStep(0.63f, 0.83f, grain) * (1f - earth);
                color = Color.Lerp(color, new Color(0.54f, 0.59f, 0.29f), moss * 0.28f);
                float grit = 1f - Mathf.SmoothStep(0.35f, 0.50f, PeriodicValue(u, v, 97, seed + 137));
                color = Color.Lerp(color, new Color(0.42f, 0.39f, 0.30f), grit * earth * 0.18f);
            }
            color *= Mathf.Lerp(0.93f, 1.06f, grain);
            pixels[y * TextureSize + x] = (Color32)color;
        }
        return pixels;
    }

    private static Color32[] BuildNormal(int seed)
    {
        var pixels = new Color32[TextureSize * TextureSize];
        const float step = 1f / TextureSize;
        for (int y = 0; y < TextureSize; y++)
        for (int x = 0; x < TextureSize; x++)
        {
            float u = x * step, v = y * step;
            float left = Fractal(u - step, v, seed, 7), right = Fractal(u + step, v, seed, 7);
            float down = Fractal(u, v - step, seed, 7), up = Fractal(u, v + step, seed, 7);
            Vector3 n = new Vector3((left - right) * 3.4f, (down - up) * 3.4f, 1f).normalized;
            pixels[y * TextureSize + x] = new Color32((byte)(Mathf.Clamp01(n.x * 0.5f + 0.5f) * 255f),
                (byte)(Mathf.Clamp01(n.y * 0.5f + 0.5f) * 255f), (byte)(Mathf.Clamp01(n.z * 0.5f + 0.5f) * 255f), 255);
        }
        return pixels;
    }

    // Periodic value noise makes every generated map seamless at its borders.
    private static float Fractal(float u, float v, int seed, int octaves)
    {
        float sum = 0f, weight = 0f, amplitude = 1f;
        for (int octave = 0; octave < octaves; octave++)
        {
            int frequency = 4 << octave;
            sum += PeriodicValue(u, v, frequency, seed + octave * 131) * amplitude;
            weight += amplitude;
            amplitude *= 0.52f;
        }
        return sum / weight;
    }

    private static float PeriodicValue(float u, float v, int frequency, int seed)
    {
        float x = u * frequency, y = v * frequency;
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float tx = Smooth(x - x0), ty = Smooth(y - y0);
        float a = Hash(Mod(x0, frequency), Mod(y0, frequency), seed);
        float b = Hash(Mod(x0 + 1, frequency), Mod(y0, frequency), seed);
        float c = Hash(Mod(x0, frequency), Mod(y0 + 1, frequency), seed);
        float d = Hash(Mod(x0 + 1, frequency), Mod(y0 + 1, frequency), seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
    }

    private static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint n = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            n = (n ^ (n >> 13)) * 1274126177u;
            n ^= n >> 16;
            return (n & 0x00FFFFFFu) / 16777215f;
        }
    }

    private static int Mod(int value, int modulus) { int r = value % modulus; return r < 0 ? r + modulus : r; }
    private static float Smooth(float t) { return t * t * (3f - 2f * t); }

    private static void WriteTexture(string path, Color32[] pixels)
    {
        var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false, false);
        texture.SetPixels32(pixels);
        texture.Apply(false, false);
        File.WriteAllBytes(path, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
    }

    private static void ConfigureImporter(string path, bool normal)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = !normal;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.filterMode = FilterMode.Trilinear;
        importer.mipmapEnabled = true;
        importer.maxTextureSize = TextureSize;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.SaveAndReimport();
    }

    private static Material ConfigureMaterial(string name, Texture2D albedo, Texture2D normal, float smoothness, float bump)
    {
        var path = BasePath + "/Materials/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) throw new InvalidOperationException("Falta el material " + path);
        if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", albedo);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
        if (material.HasProperty("_BumpMap")) material.SetTexture("_BumpMap", normal);
        if (material.HasProperty("_BumpScale")) material.SetFloat("_BumpScale", bump);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0.02f);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void ApplyUV(Mesh mesh, bool rock)
    {
        var vertices = mesh.vertices;
        var uv = new Vector2[vertices.Length];
        float scale = rock ? 0.115f : 0.105f;
        for (int i = 0; i < vertices.Length; i++)
            uv[i] = rock ? new Vector2(vertices[i].x * scale, vertices[i].y * scale) : new Vector2(vertices[i].x * scale, vertices[i].z * scale);
        mesh.uv = uv;
    }

    private static Mesh RebuildAndProBuilderizeGround(GameObject ground)
    {
        const int rings = 64;
        const int segments = 128;
        const float radius = 26f;
        var vertices = new Vector3[(rings + 1) * segments];
        var uv = new Vector2[vertices.Length];
        var triangles = new int[rings * segments * 6];
        for (int r = 0; r <= rings; r++)
        {
            float t = r / (float)rings;
            for (int s = 0; s < segments; s++)
            {
                float angle = Mathf.PI * 2f * s / segments;
                float edge = 1f + 0.13f * Mathf.Sin(angle * 3f + 0.4f)
                    + 0.065f * Mathf.Sin(angle * 7f + 1.2f) + 0.027f * Mathf.Sin(angle * 13f + 0.6f);
                float radial = radius * t * edge;
                float x = Mathf.Cos(angle) * radial;
                float z = Mathf.Sin(angle) * radial;
                float hillA = 3.4f * Mathf.Exp(-((x + 9f) * (x + 9f) / 115f + (z - 5f) * (z - 5f) / 90f));
                float hillB = 2.3f * Mathf.Exp(-((x - 10f) * (x - 10f) / 110f + (z - 7f) * (z - 7f) / 95f));
                float hillC = 1.65f * Mathf.Exp(-((x - 2f) * (x - 2f) / 85f + (z + 12f) * (z + 12f) / 70f));
                float broad = (Mathf.PerlinNoise((x + 87f) * 0.095f, (z + 91f) * 0.095f) - 0.5f) * 0.9f;
                float detail = (Mathf.PerlinNoise((x - 31f) * 0.27f, (z + 19f) * 0.27f) - 0.5f) * 0.28f;
                float edgeFade = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.83f, 1f, t));
                float y = Mathf.Max(0f, (hillA + hillB + hillC + broad + detail) * edgeFade);
                int index = r * segments + s;
                vertices[index] = new Vector3(x, y, z);
                uv[index] = new Vector2(x * 0.105f, z * 0.105f);
            }
        }
        int tri = 0;
        for (int r = 0; r < rings; r++)
        for (int s = 0; s < segments; s++)
        {
            int next = (s + 1) % segments;
            int a = r * segments + s, b = r * segments + next;
            int c = (r + 1) * segments + s, d = (r + 1) * segments + next;
            triangles[tri++] = a; triangles[tri++] = b; triangles[tri++] = c;
            triangles[tri++] = b; triangles[tri++] = d; triangles[tri++] = c;
        }

        var source = new Mesh { name = "Isla Refugio — superficie esculpible ProBuilder" };
        source.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        source.vertices = vertices; source.uv = uv; source.triangles = triangles;
        source.RecalculateNormals(); source.RecalculateBounds();
        source = SaveMesh(source, "Terreno_ProBuilder_Source");
        var filter = ground.GetComponent<MeshFilter>();
        filter.sharedMesh = source;
        var importer = new MeshImporter(ground);
        importer.Import(new MeshImportSettings { quads = true, smoothing = true, smoothingAngle = 38f });
        var proBuilderMesh = ground.GetComponent<ProBuilderMesh>();
        proBuilderMesh.ToMesh();
        proBuilderMesh.Refresh();
        var collider = ground.GetComponent<MeshCollider>();
        if (collider != null) { collider.sharedMesh = null; collider.sharedMesh = filter.sharedMesh; }
        return filter.sharedMesh;
    }

    private static void CreateFloatingFragments(Transform parent, Material soil, Material rock)
    {
        if (parent == null) throw new InvalidOperationException("No se encontró BaseRocosa en la escena.");
        var old = parent.Find("Fragmentos flotantes de tierra");
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        var root = new GameObject("Fragmentos flotantes de tierra").transform;
        root.SetParent(parent, false);
        var mesh = CreateFragmentMesh();
        mesh = SaveMesh(mesh, "Fragmento_TierraFlotante");
        var specs = new[]
        {
            new Vector4(31f, -4.2f, 5f, 3.8f), new Vector4(-31f, -6.5f, 10f, 3.3f),
            new Vector4(5f, -4.5f, 32f, 3.6f), new Vector4(-18f, -12.5f, -26f, 3.1f),
            new Vector4(23f, -15f, -20f, 2.8f), new Vector4(-5f, -20f, 21f, 2.4f),
            new Vector4(18f, -22f, 13f, 2.3f)
        };
        for (int i = 0; i < specs.Length; i++)
        {
            var spec = specs[i];
            var shard = new GameObject("Fragmento suspendido " + (i + 1).ToString("00"));
            shard.transform.SetParent(root, false);
            shard.transform.localPosition = new Vector3(spec.x, spec.y, spec.z);
            shard.transform.localRotation = Quaternion.Euler(0f, i * 37f, 0f);
            float size = spec.w;
            shard.transform.localScale = new Vector3(size, size * 0.84f, size * (0.72f + (i % 3) * 0.08f));
            shard.AddComponent<MeshFilter>().sharedMesh = mesh;
            shard.AddComponent<MeshRenderer>().sharedMaterials = new[] { soil, rock };
            shard.isStatic = true;
        }
    }

    private static Mesh CreateFragmentMesh()
    {
        const int segments = 16;
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var topTris = new List<int>();
        var sideTris = new List<int>();
        vertices.Add(Vector3.zero);
        uv.Add(new Vector2(0.5f, 0.5f));
        float[] rings = { 1f, 0.86f, 0.57f, 0.23f };
        float[] heights = { -0.12f, -0.42f, -0.95f, -1.48f };
        for (int r = 0; r < rings.Length; r++)
        for (int i = 0; i < segments; i++)
        {
            float a = Mathf.PI * 2f * i / segments;
            float jag = 1f + 0.12f * Mathf.Sin(a * 3f + 1.2f) + 0.07f * Mathf.Sin(a * 7f + r * 0.8f);
            float radius = rings[r] * jag;
            vertices.Add(new Vector3(Mathf.Cos(a) * radius, heights[r] + 0.08f * Mathf.Sin(a * 5f + r), Mathf.Sin(a) * radius));
            uv.Add(new Vector2(Mathf.Cos(a) * radius * 0.55f + 0.5f, Mathf.Sin(a) * radius * 0.55f + 0.5f));
        }
        int firstRing = 1;
        for (int i = 0; i < segments; i++)
        {
            int n = (i + 1) % segments;
            topTris.Add(0); topTris.Add(firstRing + n); topTris.Add(firstRing + i);
        }
        for (int r = 0; r < rings.Length - 1; r++)
        {
            int startA = 1 + r * segments, startB = startA + segments;
            for (int i = 0; i < segments; i++)
            {
                int n = (i + 1) % segments;
                int a = startA + i, b = startA + n, c = startB + i, d = startB + n;
                sideTris.Add(a); sideTris.Add(b); sideTris.Add(c);
                sideTris.Add(b); sideTris.Add(d); sideTris.Add(c);
            }
        }
        int tip = vertices.Count;
        vertices.Add(new Vector3(0.11f, -1.92f, -0.08f)); uv.Add(new Vector2(0.5f, 0.5f));
        int last = 1 + (rings.Length - 1) * segments;
        for (int i = 0; i < segments; i++)
        {
            int n = (i + 1) % segments;
            sideTris.Add(last + i); sideTris.Add(tip); sideTris.Add(last + n);
        }
        var mesh = new Mesh { name = "Fragmento orgánico de tierra y roca" };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uv);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(topTris, 0);
        mesh.SetTriangles(sideTris, 1);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh SaveMesh(Mesh mesh, string name)
    {
        var path = BasePath + "/Meshes/" + name + ".asset";
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old == null) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
        old.Clear(); old.subMeshCount = mesh.subMeshCount;
        old.SetVertices(mesh.vertices); old.SetUVs(0, new List<Vector2>(mesh.uv));
        for (int i = 0; i < mesh.subMeshCount; i++) old.SetTriangles(mesh.GetTriangles(i), i);
        old.RecalculateNormals(); old.RecalculateBounds();
        UnityEngine.Object.DestroyImmediate(mesh);
        return old;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        string name = Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }
}
