using System;
using System.Linq;
using Skyfall.Player.CameraRig;
using Skyfall.Player.Input;
using Skyfall.Player.Movement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Adaptación del antiguo builder de Player00. Instala el prefab de Ariana en una copia de la
/// escena de la isla, coloca al jugador en el PlayerSpawn existente y configura la cámara en
/// tercera persona. La escena original no se modifica.
/// </summary>
public static class BuildArianaIslandPlayableScene
{
    private const string SourceScenePath = "Assets/00_Scenes/IslaRefugio.unity";
    private const string OutputScenePath = "Assets/00_Scenes/Ariana_IslaRefugio.unity";
    private const string PlayerPrefabPath = "Assets/02_Prefabs/Player/ArianaPlayable.prefab";
    private const string ProfilePath = "Assets/05_ScriptableObjects/Player/Ariana_Movement.asset";

    [MenuItem("Skyfall/Player/Build Ariana Island Playable Scene")]
    public static void Build()
    {
        GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        PlayerMovementProfile profile = AssetDatabase.LoadAssetAtPath<PlayerMovementProfile>(ProfilePath);
        Install(playerPrefab, profile, SourceScenePath, OutputScenePath);
    }

    /// <summary>
    /// Instala un prefab de jugador en una copia de la escena indicada. Recibe explícitamente la
    /// referencia del jugador para poder reutilizar la herramienta con otros personajes.
    /// </summary>
    public static void Install(GameObject playerPrefab, PlayerMovementProfile profile,
        string sourceScenePath, string outputScenePath)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Sal del modo Play antes de generar la escena.");
        if (playerPrefab == null)
            throw new InvalidOperationException("No se encontró el prefab del jugador: " + PlayerPrefabPath);
        if (profile == null)
            throw new InvalidOperationException("No se encontró el perfil de movimiento: " + ProfilePath);
        if (string.IsNullOrEmpty(sourceScenePath) || !System.IO.File.Exists(sourceScenePath))
            throw new InvalidOperationException("No se encontró la escena base: " + sourceScenePath);
        if (string.IsNullOrEmpty(outputScenePath))
            throw new InvalidOperationException("La ruta de la escena de salida está vacía.");

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Scene scene = EditorSceneManager.OpenScene(sourceScenePath, OpenSceneMode.Single);
        if (!scene.IsValid() || !scene.isLoaded)
            throw new InvalidOperationException("No se pudo abrir la escena base: " + sourceScenePath);

        RemovePreviousPlayer(scene);

        Transform spawn = FindTransform(scene, "PlayerSpawn");
        Vector3 spawnPosition = spawn != null ? spawn.position : new Vector3(0f, 1f, 0f);

        GameObject player = PrefabUtility.InstantiatePrefab(playerPrefab, scene) as GameObject;
        if (player == null)
            throw new InvalidOperationException("No se pudo instanciar el prefab del jugador.");
        player.name = "Ariana";
        player.transform.position = spawnPosition + Vector3.up * 0.04f;

        PlayerInputReader input = player.GetComponent<PlayerInputReader>();
        PlayerMotor motor = player.GetComponent<PlayerMotor>();
        if (input == null || motor == null)
            throw new InvalidOperationException("El prefab del jugador no tiene PlayerInputReader o PlayerMotor.");

        Camera camera = Camera.main;
        if (camera == null)
            camera = CreateCamera(scene);

        ThirdPersonCameraRig cameraRig = camera.GetComponent<ThirdPersonCameraRig>();
        if (cameraRig == null)
            cameraRig = camera.gameObject.AddComponent<ThirdPersonCameraRig>();
        cameraRig.Configure(player.transform, input);
        motor.Configure(profile, camera.transform, input);

        PrefabUtility.RecordPrefabInstancePropertyModifications(motor);
        EditorUtility.SetDirty(motor);
        EditorUtility.SetDirty(cameraRig);

        if (!EditorSceneManager.SaveScene(scene, outputScenePath))
            throw new InvalidOperationException("No se pudo guardar la escena: " + outputScenePath);
        AssetDatabase.SaveAssets();

        Selection.activeGameObject = player;
        Debug.Log($"Ariana instalada en {outputScenePath}. Spawn={spawnPosition}, prefab={PlayerPrefabPath}.");
        EditorUtility.DisplayDialog("Ariana en la isla",
            "Se creó " + outputScenePath + " con Ariana, controles y cámara en tercera persona.", "Aceptar");
    }

    private static void RemovePreviousPlayer(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            bool isPlayer = root.GetComponent<PlayerMotor>() != null
                || root.name.Equals("Ariana", StringComparison.OrdinalIgnoreCase);
            if (isPlayer) UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static Transform FindTransform(Scene scene, string objectName)
    {
        return scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .FirstOrDefault(transform => transform.name.Equals(objectName, StringComparison.OrdinalIgnoreCase));
    }

    private static Camera CreateCamera(Scene scene)
    {
        GameObject cameraObject = new GameObject("Main Camera");
        SceneManager.MoveGameObjectToScene(cameraObject, scene);
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 62f;
        camera.nearClipPlane = 0.05f;
        camera.farClipPlane = 1000f;
        cameraObject.AddComponent<AudioListener>();
        return camera;
    }
}
