using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds an editable greybox presentation of the four-island ExpoGame MVP.
/// Run from the Skyfall menu in the Unity Editor.
/// </summary>
public static class SkyfallMapGenerator
{
    private const string ScenePath = "Assets/Scenes/Skyfall_Mapa_MVP.unity";
    private const string GenerationRequestPath = "ProjectSettings/SkyfallMapGeneration.request";

    private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

    [InitializeOnLoadMethod]
    private static void RunRequestedGeneration()
    {
        if (!File.Exists(GenerationRequestPath))
            return;
        File.Delete(GenerationRequestPath);
        EditorApplication.delayCall += GenerateScene;
    }

    [MenuItem("Skyfall/Generar mapa MVP")]
    public static void GenerateScene()
    {
        Materials.Clear();
        EnsureFolder("Assets/Skyfall");
        EnsureFolder("Assets/Skyfall/MapMaterials");
        EnsureFolder("Assets/Skyfall/MapMeshes");
        var previousScene = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);

        BuildEnvironment();
        BuildIslands();
        BuildRoutes();
        BuildPresentation();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings();
        EditorSceneManager.CloseScene(scene, true);
        if (previousScene.IsValid())
            SceneManager.SetActiveScene(previousScene);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog(
            "Skyfall Protocol",
            "Mapa MVP creado en " + ScenePath + "\n\nLa escena SampleScene se conservó sin cambios.",
            "Aceptar");
    }

    private static void BuildEnvironment()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.34f, 0.48f, 0.65f);
        RenderSettings.ambientEquatorColor = new Color(0.27f, 0.36f, 0.46f);
        RenderSettings.ambientGroundColor = new Color(0.10f, 0.13f, 0.18f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.44f, 0.62f, 0.78f);
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.0025f;

        var light = new GameObject("Luz solar — presentación");
        var sun = light.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.86f, 0.68f);
        sun.intensity = 1.35f;
        light.transform.rotation = Quaternion.Euler(38f, -28f, 0f);

        var clouds = new GameObject("Nubes bajas de referencia");
        for (var i = 0; i < 26; i++)
        {
            var angle = i * Mathf.PI * 2f / 26f;
            var radius = 86f + (i % 4) * 12f;
            var p = new Vector3(Mathf.Cos(angle) * radius, -13f + (i % 3) * 2.2f, Mathf.Sin(angle) * radius);
            var cloud = Primitive("Nube " + (i + 1).ToString("00"), PrimitiveType.Sphere, p,
                new Vector3(15f + i % 3 * 4f, 1.1f, 7f + i % 2 * 3f), "Cloud", clouds.transform);
            cloud.GetComponent<Collider>().enabled = false;
        }
    }

    private static void BuildIslands()
    {
        var refuge = IslandRoot("01 — ISLA REFUGIO", new Vector3(0, 0, -4));
        IslandBody(refuge.transform, "Isla Refugio — terreno", 23f, 3.4f, "Grass");
        BuildRefuge(refuge.transform);
        Label(refuge.transform, "ISLA REFUGIO", new Vector3(0, 8f, -4), "LabelGold", 3.2f);

        var luminar = IslandRoot("02 — BOSQUE LUMINAR", new Vector3(-54, 5, 35));
        IslandBody(luminar.transform, "Bosque Luminar — terreno", 19f, 4.2f, "LuminarGround");
        BuildLuminar(luminar.transform);
        Label(luminar.transform, "BOSQUE LUMINAR", new Vector3(-54, 12f, 35), "LabelCyan", 2.8f);

        var inverted = IslandRoot("03 — REGION INVERTIDA", new Vector3(55, 11, 35));
        IslandBody(inverted.transform, "Región Invertida — terreno", 19f, 5.5f, "InvertedGround");
        BuildInverted(inverted.transform);
        Label(inverted.transform, "REGION INVERTIDA", new Vector3(55, 18f, 35), "LabelViolet", 2.7f);

        var corrupted = IslandRoot("04 — ZONA CORRUPTA", new Vector3(2, -1, 79));
        IslandBody(corrupted.transform, "Zona Corrupta — terreno", 18f, 4.8f, "CorruptGround");
        BuildCorrupted(corrupted.transform);
        Label(corrupted.transform, "ZONA CORRUPTA", new Vector3(2, 8f, 79), "LabelRed", 2.8f);

        BuildSatelliteIslands();
    }

    private static GameObject IslandRoot(string name, Vector3 position)
    {
        var root = new GameObject(name);
        root.transform.position = position;
        return root;
    }

    private static void IslandBody(Transform parent, string name, float radius, float depth, string material)
    {
        const int segments = 18;
        var vertices = new List<Vector3> { new Vector3(0, 0, 0) };
        var triangles = new List<int>();
        var radii = new float[segments];
        for (var i = 0; i < segments; i++)
        {
            radii[i] = radius * (0.88f + Mathf.PerlinNoise(i * 0.41f, radius) * 0.23f);
            var a = Mathf.PI * 2f * i / segments;
            vertices.Add(new Vector3(Mathf.Cos(a) * radii[i], 0, Mathf.Sin(a) * radii[i]));
        }
        var bottom = vertices.Count;
        vertices.Add(new Vector3(0, -depth, 0));
        for (var i = 0; i < segments; i++)
        {
            var current = i + 1;
            var next = (i + 1) % segments + 1;
            triangles.Add(0); triangles.Add(next); triangles.Add(current);
            triangles.Add(current); triangles.Add(next); triangles.Add(bottom);
        }

        var mesh = new Mesh { name = name + " mesh" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        var meshPath = "Assets/Skyfall/MapMeshes/" + SafeName(parent.name + "_" + name) + ".asset";
        var savedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (savedMesh != null)
        {
            savedMesh.Clear();
            savedMesh.SetVertices(vertices);
            savedMesh.SetTriangles(triangles, 0);
            savedMesh.RecalculateNormals();
            mesh = savedMesh;
        }
        else
        {
            AssetDatabase.CreateAsset(mesh, meshPath);
        }
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var filter = go.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = Mat(material);
        var collider = go.AddComponent<MeshCollider>();
        collider.sharedMesh = mesh;

        // Broad, flat, walkable top added as a separate disc for a reliable greybox collision surface.
        Primitive("Superficie transitable", PrimitiveType.Cylinder, new Vector3(0, -0.18f, 0),
            new Vector3(radius * 1.72f, 0.18f, radius * 1.72f), material, parent);
    }

    private static void BuildRefuge(Transform root)
    {
        var props = Group("Poblado y ruinas", root);
        for (var i = 0; i < 9; i++)
        {
            var a = i * Mathf.PI * 2f / 9f;
            var p = new Vector3(Mathf.Cos(a) * 13f, 0, Mathf.Sin(a) * 11f);
            Primitive("Árbol de refugio", PrimitiveType.Cylinder, p + Vector3.up * 2.0f,
                new Vector3(0.7f, 2f, 0.7f), "Wood", props);
            Primitive("Copa", PrimitiveType.Sphere, p + Vector3.up * 5f,
                new Vector3(3.3f, 4f, 3.3f), "Grass", props);
        }

        Cube("Refugio — paredes", new Vector3(-4, 1.8f, 1), new Vector3(6f, 3.6f, 5f), "Wood", props);
        Cube("Refugio — techo", new Vector3(-4, 4f, 1), new Vector3(7f, 0.5f, 6f), "Stone", props);
        Cube("Torre de vigilancia", new Vector3(9, 3.5f, 4), new Vector3(2.2f, 7f, 2.2f), "Stone", props);
        Cube("Fogata", new Vector3(4, 0.5f, -6), new Vector3(2.4f, 0.7f, 2.4f), "Aether", props);
        for (var i = 0; i < 5; i++)
        {
            var a = Mathf.PI * 2f * i / 5f;
            Cube("Ruina baja", new Vector3(Mathf.Cos(a) * 18f, 1.1f, Mathf.Sin(a) * 17f),
                new Vector3(2.5f, 2.2f, 2.5f), "Stone", props);
        }
        Marker(props, "PUNTO DE RETORNO", new Vector3(0, 0.4f, -2), "LabelGold");
        Beacon(props, new Vector3(0, 0, -12), "Aether");
    }

    private static void BuildLuminar(Transform root)
    {
        var props = Group("Bosque bioluminiscente", root);
        for (var i = 0; i < 13; i++)
        {
            var angle = i * 2.39996f;
            var r = 4f + (i % 4) * 3.4f;
            var p = new Vector3(Mathf.Cos(angle) * r, 0, Mathf.Sin(angle) * r);
            var height = 6.5f + (i % 4) * 1.3f;
            Cylinder("Tronco luminoso", p + Vector3.up * height * 0.5f,
                new Vector3(0.95f, height * 0.5f, 0.95f), "LuminarBark", props);
            Sphere("Copa bioluminiscente", p + Vector3.up * (height + 1.2f),
                new Vector3(5f, 4.4f, 5f), i % 2 == 0 ? "Luminar" : "LuminarBlue", props);
        }
        for (var i = 0; i < 20; i++)
        {
            var a = i * 2.4f;
            var p = new Vector3(Mathf.Cos(a) * (5f + i % 5 * 2f), 1f, Mathf.Sin(a) * (5f + i % 5 * 2f));
            Sphere("Hongo de luz", p, new Vector3(1.4f, 0.8f, 1.4f), "LuminarBlue", props);
        }
        for (var i = 0; i < 7; i++)
        {
            var p = new Vector3(-12f + i * 4f, 2f + (i % 3), 1f);
            Sphere("Cristal Aether", p, new Vector3(1.2f, 4f + i % 3, 1.2f), "Aether", props);
        }
        Marker(props, "SAVIA RESONANTE", new Vector3(-10, 0.7f, -9), "LabelCyan");
    }

    private static void BuildInverted(Transform root)
    {
        var props = Group("Ruinas y gravedad invertida", root);
        for (var i = 0; i < 8; i++)
        {
            var a = i * Mathf.PI * 2f / 8f;
            var p = new Vector3(Mathf.Cos(a) * (8f + i % 2 * 3f), 0, Mathf.Sin(a) * 8f);
            Cube("Pilar invertido", p + Vector3.up * 4f, new Vector3(2f, 8f, 2f), "InvertedStone", props)
                .transform.rotation = Quaternion.Euler(0, i * 17f, 18f * (i % 2 == 0 ? 1 : -1));
        }
        // Floating stepping-stone path is a visual suggestion for the gravity traversal.
        for (var i = 0; i < 7; i++)
        {
            var p = new Vector3(-13f + i * 4.3f, 2.2f + Mathf.Sin(i * 0.8f) * 1.2f, -2f + i % 2 * 4f);
            Sphere("Plataforma de ruta invertida", p, new Vector3(3.5f, 0.7f, 3.5f), "InvertedStone", props);
        }
        for (var i = 0; i < 5; i++)
        {
            var x = -12f + i * 6f;
            var waterfall = Cube("Cascada ascendente", new Vector3(x, 5f, 12f), new Vector3(0.55f, 8f, 0.55f), "Water", props);
            waterfall.transform.rotation = Quaternion.Euler(0, 0, 7f * (i % 2 == 0 ? 1 : -1));
        }
        Marker(props, "GRAVEDAD ALTERADA", new Vector3(0, 0.8f, -10), "LabelViolet");
    }

    private static void BuildCorrupted(Transform root)
    {
        var props = Group("Fisura y tejido del Velo", root);
        for (var i = 0; i < 18; i++)
        {
            var a = i * 2.39996f;
            var r = 5f + i % 5 * 2.0f;
            var p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
            var height = 3.5f + i % 4 * 1.5f;
            var spike = Sphere("Espina orgánica", p + Vector3.up * height * 0.5f,
                new Vector3(1.1f, height, 1.1f), i % 3 == 0 ? "AetherCorrupt" : "Corrupt", props);
            spike.transform.rotation = Quaternion.Euler(0, i * 19f, (i % 2 == 0 ? -1 : 1) * 17f);
        }
        Cylinder("Núcleo de fisura", new Vector3(0, 1.6f, 2), new Vector3(4.5f, 1.6f, 4.5f), "AetherCorrupt", props);
        for (var i = 0; i < 6; i++)
        {
            var a = Mathf.PI * 2f * i / 6f;
            var p = new Vector3(Mathf.Cos(a) * 7f, 1.3f, Mathf.Sin(a) * 7f + 2f);
            Sphere("Fragmento suspendido", p + Vector3.up * (3f + i % 3), Vector3.one * 1.5f, "Corrupt", props);
        }
        Marker(props, "NIDO DEL TITAN", new Vector3(0, 0.8f, -10), "LabelRed");
        Beacon(props, new Vector3(0, 0, 1), "AetherCorrupt");
    }

    private static void BuildSatelliteIslands()
    {
        var root = new GameObject("Islotes y rutas aéreas");
        var stones = new[]
        {
            new Vector3(-27, -1, 16), new Vector3(-34, 1, 24),
            new Vector3(29, 3, 18), new Vector3(38, 7, 24),
            new Vector3(21, 1, 54), new Vector3(12, 0, 64),
            new Vector3(-19, 3, 51), new Vector3(-33, 4, 45)
        };
        for (var i = 0; i < stones.Length; i++)
        {
            var island = new GameObject("Islote de ruta " + (i + 1).ToString("00"));
            island.transform.SetParent(root.transform, false);
            island.transform.position = stones[i];
            IslandBody(island.transform, "Roca flotante", 4.2f + i % 3, 4f, "Stone");
            Sphere("Baliza de ruta", new Vector3(0, 1f, 0), Vector3.one * 0.65f, "Aether", island.transform);
        }
    }

    private static void BuildRoutes()
    {
        var root = new GameObject("Rutas de exploración — sugeridas");
        Route(root.transform, "Ruta A — Refugio a Luminar",
            new Vector3(0, 1, -4), new Vector3(-54, 6, 35), "RouteCyan");
        Route(root.transform, "Ruta B — Refugio a Región Invertida",
            new Vector3(0, 1, -4), new Vector3(55, 12, 35), "RouteViolet");
        Route(root.transform, "Ruta C — acceso a Zona Corrupta",
            new Vector3(55, 12, 35), new Vector3(2, 0, 79), "RouteRed");
    }

    private static void Route(Transform parent, string name, Vector3 from, Vector3 to, string material)
    {
        const int count = 12;
        var group = Group(name, parent);
        for (var i = 1; i < count; i++)
        {
            var t = i / (float)count;
            var p = Vector3.Lerp(from, to, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 7f);
            Sphere("Baliza de navegación", p, Vector3.one * 0.48f, material, group);
        }
    }

    private static void BuildPresentation()
    {
        var cameraObject = new GameObject("Cámara — mapa general");
        var camera = cameraObject.AddComponent<Camera>();
        cameraObject.tag = "MainCamera";
        camera.orthographic = true;
        camera.orthographicSize = 88f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 500f;
        camera.backgroundColor = new Color(0.47f, 0.66f, 0.83f);
        camera.clearFlags = CameraClearFlags.SolidColor;
        cameraObject.transform.position = new Vector3(0, 126, -125);
        cameraObject.transform.rotation = Quaternion.Euler(42f, 0f, 0f);

        var title = new GameObject("Título — SKYFALL PROTOCOL");
        var text = title.AddComponent<TextMesh>();
        text.text = "SKYFALL PROTOCOL";
        text.fontSize = 72;
        text.characterSize = 0.42f;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = new Color(0.80f, 0.94f, 1f);
        title.transform.position = new Vector3(0, 31, -42);
        title.transform.rotation = Quaternion.Euler(35, 0, 0);

        var subtitle = new GameObject("Subtítulo — mapa de demo");
        var sub = subtitle.AddComponent<TextMesh>();
        sub.text = "MAPA MVP  /  EXPOGAME  /  4 ISLAS";
        sub.fontSize = 30;
        sub.characterSize = 0.22f;
        sub.anchor = TextAnchor.MiddleCenter;
        sub.alignment = TextAlignment.Center;
        sub.color = Color.white;
        subtitle.transform.position = new Vector3(0, 27, -42);
        subtitle.transform.rotation = title.transform.rotation;
    }

    private static void AddToBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        var found = false;
        foreach (var scene in scenes)
            if (scene.path == ScenePath) found = true;
        if (!found)
        {
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }

    private static void Marker(Transform parent, string text, Vector3 position, string color)
    {
        var marker = new GameObject(text);
        var mesh = marker.AddComponent<TextMesh>();
        mesh.text = text;
        mesh.fontSize = 36;
        mesh.characterSize = 0.16f;
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.alignment = TextAlignment.Center;
        mesh.color = MatColor(color);
        marker.transform.SetParent(parent, false);
        marker.transform.localPosition = position;
        marker.transform.localRotation = Quaternion.Euler(55f, 0f, 0f);
        marker.transform.localScale = Vector3.one * 1.5f;
    }

    private static void Label(Transform parent, string text, Vector3 position, string material, float size)
    {
        var label = new GameObject("Rótulo — " + text);
        label.transform.SetParent(parent, false);
        label.transform.localPosition = position;
        label.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);
        var mesh = label.AddComponent<TextMesh>();
        mesh.text = text;
        mesh.fontSize = 56;
        mesh.characterSize = size * 0.1f;
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.alignment = TextAlignment.Center;
        mesh.color = MatColor(material);
    }

    private static void Beacon(Transform parent, Vector3 position, string material)
    {
        var beacon = Cylinder("Baliza Aether", position + Vector3.up * 4f, new Vector3(0.3f, 4f, 0.3f), material, parent);
        beacon.transform.localRotation = Quaternion.identity;
        Sphere("Luz de baliza", position + Vector3.up * 8f, Vector3.one * 2f, material, parent);
    }

    private static GameObject Cube(string name, Vector3 position, Vector3 scale, string material, Transform parent)
        => Primitive(name, PrimitiveType.Cube, position, scale, material, parent);

    private static GameObject Sphere(string name, Vector3 position, Vector3 scale, string material, Transform parent)
        => Primitive(name, PrimitiveType.Sphere, position, scale, material, parent);

    private static GameObject Cylinder(string name, Vector3 position, Vector3 scale, string material, Transform parent)
        => Primitive(name, PrimitiveType.Cylinder, position, scale, material, parent);

    private static GameObject Primitive(string name, PrimitiveType type, Vector3 position, Vector3 scale, string material, Transform parent)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = Mat(material);
        return go;
    }

    private static Transform Group(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    private static Color MatColor(string key)
    {
        switch (key)
        {
            case "Grass": return new Color(0.22f, 0.38f, 0.27f);
            case "Luminar": return new Color(0.13f, 0.62f, 0.46f);
            case "LuminarBlue": return new Color(0.16f, 0.72f, 0.95f);
            case "LuminarBark": return new Color(0.20f, 0.30f, 0.27f);
            case "LuminarGround": return new Color(0.12f, 0.30f, 0.27f);
            case "InvertedGround": return new Color(0.34f, 0.30f, 0.48f);
            case "InvertedStone": return new Color(0.49f, 0.46f, 0.65f);
            case "CorruptGround": return new Color(0.28f, 0.12f, 0.18f);
            case "Corrupt": return new Color(0.45f, 0.12f, 0.22f);
            case "AetherCorrupt": return new Color(0.86f, 0.16f, 0.28f);
            case "Aether": return new Color(0.18f, 0.77f, 1f);
            case "Wood": return new Color(0.38f, 0.25f, 0.16f);
            case "Stone": return new Color(0.39f, 0.46f, 0.53f);
            case "Water": return new Color(0.25f, 0.72f, 0.94f, 0.72f);
            case "Cloud": return new Color(0.76f, 0.86f, 0.94f, 0.38f);
            case "RouteCyan": return new Color(0.24f, 0.90f, 1f);
            case "RouteViolet": return new Color(0.74f, 0.54f, 1f);
            case "RouteRed": return new Color(1f, 0.35f, 0.37f);
            case "LabelGold": return new Color(1f, 0.83f, 0.43f);
            case "LabelCyan": return new Color(0.36f, 0.95f, 1f);
            case "LabelViolet": return new Color(0.77f, 0.66f, 1f);
            case "LabelRed": return new Color(1f, 0.47f, 0.51f);
            default: return Color.magenta;
        }
    }

    private static Material Mat(string key)
    {
        if (Materials.TryGetValue(key, out var existing) && existing != null)
            return existing;
        var path = "Assets/Skyfall/MapMaterials/" + SafeName(key) + ".mat";
        var savedMaterial = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (savedMaterial != null)
        {
            Materials[key] = savedMaterial;
            return savedMaterial;
        }
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var mat = new Material(shader) { name = "Skyfall — " + key, color = MatColor(key) };
        if (key == "Aether" || key == "LuminarBlue" || key == "AetherCorrupt" || key.StartsWith("Route"))
        {
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", MatColor(key) * 1.6f);
            }
        }
        AssetDatabase.CreateAsset(mat, path);
        Materials[key] = mat;
        return mat;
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

    private static string SafeName(string value)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
            value = value.Replace(c, '_');
        return value.Replace('/', '_').Replace('\\', '_').Replace(':', '_');
    }
}
