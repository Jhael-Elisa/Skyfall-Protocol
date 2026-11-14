using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Creates an editable, single-island refuge scene from reusable Unity meshes and primitives.</summary>
public static class SkyfallRefugeSceneGenerator
{
    private const string ScenePath = "Assets/Scenes/IslaRefugio.unity";
    private const string RequestPath = "ProjectSettings/IslaRefugioGeneration.request";
    private const float IslandRadius = 26f;
    private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

    [InitializeOnLoadMethod]
    private static void RunRequestedGeneration()
    {
        if (!File.Exists(RequestPath))
            return;
        File.Delete(RequestPath);
        EditorApplication.delayCall += Generate;
    }

    [MenuItem("Skyfall/Crear escena Isla Refugio")]
    public static void Generate()
    {
        // Avoid opening a second scene with the same path: Unity refuses to save it over
        // an already loaded scene. The existing scene remains editable in the Editor.
        var existingScene = SceneManager.GetSceneByPath(ScenePath);
        if (existingScene.IsValid() && existingScene.isLoaded)
        {
            EditorUtility.DisplayDialog("Isla Refugio",
                "La escena ya está abierta. Para conservar sus cambios, no se generó una copia encima.",
                "Aceptar");
            return;
        }

        Materials.Clear();
        EnsureFolder("Assets/Skyfall");
        EnsureFolder("Assets/Skyfall/IslaRefugio");
        EnsureFolder("Assets/Skyfall/IslaRefugio/Materials");
        EnsureFolder("Assets/Skyfall/IslaRefugio/Meshes");

        var previous = SceneManager.GetActiveScene();
        bool preserveUnsaved = previous.IsValid() && previous.isDirty;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);

