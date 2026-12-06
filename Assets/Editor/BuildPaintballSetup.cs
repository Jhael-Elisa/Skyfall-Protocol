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
        private const string ResourcesPaintballFolder = "Assets/Resources/Paintball";
        private const string DecalMaterialPath = ResourcesPaintballFolder + "/PaintDecalMaterial.mat";
        private const string SplatTexturePath = ResourcesPaintballFolder + "/DefaultPaintSplat.png";
        private const string SourceWeaponModelPath = "Assets/02_Prefabs/PaintballArm (1).obj";
        private const string SourceWeaponMaterialPath = "Assets/02_Prefabs/PaintballArm.mat";
        private const string UserWeaponPrefabFolder = "Assets/02_Prefabs/PaintBallPrefabs";
        private const string UserWeaponPrefabPath = UserWeaponPrefabFolder + "/PaintballArmWeapon.prefab";
        private const string ResourcesWeaponPrefabPath = ResourcesPaintballFolder + "/PaintballArmWeapon.prefab";
        private const string ArenaRootName = "PaintballArena";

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
            BuildSpeedballPracticeArena(scene);

            // Actualiza también BuildSurvivalScene si se vuelve a ejecutar más adelante
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[Skyfall Paintball] Mecánicas de Paintball instaladas: URP Decals activos, " +
                      "marcadora configurada en el jugador y Arena de Paintball (búnkeres + dianas) lista en " + scene.name + ".");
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
            PlaceBunker(arenaRoot.transform, terrain, "Bunker_CenterWall", PrimitiveType.Cube,
                arenaCenter - dir * 2.5f, arenaRoot.transform.rotation, new Vector3(2.8f, 1.35f, 0.65f), bunkerDark);

            PlaceBunker(arenaRoot.transform, terrain, "Bunker_Can_Left", PrimitiveType.Cylinder,
                arenaCenter + dir * 2.5f - side * 4.2f, arenaRoot.transform.rotation, new Vector3(1.5f, 1.05f, 1.5f), bunkerYellow);

            PlaceBunker(arenaRoot.transform, terrain, "Bunker_Can_Right", PrimitiveType.Cylinder,
                arenaCenter + dir * 2.5f + side * 4.2f, arenaRoot.transform.rotation, new Vector3(1.5f, 1.05f, 1.5f), bunkerBlue);

            PlaceBunker(arenaRoot.transform, terrain, "Bunker_BackWall", PrimitiveType.Cube,
                arenaCenter + dir * 11.5f, arenaRoot.transform.rotation, new Vector3(9.5f, 2.4f, 0.5f), bunkerDark);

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

            // --- Mejoras de Paintball Royale: Trampolines, Trampas Explosivas y Power-Ups ---
            Material bounceCyan = CreateSavedMaterial("BouncePadCyan", lit, new Color(0.12f, 0.92f, 0.98f, 1f), 0.8f);
            bounceCyan.EnableKeyword("_EMISSION");
            if (bounceCyan.HasProperty("_EmissionColor"))
                bounceCyan.SetColor("_EmissionColor", new Color(0.06f, 0.48f, 0.55f, 1f));

            Material trapOrange = CreateSavedMaterial("BarrelTrapOrange", lit, new Color(1.00f, 0.42f, 0.08f, 1f), 0.65f);
            Material trapBand = CreateSavedMaterial("BarrelTrapBand", lit, new Color(0.96f, 0.16f, 0.36f, 1f), 0.7f);

            // 2 Trampolines laterales para saltar por encima de los búnkeres y disparar desde el aire
            BuildBouncePad(arenaRoot.transform, terrain, "Trampolin_Izquierdo",
                arenaCenter - dir * 0.5f - side * 5.8f, arenaRoot.transform.rotation, bunkerDark, bounceCyan);
            BuildBouncePad(arenaRoot.transform, terrain, "Trampolin_Derecho",
                arenaCenter - dir * 0.5f + side * 5.8f, arenaRoot.transform.rotation, bunkerDark, bounceCyan);

            // 3 Barriles / Trampas ambientales explosivas de pintura junto a coberturas
            BuildBarrelTrap(arenaRoot.transform, terrain, "TrampaBarril_1",
                arenaCenter + dir * 3.8f - side * 2.2f, trapOrange, trapBand, new Color(1f, 0.55f, 0.10f, 1f));
            BuildBarrelTrap(arenaRoot.transform, terrain, "TrampaBarril_2",
                arenaCenter + dir * 3.8f + side * 2.2f, trapOrange, trapBand, new Color(0.96f, 0.18f, 0.48f, 1f));
            BuildBarrelTrap(arenaRoot.transform, terrain, "TrampaBarril_Centro",
                arenaCenter + dir * 8.8f, trapOrange, trapBand, new Color(0.55f, 0.96f, 0.16f, 1f));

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
                Material puMat = CreateSavedMaterial($"PowerUp_{types[i]}", lit, PaintballPowerUp.ColorFor(types[i]), 0.85f);
                puMat.EnableKeyword("_EMISSION");
                if (puMat.HasProperty("_EmissionColor"))
                    puMat.SetColor("_EmissionColor", PaintballPowerUp.ColorFor(types[i]) * 0.65f);

                BuildPowerUpNode(arenaRoot.transform, terrain, $"PowerUp_{types[i]}",
                    arenaCenter + powerOffsets[i], types[i], bunkerDark, puMat);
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

        private static void PlaceBunker(Transform parent, Terrain terrain, string name, PrimitiveType shape,
            Vector3 worldPos, Quaternion rot, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(shape);
            go.name = name;
            go.isStatic = true;
            go.transform.SetParent(parent, true);
            float groundY = SampleGround(terrain, worldPos);
            float halfHeight = shape == PrimitiveType.Cylinder ? scale.y : scale.y * 0.5f;
            go.transform.position = new Vector3(worldPos.x, groundY + halfHeight - 0.05f, worldPos.z);
            go.transform.rotation = rot;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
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

        private static void BuildBouncePad(Transform parent, Terrain terrain, string name, Vector3 worldPos,
            Quaternion rot, Material frameMat, Material membraneMat)
        {
            float groundY = SampleGround(terrain, worldPos);
            var root = new GameObject(name);
            root.transform.SetParent(parent, true);
            root.transform.position = new Vector3(worldPos.x, groundY, worldPos.z);
            root.transform.rotation = rot;

            var trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.35f, 0f);
            trigger.radius = 1.05f;

            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Frame";
            ring.transform.SetParent(root.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            ring.transform.localScale = new Vector3(2.1f, 0.12f, 2.1f);
            ring.GetComponent<MeshRenderer>().sharedMaterial = frameMat;

            GameObject membrane = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            membrane.name = "Membrane";
            Object.DestroyImmediate(membrane.GetComponent<Collider>());
            membrane.transform.SetParent(root.transform, false);
            membrane.transform.localPosition = new Vector3(0f, 0.23f, 0f);
            membrane.transform.localScale = new Vector3(1.75f, 0.06f, 1.75f);
            membrane.GetComponent<MeshRenderer>().sharedMaterial = membraneMat;

            var pad = root.AddComponent<PaintballBouncePad>();
            pad.Configure(membrane.transform, 13.2f, 3.5f);
        }

        private static void BuildBarrelTrap(Transform parent, Terrain terrain, string name, Vector3 worldPos,
            Material bodyMat, Material stripeMat, Color explosionPaintColor)
        {
            float groundY = SampleGround(terrain, worldPos);
            var root = new GameObject(name);
            root.transform.SetParent(parent, true);
            root.transform.position = new Vector3(worldPos.x, groundY, worldPos.z);

            var hitCol = root.AddComponent<CapsuleCollider>();
            hitCol.center = new Vector3(0f, 0.58f, 0f);
            hitCol.radius = 0.42f;
            hitCol.height = 1.18f;

            var visuals = new GameObject("Visuals");
            visuals.transform.SetParent(root.transform, false);

            GameObject drum = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            drum.name = "Drum";
            Object.DestroyImmediate(drum.GetComponent<Collider>());
            drum.transform.SetParent(visuals.transform, false);
            drum.transform.localPosition = new Vector3(0f, 0.56f, 0f);
            drum.transform.localScale = new Vector3(0.76f, 0.56f, 0.76f);
            drum.GetComponent<MeshRenderer>().sharedMaterial = bodyMat;

            GameObject band = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            band.name = "HazardBand";
            Object.DestroyImmediate(band.GetComponent<Collider>());
            band.transform.SetParent(visuals.transform, false);
            band.transform.localPosition = new Vector3(0f, 0.56f, 0f);
            band.transform.localScale = new Vector3(0.80f, 0.14f, 0.80f);
            band.GetComponent<MeshRenderer>().sharedMaterial = stripeMat;

            var trap = root.AddComponent<PaintballBarrelTrap>();
            trap.Configure(explosionPaintColor, visuals);
        }

        private static void BuildPowerUpNode(Transform parent, Terrain terrain, string name, Vector3 worldPos,
            PaintPowerUpType type, Material baseMat, Material orbMat)
        {
            float groundY = SampleGround(terrain, worldPos);
            var root = new GameObject(name);
            root.transform.SetParent(parent, true);
            root.transform.position = new Vector3(worldPos.x, groundY, worldPos.z);

            var trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.85f, 0f);
            trigger.radius = 0.85f;

            GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pad.name = "Pedestal";
            Object.DestroyImmediate(pad.GetComponent<Collider>());
            pad.transform.SetParent(root.transform, false);
            pad.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            pad.transform.localScale = new Vector3(0.95f, 0.05f, 0.95f);
            pad.GetComponent<MeshRenderer>().sharedMaterial = baseMat;

            PrimitiveType gemShape = type == PaintPowerUpType.GrenadePack ? PrimitiveType.Sphere : PrimitiveType.Cube;
            GameObject visual = GameObject.CreatePrimitive(gemShape);
            visual.name = "Visual";
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            visual.transform.localRotation = Quaternion.Euler(35f, 45f, 35f);
            visual.transform.localScale = Vector3.one * 0.38f;
            visual.GetComponent<MeshRenderer>().sharedMaterial = orbMat;

            var powerUp = root.AddComponent<PaintballPowerUp>();
            powerUp.Configure(type, visual.transform);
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
