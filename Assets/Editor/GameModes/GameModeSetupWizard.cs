using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Skyfall.GameModes;

namespace Skyfall.Editor.GameModes
{
    public class GameModeSetupWizard : EditorWindow
    {
        private const string ConfigsPath = "Assets/Resources/GameModes";
        
        [MenuItem("Skyfall/Game Modes/Setup Wizard")]
        public static void ShowWindow()
        {
            GetWindow<GameModeSetupWizard>("Game Mode Setup");
        }

        private void OnGUI()
        {
            GUILayout.Label("Game Mode Setup Wizard", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            if (GUILayout.Button("1. Create GameModeConfig ScriptableObjects", GUILayout.Height(40)))
            {
                CreateGameModeConfigs();
            }

            EditorGUILayout.Space();

            if (GUILayout.Button("2. Add Spawn Points to Paintball Scenes", GUILayout.Height(40)))
            {
                AddSpawnPointsToScenes();
            }

            EditorGUILayout.Space();

            if (GUILayout.Button("3. Create HUD Panels (CTF, Domination, LastSurvivor)", GUILayout.Height(40)))
            {
                CreateHUDPanels();
            }

            EditorGUILayout.Space();

            if (GUILayout.Button("4. Create GameModeHUDAdapter Prefab (with panels connected)", GUILayout.Height(40)))
            {
                CreateHUDAdapterPrefab();
            }

            EditorGUILayout.Space();

            if (GUILayout.Button("5. Create GameModeSelectionUI Prefab", GUILayout.Height(40)))
            {
                CreateSelectionUIPrefab();
            }

            EditorGUILayout.Space();

            if (GUILayout.Button("6. Full Setup (All Steps)", GUILayout.Height(50)))
            {
                FullSetup();
            }

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("This wizard creates the necessary assets and scene setup for the game modes system.", MessageType.Info);
        }

        private static void CreateGameModeConfigs()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            
            if (!AssetDatabase.IsValidFolder(ConfigsPath))
                AssetDatabase.CreateFolder("Assets/Resources", "GameModes");

            GameModeType[] modes = new GameModeType[]
            {
                GameModeType.TeamDeathmatch,
                GameModeType.CaptureTheFlag,
                GameModeType.Domination,
                GameModeType.LastSurvivor
            };

            foreach (var mode in modes)
            {
                var config = GameModeConfig.CreateDefault(mode);
                string path = ConfigsPath + "/GameModeConfig_" + mode + ".asset";
                AssetDatabase.CreateAsset(config, path);
                Debug.Log("Created: " + path);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("All GameModeConfig assets created!");
        }

        private static void AddSpawnPointsToScenes()
        {
            string[] scenePaths = new string[]
            {
                "Assets/00_Scenes/Tutorial de Paintball.unity",
                "Assets/00_Scenes/Valle del Refugio.unity",
                "Assets/00_Scenes/Skyfall_Mapa_MVP.unity"
            };

            foreach (var scenePath in scenePaths)
            {
                if (!System.IO.File.Exists(scenePath))
                {
                    Debug.LogWarning("Scene not found: " + scenePath);
                    continue;
                }

                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
                AddSpawnPointsToScene(scene);
                EditorSceneManager.SaveScene(scene);
                EditorSceneManager.CloseScene(scene, true);
            }

            Debug.Log("Spawn points added to all paintball scenes!");
        }

        private static void AddSpawnPointsToScene(UnityEngine.SceneManagement.Scene scene)
        {
            var existingMarkers = GameObject.FindObjectsByType<TeamSpawnPointMarker>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (existingMarkers.Length > 0)
            {
                Debug.Log("Scene " + scene.name + " already has " + existingMarkers.Length + " spawn markers");
                return;
            }

            GameObject spawnParent = new GameObject("TeamSpawnPoints");
            
            // Blue team spawn
            var blueMarker = new GameObject("Blue_Spawn_1");
            blueMarker.transform.SetParent(spawnParent.transform);
            blueMarker.transform.position = new Vector3(-15f, 2f, -10f);
            blueMarker.transform.rotation = Quaternion.Euler(0, 90, 0);
            var blueComp = blueMarker.AddComponent<TeamSpawnPointMarker>();
            var teamField = typeof(TeamSpawnPointMarker).GetField("_team", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            teamField?.SetValue(blueComp, TeamId.Blue);
            var weightField = typeof(TeamSpawnPointMarker).GetField("_weight", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            weightField?.SetValue(blueComp, 1f);

            var blueMarker2 = new GameObject("Blue_Spawn_2");
            blueMarker2.transform.SetParent(spawnParent.transform);
            blueMarker2.transform.position = new Vector3(-15f, 2f, 10f);
            blueMarker2.transform.rotation = Quaternion.Euler(0, 90, 0);
            var blueComp2 = blueMarker2.AddComponent<TeamSpawnPointMarker>();
            teamField?.SetValue(blueComp2, TeamId.Blue);
            weightField?.SetValue(blueComp2, 1f);

            // Red team spawn
            var redMarker = new GameObject("Red_Spawn_1");
            redMarker.transform.SetParent(spawnParent.transform);
            redMarker.transform.position = new Vector3(15f, 2f, 10f);
            redMarker.transform.rotation = Quaternion.Euler(0, -90, 0);
            var redComp = redMarker.AddComponent<TeamSpawnPointMarker>();
            teamField?.SetValue(redComp, TeamId.Red);
            weightField?.SetValue(redComp, 1f);

            var redMarker2 = new GameObject("Red_Spawn_2");
            redMarker2.transform.SetParent(spawnParent.transform);
            redMarker2.transform.position = new Vector3(15f, 2f, -10f);
            redMarker2.transform.rotation = Quaternion.Euler(0, -90, 0);
            var redComp2 = redMarker2.AddComponent<TeamSpawnPointMarker>();
            teamField?.SetValue(redComp2, TeamId.Red);
            weightField?.SetValue(redComp2, 1f);

            if (scene.name.Contains("Paintball") || scene.name.Contains("Valle") || scene.name.Contains("MVP"))
            {
                CreateCTFFlagBases(spawnParent.transform);
                CreateDominationPoints(spawnParent.transform);
            }

            Debug.Log("Added spawn points to " + scene.name);
        }

        private static void CreateCTFFlagBases(Transform parent)
        {
            // Blue flag base
            var blueBase = new GameObject("Blue_FlagBase");
            blueBase.transform.SetParent(parent);
            blueBase.transform.position = new Vector3(-20f, 1f, 0f);
            blueBase.transform.rotation = Quaternion.Euler(0, 90, 0);
            
            var baseCollider = blueBase.AddComponent<BoxCollider>();
            baseCollider.isTrigger = true;
            baseCollider.size = new Vector3(4f, 3f, 4f);
            baseCollider.center = new Vector3(0, 1.5f, 0);

            var flagBase = blueBase.AddComponent<Skyfall.GameModes.CaptureTheFlag.FlagBase>();
            var teamField = typeof(Skyfall.GameModes.CaptureTheFlag.FlagBase).GetField("_teamId", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            teamField?.SetValue(flagBase, TeamId.Blue);

            var ownFlagField = typeof(Skyfall.GameModes.CaptureTheFlag.FlagBase).GetField("_ownFlag", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            // Blue flag
            var blueFlag = new GameObject("Blue_Flag");
            blueFlag.transform.SetParent(blueBase.transform);
            blueFlag.transform.localPosition = Vector3.zero;
            
            var flagComp = blueFlag.AddComponent<Skyfall.GameModes.CaptureTheFlag.CaptureFlag>();
            var flagTeamField = typeof(Skyfall.GameModes.CaptureTheFlag.CaptureFlag).GetField("_teamId", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            flagTeamField?.SetValue(flagComp, TeamId.Blue);
            
            var homePosField = typeof(Skyfall.GameModes.CaptureTheFlag.CaptureFlag).GetField("_homePosition", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            homePosField?.SetValue(flagComp, blueFlag.transform);

            // Red flag base
            var redBase = new GameObject("Red_FlagBase");
            redBase.transform.SetParent(parent);
            redBase.transform.position = new Vector3(20f, 1f, 0f);
            redBase.transform.rotation = Quaternion.Euler(0, -90, 0);
            
            var redCollider = redBase.AddComponent<BoxCollider>();
            redCollider.isTrigger = true;
            redCollider.size = new Vector3(4f, 3f, 4f);
            redCollider.center = new Vector3(0, 1.5f, 0);

            var redFlagBase = redBase.AddComponent<Skyfall.GameModes.CaptureTheFlag.FlagBase>();
            var redTeamField = typeof(Skyfall.GameModes.CaptureTheFlag.FlagBase).GetField("_teamId", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            redTeamField?.SetValue(redFlagBase, TeamId.Red);

            // Red flag
            var redFlag = new GameObject("Red_Flag");
            redFlag.transform.SetParent(redBase.transform);
            redFlag.transform.localPosition = Vector3.zero;
            
            var redFlagComp = redFlag.AddComponent<Skyfall.GameModes.CaptureTheFlag.CaptureFlag>();
            var redFlagTeamField = typeof(Skyfall.GameModes.CaptureTheFlag.CaptureFlag).GetField("_teamId", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            redFlagTeamField?.SetValue(redFlagComp, TeamId.Red);
            
            var redHomePosField = typeof(Skyfall.GameModes.CaptureTheFlag.CaptureFlag).GetField("_homePosition", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            redHomePosField?.SetValue(redFlagComp, redFlag.transform);

            // Link flag to base
            ownFlagField?.SetValue(flagBase, flagComp);
            ownFlagField?.SetValue(redFlagBase, redFlagComp);
        }

        private static void CreateDominationPoints(Transform parent)
        {
            string[] pointIds = { "A", "B", "C" };
            Vector3[] positions = 
            {
                new Vector3(-15f, 1f, 15f),
                new Vector3(0f, 1f, 0f),
                new Vector3(15f, 1f, -15f)
            };

            for (int i = 0; i < 3; i++)
            {
                var pointObj = new GameObject("ControlPoint_" + pointIds[i]);
                pointObj.transform.SetParent(parent);
                pointObj.transform.position = positions[i];

                var collider = pointObj.AddComponent<SphereCollider>();
                collider.isTrigger = true;
                collider.radius = 5f;
                collider.center = new Vector3(0, 1f, 0);

                var point = pointObj.AddComponent<Skyfall.GameModes.Domination.ControlPoint>();
                var idField = typeof(Skyfall.GameModes.Domination.ControlPoint).GetField("_pointId", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                idField?.SetValue(point, pointIds[i]);

                var timeField = typeof(Skyfall.GameModes.Domination.ControlPoint).GetField("_captureTime", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                timeField?.SetValue(point, 5f);
            }
        }

        private static void CreateHUDPanels()
        {
            GameModeHUDPanelsCreator.CreateCTFPanel();
            GameModeHUDPanelsCreator.CreateDominationPanel();
            GameModeHUDPanelsCreator.CreateLastSurvivorPanel();
            Debug.Log("All HUD panels created!");
        }

        private static void CreateHUDAdapterPrefab()
        {
            GameObject adapter = new GameObject("GameModeHUDAdapter");
            var component = adapter.AddComponent<GameModeHUDAdapter>();
            
            // Load and assign panel prefabs
            var ctfPanel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/01_Prefabs/UI/HUD/PF_CTFPanel.prefab");
            var dominationPanel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/01_Prefabs/UI/HUD/PF_DominationPanel.prefab");
            var lastSurvivorPanel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/01_Prefabs/UI/HUD/PF_LastSurvivorPanel.prefab");

            if (ctfPanel != null)
            {
                var field = typeof(GameModeHUDAdapter).GetField("_ctfPanel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                field?.SetValue(component, ctfPanel);
            }
            if (dominationPanel != null)
            {
                var field = typeof(GameModeHUDAdapter).GetField("_dominationPanel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                field?.SetValue(component, dominationPanel);
            }
            if (lastSurvivorPanel != null)
            {
                var field = typeof(GameModeHUDAdapter).GetField("_lastSurvivorPanel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                field?.SetValue(component, lastSurvivorPanel);
            }
            
            string prefabPath = "Assets/01_Prefabs/UI/GameModeHUDAdapter.prefab";
            if (!AssetDatabase.IsValidFolder("Assets/01_Prefabs")) AssetDatabase.CreateFolder("Assets", "01_Prefabs");
            if (!AssetDatabase.IsValidFolder("Assets/01_Prefabs/UI")) AssetDatabase.CreateFolder("Assets/01_Prefabs", "UI");
            
            PrefabUtility.SaveAsPrefabAsset(adapter, prefabPath);
            UnityEngine.Object.DestroyImmediate(adapter);
            Debug.Log("Created HUD Adapter prefab at " + prefabPath);
        }

        private static void CreateSelectionUIPrefab()
        {
            GameObject selectionUI = new GameObject("GameModeSelectionUI");
            var canvas = selectionUI.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            selectionUI.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            
            var component = selectionUI.AddComponent<GameModeSelectionUI>();
            
            string prefabPath = "Assets/01_Prefabs/UI/GameModeSelectionUI.prefab";
            PrefabUtility.SaveAsPrefabAsset(selectionUI, prefabPath);
            UnityEngine.Object.DestroyImmediate(selectionUI);
            Debug.Log("Created Selection UI prefab at " + prefabPath);
        }

        private static void FullSetup()
        {
            CreateGameModeConfigs();
            AddSpawnPointsToScenes();
            CreateHUDPanels();
            CreateHUDAdapterPrefab();
            CreateSelectionUIPrefab();
            Debug.Log("Full setup complete!");
        }
    }
}