        ConfigureSceneLighting();
        var island = new GameObject("IslaRefugio");
        BuildTerrain(island.transform);
        BuildRockBase(island.transform);
        BuildSettlement(island.transform);
        BuildRuins(island.transform);
        BuildVegetation(island.transform);
        BuildResources(island.transform);
        BuildPointsOfInterest(island.transform);
        BuildSpawn(island.transform);
        BuildCamera();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (preserveUnsaved)
        {
            EditorSceneManager.CloseScene(scene, true);
            SceneManager.SetActiveScene(previous);
            EditorUtility.DisplayDialog("Isla Refugio",
                "La escena IslaRefugio se guardó. Conservé la escena activa sin cambiar porque tenía cambios sin guardar. Ábrela desde Assets/Scenes/IslaRefugio.unity.",
                "Aceptar");
        }
        else
        {
            EditorSceneManager.CloseScene(scene, true);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorUtility.DisplayDialog("Isla Refugio",
                "La escena se creó y abrió en Unity: " + ScenePath + "\nLa escena anterior se conservó en disco.",
                "Aceptar");
        }
    }

    private static void ConfigureSceneLighting()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.37f, 0.53f, 0.68f);
        RenderSettings.ambientEquatorColor = new Color(0.30f, 0.39f, 0.45f);
        RenderSettings.ambientGroundColor = new Color(0.12f, 0.15f, 0.15f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.53f, 0.67f, 0.76f);
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.0025f;

        var sunObject = new GameObject("Iluminación — sol cinematográfico");
        var sun = sunObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.87f, 0.72f);
        sun.intensity = 1.2f;
        sun.shadows = LightShadows.Soft;
        sunObject.transform.rotation = Quaternion.Euler(38f, -32f, 0f);

        var fillObject = new GameObject("Luz de rebote — cielo");
        var fill = fillObject.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.color = new Color(0.43f, 0.66f, 0.86f);
        fill.intensity = 0.25f;
        fill.shadows = LightShadows.None;
        fillObject.transform.rotation = Quaternion.Euler(145f, 25f, 0f);
    }

    private static void BuildTerrain(Transform island)
    {
        var root = Group("Terreno", island);
        var mesh = CreateRadialTerrainMesh();
        var go = new GameObject("Superficie transitable — colinas suaves");
        go.transform.SetParent(root, false);
        go.AddComponent<MeshFilter>().sharedMesh = SaveMesh(mesh, "Terreno_IslaRefugio");
        go.AddComponent<MeshRenderer>().sharedMaterial = Mat("Tierra");
        go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;

        // Natural grass patches break up the ground color; these sit flush with the walkable mesh.
        var patches = Group("Praderas y claros", root);
        Patch(patches, -12f, 2f, 9f, 7f, "Hierba");
        Patch(patches, 10f, 4f, 8f, 6f, "Hierba");
        Patch(patches, 4f, 15f, 6f, 4f, "Hierba");
        Patch(patches, -18f, -9f, 5f, 6f, "Hierba");
    }

    private static Mesh CreateRadialTerrainMesh()
    {
        const int rings = 48;
        const int segments = 96;
        var vertices = new Vector3[(rings + 1) * segments];
        var triangles = new int[rings * segments * 6];
        for (var r = 0; r <= rings; r++)
        {
            var t = r / (float)rings;
            for (var s = 0; s < segments; s++)
            {
                var angle = 2f * Mathf.PI * s / segments;
                var edge = 1f + 0.045f * Mathf.Sin(angle * 3f + 0.4f) + 0.025f * Mathf.Sin(angle * 7f + 1.2f);
                var radius = IslandRadius * t * edge;
                var x = Mathf.Cos(angle) * radius;
                var z = Mathf.Sin(angle) * radius;
                var hillA = 3.2f * Mathf.Exp(-((x + 9f) * (x + 9f) / 115f + (z - 5f) * (z - 5f) / 90f));
                var hillB = 2.1f * Mathf.Exp(-((x - 10f) * (x - 10f) / 110f + (z - 7f) * (z - 7f) / 95f));
                var hillC = 1.5f * Mathf.Exp(-((x - 2f) * (x - 2f) / 85f + (z + 12f) * (z + 12f) / 70f));
                var noise = (Mathf.PerlinNoise((x + 87f) * 0.055f, (z + 91f) * 0.055f) - 0.5f) * 0.52f;
                var edgeFade = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.82f, 1f, t));
                var y = Mathf.Max(0f, (hillA + hillB + hillC + noise) * edgeFade);
                vertices[r * segments + s] = new Vector3(x, y, z);
            }
        }
        var index = 0;
        for (var r = 0; r < rings; r++)
        {
            for (var s = 0; s < segments; s++)
            {
                var next = (s + 1) % segments;
                var a = r * segments + s;
                var b = r * segments + next;
                var c = (r + 1) * segments + s;
                var d = (r + 1) * segments + next;
                // Winding points the terrain normals upward and keeps the MeshCollider front-facing.
                triangles[index++] = a; triangles[index++] = b; triangles[index++] = c;
                triangles[index++] = b; triangles[index++] = d; triangles[index++] = c;
            }
        }
        var mesh = new Mesh { name = "Terreno radial de la Isla Refugio", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void BuildRockBase(Transform island)
    {
        var root = Group("BaseRocosa", island);
        const int segments = 64;
        var ringRadii = new[] { 25.5f, 24.5f, 21f, 17f, 12.5f, 7.2f, 2.8f };
        var heights = new[] { -0.65f, -3.2f, -7.8f, -13.5f, -20f, -26f, -31f };
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        for (var ring = 0; ring < ringRadii.Length; ring++)
        {
            for (var i = 0; i < segments; i++)
            {
                var a = 2f * Mathf.PI * i / segments;
                var n = 1f + 0.085f * Mathf.Sin(a * 5f + ring * 0.8f) + 0.045f * Mathf.Sin(a * 11f + 1.3f);
                var offset = heights[ring] < -10f ? Mathf.Sin(a * 2f) * 1.5f : 0f;
                vertices.Add(new Vector3(Mathf.Cos(a) * ringRadii[ring] * n + offset, heights[ring], Mathf.Sin(a) * ringRadii[ring] * n));
            }
        }
        for (var ring = 0; ring < ringRadii.Length - 1; ring++)
        {
            for (var i = 0; i < segments; i++)
            {
                var next = (i + 1) % segments;
                var a = ring * segments + i;
                var b = ring * segments + next;
                var c = (ring + 1) * segments + i;
                var d = (ring + 1) * segments + next;
                triangles.Add(a); triangles.Add(b); triangles.Add(c);
                triangles.Add(b); triangles.Add(d); triangles.Add(c);
            }
        }
        var tip = vertices.Count;
        vertices.Add(new Vector3(1.5f, -37f, -1f));
        var lastRing = (ringRadii.Length - 1) * segments;
        for (var i = 0; i < segments; i++)
        {
            triangles.Add(lastRing + i);
            triangles.Add(lastRing + (i + 1) % segments);
            triangles.Add(tip);
        }
        var mesh = new Mesh { name = "Masa rocosa puntiaguda", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        var rock = new GameObject("Masa rocosa suspendida — punta inferior");
        rock.transform.SetParent(root, false);
        rock.AddComponent<MeshFilter>().sharedMesh = SaveMesh(mesh, "BaseRocosa_IslaRefugio");
        rock.AddComponent<MeshRenderer>().sharedMaterial = Mat("Roca");
        rock.AddComponent<MeshCollider>().sharedMesh = rock.GetComponent<MeshFilter>().sharedMesh;

        var aether = Group("Grietas Aether sutiles", root);
        for (var i = 0; i < 7; i++)
        {
            var angle = 0.45f + i * 0.81f;
            var radius = 23.7f;
            var x = Mathf.Cos(angle) * radius;
            var z = Mathf.Sin(angle) * radius;
            var crack = Cube("Veta azul", new Vector3(x, -4.6f - i % 3 * 1.15f, z),
                new Vector3(0.16f, 1.15f + (i % 3) * 0.5f, 0.34f), "Aether", aether);
            crack.transform.rotation = Quaternion.Euler(0, angle * Mathf.Rad2Deg + 24f, 18f);
            RemoveCollider(crack);
        }
    }

    private static void BuildSettlement(Transform island)
    {
        var root = Group("Asentamiento", island);
        var cabins = Group("Refugios improvisados", root);
        BuildCabin(cabins, "Refugio principal", new Vector3(-7.5f, TerrainHeight(-7.5f, -5f), -5f), new Vector3(6.5f, 4.2f, 5.3f));
        BuildCabin(cabins, "Cobertizo", new Vector3(-13.5f, TerrainHeight(-13.5f, 0f), 0f), new Vector3(4.6f, 3.2f, 4.1f));

        var camp = Group("Fogata y campamento", root);
        var campY = TerrainHeight(-2f, -7f);
        Cylinder("Aro de piedras", new Vector3(-2f, campY + 0.15f, -7f), new Vector3(1.55f, 0.2f, 1.55f), "Roca", camp);
        Sphere("Leña", new Vector3(-2f, campY + 0.38f, -7f), new Vector3(1.4f, 0.32f, 0.42f), "Madera", camp);
        Cube("Leña cruzada", new Vector3(-2f, campY + 0.55f, -7f), new Vector3(1.2f, 0.22f, 0.25f), "Madera", camp);
        Sphere("Brasa Aether apagada", new Vector3(-2f, campY + 0.66f, -7f), new Vector3(0.36f, 0.54f, 0.34f), "Aether", camp);

        var storage = Group("Cajas y herramientas", root);
        for (var i = 0; i < 5; i++)
        {
            var x = -2f + (i % 3) * 1.45f;
            var z = -1.5f - (i / 3) * 1.3f;
            var y = TerrainHeight(x, z);
            Cube("Cajón de madera", new Vector3(x, y + 0.48f, z), new Vector3(1.05f, 0.9f, 0.95f), "Madera", storage);
        }
        var tools = Group("Herramientas de supervivencia", storage);
        for (var i = 0; i < 3; i++)
        {
            var x = -0.5f + i * 0.6f;
            var y = TerrainHeight(x, -2.2f);
            Cylinder("Mango de herramienta", new Vector3(x, y + 0.72f, -2.2f), new Vector3(0.08f, 0.68f, 0.08f), "Madera", tools);
            Cube("Cabeza de herramienta", new Vector3(x, y + 1.35f, -2.2f), new Vector3(0.56f, 0.18f, 0.3f), "Metal", tools);
        }

        BuildWoodenBridge(root, new Vector3(16f, TerrainHeight(16f, 6f), 6f));
    }

    private static void BuildCabin(Transform parent, string name, Vector3 position, Vector3 size)
    {
        var cabin = Group(name, parent);
        var walls = Cube("Paredes ensambladas", position + Vector3.up * (size.y * 0.5f), size, "Madera", cabin);
        var door = Cube("Puerta abierta", position + new Vector3(0, size.y * 0.38f, -size.z * 0.51f),
            new Vector3(size.x * 0.22f, size.y * 0.76f, 0.12f), "MaderaOscura", cabin);
        var roof = Cube("Techo inclinado A", position + new Vector3(0, size.y + 1.2f, -size.z * 0.22f),
            new Vector3(size.x * 1.2f, 0.28f, size.z * 0.7f), "Techo", cabin);
        roof.transform.rotation = Quaternion.Euler(0, 0, -23f);
        var roof2 = Cube("Techo inclinado B", position + new Vector3(0, size.y + 1.2f, size.z * 0.22f),
            new Vector3(size.x * 1.2f, 0.28f, size.z * 0.7f), "Techo", cabin);
        roof2.transform.rotation = Quaternion.Euler(0, 0, 23f);
        Cube("Viga frontal", position + new Vector3(0, size.y + 0.2f, -size.z * 0.54f),
            new Vector3(size.x * 1.05f, 0.22f, 0.24f), "MaderaOscura", cabin);
    }

    private static void BuildWoodenBridge(Transform parent, Vector3 start)
    {
        var bridge = Group("Puente de madera", parent);
        const int planks = 12;
        for (var i = 0; i < planks; i++)
        {
            var t = i / (float)(planks - 1);
            var x = start.x + t * 13f;
            var z = start.z + Mathf.Sin(t * Mathf.PI) * 1.1f;
            var y = start.y - Mathf.Sin(t * Mathf.PI) * 0.6f;
            var plank = Cube("Tablón " + (i + 1).ToString("00"), new Vector3(x, y, z),
                new Vector3(1.28f, 0.24f, 3.2f), "Madera", bridge);
            plank.transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(t * Mathf.PI) * -4f);
        }
        for (var side = -1; side <= 1; side += 2)
        {
            for (var i = 0; i < 5; i++)
            {
                var t = i / 4f;
                var x = start.x + t * 13f;
                var z = start.z + side * 1.55f;
                var y = start.y + 0.65f - Mathf.Sin(t * Mathf.PI) * 0.6f;
                Cylinder("Poste de baranda", new Vector3(x, y, z), new Vector3(0.16f, 0.82f, 0.16f), "MaderaOscura", bridge);
            }
            Cube("Baranda", new Vector3(start.x + 6.5f, start.y + 1.38f, start.z + side * 1.55f),
                new Vector3(13.4f, 0.18f, 0.2f), "Madera", bridge);
        }
    }

    private static void BuildRuins(Transform island)
    {
        var root = Group("Ruinas", island);
        var center = new Vector3(10f, TerrainHeight(10f, 15f), 15f);
        for (var i = 0; i < 7; i++)
        {
            var angle = i * Mathf.PI * 2f / 7f;
            var p = center + new Vector3(Mathf.Cos(angle) * 5.5f, 0, Mathf.Sin(angle) * 5.5f);
            var height = 2.2f + i % 3 * 0.85f;
            var column = Cylinder("Columna antigua rota", p + Vector3.up * height * 0.5f, new Vector3(0.72f, height * 0.5f, 0.72f), "PiedraAntigua", root);
            column.transform.rotation = Quaternion.Euler(0, i * 17f, (i % 2 == 0 ? 1f : -1f) * 7f);
            if (i % 2 == 0)
                Sphere("Musgo de columna", p + Vector3.up * height, new Vector3(1.4f, 0.5f, 1.3f), "Hierba", root, false);
        }
        Cube("Dintel derrumbado", center + new Vector3(0, 2.2f, 0), new Vector3(8.5f, 0.75f, 1.2f), "PiedraAntigua", root);
        for (var i = 0; i < 5; i++)
        {
            var p = center + new Vector3(-5f + i * 2.5f, 0.1f, -7f);
            Sphere("Enredadera", p + Vector3.up * 0.18f, new Vector3(2.8f, 0.28f, 0.55f), "Hierba", root, false);
        }
    }

    private static void BuildVegetation(Transform island)
    {
        var root = Group("Vegetacion", island);
        var treePositions = new[]
        {
            new Vector2(-20, 3), new Vector2(-19, -3), new Vector2(-16, 12), new Vector2(-12, 18),
            new Vector2(-5, 18), new Vector2(0, 21), new Vector2(18, 15), new Vector2(21, 8),
            new Vector2(20, -4), new Vector2(15, -16), new Vector2(8, -19), new Vector2(-11, -17),
            new Vector2(-20, -14), new Vector2(2, 11), new Vector2(-18, 8)
        };
        for (var i = 0; i < treePositions.Length; i++)
        {
            var p = treePositions[i];
            var y = TerrainHeight(p.x, p.y);
            var height = 5.4f + (i % 4) * 0.7f;
            var tree = Group("Árbol — " + (i + 1).ToString("00"), root);
            Cylinder("Tronco", new Vector3(p.x, y + height * 0.5f, p.y), new Vector3(0.48f, height * 0.5f, 0.48f), "Corteza", tree);
            var crown = Sphere("Copa", new Vector3(p.x, y + height + 1.3f, p.y),
                new Vector3(3.8f + i % 3 * 0.5f, 4.1f + i % 2 * 0.6f, 3.7f + i % 3 * 0.4f), i % 4 == 0 ? "HojasClaras" : "Hojas", tree, false);
            crown.transform.localScale *= 0.92f;
        }
        var shrubs = Group("Arbustos y fibras", root);
        for (var i = 0; i < 22; i++)
        {
            var a = i * 2.39996f;
            var r = 7f + (i % 4) * 3.8f;
            var x = Mathf.Cos(a) * r;
            var z = Mathf.Sin(a) * r;
            var y = TerrainHeight(x, z);
            Sphere(i % 3 == 0 ? "Mata de fibra vegetal" : "Arbusto", new Vector3(x, y + 0.65f, z),
                new Vector3(1.4f, 1f, 1.3f), i % 3 == 0 ? "HierbaClara" : "Hierba", shrubs, false);
        }
        var rocks = Group("Rocas superficiales", root);
        for (var i = 0; i < 18; i++)
        {
            var a = i * 2.17f;
            var r = 9f + (i % 5) * 2.8f;
            var x = Mathf.Cos(a) * r;
            var z = Mathf.Sin(a) * r;
            var y = TerrainHeight(x, z);
            var rock = Sphere("Roca", new Vector3(x, y + 0.45f, z),
                new Vector3(1.3f + i % 3 * 0.4f, 0.8f + i % 2 * 0.35f, 1.1f), "Roca", rocks);
            rock.transform.rotation = Quaternion.Euler(i * 13f, i * 27f, i * 9f);
        }
    }

    private static void BuildResources(Transform island)
    {
        var root = Group("Recursos", island);
        var wood = Group("Madera recolectable — referencia visual", root);
        for (var i = 0; i < 4; i++)
        {
            var p = new Vector3(-19f + i * 1.25f, TerrainHeight(-19f + i * 1.25f, -1f) + 0.35f, -1f);
            var log = Cylinder("Tronco caído", p, new Vector3(0.28f, 1.5f, 0.28f), "Madera", wood);
            log.transform.rotation = Quaternion.Euler(0, 0, 90f);
        }
        var stone = Group("Piedra recolectable — referencia visual", root);
        for (var i = 0; i < 5; i++)
        {
            var x = 16f + i % 2 * 1.1f;
            var z = -9f + i * 0.9f;
            var y = TerrainHeight(x, z);
            Sphere("Fragmento de piedra", new Vector3(x, y + 0.34f, z), new Vector3(0.9f, 0.65f, 0.82f), "Roca", stone);
        }
        var aether = Group("Piedras Aether — referencia visual", root);
        for (var i = 0; i < 3; i++)
        {
            var x = -2f + i * 1.1f;
            var z = 18f + i % 2 * 1.1f;
            var shard = Sphere("Fragmento azul tenue", new Vector3(x, TerrainHeight(x, z) + 0.7f, z),
                new Vector3(0.65f, 1.25f, 0.6f), "Aether", aether, false);
            shard.transform.rotation = Quaternion.Euler(0, i * 37f, 12f);
        }
    }

    private static void BuildPointsOfInterest(Transform island)
    {
        var root = Group("PuntosDeInteres", island);
        var well = Group("Pozo de agua", root);
        var wx = 4f;
        var wz = -1f;
        var wy = TerrainHeight(wx, wz);
        Cylinder("Brocal de piedra", new Vector3(wx, wy + 0.42f, wz), new Vector3(1.8f, 0.42f, 1.8f), "PiedraAntigua", well);
        Cylinder("Agua", new Vector3(wx, wy + 0.52f, wz), new Vector3(1.32f, 0.06f, 1.32f), "Agua", well, false);
        var tower = Group("Torre abandonada", root);
        var tx = 15f;
        var tz = 12f;
        var ty = TerrainHeight(tx, tz);
        for (var i = -1; i <= 1; i += 2)
        for (var j = -1; j <= 1; j += 2)
            Cube("Pata de torre", new Vector3(tx + i * 0.85f, ty + 3.5f, tz + j * 0.85f),
                new Vector3(0.24f, 3.5f, 0.24f), "MaderaOscura", tower);
        Cube("Plataforma de vigilancia", new Vector3(tx, ty + 6.6f, tz), new Vector3(3.3f, 0.38f, 3.3f), "Madera", tower);
        for (var i = 0; i < 4; i++)
        {
            var a = i * Mathf.PI * 0.5f;
            Cube("Baranda rota", new Vector3(tx + Mathf.Cos(a) * 1.45f, ty + 7.15f, tz + Mathf.Sin(a) * 1.45f),
                new Vector3(i % 2 == 0 ? 0.18f : 2.9f, 0.8f, i % 2 == 0 ? 2.9f : 0.18f), "MaderaOscura", tower);
        }
        Cylinder("Poste de señal", new Vector3(tx, ty + 8.4f, tz), new Vector3(0.16f, 1.1f, 0.16f), "Madera", tower);
    }

    private static void BuildSpawn(Transform island)
    {
        var group = Group("Inicio", island);
        var spawn = new GameObject("PlayerSpawn");
        spawn.transform.SetParent(group, false);
        spawn.transform.position = new Vector3(1f, TerrainHeight(1f, -12f) + 0.15f, -12f);
        spawn.transform.rotation = Quaternion.Euler(0, 0, 0);
        // A small ground ring marks the safe, clear starting point without adding a gameplay system.
        Cylinder("Marcador visual de aparición", spawn.transform.position + Vector3.up * 0.04f,
            new Vector3(1.2f, 0.04f, 1.2f), "Spawn", group, false);
        var glow = Group("Luz de campamento", group);
        var pointLight = glow.gameObject.AddComponent<Light>();
        pointLight.type = LightType.Point;
        pointLight.color = new Color(0.27f, 0.68f, 1f);
        pointLight.intensity = 0.7f;
        pointLight.range = 5f;
        glow.position = spawn.transform.position + Vector3.up * 1.3f;
    }

    private static void BuildCamera()
    {
        var cameraObject = new GameObject("Camera_IslaRefugio");
        cameraObject.tag = "MainCamera";
        var camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.Skybox;
        camera.fieldOfView = 42f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 500f;
        camera.allowHDR = true;
        cameraObject.transform.position = new Vector3(43f, 51f, -67f);
        cameraObject.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 1.5f, 0f) - cameraObject.transform.position, Vector3.up);
        cameraObject.AddComponent<AudioListener>();
    }

    private static void Patch(Transform parent, float x, float z, float sx, float sz, string material)
    {
        var patch = Cube("Parche de hierba", new Vector3(x, TerrainHeight(x, z) + 0.025f, z), new Vector3(sx, 0.06f, sz), material, parent, false);
    }

    private static float TerrainHeight(float x, float z)
    {
        var d = new Vector2(x, z).magnitude;
        var hillA = 3.2f * Mathf.Exp(-((x + 9f) * (x + 9f) / 115f + (z - 5f) * (z - 5f) / 90f));
        var hillB = 2.1f * Mathf.Exp(-((x - 10f) * (x - 10f) / 110f + (z - 7f) * (z - 7f) / 95f));
        var hillC = 1.5f * Mathf.Exp(-((x - 2f) * (x - 2f) / 85f + (z + 12f) * (z + 12f) / 70f));
        var noise = (Mathf.PerlinNoise((x + 87f) * 0.055f, (z + 91f) * 0.055f) - 0.5f) * 0.52f;
        var fade = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(IslandRadius * 0.82f, IslandRadius, d));
        return Mathf.Max(0f, (hillA + hillB + hillC + noise) * fade);
    }

    private static GameObject Cube(string name, Vector3 position, Vector3 scale, string material, Transform parent, bool collider = true)
        => Primitive(name, PrimitiveType.Cube, position, scale, material, parent, collider);
    private static GameObject Sphere(string name, Vector3 position, Vector3 scale, string material, Transform parent, bool collider = true)
        => Primitive(name, PrimitiveType.Sphere, position, scale, material, parent, collider);
    private static GameObject Cylinder(string name, Vector3 position, Vector3 scale, string material, Transform parent, bool collider = true)
        => Primitive(name, PrimitiveType.Cylinder, position, scale, material, parent, collider);

    private static GameObject Primitive(string name, PrimitiveType type, Vector3 position, Vector3 scale, string material, Transform parent, bool collider)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = Mat(material);
        if (!collider) RemoveCollider(go);
        return go;
    }

    private static void RemoveCollider(GameObject go)
    {
        var collider = go.GetComponent<Collider>();
        if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
    }

    private static Transform Group(string name, Transform parent)
    {
        var group = new GameObject(name);
        group.transform.SetParent(parent, false);
        return group.transform;
    }

    private static Mesh SaveMesh(Mesh mesh, string assetName)
    {
        var path = "Assets/Skyfall/IslaRefugio/Meshes/" + assetName + ".asset";
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old != null)
        {
            old.Clear();
            old.indexFormat = mesh.indexFormat;
            old.vertices = mesh.vertices;
            old.triangles = mesh.triangles;
            old.RecalculateNormals();
            old.RecalculateBounds();
            UnityEngine.Object.DestroyImmediate(mesh);
            return old;
        }
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    private static Material Mat(string key)
    {
        if (Materials.TryGetValue(key, out var cached) && cached != null)
            return cached;
        var path = "Assets/Skyfall/IslaRefugio/Materials/" + key + ".mat";
        var saved = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (saved != null)
        {
            Materials[key] = saved;
            return saved;
        }
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = "IslaRefugio — " + key };
        var color = ColorFor(key);
        material.color = color;
        if (key == "Aether" && material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", new Color(0.04f, 0.42f, 0.95f) * 1.4f);
        }
        AssetDatabase.CreateAsset(material, path);
        Materials[key] = material;
        return material;
    }

    private static Color ColorFor(string key)
    {
        switch (key)
        {
            case "Tierra": return new Color(0.31f, 0.28f, 0.20f);
            case "Hierba": return new Color(0.16f, 0.34f, 0.19f);
            case "HierbaClara": return new Color(0.31f, 0.48f, 0.23f);
            case "Hojas": return new Color(0.14f, 0.29f, 0.18f);
            case "HojasClaras": return new Color(0.24f, 0.39f, 0.23f);
            case "Corteza": return new Color(0.22f, 0.16f, 0.10f);
            case "Roca": return new Color(0.31f, 0.34f, 0.36f);
            case "PiedraAntigua": return new Color(0.42f, 0.43f, 0.39f);
            case "Madera": return new Color(0.35f, 0.24f, 0.15f);
            case "MaderaOscura": return new Color(0.18f, 0.13f, 0.09f);
            case "Techo": return new Color(0.27f, 0.20f, 0.15f);
            case "Metal": return new Color(0.33f, 0.38f, 0.4f);
            case "Aether": return new Color(0.12f, 0.58f, 0.93f);
            case "Agua": return new Color(0.08f, 0.36f, 0.48f);
            case "Spawn": return new Color(0.15f, 0.60f, 0.87f);
            default: return Color.magenta;
        }
    }

    private static void EnsureFolder(string path)
    {
        var parts = path.Split('/');
        var current = parts[0];
        for (var i = 1; i < parts.Length; i++)
        {
            var next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
