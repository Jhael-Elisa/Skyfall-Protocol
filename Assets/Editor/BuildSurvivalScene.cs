using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Skyfall.Interaction;
using Skyfall.Paintball;
using Skyfall.Player.Movement;
using Skyfall.Survival;
using Skyfall.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Skyfall.EditorTools
{
    /// <summary>
    /// Prepara el bucle de supervivencia en el Valle del Refugio: crea los objetos del catálogo,
    /// añade inventario y estadísticas al jugador, reparte nodos recolectables con reaparición y
    /// deja el menú y las Build Settings apuntando a esta escena.
    /// Es idempotente: vuelve a generar los recursos desde cero cada vez que se ejecuta.
    /// </summary>
    public static class BuildSurvivalScene
    {
        private const string ScenePath = "Assets/00_Scenes/Valle del Refugio.unity";
        private const string SceneName = "Valle del Refugio";
        private const string MainMenuPath = "Assets/00_Scenes/MainMenu.unity";
        private const string ItemsFolder = "Assets/Resources/Items";
        private const string PrefabsFolder = "Assets/02_Prefabs/Recursos";
        private const string MaterialsFolder = "Assets/05_ScriptableObjects/Supervivencia";
        private const string ResourcesRootName = "Recursos";

        private const float MaxGroundGrade = 0.16f;
        private const float GroundProbeRadius = 3f;
        private const float TerrainMargin = 30f;
        private const float NodeSpacing = 3.2f;

        private sealed class ItemSpec
        {
            public readonly string Id;
            public readonly string AssetName;
            public readonly string DisplayName;
            public readonly ItemCategory Category;
            public readonly string Description;
            public readonly int MaxStack;
            public readonly float Hunger;
            public readonly float Thirst;
            public readonly float Health;
            public readonly string Hex;

            public ItemSpec(string id, string assetName, string displayName, ItemCategory category,
                string description, int maxStack, float hunger, float thirst, float health, string hex)
            {
                Id = id;
                AssetName = assetName;
                DisplayName = displayName;
                Category = category;
                Description = description;
                MaxStack = maxStack;
                Hunger = hunger;
                Thirst = thirst;
                Health = health;
                Hex = hex;
            }
        }

        private sealed class NodeSpec
        {
            public readonly string ItemId;
            public readonly string PrefabKey;
            public readonly string TemplateName;
            public readonly int Count;
            public readonly float Scale;
            public readonly bool TintBerry;

            public NodeSpec(string itemId, string prefabKey, string templateName, int count, float scale,
                bool tintBerry = false)
            {
                ItemId = itemId;
                PrefabKey = prefabKey;
                TemplateName = templateName;
                Count = count;
                Scale = scale;
                TintBerry = tintBerry;
            }
        }

        private static readonly ItemSpec[] Items =
        {
            new ItemSpec("madera", "Madera", "Madera", ItemCategory.Material,
                "Troncos secos para construir y encender fuego.", 30, 0f, 0f, 0f, "#A9793F"),
            new ItemSpec("piedra", "Piedra", "Piedra", ItemCategory.Material,
                "Piedra suelta para herramientas y refugios.", 30, 0f, 0f, 0f, "#9AA5AD"),
            new ItemSpec("manzana", "Manzana", "Manzana", ItemCategory.Food,
                "Fruta fresca del valle. Calma el hambre y algo la sed.", 12, 18f, 6f, 0f, "#D8514A"),
            new ItemSpec("seta", "Seta", "Seta", ItemCategory.Food,
                "Seta comestible. Nutritiva y ligeramente curativa.", 12, 10f, 4f, 2f, "#C9A46B"),
            new ItemSpec("baya", "BayaRocio", "Baya de rocío", ItemCategory.Food,
                "Bayas jugosas cubiertas de rocío. Quitan la sed.", 15, 5f, 16f, 2f, "#5FE7E0")
        };

        private static readonly NodeSpec[] Nodes =
        {
            new NodeSpec("madera", "Madera", "Pickup_Madera", 16, 1f),
            new NodeSpec("piedra", "Piedra", "Pickup_Piedra", 14, 1f),
            new NodeSpec("manzana", "Manzana", "Pickup_Manzana", 10, 1.6f),
            new NodeSpec("seta", "Seta", "Pickup_Seta", 10, 1f),
            new NodeSpec("baya", "BayaRocio", "Pickup_Manzana", 10, 0.45f, true)
        };

        [MenuItem("Skyfall/Supervivencia/Instalar bucle de supervivencia")]
        public static void Install()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("[Skyfall] Sal del modo Play antes de instalar la supervivencia.");
                return;
            }

            EnsureFolder("Assets/Resources");
            EnsureFolder(ItemsFolder);
            EnsureFolder(PrefabsFolder);
            EnsureFolder(MaterialsFolder);

            Dictionary<string, ItemDefinition> definitions = EnsureItems();
            Material berryMaterial = EnsureBerryMaterial();

            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            Terrain terrain = FindTerrain(scene);
            if (terrain == null)
            {
                Debug.LogError("[Skyfall] No hay terreno en " + ScenePath);
                return;
            }

            Vector3 anchor = FindPlayerAnchor(scene);
            SetupPlayer(scene);
            ScatterResources(scene, terrain, anchor, definitions, berryMaterial);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            EnsureBuildSettings();
            FixMainMenuScene();

            Debug.Log("[Skyfall] Supervivencia instalada en " + ScenePath + ": inventario, estadísticas, " +
                      "HUD, guardado y recursos recolectables con reaparición.");
        }

        private static Dictionary<string, ItemDefinition> EnsureItems()
        {
            var definitions = new Dictionary<string, ItemDefinition>();

            foreach (ItemSpec spec in Items)
            {
                ColorUtility.TryParseHtmlString(spec.Hex, out Color color);
                string path = $"{ItemsFolder}/{spec.AssetName}.asset";

                var definition = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if (definition == null)
                {
                    definition = ScriptableObject.CreateInstance<ItemDefinition>();
                    AssetDatabase.CreateAsset(definition, path);
                }

                definition.Configure(spec.Id, spec.DisplayName, spec.Category, spec.Description,
                    spec.MaxStack, spec.Hunger, spec.Thirst, spec.Health, color);
                EditorUtility.SetDirty(definition);
                definitions[spec.Id] = definition;
            }

            AssetDatabase.SaveAssets();
            return definitions;
        }

        private static Material EnsureBerryMaterial()
        {
            string path = $"{MaterialsFolder}/BayaRocio.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                material = new Material(shader) { name = "BayaRocio" };
                AssetDatabase.CreateAsset(material, path);
            }

            ColorUtility.TryParseHtmlString("#4FD8B8", out Color tint);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tint);
            if (material.HasProperty("_Color")) material.SetColor("_Color", tint);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.6f);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void SetupPlayer(Scene scene)
        {
            PlayerMotor motor = FindPlayer(scene);
            if (motor == null)
            {
                Debug.LogError("[Skyfall] No se encontró el jugador en " + ScenePath);
                return;
            }

            GameObject player = motor.gameObject;
            bool prefabInstance = PrefabUtility.IsPartOfPrefabInstance(player);

            if (player.GetComponent<Inventory>() == null) player.AddComponent<Inventory>();
            if (player.GetComponent<SurvivalStats>() == null) player.AddComponent<SurvivalStats>();
            if (player.GetComponent<SurvivalController>() == null) player.AddComponent<SurvivalController>();
            if (player.GetComponent<PaintballShooter>() == null) player.AddComponent<PaintballShooter>();

            if (prefabInstance) PrefabUtility.RecordPrefabInstancePropertyModifications(player);
        }

        private static void ScatterResources(Scene scene, Terrain terrain, Vector3 anchor,
            Dictionary<string, ItemDefinition> definitions, Material berryMaterial)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name != ResourcesRootName) continue;
                UnityEngine.Object.DestroyImmediate(root);
            }

            var rootObject = new GameObject(ResourcesRootName);
            SceneManager.MoveGameObjectToScene(rootObject, scene);
            Transform rootTransform = rootObject.transform;

            var prefabs = new Dictionary<string, GameObject>();
            foreach (NodeSpec spec in Nodes)
            {
                if (prefabs.ContainsKey(spec.PrefabKey)) continue;

                string prefabPath = $"{PrefabsFolder}/{spec.PrefabKey}.prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefab == null) prefab = CreatePickupPrefab(scene, spec.TemplateName, prefabPath);
                if (prefab == null)
                {
                    Debug.LogWarning("[Skyfall] Falta la plantilla de " + spec.ItemId + " en la escena.");
                    continue;
                }

                prefabs[spec.PrefabKey] = prefab;
            }

            // Los objetos de ejemplo que ya estaban en la escena quedan sustituidos por los nodos
            // nuevos; si no se borran, seguirían siendo recogibles sin reaparición.
            foreach (string templateName in Nodes.Select(node => node.TemplateName).Distinct())
                DestroyTemplate(scene, templateName);

            var placed = new List<Vector3>();
            int total = 0;

            foreach (NodeSpec spec in Nodes)
            {
                if (!prefabs.TryGetValue(spec.PrefabKey, out GameObject prefab)) continue;
                if (!definitions.TryGetValue(spec.ItemId, out ItemDefinition definition)) continue;

                for (int i = 0; i < spec.Count; i++)
                {
                    bool near = i == 0;
                    if (!TryFindSpot(terrain, anchor, placed, near, out Vector3 spot))
                    {
                        Debug.LogWarning("[Skyfall] No se encontró sitio llano para " + spec.ItemId + ".");
                        break;
                    }

                    placed.Add(spot);

                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    instance.name = $"{definition.DisplayName} {total + 1}";
                    instance.transform.SetParent(rootTransform, true);
                    instance.transform.position = spot;
                    instance.transform.rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);
                    instance.transform.localScale = prefab.transform.localScale * spec.Scale;

                    // El pivote de los prefabs no está en la base: se apoya la caja de render
                    // sobre el terreno para que el objeto no quede flotando.
                    AlignToGround(instance, spot.y);

                    if (spec.TintBerry) ApplyMaterial(instance, berryMaterial);

                    var interactable = instance.GetComponent<InteractableItem>();
                    if (interactable == null) interactable = instance.AddComponent<InteractableItem>();

                    interactable.Configure(definition.DisplayName, false, true, definition.Id, false);

                    var node = instance.GetComponent<ResourceNode>();
                    if (node == null) node = instance.AddComponent<ResourceNode>();

                    var serialized = new SerializedObject(node);
                    serialized.FindProperty("item").objectReferenceValue = definition;
                    serialized.FindProperty("amount").intValue = 1;
                    serialized.FindProperty("respawnSeconds").vector2Value = new Vector2(80f, 170f);
                    serialized.FindProperty("nodeId").stringValue = Guid.NewGuid().ToString("N");
                    serialized.FindProperty("interactable").objectReferenceValue = interactable;
                    serialized.ApplyModifiedPropertiesWithoutUndo();

                    total++;
                }
            }

            Debug.Log($"[Skyfall] {total} nodos de recursos repartidos sobre suelo llano.");
        }

        private static GameObject CreatePickupPrefab(Scene scene, string templateName, string prefabPath)
        {
            if (string.IsNullOrEmpty(templateName)) return null;

            GameObject template = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                {
                    if (child.name != templateName) continue;
                    template = child.gameObject;
                    break;
                }

                if (template == null && root.name == templateName) template = root;
                if (template != null) break;
            }

            if (template == null) return null;
            return PrefabUtility.SaveAsPrefabAsset(template, prefabPath);
        }

        private static void ApplyMaterial(GameObject instance, Material material)
        {
            if (material == null) return;

            foreach (MeshRenderer renderer in instance.GetComponentsInChildren<MeshRenderer>(true))
                renderer.sharedMaterial = material;
        }

        /// <summary>
        /// Desplaza el objeto para que la parte baja de su geometría quede justo sobre el
        /// terreno. El pivote del prefab puede estar en el centro o en un lateral, así que
        /// usar la caja de render evita que las setas, bayas o troncos floten.
        /// </summary>
        private static void AlignToGround(GameObject instance, float groundY)
        {
            if (!TryGetWorldBounds(instance, out Bounds bounds)) return;

            float delta = groundY - 0.0015f - bounds.min.y;
            if (Mathf.Abs(delta) > 0.005f)
                instance.transform.position += Vector3.up * delta;
        }

        private static bool TryGetWorldBounds(GameObject instance, out Bounds bounds)
        {
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            bounds = default;
            bool found = false;

            foreach (Renderer renderer in renderers)
            {
                if (renderer is ParticleSystemRenderer) continue;
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;

                if (!found)
                {
                    bounds = renderer.bounds;
                    found = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            return found;
        }

        private static void DestroyTemplate(Scene scene, string templateName)
        {
            if (string.IsNullOrEmpty(templateName)) return;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                {
                    if (child.name != templateName) continue;
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
                    return;
                }
            }
        }

        private static bool TryFindSpot(Terrain terrain, Vector3 anchor, List<Vector3> placed, bool near,
            out Vector3 point)
        {
            for (int attempt = 0; attempt < 500; attempt++)
            {
                float radius = near
                    ? UnityEngine.Random.Range(7f, 24f)
                    : UnityEngine.Random.Range(18f, 210f);
                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float x = anchor.x + Mathf.Cos(angle) * radius;
                float z = anchor.z + Mathf.Sin(angle) * radius;

                if (!IsFlatGround(terrain, x, z)) continue;
                if (IsTooClose(placed, x, z, NodeSpacing)) continue;
                if (IsBlocked(new Vector3(x, 0f, z))) continue;

                point = new Vector3(x, SampleWorldHeight(terrain, x, z), z);
                return true;
            }

            point = default;
            return false;
        }

        private static bool IsFlatGround(Terrain terrain, float x, float z)
        {
            Vector3 origin = terrain.transform.position;
            Vector3 size = terrain.terrainData.size;
            float localX = x - origin.x, localZ = z - origin.z;

            if (localX < TerrainMargin || localZ < TerrainMargin ||
                localX > size.x - TerrainMargin || localZ > size.z - TerrainMargin)
                return false;

            float center = SampleWorldHeight(terrain, x, z);
            if (center < 1.5f) return false;

            const float d = GroundProbeRadius;
            float riseX = SampleWorldHeight(terrain, x + d, z) - SampleWorldHeight(terrain, x - d, z);
            float riseZ = SampleWorldHeight(terrain, x, z + d) - SampleWorldHeight(terrain, x, z - d);
            float grade = Mathf.Sqrt(riseX * riseX + riseZ * riseZ) / (2f * d);
            if (grade > MaxGroundGrade) return false;

            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4f;
                float height = SampleWorldHeight(terrain,
                    x + Mathf.Cos(angle) * 6f,
                    z + Mathf.Sin(angle) * 6f);
                if (Mathf.Abs(height - center) > 1.6f) return false;
            }

            return true;
        }

        private static bool IsTooClose(List<Vector3> points, float x, float z, float spacing)
        {
            foreach (Vector3 other in points)
            {
                float dx = x - other.x, dz = z - other.z;
                if (dx * dx + dz * dz < spacing * spacing) return true;
            }

            return false;
        }

        private static bool IsBlocked(Vector3 point)
        {
            Physics.SyncTransforms();
            Collider[] overlaps = Physics.OverlapSphere(point + Vector3.up * 1.2f, 1.5f, ~0,
                QueryTriggerInteraction.Ignore);

            foreach (Collider collider in overlaps)
            {
                if (collider == null) continue;
                if (collider is TerrainCollider) continue;
                return true;
            }

            return false;
        }

        private static Terrain FindTerrain(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Terrain terrain = root.GetComponentInChildren<Terrain>(true);
                if (terrain != null) return terrain;
            }

            return Terrain.activeTerrain;
        }

        private static PlayerMotor FindPlayer(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                PlayerMotor motor = root.GetComponentInChildren<PlayerMotor>(true);
                if (motor != null) return motor;
            }

            return null;
        }

        private static Vector3 FindPlayerAnchor(Scene scene)
        {
            PlayerMotor motor = FindPlayer(scene);
            return motor != null ? motor.transform.position : new Vector3(730f, 20f, 430f);
        }

        private static float SampleWorldHeight(Terrain terrain, float x, float z)
        {
            return terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;
        }

        private static void EnsureBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(scene => scene.path == ScenePath))
                scenes.Insert(Mathf.Min(1, scenes.Count), new EditorBuildSettingsScene(ScenePath, true));

            bool hasMenu = scenes.Any(scene => scene.path == MainMenuPath);
            if (!hasMenu)
                scenes.Insert(0, new EditorBuildSettingsScene(MainMenuPath, true));

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        /// <summary>
        /// Corrige el nombre de escena guardado en el menú principal, que apuntaba a BiomeNature.
        /// </summary>
        private static void FixMainMenuScene()
        {
            Scene menu = SceneManager.GetSceneByPath(MainMenuPath);
            bool alreadyLoaded = menu.IsValid() && menu.isLoaded;
            if (!alreadyLoaded)
                menu = EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Additive);

            bool changed = false;
            foreach (GameObject root in menu.GetRootGameObjects())
            {
                foreach (MainMenuController controller in root.GetComponentsInChildren<MainMenuController>(true))
                {
                    var serialized = new SerializedObject(controller);
                    SerializedProperty sceneName = serialized.FindProperty("gameplaySceneName");
                    if (sceneName == null || sceneName.stringValue == SceneName) continue;

                    sceneName.stringValue = SceneName;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    changed = true;
                }
            }

            if (changed) EditorSceneManager.SaveScene(menu);
            if (!alreadyLoaded) EditorSceneManager.CloseScene(menu, true);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string name = Path.GetFileName(path);
            if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(name)) return;

            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
