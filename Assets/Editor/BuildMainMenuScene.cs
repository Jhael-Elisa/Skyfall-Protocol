using System;
using System.Collections.Generic;
using System.IO;
using Skyfall.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>
/// Genera la escena del menú principal: cámara cinematográfica, islas flotantes de fondo,
/// núcleos de Aether y el controlador de UI. La escena del usuario no se modifica.
/// </summary>
public static class BuildMainMenuScene
{
    private const string ScenePath = "Assets/00_Scenes/MainMenu.unity";
    private const string GameplayScenePath = "Assets/00_Scenes/BiomeNature.unity";
    private const string RootFolder = "Assets/Skyfall/MainMenu";
    private const string MaterialFolder = RootFolder + "/Materials";
    private const string TextureFolder = RootFolder + "/Textures";
    private const string AutoBuildKey = "Skyfall.MainMenu.AutoBuild";

    private static readonly Color SkyTop = Hex("02070D");
    private static readonly Color SkyHorizon = Hex("0A2831");
    private static readonly Color SkyLow = Hex("14494A");
    private static readonly Color AetherColor = Hex("5FE7E0");

    [MenuItem("Skyfall/UI/Build Main Menu Scene", priority = 0)]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Sal del modo Play antes de generar el menú.");

        EnsureFolders();

