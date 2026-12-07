using System.IO;
using System.Linq;
using Skyfall.Paintball;
using Skyfall.Player.Movement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Skyfall.EditorTools
{
    /// <summary>
    /// Configura automáticamente las mecánicas de Paintball en el proyecto:
    /// 1. Añade DecalRendererFeature a los UniversalRendererData (PC y Mobile) para que las manchas
    ///    se proyecten sobre terreno, rocas, árboles y búnkeres sin parpadeos.
    /// 2. Crea el material base Resources/Paintball/PaintDecalMaterial.
    /// 3. Añade PaintballShooter al jugador activo de la escena Valle del Refugio.
    /// 4. Construye una zona de práctica/arena de Paintball con búnkeres inflables ("speedball") y dianas abatibles
    ///    cerca del jugador para probar la balística y las manchas de inmediato.
    /// </summary>
    public static class BuildPaintballSetup
    {
        private const string ScenePath = "Assets/00_Scenes/Valle del Refugio.unity";
        private const string TutorialScenePath = "Assets/00_Scenes/Tutorial de Paintball.unity";
        private const string ResourcesPaintballFolder = "Assets/Resources/Paintball";
        private const string DecalMaterialPath = ResourcesPaintballFolder + "/PaintDecalMaterial.mat";
        private const string SplatTexturePath = ResourcesPaintballFolder + "/DefaultPaintSplat.png";
        private const string SourceWeaponModelPath = "Assets/02_Prefabs/PaintballArm (1).obj";
        private const string SourceWeaponMaterialPath = "Assets/02_Prefabs/PaintballArm.mat";
        private const string UserWeaponPrefabFolder = "Assets/02_Prefabs/PaintBallPrefabs";
        private const string UserWeaponPrefabPath = UserWeaponPrefabFolder + "/PaintballArmWeapon.prefab";
        private const string ResourcesWeaponPrefabPath = ResourcesPaintballFolder + "/PaintballArmWeapon.prefab";
        private const string ArenaRootName = "PaintballArena";
        private const string ObstacleRoot = "Assets/02_Prefabs/PaintBallPrefabs/Obstacles";

        private static readonly string[] RendererAssetPaths =
        {
            "Assets/Settings/PC_Renderer.asset",
            "Assets/Settings/Mobile_Renderer.asset"
        };

        [MenuItem("Skyfall/Paintball/Instalar mecánicas y arena de Paintball")]
        public static void Install()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("[Skyfall Paintball] Sal del modo Play antes de ejecutar el instalador.");
                return;
            }

            EnsureFolder("Assets/Resources");
            EnsureFolder(ResourcesPaintballFolder);
            EnsureFolder(UserWeaponPrefabFolder);

            bool decalFeatureReady = ConfigureUrpDecalRenderers();
            EnsureDecalResources(decalFeatureReady);
            GameObject weaponPrefab = EnsureWeaponPrefab();

            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath && File.Exists(ScenePath))
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            SetupPlayersInScene(scene, weaponPrefab);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Scene tutorialScene = EditorSceneManager.OpenScene(TutorialScenePath, OpenSceneMode.Single);
            SetupPlayersInScene(tutorialScene, weaponPrefab);
            if (!tutorialScene.GetRootGameObjects().Any(root => root.name == ArenaRootName))
                BuildSpeedballPracticeArena(tutorialScene);
            EditorSceneManager.MarkSceneDirty(tutorialScene);
            EditorSceneManager.SaveScene(tutorialScene);
            AssetDatabase.SaveAssets();

            Debug.Log("[Skyfall Paintball] Mecánicas de Paintball instaladas: URP Decals activos, " +
                      "marcadora configurada en el jugador y Arena de Paintball (búnkeres + dianas) lista en " + tutorialScene.name + ".");
        }

        private static bool ConfigureUrpDecalRenderers()
        {
            bool anyConfigured = false;

            foreach (string path in RendererAssetPaths)
            {
                var rendererData = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(path);
                if (rendererData == null) continue;

                bool alreadyHasDecal = rendererData.rendererFeatures != null &&
                                       rendererData.rendererFeatures.Any(f => f != null && f.GetType().Name.Contains("DecalRendererFeature"));

                if (!alreadyHasDecal)
                {
                    var decalFeature = ScriptableObject.CreateInstance<DecalRendererFeature>();
                    decalFeature.name = "DecalRendererFeature";
                    decalFeature.SetActive(true);

                    AssetDatabase.AddObjectToAsset(decalFeature, rendererData);

                    var so = new SerializedObject(rendererData);
                    SerializedProperty featuresProp = so.FindProperty("m_RendererFeatures");
                    SerializedProperty mapProp = so.FindProperty("m_RendererFeatureMap");

                    int idx = featuresProp.arraySize;
                    featuresProp.InsertArrayElementAtIndex(idx);
                    featuresProp.GetArrayElementAtIndex(idx).objectReferenceValue = decalFeature;

                    if (mapProp != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(decalFeature, out _, out long localId))
                    {
                        mapProp.InsertArrayElementAtIndex(mapProp.arraySize);
                        mapProp.GetArrayElementAtIndex(mapProp.arraySize - 1).longValue = localId;
                    }

                    so.ApplyModifiedPropertiesWithoutUndo();
                    rendererData.SetDirty();
                    EditorUtility.SetDirty(decalFeature);
                    EditorUtility.SetDirty(rendererData);
                }

                anyConfigured = true;
            }

            AssetDatabase.SaveAssets();
            return anyConfigured;
        }

        private static void EnsureDecalResources(bool decalFeatureReady)
        {
            if (!File.Exists(SplatTexturePath))
            {
                Texture2D splat = PaintSplatManager.GenerateSplatTexture(256, 2026);
                byte[] png = splat.EncodeToPNG();
                File.WriteAllBytes(SplatTexturePath, png);
                Object.DestroyImmediate(splat);
                AssetDatabase.ImportAsset(SplatTexturePath, ImportAssetOptions.ForceSynchronousImport);

                var importer = AssetImporter.GetAtPath(SplatTexturePath) as TextureImporter;
                if (importer != null)
                {
                    importer.alphaIsTransparency = true;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.SaveAndReimport();
                }
            }

            if (!decalFeatureReady) return;

            Shader decalShader = Shader.Find("Shader Graphs/Decal") ??
                                 Shader.Find("Universal Render Pipeline/Decal");
            if (decalShader == null)
            {
                // Si la versión concreta de URP usa otro nombre de shader, dejamos que PaintSplatManager use su fallback limpio.
                if (AssetDatabase.LoadAssetAtPath<Material>(DecalMaterialPath) != null)
                    AssetDatabase.DeleteAsset(DecalMaterialPath);
                return;
            }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(DecalMaterialPath);
            if (mat == null)
            {
                mat = new Material(decalShader) { name = "PaintDecalMaterial" };
                AssetDatabase.CreateAsset(mat, DecalMaterialPath);
            }
            else if (mat.shader != decalShader)
            {
                mat.shader = decalShader;
            }

            var defaultTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SplatTexturePath);
            if (defaultTex != null)
            {
                if (mat.HasProperty("Base_Map")) mat.SetTexture("Base_Map", defaultTex);
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", defaultTex);
            }

            EditorUtility.SetDirty(mat);
        }

        private static GameObject EnsureWeaponPrefab()
        {
            var sourceModel = AssetDatabase.LoadAssetAtPath<GameObject>(SourceWeaponModelPath);
            if (sourceModel == null)
            {
                Debug.LogWarning("[Skyfall Paintball] No se encontró el modelo " + SourceWeaponModelPath);
                return null;
            }

            // Ajustamos el material PBR de PaintballArm para que no se vea quemado/espejo puro en URP
            var weaponMat = AssetDatabase.LoadAssetAtPath<Material>(SourceWeaponMaterialPath);
            if (weaponMat != null)
            {
                var baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/02_Prefabs/PaintballArm_baseColor.png");
                var normalMap = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/02_Prefabs/PaintballArm_normal.png");
                var metallicMap = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/02_Prefabs/PaintballArm_metallic.png");

                if (baseMap != null && weaponMat.HasProperty("_BaseMap")) weaponMat.SetTexture("_BaseMap", baseMap);
                if (normalMap != null && weaponMat.HasProperty("_BumpMap"))
                {
                    weaponMat.SetTexture("_BumpMap", normalMap);
                    weaponMat.EnableKeyword("_NORMALMAP");
                }
                if (metallicMap != null && weaponMat.HasProperty("_MetallicGlossMap"))
                {
                    weaponMat.SetTexture("_MetallicGlossMap", metallicMap);
                    weaponMat.EnableKeyword("_METALLICSPECGLOSSMAP");
                }
                if (weaponMat.HasProperty("_Smoothness")) weaponMat.SetFloat("_Smoothness", 0.52f);
                if (weaponMat.HasProperty("_Metallic")) weaponMat.SetFloat("_Metallic", 0.65f);
                EditorUtility.SetDirty(weaponMat);
            }

            var root = new GameObject("PaintballArmWeapon");

            // El .obj tiene el cañón apuntando en +X (minX=-0.44 a maxX=+0.60, largo ~1.04m) y la base en Y=0.
            // Con rotación Y=-90° pasa a apuntar exactamente hacia +Z (forward de Unity), escalado a ~0.58m reales
            // y centrado en la empuñadura.
            const float scale = 0.56f;
            var modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(sourceModel);
            modelInstance.name = "PaintballMarker_Mesh";
            modelInstance.transform.SetParent(root.transform, false);
            modelInstance.transform.localScale = Vector3.one * scale;
            modelInstance.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            modelInstance.transform.localPosition = new Vector3(0f, -0.20f, 0.02f);

            foreach (Renderer r in modelInstance.GetComponentsInChildren<Renderer>(true))
            {
                r.gameObject.name = "PaintballMarker_" + r.gameObject.name;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (weaponMat != null) r.sharedMaterial = weaponMat;
            }

            // Indicador luminoso sutil del color de pintura activo en la parte trasera/superior del hopper
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material podMat = CreateSavedMaterial("WeaponColorPod", lit, PaintSplatManager.Palette[0], 0.85f);
            podMat.EnableKeyword("_EMISSION");

            GameObject colorPod = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            colorPod.name = "PaintballMarkerColorPod";
            Object.DestroyImmediate(colorPod.GetComponent<Collider>());
            colorPod.transform.SetParent(root.transform, false);
            colorPod.transform.localPosition = new Vector3(0f, 0.21f, -0.02f);
            colorPod.transform.localScale = new Vector3(0.036f, 0.024f, 0.055f);
            var podRenderer = colorPod.GetComponent<MeshRenderer>();
            podRenderer.sharedMaterial = podMat;
            podRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Boca del cañón alineada con el extremo frontal del .obj (X=+0.60 -> Z = 0.02 + 0.60 * 0.56 = 0.356)
            var muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(root.transform, false);
            muzzle.transform.localPosition = new Vector3(0f, 0.052f, 0.37f);

            PrefabUtility.SaveAsPrefabAsset(root, UserWeaponPrefabPath);
            GameObject resourcesPrefab = PrefabUtility.SaveAsPrefabAsset(root, ResourcesWeaponPrefabPath);
            Object.DestroyImmediate(root);

            return resourcesPrefab;
        }

        private static void SetupPlayersInScene(Scene scene, GameObject weaponPrefab)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (PlayerMotor motor in root.GetComponentsInChildren<PlayerMotor>(true))
                {
                    GameObject player = motor.gameObject;
                    bool isPrefab = PrefabUtility.IsPartOfPrefabInstance(player);
                    var shooter = player.GetComponent<PaintballShooter>();
                    if (shooter == null)
                        shooter = player.AddComponent<PaintballShooter>();

                    if (weaponPrefab != null)
                    {
                        var so = new SerializedObject(shooter);
                        SerializedProperty prop = so.FindProperty("weaponModelPrefab");
                        if (prop != null)
                        {
                            prop.objectReferenceValue = weaponPrefab;
                            so.ApplyModifiedPropertiesWithoutUndo();
                        }
                    }

                    if (isPrefab)
                        PrefabUtility.RecordPrefabInstancePropertyModifications(player);
                    EditorUtility.SetDirty(player);
                }
            }
        }

        private static void BuildSpeedballPracticeArena(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == ArenaRootName)
                    Object.DestroyImmediate(root);
            }

            PlayerMotor activePlayer = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (!root.activeInHierarchy) continue;
                activePlayer = root.GetComponentInChildren<PlayerMotor>(false);
                if (activePlayer != null) break;
            }

            if (activePlayer == null) return;

            Terrain terrain = FindTerrain(scene);
            Vector3 playerPos = activePlayer.transform.position;
            Vector3 forward = activePlayer.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

            Vector3 arenaCenter = FindArenaCenter(terrain, playerPos, forward);

            var arenaRoot = new GameObject(ArenaRootName);
            SceneManager.MoveGameObjectToScene(arenaRoot, scene);
            arenaRoot.transform.position = arenaCenter;
            arenaRoot.transform.rotation = Quaternion.LookRotation((arenaCenter - playerPos).normalized, Vector3.up);

            Vector3 dir = arenaRoot.transform.forward;
            Vector3 side = arenaRoot.transform.right;

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material bunkerYellow = CreateSavedMaterial("BunkerYellow", lit, new Color(0.95f, 0.76f, 0.14f, 1f), 0.55f);
            Material bunkerBlue = CreateSavedMaterial("BunkerBlue", lit, new Color(0.14f, 0.44f, 0.85f, 1f), 0.55f);
            Material bunkerDark = CreateSavedMaterial("BunkerDark", lit, new Color(0.16f, 0.19f, 0.23f, 1f), 0.4f);
            Material targetWhite = CreateSavedMaterial("TargetWhite", lit, new Color(0.95f, 0.96f, 0.98f, 1f), 0.5f);

            // Búnkeres inflables clásicos de Speedball / N.E.R.P. (cilindros "cans", pirámides "doritos" y muros bajos)
            PlaceBunker(arenaRoot.transform, terrain, "Bunker_CenterWall", "InflableTrapezoide",
                arenaCenter - dir * 2.5f, arenaRoot.transform.rotation, new Vector3(2.8f, 1.35f, 0.65f));

            PlaceBunker(arenaRoot.transform, terrain, "Bunker_Can_Left", "InflableCilindro",
                arenaCenter + dir * 2.5f - side * 4.2f, arenaRoot.transform.rotation, new Vector3(1.5f, 2.1f, 1.5f));

            PlaceBunker(arenaRoot.transform, terrain, "Bunker_Can_Right", "InflableTriangulo",
                arenaCenter + dir * 2.5f + side * 4.2f, arenaRoot.transform.rotation, new Vector3(1.5f, 2.1f, 1.5f));

            PlaceBunker(arenaRoot.transform, terrain, "Bunker_BackWall", "InflableTrapezoide",
                arenaCenter + dir * 11.5f, arenaRoot.transform.rotation, new Vector3(9.5f, 2.4f, 0.5f));

            // 5 dianas abatibles de práctica (3 estáticas + 2 móviles)
            float[] offsetsX = { -3.4f, -1.7f, 0f, 1.7f, 3.4f };
            float[] offsetsZ = { 5.2f, 7.6f, 6.2f, 7.6f, 5.2f };
            for (int i = 0; i < offsetsX.Length; i++)
            {
                Vector3 pos = arenaCenter + dir * offsetsZ[i] + side * offsetsX[i];
                pos.y = SampleGround(terrain, pos);
                bool moving = i == 1 || i == 3;
                BuildTargetStand(arenaRoot.transform, $"Diana_{i + 1}", pos, arenaRoot.transform.rotation,
                    bunkerDark, targetWhite, moving);
            }

            // --- Mejoras de Paintball Royale: Prefabs importados en Assets/02_Prefabs/PaintBallPrefabs/PowerUps ---
            const string powerUpsRoot = "Assets/02_Prefabs/PaintBallPrefabs/PowerUps";

            GameObject bouncePrefab = EnsureBouncePadPrefab(
                $"{powerUpsRoot}/TrampolinDeImpulso", "TrampolinDeImpulso.obj", "TrampolinDeImpulso.prefab");

            GameObject barrelPrefab = EnsureBarrelTrapPrefab(
                $"{powerUpsRoot}/Barril", "Barril.obj", "BarrilExplosivo.prefab");

            var powerUpPrefabs = new System.Collections.Generic.Dictionary<PaintPowerUpType, GameObject>
            {
                [PaintPowerUpType.SpeedBoost] = EnsurePowerUpPrefab(
                    $"{powerUpsRoot}/Turbo de Velocidad", "TurboVelocidad.obj", "TurboVelocidad.prefab", PaintPowerUpType.SpeedBoost, bunkerDark),
                [PaintPowerUpType.RapidFire] = EnsurePowerUpPrefab(
                    $"{powerUpsRoot}/Ráfaga Infinita", "RafagaInfinita.obj", "RafagaInfinita.prefab", PaintPowerUpType.RapidFire, bunkerDark),
                [PaintPowerUpType.GrenadePack] = EnsurePowerUpPrefab(
                    $"{powerUpsRoot}/Pack de Granadas", "PackDeGranadas.obj", "PackDeGranadas.prefab", PaintPowerUpType.GrenadePack, bunkerDark),
                [PaintPowerUpType.PaintShield] = EnsurePowerUpPrefab(
                    $"{powerUpsRoot}/EscudoDePintura", "EscudoDePintura.obj", "EscudoDePintura.prefab", PaintPowerUpType.PaintShield, bunkerDark)
            };

            // 2 Trampolines laterales para saltar por encima de los búnkeres y disparar desde el aire
            SpawnArenaPrefab(arenaRoot.transform, scene, terrain, bouncePrefab, "Trampolin_Izquierdo",
                arenaCenter - dir * 0.5f - side * 5.8f, arenaRoot.transform.rotation);
            SpawnArenaPrefab(arenaRoot.transform, scene, terrain, bouncePrefab, "Trampolin_Derecho",
                arenaCenter - dir * 0.5f + side * 5.8f, arenaRoot.transform.rotation);

            // 3 Barriles / Trampas ambientales explosivas de pintura junto a coberturas
            SpawnBarrelInstance(arenaRoot.transform, scene, terrain, barrelPrefab, "TrampaBarril_1",
                arenaCenter + dir * 3.8f - side * 2.2f, new Color(1f, 0.55f, 0.10f, 1f));
            SpawnBarrelInstance(arenaRoot.transform, scene, terrain, barrelPrefab, "TrampaBarril_2",
                arenaCenter + dir * 3.8f + side * 2.2f, new Color(0.96f, 0.18f, 0.48f, 1f));
            SpawnBarrelInstance(arenaRoot.transform, scene, terrain, barrelPrefab, "TrampaBarril_Centro",
                arenaCenter + dir * 8.8f, new Color(0.55f, 0.96f, 0.16f, 1f));

            // 4 Estaciones de Power-Ups con reaparición (Turbo, Ráfaga, Granadas y Escudo)
            PaintPowerUpType[] types =
            {
                PaintPowerUpType.SpeedBoost,
                PaintPowerUpType.RapidFire,
                PaintPowerUpType.GrenadePack,
                PaintPowerUpType.PaintShield
            };
            Vector3[] powerOffsets =
            {
                -dir * 5.2f - side * 3.2f,
                -dir * 5.2f + side * 3.2f,
                 dir * 0.6f - side * 2.1f,
                 dir * 0.6f + side * 2.1f
            };
            for (int i = 0; i < types.Length; i++)
            {
                if (powerUpPrefabs.TryGetValue(types[i], out GameObject puPrefab) && puPrefab != null)
                {
                    SpawnArenaPrefab(arenaRoot.transform, scene, terrain, puPrefab, $"PowerUp_{types[i]}",
                        arenaCenter + powerOffsets[i], arenaRoot.transform.rotation);
                }
            }

            // Si el usuario también arrastró manualmente los .obj crudos a la escena, los sustituimos en su misma posición
            // por su Prefab funcional completo (con colliders sólidos, texturas URP y script activo).
            UpgradeRawSceneObjects(scene, powerUpsRoot, bouncePrefab, barrelPrefab, powerUpPrefabs);
        }

        private static void UpgradeRawSceneObjects(
            Scene scene,
            string powerUpsRoot,
            GameObject bouncePrefab,
            GameObject barrelPrefab,
            System.Collections.Generic.Dictionary<PaintPowerUpType, GameObject> powerUpPrefabs)
        {
            var mapping = new System.Collections.Generic.Dictionary<string, GameObject>(System.StringComparer.OrdinalIgnoreCase)
            {
                [$"{powerUpsRoot}/Barril/Barril.obj"] = barrelPrefab,
                [$"{powerUpsRoot}/TrampolinDeImpulso/TrampolinDeImpulso.obj"] = bouncePrefab,
                [$"{powerUpsRoot}/Turbo de Velocidad/TurboVelocidad.obj"] = powerUpPrefabs[PaintPowerUpType.SpeedBoost],
                [$"{powerUpsRoot}/Ráfaga Infinita/RafagaInfinita.obj"] = powerUpPrefabs[PaintPowerUpType.RapidFire],
                [$"{powerUpsRoot}/Pack de Granadas/PackDeGranadas.obj"] = powerUpPrefabs[PaintPowerUpType.GrenadePack],
                [$"{powerUpsRoot}/EscudoDePintura/EscudoDePintura.obj"] = powerUpPrefabs[PaintPowerUpType.PaintShield]
            };

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root == null || root.name == ArenaRootName) continue;

                // Limpia un posible objeto vacío temporal sin hijos con malla
                if (root.name == "TrampolinDeImpulso" && root.GetComponentInChildren<Renderer>(true) == null)
                {
                    Object.DestroyImmediate(root);
                    continue;
                }

                string srcPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root);
                if (string.IsNullOrEmpty(srcPath)) continue;

                if (mapping.TryGetValue(srcPath, out GameObject targetPrefab) && targetPrefab != null)
                {
                    Vector3 pos = root.transform.position;
                    Quaternion rot = root.transform.rotation;
                    Transform parent = root.transform.parent;
                    string originalName = root.name;

                    Object.DestroyImmediate(root);

                    var upgraded = (GameObject)PrefabUtility.InstantiatePrefab(targetPrefab, scene);
                    upgraded.name = originalName;
                    upgraded.transform.SetParent(parent, true);
                    upgraded.transform.SetPositionAndRotation(pos, rot);
                }
            }
        }

        private static Vector3 FindArenaCenter(Terrain terrain, Vector3 playerPos, Vector3 preferredDir)
        {
            for (int i = 0; i < 12; i++)
            {
                float angle = i * 30f * Mathf.Deg2Rad;
                Vector3 candidateDir = Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 0f) * preferredDir;
                Vector3 candidate = playerPos + candidateDir * 14f;
                float y = SampleGround(terrain, candidate);
                if (Mathf.Abs(y - playerPos.y) <= 3.5f)
                {
                    candidate.y = y;
                    return candidate;
                }
            }

            Vector3 fallback = playerPos + preferredDir * 12f;
            fallback.y = SampleGround(terrain, fallback);
            return fallback;
        }

        private static void PlaceBunker(Transform parent, Terrain terrain, string name, string modelName,
            Vector3 worldPos, Quaternion rot, Vector3 size)
        {
            GameObject go = new GameObject(name);
            go.name = name;
            go.isStatic = true;
            go.transform.SetParent(parent, true);
            float groundY = SampleGround(terrain, worldPos);
            go.transform.position = new Vector3(worldPos.x, groundY, worldPos.z);
            go.transform.rotation = rot;
            AddInflatable(go, modelName, size);
        }

        private static void AddInflatable(GameObject root, string modelName, Vector3 size)
        {
            string folder = ObstacleRoot + "/" + modelName;
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "/" + modelName + ".obj");
            if (source == null)
            {
                Debug.LogError("[Skyfall Paintball] Falta el inflable: " + modelName);
                return;
            }

            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(source);
            visual.name = modelName;
            visual.transform.SetParent(root.transform, false);
            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;

            Material material = EnsureFolderPbrMaterial(folder, modelName + "_Mat");
            foreach (Renderer renderer in renderers) renderer.sharedMaterial = material;

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            Vector3 dimensions = bounds.size;
            Vector3 fit = new Vector3(size.x / Mathf.Max(dimensions.x, 0.001f),
                size.y / Mathf.Max(dimensions.y, 0.001f),
                size.z / Mathf.Max(dimensions.z, 0.001f));
            visual.transform.localScale = fit;
            // Renderer.bounds está en coordenadas globales; primero hay que restar
            // la posición del modelo para obtener el desplazamiento local.
            Vector3 modelOrigin = visual.transform.position;
            visual.transform.localPosition = new Vector3(
                -(bounds.center.x - modelOrigin.x) * fit.x,
                -(bounds.min.y - modelOrigin.y) * fit.y - 0.05f,
                -(bounds.center.z - modelOrigin.z) * fit.z);

            foreach (MeshFilter filter in visual.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null || filter.GetComponent<MeshCollider>() != null) continue;
                var collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
                collider.convex = false;
            }
            visual.isStatic = true;
        }

        [MenuItem("Skyfall/Paintball/Reemplazar obstáculos con inflables")]
        public static void ReplaceArenaObstacles()
        {
            Scene scene = EditorSceneManager.OpenScene(TutorialScenePath, OpenSceneMode.Single);
            string[] names = { "Bunker_CenterWall", "Bunker_Can_Left", "Bunker_Can_Right", "Bunker_BackWall" };
            string[] models = { "InflableTrapezoide", "InflableCilindro", "InflableTriangulo", "InflableTrapezoide" };
            Vector3[] sizes = {
                new Vector3(2.8f, 1.35f, 0.65f), new Vector3(1.5f, 2.1f, 1.5f),
                new Vector3(1.5f, 2.1f, 1.5f), new Vector3(9.5f, 2.4f, 0.5f)
            };
            for (int i = 0; i < names.Length; i++)
            {
                GameObject old = GameObject.Find(names[i]);
                if (old == null) continue;
                Transform parent = old.transform.parent;
                Vector3 position = old.transform.position;
                position.y -= sizes[i].y * 0.5f - 0.05f;
                Quaternion rotation = old.transform.rotation;
                Object.DestroyImmediate(old);
                GameObject replacement = new GameObject(names[i]);
                replacement.transform.SetParent(parent, true);
                replacement.transform.SetPositionAndRotation(position, rotation);
                replacement.isStatic = true;
                AddInflatable(replacement, models[i], sizes[i]);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        private static void BuildTargetStand(Transform parent, string name, Vector3 groundPos, Quaternion facing,
            Material frameMat, Material plateMat, bool moving)
        {
            var stand = new GameObject(name);
            stand.transform.SetParent(parent, true);
            stand.transform.position = groundPos;
            stand.transform.rotation = facing;

            GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            post.name = "Base";
            post.transform.SetParent(stand.transform, false);
            post.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            post.transform.localScale = new Vector3(0.32f, 0.9f, 0.32f);
            post.GetComponent<MeshRenderer>().sharedMaterial = frameMat;

            var pivot = new GameObject("Pivot");
            pivot.transform.SetParent(stand.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 0.92f, 0f);

            GameObject plate = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            plate.name = "Plate";
            plate.transform.SetParent(pivot.transform, false);
            plate.transform.localPosition = new Vector3(0f, 0.46f, 0f);
            plate.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            plate.transform.localScale = new Vector3(0.82f, 0.05f, 0.82f);
            var plateRenderer = plate.GetComponent<MeshRenderer>();
            plateRenderer.sharedMaterial = plateMat;

            var target = stand.AddComponent<PaintballTarget>();
            target.Configure(pivot.transform, plateRenderer, moving);
        }

        private static Material EnsureFolderPbrMaterial(string folderPath, string matName)
        {
            string normalPath = $"{folderPath}/texture_pbr_20250901_normal.png";
            var normalImporter = AssetImporter.GetAtPath(normalPath) as TextureImporter;
            if (normalImporter != null && normalImporter.textureType != TextureImporterType.NormalMap)
            {
                normalImporter.textureType = TextureImporterType.NormalMap;
                normalImporter.SaveAndReimport();
            }

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            string matPath = $"{folderPath}/{matName}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(lit) { name = matName, enableInstancing = true };
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != lit)
            {
                mat.shader = lit;
            }

            var baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folderPath}/texture_pbr_20250901.png");
            var normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            var metallicTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folderPath}/texture_pbr_20250901_metallic.png");

            if (baseTex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", baseTex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", baseTex);
            }
            if (normalTex != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normalTex);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (metallicTex != null && mat.HasProperty("_MetallicGlossMap"))
            {
                mat.SetTexture("_MetallicGlossMap", metallicTex);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.55f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.55f);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject InstantiateModelWithMaterial(string folderPath, string objFileName, string matName,
            Transform parent, float uniformScale, Vector3 localOffset)
        {
            string modelPath = $"{folderPath}/{objFileName}";
            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (modelAsset == null)
            {
                Debug.LogWarning("[Skyfall Paintball] No se encontró el modelo: " + modelPath);
                return null;
            }

            Material mat = EnsureFolderPbrMaterial(folderPath, matName);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            instance.name = "ModelVisual";
            instance.transform.SetParent(parent, false);
            instance.transform.localScale = Vector3.one * uniformScale;
            instance.transform.localPosition = localOffset;
            instance.transform.localRotation = Quaternion.identity;

            foreach (Renderer r in instance.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterial = mat;

            return instance;
        }

        private static GameObject EnsureBouncePadPrefab(string folderPath, string objFile, string prefabFile)
        {
            var root = new GameObject("TrampolinDeImpulso");

            // El modelo original mide ~3.0m x 2.45m; a escala 0.72 queda en ~2.18m de ancho con plataforma pisable de ~0.26m
            GameObject model = InstantiateModelWithMaterial(folderPath, objFile, "TrampolinMat",
                root.transform, 0.72f, new Vector3(0.02f, 0f, -0.30f));

            // 1. Colliders sólidos compuestos (plataforma pisable baja + respaldo trasero alto para que no se pueda atravesar)
            var basePlatformCol = root.AddComponent<BoxCollider>();
            basePlatformCol.isTrigger = false;
            basePlatformCol.center = new Vector3(0f, 0.13f, 0.10f);
            basePlatformCol.size = new Vector3(2.15f, 0.26f, 2.05f);

            var backWallCol = root.AddComponent<BoxCollider>();
            backWallCol.isTrigger = false;
            backWallCol.center = new Vector3(0.18f, 0.90f, -0.72f);
            backWallCol.size = new Vector3(1.35f, 1.75f, 0.36f);

            // 2. Trigger de impulso sobre la plataforma central
            var trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.45f, 0.14f);
            trigger.radius = 1.15f;

            var pad = root.AddComponent<PaintballBouncePad>();
            pad.Configure(model != null ? model.transform : null, 15.5f, 5.2f);

            string prefabPath = $"{folderPath}/{prefabFile}";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject EnsureBarrelTrapPrefab(string folderPath, string objFile, string prefabFile)
        {
            var root = new GameObject("BarrilExplosivo");

            var visuals = new GameObject("Visuals");
            visuals.transform.SetParent(root.transform, false);

            // Barril.obj tiene altura 1.767m y centro (-0.088, 0.884, 0.015). A escala 0.72 mide ~1.27m de alto
            InstantiateModelWithMaterial(folderPath, objFile, "BarrilMat",
                visuals.transform, 0.72f, new Vector3(0.063f, 0f, -0.01f));

            // Collider sólido (CapsuleCollider no-trigger): impide traspasar el barril a pie y recibe disparos de pintura
            var solidCol = root.AddComponent<CapsuleCollider>();
            solidCol.isTrigger = false;
            solidCol.center = new Vector3(0f, 0.64f, 0f);
            solidCol.radius = 0.50f;
            solidCol.height = 1.28f;

            var trap = root.AddComponent<PaintballBarrelTrap>();
            trap.Configure(new Color(1f, 0.55f, 0.12f, 1f), visuals);

            string prefabPath = $"{folderPath}/{prefabFile}";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject EnsurePowerUpPrefab(string folderPath, string objFile, string prefabFile,
            PaintPowerUpType type, Material pedestalMat)
        {
            string baseName = Path.GetFileNameWithoutExtension(prefabFile);
            var root = new GameObject(baseName);

            // Pedestal sólido en el suelo (no traspasable lateralmente, escalable)
            GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pad.name = "Pedestal";
            Object.DestroyImmediate(pad.GetComponent<Collider>());
            pad.transform.SetParent(root.transform, false);
            pad.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            pad.transform.localScale = new Vector3(0.95f, 0.05f, 0.95f);
            pad.GetComponent<MeshRenderer>().sharedMaterial = pedestalMat;

            var visualPivot = new GameObject("Visual");
            visualPivot.transform.SetParent(root.transform, false);
            visualPivot.transform.localPosition = new Vector3(0f, 0.38f, 0f);

            // Modelos miden entre 0.58m y 0.94m; a escala 0.78 lucen con presencia clara y proporcionada
            GameObject model = InstantiateModelWithMaterial(folderPath, objFile, baseName + "_Mat",
                visualPivot.transform, 0.78f, Vector3.zero);

            // Collider sólido en el propio modelo para que no se pueda traspasar (y se apaga al recogerlo hasta que reaparece)
            var solidBody = visualPivot.AddComponent<BoxCollider>();
            solidBody.isTrigger = false;
            if (model != null)
            {
                MeshFilter mf = model.GetComponentInChildren<MeshFilter>(true);
                if (mf != null && mf.sharedMesh != null)
                {
                    Bounds b = mf.sharedMesh.bounds;
                    solidBody.center = b.center * 0.78f;
                    solidBody.size = b.size * 0.78f;
                }
            }
            else
            {
                solidBody.center = new Vector3(0f, 0.35f, 0f);
                solidBody.size = new Vector3(0.65f, 0.65f, 0.65f);
            }

            // Trigger ligeramente más amplio alrededor del modelo para recoger el Power-Up al tocarlo
            var pickupTrigger = root.AddComponent<SphereCollider>();
            pickupTrigger.isTrigger = true;
            pickupTrigger.center = new Vector3(0f, 0.72f, 0f);
            pickupTrigger.radius = 0.95f;

            var powerUp = root.AddComponent<PaintballPowerUp>();
            powerUp.Configure(type, visualPivot.transform);

            string prefabPath = $"{folderPath}/{prefabFile}";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject SpawnArenaPrefab(Transform parent, Scene scene, Terrain terrain, GameObject prefab,
            string instanceName, Vector3 worldPos, Quaternion rot)
        {
            if (prefab == null) return null;
            float groundY = SampleGround(terrain, worldPos);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = instanceName;
            instance.transform.SetParent(parent, true);
            instance.transform.position = new Vector3(worldPos.x, groundY, worldPos.z);
            instance.transform.rotation = rot;
            return instance;
        }

        private static void SpawnBarrelInstance(Transform parent, Scene scene, Terrain terrain, GameObject prefab,
            string instanceName, Vector3 worldPos, Color splashColor)
        {
            GameObject instance = SpawnArenaPrefab(parent, scene, terrain, prefab, instanceName, worldPos, Quaternion.identity);
            if (instance == null) return;

            var trap = instance.GetComponent<PaintballBarrelTrap>();
            if (trap != null)
            {
                Transform vis = instance.transform.Find("Visuals");
                trap.Configure(splashColor, vis != null ? vis.gameObject : null);
                EditorUtility.SetDirty(trap);
            }
        }

        private static Material CreateSavedMaterial(string matName, Shader shader, Color color, float smoothness)
        {
            string path = $"{ResourcesPaintballFolder}/{matName}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = matName, enableInstancing = true };
                AssetDatabase.CreateAsset(mat, path);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Terrain FindTerrain(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Terrain t = root.GetComponentInChildren<Terrain>(true);
                if (t != null) return t;
            }
            return Terrain.activeTerrain;
        }

        private static float SampleGround(Terrain terrain, Vector3 pos)
        {
            if (terrain != null && terrain.terrainData != null)
            {
                Vector3 origin = terrain.transform.position;
                Vector3 size = terrain.terrainData.size;
                if (pos.x >= origin.x && pos.x <= origin.x + size.x &&
                    pos.z >= origin.z && pos.z <= origin.z + size.z)
                {
                    return origin.y + terrain.SampleHeight(pos);
                }
            }

            if (Physics.Raycast(pos + Vector3.up * 80f, Vector3.down, out RaycastHit hit, 200f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point.y;

            return pos.y;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string folder = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(folder))
            {
                EnsureFolder(parent);
                AssetDatabase.CreateFolder(parent, folder);
            }
        }
    }
}
