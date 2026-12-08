using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class RepairTreeMaterials
{
    private const string MaterialRoot = "Assets/FantasyEnvironments/Environments/Ambient-Occlusion-Trees/Materials/";
    private const string TextureRoot = "Assets/FantasyEnvironments/Environments/Ambient-Occlusion-Trees/Textures/";

    private static readonly (string material, string texture, bool cutout)[] Entries =
    {
        ("Birch_bark.mat", "Birch_bark.png", false),
        ("Birch_leaves.mat", "Birch_leaves.tga", true),
        ("Deciduous_tree_stump.mat", "Tree_bark2.png", false),
        ("Oak_bark.mat", "Oak_bark.png", false),
        ("Oak_leaves.mat", "oak_leaves.tga", true),
        ("Pine_bark.mat", "Pine_bark.png", false),
        ("Pine_leaves.mat", "Pine_leaves.tga", true),
        ("Pine_stump.mat", "Pine_bark.png", false),
        ("Tree_bark1.mat", "Tree_bark1.png", false),
        ("Tree_bark2.mat", "Tree_bark2.png", false),
        ("Tree_leaves1.mat", "Tree_leaves1.tga", true),
        ("Tree_leaves2.mat", "Tree_leaves2.tga", true),
        ("Willow_bark.mat", "Willow_bark.png", false),
        ("Willow_leaves.mat", "Willow_leaves.tga", true),
    };

    [MenuItem("Skyfall/Repair Tree Materials for URP")]
    private static void Repair()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            Debug.LogError("URP Lit shader was not found. Tree materials were not changed.");
            return;
        }

        var repaired = 0;
        foreach (var entry in Entries)
        {
            var materialPath = MaterialRoot + entry.material;
            var texturePath = TextureRoot + entry.texture;
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (material == null || texture == null)
            {
                Debug.LogError($"Tree material repair skipped: material={materialPath}, texture={texturePath}, materialLoaded={material != null}, textureLoaded={texture != null}");
                continue;
            }

            material.shader = shader;
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
            // Preserve each leaf material's green tint when repairing its URP shader.
            var tint = entry.cutout && material.HasProperty("_BaseColor")
                ? material.GetColor("_BaseColor") : Color.white;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tint);
            if (material.HasProperty("_Color")) material.SetColor("_Color", tint);
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 0f);
            if (material.HasProperty("_AlphaClip")) material.SetFloat("_AlphaClip", entry.cutout ? 1f : 0f);
            if (material.HasProperty("_Cutoff")) material.SetFloat("_Cutoff", 0.45f);
            if (material.HasProperty("_Cull")) material.SetFloat("_Cull", entry.cutout ? 0f : 2f);

            material.SetOverrideTag("RenderType", entry.cutout ? "TransparentCutout" : "Opaque");
            material.renderQueue = entry.cutout ? (int)RenderQueue.AlphaTest : (int)RenderQueue.Geometry;
            if (entry.cutout)
            {
                material.EnableKeyword("_ALPHATEST_ON");
                material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.doubleSidedGI = true;
            }
            else
            {
                material.DisableKeyword("_ALPHATEST_ON");
            }

            EditorUtility.SetDirty(material);
            repaired++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Tree material repair finished: {repaired}/{Entries.Length} materials converted to URP Lit with their matching textures.");
    }

    [MenuItem("Skyfall/Report Active Scene Tree Materials")]
    private static void ReportActiveSceneTreeMaterials()
    {
        var seen = new System.Collections.Generic.HashSet<Material>();
        foreach (var terrain in Terrain.activeTerrains)
        {
            if (terrain.terrainData == null) continue;
            var prototypes = terrain.terrainData.treePrototypes;
            var instances = terrain.terrainData.treeInstances;
            for (var prototypeIndex = 0; prototypeIndex < prototypes.Length; prototypeIndex++)
            {
                var count = 0;
                var sum = Vector4.zero;
                foreach (var instance in instances)
                {
                    if (instance.prototypeIndex != prototypeIndex) continue;
                    var color = instance.color;
                    sum += new Vector4(color.r, color.g, color.b, color.a);
                    count++;
                }
                if (count > 0)
                    Debug.Log($"TREE_INSTANCE_COLOR|{prototypes[prototypeIndex].prefab?.name ?? "<missing>"}|count={count}|avg={sum / count}");
            }
            foreach (var prototype in prototypes)
            {
                var prefab = prototype.prefab;
                if (prefab == null) continue;
                foreach (var renderer in prefab.GetComponentsInChildren<Renderer>(true))
                    LogRendererMaterials($"Terrain tree prototype {prefab.name}/{renderer.name}", renderer, seen);
            }
        }

        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var name = renderer.gameObject.name;
                if (name.IndexOf("tree", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("foliage", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("arbol", StringComparison.OrdinalIgnoreCase) >= 0)
                    LogRendererMaterials($"Scene object {renderer.transform.root.name}/{renderer.name}", renderer, seen);
            }
        }

        Debug.Log($"Tree material report finished: {seen.Count} unique materials found.");
    }

    [MenuItem("Skyfall/Repair Environment Foliage and Fog")]
    private static void RepairEnvironmentFoliageAndFog()
    {
        // The Fantasy Landscape pack's ground-plant material was authored with
        // a magenta tint and its fog color was set to bright cyan in the demo scene.
        var plant = AssetDatabase.LoadAssetAtPath<Material>("Assets/FantasyEnvironments/Environments/Materials/Plant.mat");
        if (plant != null)
        {
            if (plant.HasProperty("_BaseColor")) plant.SetColor("_BaseColor", Color.white);
            if (plant.HasProperty("_Color")) plant.SetColor("_Color", Color.white);
            EditorUtility.SetDirty(plant);
            AssetDatabase.SaveAssets();
            Debug.Log("Environment foliage tint reset to white.");
        }

        var scene = SceneManager.GetActiveScene();
        if (scene.IsValid() && scene.isLoaded)
        {
            RenderSettings.fogColor = new Color(0.62f, 0.68f, 0.72f, 1f);
            RenderSettings.fogDensity = 0.0012f;
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"Neutralized cyan fog in active scene '{scene.name}'. Save the scene to persist the change.");
        }

        // Also repair the shared Fantasy Landscape ground vegetation material.
        var environmentPlant = AssetDatabase.LoadAssetAtPath<Material>("Assets/FantasyEnvironments/Environments/Materials/Plant.mat");
        if (environmentPlant != null)
        {
            var urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit != null) environmentPlant.shader = urpLit;
            var plantTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/FantasyEnvironments/Environments/Textures/Plant.tga");
            if (plantTexture != null && environmentPlant.HasProperty("_BaseMap")) environmentPlant.SetTexture("_BaseMap", plantTexture);
            if (environmentPlant.HasProperty("_BaseColor")) environmentPlant.SetColor("_BaseColor", Color.white);
            if (environmentPlant.HasProperty("_AlphaClip")) environmentPlant.SetFloat("_AlphaClip", 1f);
            if (environmentPlant.HasProperty("_Cutoff")) environmentPlant.SetFloat("_Cutoff", 0.5f);
            environmentPlant.EnableKeyword("_ALPHATEST_ON");
            environmentPlant.renderQueue = (int)RenderQueue.AlphaTest;
            environmentPlant.SetOverrideTag("RenderType", "TransparentCutout");
            EditorUtility.SetDirty(environmentPlant);
            AssetDatabase.SaveAssets();
            Debug.Log("Fantasy Landscape plant material restored to URP Lit with Plant.tga and alpha clipping.");
        }
    }

    private static void LogRendererMaterials(string context, Renderer renderer, System.Collections.Generic.HashSet<Material> seen)
    {
        foreach (var material in renderer.sharedMaterials)
        {
            if (material == null || !seen.Add(material)) continue;
            var baseTexture = material.HasProperty("_BaseMap") ? material.GetTexture("_BaseMap") : null;
            if (baseTexture == null && material.HasProperty("_MainTex")) baseTexture = material.GetTexture("_MainTex");
            var color = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : Color.white;
            var alphaClip = material.HasProperty("_AlphaClip") && material.GetFloat("_AlphaClip") > 0.5f;
            Debug.Log($"TREE_MATERIAL|{context}|{material.name}|path={AssetDatabase.GetAssetPath(material)}|shader={material.shader?.name ?? "<missing>"}|shaderError={(material.shader != null && ShaderUtil.ShaderHasError(material.shader))}|texture={baseTexture?.name ?? "<none>"}|alphaClip={alphaClip}|color={color}");
        }
    }
}