        Material rock = EnsureMaterial("MenuRock", LitShader, material =>
        {
            material.SetColor("_BaseColor", Hex("14323C"));
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.18f);
        });

        Material grass = EnsureMaterial("MenuGrass", LitShader, material =>
        {
            material.SetColor("_BaseColor", Hex("2A5C50"));
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.26f);
        });

        Material bark = EnsureMaterial("MenuBark", LitShader, material =>
        {
            material.SetColor("_BaseColor", Hex("0E2830"));
            material.SetFloat("_Smoothness", 0.10f);
        });

        Material aether = EnsureMaterial("MenuAether", LitShader, material =>
        {
            material.SetColor("_BaseColor", Hex("06201F"));
            material.SetFloat("_Smoothness", 0.85f);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Multiply(AetherColor, 1.1f));
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        });

        Material sky = EnsureMaterial("MenuSky", UnlitShader, material =>
        {
            material.SetTexture("_BaseMap", EnsureSkyGradient());
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Cull", 0f);
        });

        Material moon = EnsureMaterial("MenuMoon", UnlitShader, material =>
        {
            material.SetColor("_BaseColor", Hex("B9E4E0"));
            material.SetFloat("_Cull", 0f);
        });

        Material halo = EnsureMaterial("MenuMoonHalo", UnlitShader, material =>
        {
            material.SetColor("_BaseColor", new Color(0.55f, 0.95f, 0.90f, 0.10f));
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.One);
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
        });

        Scene previous = SceneManager.GetActiveScene();
        Scene scene = FindLoadedScene(ScenePath);
        bool reused = scene.IsValid();

        if (!reused)
        {
            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        }
        else
        {
            // La escena ya está abierta en el editor: se vacía y se regenera en el sitio para
            // evitar el error "Overwriting the same path as another open scene".
            foreach (GameObject root in scene.GetRootGameObjects())
                Object.DestroyImmediate(root);
        }

        try
        {
            SceneManager.SetActiveScene(scene);
            ConfigureLighting();
            Camera camera = CreateCamera();
            CreateSky(sky, moon, halo);
            CreateBackdrop(rock, grass, bark, aether, camera.transform);
            CreateController();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("No se pudo guardar " + ScenePath);
        }
        finally
        {
            if (!reused && previous.IsValid() && previous.isLoaded)
                SceneManager.SetActiveScene(previous);
            if (!reused && scene.IsValid() && scene.isLoaded)
                EditorSceneManager.CloseScene(scene, true);
        }

        AssetDatabase.SaveAssets();
        RegisterScenes();
        Debug.Log("MainMenu generado en " + ScenePath + " con fondo procedural y UI de " + Application.productName + ".");
    }

    [MenuItem("Skyfall/UI/Open Main Menu Scene", priority = 1)]
    public static void Open()
    {
        if (!File.Exists(ScenePath))
            Build();

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
    }

    /// <summary>
    /// Genera la escena una sola vez al cargar el editor si todavía no existe. Se hace en
    /// una escena aditiva para no cerrar ni ensuciar la escena que tenga abierta el usuario.
    /// </summary>
    [InitializeOnLoadMethod]
    private static void AutoBuildOnce()
    {
        if (File.Exists(ScenePath))
            return;

        if (SessionState.GetBool(AutoBuildKey, false))
            return;

        SessionState.SetBool(AutoBuildKey, true);
        EditorApplication.delayCall += () =>
        {
            if (File.Exists(ScenePath) || EditorApplication.isPlayingOrWillChangePlaymode
                || EditorApplication.isCompiling || BuildPipeline.isBuildingPlayer)
                return;

            Build();
            Debug.Log("MainMenu se generó automáticamente. Ábrelo desde Skyfall > UI > Open Main Menu Scene.");
        };
    }

    private static void ConfigureLighting()
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Hex("335B63");
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.fog = false;

        var lightObject = new GameObject("Key Light");
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = Hex("D8F3EF");
        light.intensity = 1.7f;
        light.shadows = LightShadows.Soft;
        light.shadowStrength = 0.72f;
        lightObject.transform.rotation = Quaternion.Euler(36f, -34f, 0f);
        RenderSettings.sun = light;

        var rimObject = new GameObject("Aether Rim Light");
        var rim = rimObject.AddComponent<Light>();
        rim.type = LightType.Directional;
        rim.color = Hex("5FE7E0");
        rim.intensity = 0.55f;
        rim.shadows = LightShadows.None;
        rimObject.transform.rotation = Quaternion.Euler(10f, 148f, 0f);
    }

    private static Camera CreateCamera()
    {
        var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
        var camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Hex("041017");
        camera.fieldOfView = 42f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 400f;
        cameraObject.AddComponent<AudioListener>();
        cameraObject.transform.SetPositionAndRotation(
            new Vector3(0f, 3.2f, -18f), Quaternion.Euler(7f, 0f, 0f));
        return camera;
    }

    private static void CreateSky(Material sky, Material moon, Material halo)
    {
        GameObject skyQuad = Primitive(PrimitiveType.Quad, "Sky Gradient", null, sky);
        skyQuad.transform.SetPositionAndRotation(new Vector3(0f, 14f, 170f), Quaternion.identity);
        skyQuad.transform.localScale = new Vector3(460f, 260f, 1f);

        GameObject moonSphere = Primitive(PrimitiveType.Sphere, "Moon", null, moon);
        moonSphere.transform.position = new Vector3(38f, 40f, 165f);
        moonSphere.transform.localScale = Vector3.one * 13f;

        GameObject moonHalo = Primitive(PrimitiveType.Sphere, "Moon Halo", null, halo);
        moonHalo.transform.position = moonSphere.transform.position;
        moonHalo.transform.localScale = Vector3.one * 22f;
    }

    private static GameObject CreateBackdrop(Material rock, Material grass, Material bark, Material aether,
        Transform camera)
    {
        var backdrop = new GameObject("Backdrop");
        var drifters = new List<MenuBackdropMotion.Drifter>();

        GameObject main = CreateIsland(backdrop.transform, "Isla Principal", new Vector3(9f, -1.5f, 36f),
            5.5f, 8f, 18f, rock, grass, bark, true);
        drifters.Add(Drifter(main.transform, 0.55f, 0.9f, 8f, 0.4f));
        AddAetherCore(main, 5.5f, 8f, aether, 0.2f);

        GameObject high = CreateIsland(backdrop.transform, "Isla Alta", new Vector3(26f, 10f, 64f),
            7f, 9f, -32f, rock, grass, bark, true);
        drifters.Add(Drifter(high.transform, 0.8f, 0.6f, 11f, 1.7f));
        AddAetherCore(high, 7f, 9f, aether, 1.4f);

        GameObject far = CreateIsland(backdrop.transform, "Isla Lejana", new Vector3(55f, 26f, 150f),
            9f, 11f, 46f, rock, grass, bark, false);
        drifters.Add(Drifter(far.transform, 0.9f, 0.4f, 15f, 2.8f));
        AddAetherCore(far, 9f, 11f, aether, 2.2f);

        GameObject shard = CreateIsland(backdrop.transform, "Fragmento Cercano", new Vector3(-2f, -16f, 40f),
            2.2f, 3f, 70f, rock, grass, bark, false);
        drifters.Add(Drifter(shard.transform, 0.35f, 1.6f, 6f, 3.3f));

        GameObject islet = CreateIsland(backdrop.transform, "Islote", new Vector3(18f, -8f, 28f),
            2.6f, 2.6f, 55f, rock, grass, bark, false);
        drifters.Add(Drifter(islet.transform, 0.3f, 1.2f, 7f, 4.1f));
        AddAetherCore(islet, 2.6f, 2.6f, aether, 3.0f);

        var motion = backdrop.AddComponent<MenuBackdropMotion>();
        motion.Configure(camera, drifters.ToArray());
        return backdrop;
    }

    private static GameObject CreateIsland(Transform parent, string name, Vector3 position, float radius,
        float depth, float yaw, Material rock, Material grass, Material bark, bool trees)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = position;
        root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        GameObject crown = Primitive(PrimitiveType.Cylinder, "Crown", root.transform, grass);
        crown.transform.localScale = new Vector3(radius * 1.95f, radius * 0.26f, radius * 1.95f);
        crown.transform.localPosition = Vector3.zero;

        GameObject belly = Primitive(PrimitiveType.Sphere, "Belly", root.transform, rock);
        belly.transform.localScale = new Vector3(radius * 1.5f, depth * 0.72f, radius * 1.5f);
        belly.transform.localPosition = new Vector3(0f, -depth * 0.5f, 0f);

        GameObject tip = Primitive(PrimitiveType.Sphere, "Tip", root.transform, rock);
        tip.transform.localScale = new Vector3(radius * 0.72f, depth * 0.55f, radius * 0.72f);
        tip.transform.localPosition = new Vector3(0f, -depth * 1.02f, 0f);

        for (int i = 0; i < 3; i++)
        {
            float angle = 40f + i * 110f + yaw;
            float distance = radius * (0.5f + i * 0.12f);
            GameObject chunk = Primitive(PrimitiveType.Sphere, "Chunk " + (i + 1), root.transform, rock);
            chunk.transform.localScale = Vector3.one * (radius * (0.2f + i * 0.05f));
            chunk.transform.localPosition = new Vector3(
                Mathf.Cos(angle * Mathf.Deg2Rad) * distance,
                -depth * (0.86f + i * 0.2f),
                Mathf.Sin(angle * Mathf.Deg2Rad) * distance);
        }

        if (!trees)
            return root;

        int count = radius > 6f ? 3 : 2;
        for (int i = 0; i < count; i++)
        {
            float angle = 20f + i * 130f;
            float distance = radius * 0.45f;
            var tree = new GameObject("Tree " + (i + 1));
            tree.transform.SetParent(root.transform, false);
            tree.transform.localPosition = new Vector3(
                Mathf.Cos(angle * Mathf.Deg2Rad) * distance,
                radius * 0.22f,
                Mathf.Sin(angle * Mathf.Deg2Rad) * distance);

            float height = radius * 0.34f;
            GameObject trunk = Primitive(PrimitiveType.Cylinder, "Trunk", tree.transform, bark);
            trunk.transform.localScale = new Vector3(radius * 0.11f, height, radius * 0.11f);
            trunk.transform.localPosition = new Vector3(0f, height, 0f);

            for (int c = 0; c < 3; c++)
            {
                float spread = radius * (c == 0 ? 0f : 0.24f);
                float offsetAngle = c * 120f;
                GameObject canopy = Primitive(PrimitiveType.Sphere, "Canopy " + (c + 1), tree.transform, grass);
                canopy.transform.localScale = new Vector3(
                    radius * 0.62f, radius * 0.44f, radius * 0.62f);
                canopy.transform.localPosition = new Vector3(
                    Mathf.Cos(offsetAngle * Mathf.Deg2Rad) * spread,
                    height * 1.9f + radius * (c == 0 ? 0.22f : 0.12f),
                    Mathf.Sin(offsetAngle * Mathf.Deg2Rad) * spread);
            }
        }

        return root;
    }

    private static void AddAetherCore(GameObject island, float radius, float depth, Material aether, float phase)
    {
        GameObject core = Primitive(PrimitiveType.Sphere, "Aether Core", island.transform, aether);
        core.transform.localScale = new Vector3(radius * 0.12f, radius * 0.2f, radius * 0.12f);
        core.transform.localPosition = new Vector3(0f, -depth * 1.85f, 0f);

        var light = core.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = AetherColor;
        light.range = Mathf.Max(12f, radius * 3.4f);
        light.intensity = 3f;
        light.shadows = LightShadows.None;

        var pulse = core.AddComponent<AetherPulse>();
        pulse.Configure(core.GetComponent<Renderer>(), phase);
    }

    private static MenuBackdropMotion.Drifter Drifter(Transform target, float amplitude, float rotation,
        float period, float phase)
    {
        return new MenuBackdropMotion.Drifter
        {
            target = target,
            positionAmplitude = new Vector3(0.2f * amplitude, amplitude, 0f),
            rotationPerSecond = new Vector3(0f, rotation, 0f),
            period = period,
            phase = phase
        };
    }

    private static void CreateController()
    {
        var controllerObject = new GameObject("MainMenu");
        controllerObject.AddComponent<MainMenuController>();
    }

    private static GameObject Primitive(PrimitiveType type, string name, Transform parent, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        if (parent != null)
            go.transform.SetParent(parent, false);

        Collider collider = go.GetComponent<Collider>();
        if (collider != null)
            Object.DestroyImmediate(collider);

        go.GetComponent<Renderer>().sharedMaterial = material;
        return go;
    }

    private static Scene FindLoadedScene(string path)
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene loaded = SceneManager.GetSceneAt(i);
            if (loaded.isLoaded && loaded.path == path)
                return loaded;
        }

        return default;
    }

    private static void RegisterScenes()
    {
        var desired = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(ScenePath, true)
        };

        if (File.Exists(GameplayScenePath))
            desired.Add(new EditorBuildSettingsScene(GameplayScenePath, true));

        foreach (EditorBuildSettingsScene entry in EditorBuildSettings.scenes)
        {
            if (entry.path == ScenePath || entry.path == GameplayScenePath)
                continue;
            desired.Add(entry);
        }

        EditorBuildSettings.scenes = desired.ToArray();
    }

    private static void EnsureFolders()
    {
        EnsureFolder("Assets/Skyfall");
        EnsureFolder(RootFolder);
        EnsureFolder(MaterialFolder);
        EnsureFolder(TextureFolder);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        if (string.IsNullOrEmpty(parent))
            return;

        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    private static Texture2D EnsureSkyGradient()
    {
        string path = TextureFolder + "/MenuSkyGradient.png";
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null)
            return existing;

        const int width = 4;
        const int height = 512;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);

        for (int y = 0; y < height; y++)
        {
            float t = y / (height - 1f);
            Color color = t < 0.55f
                ? Color.Lerp(SkyLow, SkyHorizon, t / 0.55f)
                : Color.Lerp(SkyHorizon, SkyTop, (t - 0.55f) / 0.45f);

            for (int x = 0; x < width; x++)
                texture.SetPixel(x, y, color);
        }

        texture.Apply();
        File.WriteAllBytes(Path.GetFullPath(path), texture.EncodeToPNG());
        Object.DestroyImmediate(texture);

        AssetDatabase.ImportAsset(path);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.sRGBTexture = true;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private const string LitShader = "Universal Render Pipeline/Lit";
    private const string UnlitShader = "Universal Render Pipeline/Unlit";

    private static Material EnsureMaterial(string name, string shaderName, Action<Material> configure)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (material == null)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogWarning("No se encontró el shader " + shaderName + "; se usa Unlit por defecto.");
                shader = Shader.Find(UnlitShader);
            }

            material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }

        configure(material);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Color Multiply(Color color, float factor)
    {
        return new Color(color.r * factor, color.g * factor, color.b * factor, 1f);
    }

    private static Color Hex(string value)
    {
        return ColorUtility.TryParseHtmlString("#" + value, out Color color) ? color : Color.magenta;
    }
}
