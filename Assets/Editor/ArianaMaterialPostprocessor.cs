using System;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Adaptación del antiguo postprocesador de Player00. Garantiza que el FBX del jugador actual
/// (Ariana) use el material URP externo Ariana.mat en lugar del material embebido del FBX.
/// </summary>
public sealed class ArianaMaterialPostprocessor : AssetPostprocessor
{
    private const string CharacterFolder = "Assets/03_Models/Characters";
    private const string ModelPath = CharacterFolder + "/Ariana_Rigged.fbx";
    private const string MaterialPath = CharacterFolder + "/Ariana.mat";
    private const string SourceMaterialName = "Ariana";
    private const string AppliedKey = "Skyfall.Ariana.MaterialRemap.v1";

    private static bool IsPlayerModel(string path) =>
        string.Equals(path, ModelPath, StringComparison.OrdinalIgnoreCase);

    private void OnPostprocessModel(GameObject root)
    {
        if (assetPath == "Assets/02_Prefabs/Player/Ariana.fbx")
        {
            const string controllerPath = CharacterFolder + "/Ariana_Locomotion.controller";
            context.DependsOnArtifact(controllerPath);
            var animator = root.GetComponent<Animator>();
            if (animator != null)
            {
                animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath);
                animator.applyRootMotion = false;
            }
            return;
        }

        if (!IsPlayerModel(assetPath))
            return;

        Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            Debug.LogWarning("ArianaMaterialPostprocessor: no se encontró " + MaterialPath);
            return;
        }

        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            Material[] slots = renderer.sharedMaterials;
            if (slots == null || slots.Length == 0)
            {
                renderer.sharedMaterial = material;
                continue;
            }

            for (int i = 0; i < slots.Length; i++)
                slots[i] = material;
            renderer.sharedMaterials = slots;
        }
    }

    private static int RemapAndReimportPlayerModel()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            Debug.LogError("No se encontró el material externo de Ariana: " + MaterialPath);
            return 0;
        }

        ModelImporter importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
        if (importer == null)
        {
            Debug.LogError("No se encontró el modelo de Ariana: " + ModelPath);
            return 0;
        }

        var source = new AssetImporter.SourceAssetIdentifier(typeof(Material), SourceMaterialName);
        importer.AddRemap(source, material);
        importer.SaveAndReimport();
        Debug.Log("Ariana: material externo remapeado y modelo reimportado.");
        return 1;
    }

    [MenuItem("Tools/Skyfall/Repair Ariana Material Remap")]
    private static void RepairPlayerMaterialRemap() => RemapAndReimportPlayerModel();

    [InitializeOnLoadMethod]
    private static void RemapExistingPlayerModelOnce()
    {
        if (EditorPrefs.GetBool(AppliedKey, false))
            return;

        EditorApplication.delayCall += () =>
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(MaterialPath) == null)
                return;

            EditorPrefs.SetBool(AppliedKey, true);
            RemapAndReimportPlayerModel();
        };
    }
}
