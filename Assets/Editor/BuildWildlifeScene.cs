using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Skyfall.Animals;
using Skyfall.Interaction;
using Skyfall.Player.Movement;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Skyfall.EditorTools
{
    /// <summary>
    /// Crea los prefabs de fauna (conejo blanco + pack Animals FREE) con la IA de paseo
    /// <see cref="CreatureWander"/> y reparte manadas, familias y animales solitarios por todo el
    /// terreno llano del Valle del Refugio. Cada familia mezcla adultos y crías de distinto tamaño.
    /// Es idempotente: vuelve a generar los prefabs y reemplaza el grupo "Fauna" cada vez que se
    /// ejecuta.
    /// </summary>
    public static class BuildWildlifeScene
    {
        private const string ScenePath = "Assets/00_Scenes/Valle del Refugio.unity";
        private const string RabbitModelPath = "Assets/Rabbits/Prefabs/Rabbit 1.prefab";
        private const string RabbitControllerPath = "Assets/03_Models/Characters/Rabbit/Rabbit_Wander.controller";
        private const string RabbitMaterialsFolder = "Assets/03_Models/Characters/Rabbit/Materials";
        private const string FaunaRootName = "Fauna";

        /// <summary>Pendiente máxima (en tanto por uno) del suelo donde se puede colocar fauna.</summary>
        private const float MaxGroundGrade = 0.16f;
        private const float GroundProbeRadius = 3f;
        private const float TerrainMargin = 30f;
        private const int MaxPlacementAttempts = 600;

        private static readonly WildlifeEntry[] Entries =
        {
            new WildlifeEntry("Conejo blanco", "Assets/02_Prefabs/Animals/Conejo/ConejoBlanco.prefab",
                "Conejo blanco", "Familia de conejos", 3, 2, 4, 2, 26f, 4.5f),
            new WildlifeEntry("Gallina", "Assets/02_Prefabs/Animals/Gallina/Gallina.prefab",
                "Gallina", "Bandada de gallinas", 2, 3, 5, 1, 24f, 4f),
            new WildlifeEntry("Gato", "Assets/02_Prefabs/Animals/Gato/Gato.prefab",
                "Gato montés", "Familia de gatos", 1, 2, 3, 2, 22f, 3.5f),
            new WildlifeEntry("Perro", "Assets/02_Prefabs/Animals/Perro/Perro.prefab",
                "Perro", "Pareja de perros", 1, 2, 3, 1, 28f, 4f),
            new WildlifeEntry("Ciervo", "Assets/02_Prefabs/Animals/Ciervo/Ciervo.prefab",
                "Ciervo", "Manada de ciervos", 2, 3, 5, 1, 34f, 7f),
            new WildlifeEntry("Caballo", "Assets/02_Prefabs/Animals/Caballo/Caballo.prefab",
                "Caballo", "Manada de caballos", 1, 2, 3, 1, 36f, 8f),
            new WildlifeEntry("Tigre", "Assets/02_Prefabs/Animals/Tigre/Tigre.prefab",
                "Tigre", "Camada de tigres", 1, 2, 2, 1, 36f, 5f)
        };

        [MenuItem("Skyfall/Vida salvaje/Instalar fauna en el Valle del Refugio")]
        public static void Install()
        {
            EnsureFolder("Assets/03_Models/Characters/Rabbit");
            EnsureFolder("Assets/02_Prefabs/Animals/Conejo");
            EnsureFolder("Assets/02_Prefabs/Animals/Gallina");
            EnsureFolder("Assets/02_Prefabs/Animals/Gato");
            EnsureFolder("Assets/02_Prefabs/Animals/Perro");
            EnsureFolder("Assets/02_Prefabs/Animals/Ciervo");
            EnsureFolder("Assets/02_Prefabs/Animals/Caballo");
            EnsureFolder("Assets/02_Prefabs/Animals/Tigre");

            AnimatorController rabbitController = EnsureRabbitController();
            CreateRabbitPrefab(rabbitController);
            CreateIthappyPrefab("Assets/ithappy/Animals_FREE/Prefabs/Chicken_001.prefab",
                "Assets/02_Prefabs/Animals/Gallina/Gallina.prefab", 0.45f, 5f);
            CreateIthappyPrefab("Assets/ithappy/Animals_FREE/Prefabs/Kitty_001.prefab",
                "Assets/02_Prefabs/Animals/Gato/Gato.prefab", 0.55f, 6f);
            CreateIthappyPrefab("Assets/ithappy/Animals_FREE/Prefabs/Dog_001.prefab",
                "Assets/02_Prefabs/Animals/Perro/Perro.prefab", 0.9f, 8f);
            CreateIthappyPrefab("Assets/ithappy/Animals_FREE/Prefabs/Deer_001.prefab",
                "Assets/02_Prefabs/Animals/Ciervo/Ciervo.prefab", 1.1f, 9f, 0.75f);
            CreateIthappyPrefab("Assets/ithappy/Animals_FREE/Prefabs/Horse_001.prefab",
                "Assets/02_Prefabs/Animals/Caballo/Caballo.prefab", 1.4f, 9f);
            CreateIthappyPrefab("Assets/ithappy/Animals_FREE/Prefabs/Tiger_001.prefab",
                "Assets/02_Prefabs/Animals/Tigre/Tigre.prefab", 1.2f, 10f);

            AssetDatabase.SaveAssets();
            PlaceFaunaInScene();

            Debug.Log("[Skyfall] Fauna instalada: prefabs de conejo y Animals FREE con CreatureWander, " +
                      "colocados en " + ScenePath + ".");
        }

        /// <summary>Genera (o reutiliza) el controller Idle/Run del conejo con el bool isRunning.</summary>
        private static AnimatorController EnsureRabbitController()
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(RabbitControllerPath);
            if (existing != null) return existing;

            AnimationClip idleClip = LoadFirstClip("Assets/Rabbits/Animations/Rabbit@Idle.fbx");
            AnimationClip runClip = LoadFirstClip("Assets/Rabbits/Animations/Rabbit@Run.fbx");
            if (idleClip == null || runClip == null)
                throw new InvalidOperationException("No se encontraron los clips Idle/Run del conejo.");

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(RabbitControllerPath);
            controller.AddParameter("isRunning", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
            AnimatorState idle = stateMachine.AddState("Idle");
            idle.motion = idleClip;
            idle.writeDefaultValues = true;
            stateMachine.defaultState = idle;

            AnimatorState run = stateMachine.AddState("Run");
            run.motion = runClip;

            AnimatorStateTransition toRun = idle.AddTransition(run);
            toRun.hasExitTime = false;
            toRun.duration = 0.2f;
            toRun.AddCondition(AnimatorConditionMode.If, 0f, "isRunning");

            AnimatorStateTransition toIdle = run.AddTransition(idle);
            toIdle.hasExitTime = false;
            toIdle.duration = 0.25f;
            toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "isRunning");

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void CreateRabbitPrefab(AnimatorController controller)
        {
            // El SkinnedMeshRenderer del conejo reporta bounds poco fiables en edición, así que la
            // escala se fija con la altura real medida en escena: 0,90 m a escala 1 → 0,65 m.
            const float targetHeight = 0.65f;
            const float rabbitScale = 0.72f;

            GameObject contents = PrefabUtility.LoadPrefabContents(RabbitModelPath);
            try
            {
                Animator animator = contents.GetComponentInChildren<Animator>(true);
                if (animator == null) animator = contents.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;

                ApplyRabbitMaterials(contents);

                contents.transform.localScale = Vector3.one * rabbitScale;

                var capsule = contents.AddComponent<CapsuleCollider>();
                capsule.direction = 1;
                capsule.height = targetHeight / rabbitScale;
                capsule.radius = Mathf.Max(0.08f, 0.18f / rabbitScale);
                capsule.center = new Vector3(0f, capsule.height * 0.5f, 0f);

                CreatureWander wander = contents.AddComponent<CreatureWander>();
                wander.Configure(CreatureWander.AnimationMode.BoolParameter, 1.05f, 7f);

                InteractableItem info = contents.AddComponent<InteractableItem>();
                info.Configure("Conejo blanco", false, false);

                PrefabUtility.SaveAsPrefabAsset(contents, "Assets/02_Prefabs/Animals/Conejo/ConejoBlanco.prefab");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static void CreateIthappyPrefab(string sourcePath, string outputPath, float speed, float leash,
            float prefabScale = 1f)
        {
            GameObject contents = PrefabUtility.LoadPrefabContents(sourcePath);
            try
            {
                if (!Mathf.Approximately(prefabScale, 1f))
                    contents.transform.localScale *= prefabScale;
                // El pack trae su propio controlador de demo; la IA nueva mueve el transform y
                // escribe directamente los parámetros Vert/State del Animator.
                // MovePlayerInput exige CreatureMover: hay que borrarlo antes o Unity lo readd.
                RemoveDemoControllers(contents);

                // El CharacterController del pack no permite desplazar el transform sin pelear
                // con la física; se sustituye por un collider pasivo para el raycast de selección.
                foreach (CharacterController controller in contents.GetComponentsInChildren<CharacterController>(true))
                    UnityEngine.Object.DestroyImmediate(controller, true);

                foreach (Collider collider in contents.GetComponentsInChildren<Collider>(true))
                    UnityEngine.Object.DestroyImmediate(collider, true);

                if (TryGetLocalBounds(contents, out Bounds bounds))
                {
                    var capsule = contents.AddComponent<CapsuleCollider>();
                    capsule.direction = 1;
                    capsule.height = Mathf.Max(0.3f, bounds.size.y * 0.9f);
                    capsule.radius = Mathf.Max(0.1f, Mathf.Min(bounds.extents.x, bounds.extents.z) * 0.9f);
                    capsule.center = new Vector3(0f, bounds.center.y, 0f);
                }
                else
                {
                    var capsule = contents.AddComponent<CapsuleCollider>();
                    capsule.direction = 1;
                    capsule.height = 1f;
                    capsule.radius = 0.25f;
                    capsule.center = new Vector3(0f, 0.5f, 0f);
                }

                CreatureWander wander = contents.AddComponent<CreatureWander>();
                wander.Configure(CreatureWander.AnimationMode.Ithappy, speed, leash);

                InteractableItem info = contents.AddComponent<InteractableItem>();
                info.Configure(DisplayNameFor(outputPath), false, false);

                PrefabUtility.SaveAsPrefabAsset(contents, outputPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static void PlaceFaunaInScene()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            Terrain terrain = FindTerrain(scene);
            if (terrain == null)
            {
                Debug.LogWarning("[Skyfall] La escena no tiene terreno; no se coloca fauna.");
                return;
            }

            GameObject previous = GameObject.Find(FaunaRootName);
            if (previous != null) UnityEngine.Object.DestroyImmediate(previous);

            var root = new GameObject(FaunaRootName);
            Vector3 anchor = FindPlayerAnchor(scene);
            var placed = new List<Vector3>();
            var groupCenters = new List<Vector3>();
            int total = 0;

            foreach (WildlifeEntry entry in Entries)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(entry.PrefabPath);
                if (prefab == null)
                {
                    Debug.LogWarning("[Skyfall] No se encontró el prefab de fauna: " + entry.PrefabPath);
                    continue;
                }

                int index = 0;

                // Manadas y familias: varios individuos alrededor de un mismo punto llano. La
                // primera de cada especie grande queda cerca del inicio para que se vea al entrar.
                for (int g = 0; g < entry.Groups; g++)
                {
                    bool near = g == 0 && entry.Groups >= 2;
                    if (!TryFindGroupCenter(terrain, groupCenters, entry.GroupSpacing, near, anchor,
                            out Vector3 center))
                    {
                        if (!near || !TryFindGroupCenter(terrain, groupCenters, entry.GroupSpacing,
                                false, anchor, out center))
                        {
                            Debug.LogWarning("[Skyfall] No se encontró zona llana para " + entry.Name + ".");
                            continue;
                        }
                    }

                    groupCenters.Add(center);

                    var family = new GameObject(entry.FamilyLabel + " " + (g + 1));
                    family.transform.SetParent(root.transform, false);
                    family.transform.position = center;

                    int members = UnityEngine.Random.Range(entry.MinPerGroup, entry.MaxPerGroup + 1);
                    bool[] juveniles = PickJuveniles(members);

                    for (int i = 0; i < members; i++)
                    {
                        Vector3 spot;
                        float growth;

                        if (i == 0)
                        {
                            // El primer miembro es un adulto que marca el centro de la familia.
                            spot = center;
                            growth = UnityEngine.Random.Range(0.95f, 1.08f);
                        }
                        else
                        {
                            growth = juveniles[i]
                                ? UnityEngine.Random.Range(0.5f, 0.72f)
                                : UnityEngine.Random.Range(0.9f, 1.08f);

                            if (!TryFindMemberSpot(terrain, placed, center, entry.GroupRadius,
                                    Mathf.Max(1.8f, entry.GroupRadius * 0.4f), out spot))
                                continue;
                        }

                        placed.Add(spot);
                        SpawnAnimal(entry, prefab, scene, family.transform, spot, growth, ++index,
                            family.transform);
                        total++;
                    }
                }

                // Ejemplares solitarios: mismos controles de suelo y separación, uno por zona.
                for (int s = 0; s < entry.Solos; s++)
                {
                    if (!TryFindGroupCenter(terrain, groupCenters, entry.GroupSpacing, false, anchor,
                            out Vector3 center))
                    {
                        Debug.LogWarning("[Skyfall] No se encontró más zona llana para " + entry.Name + ".");
                        break;
                    }

                    groupCenters.Add(center);
                    placed.Add(center);

                    SpawnAnimal(entry, prefab, scene, root.transform, center, 1f, ++index, null);
                    total++;
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("[Skyfall] " + total + " animales en " + groupCenters.Count +
                      " zonas (manadas, familias y solitarios) sobre suelo llano en " + ScenePath + ".");
        }

        /// <summary>
        /// Decide qué miembros de la familia son crías. Se asegura al menos una por manada
        /// (si hay más de un animal), para que todas las familias tengan pequeños y grandes.
        /// </summary>
        private static bool[] PickJuveniles(int members)
        {
            var juveniles = new bool[members];
            int maxJuveniles = Mathf.Clamp(members / 2, 1, 2);
            int count = 0;

            for (int i = 1; i < members && count < maxJuveniles; i++)
            {
                if (UnityEngine.Random.value >= 0.55f) continue;
                juveniles[i] = true;
                count++;
            }

            // Toda familia con más de un animal tiene al menos una cría, pero nunca una manada
            // entera de pequeños: como mucho dos por grupo.
            if (members > 1 && count == 0) juveniles[members - 1] = true;
            return juveniles;
        }

        private static void SpawnAnimal(WildlifeEntry entry, GameObject prefab, Scene scene,
            Transform parent, Vector3 position, float growth, int index, Transform homeAnchor)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            bool juvenile = growth < 0.8f;

            instance.name = entry.Name + " " + index + (juvenile ? " (cría)" : string.Empty);
            instance.transform.position = position;
            instance.transform.rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);
            instance.transform.SetParent(parent, true);
            instance.transform.localScale *= growth;

            var wander = instance.GetComponent<CreatureWander>();
            if (wander != null && homeAnchor != null)
            {
                // Toda la familia comparte el centro de la manada como zona de paseo.
                var serialized = new SerializedObject(wander);
                SerializedProperty anchor = serialized.FindProperty("homeAnchor");
                if (anchor != null)
                {
                    anchor.objectReferenceValue = homeAnchor;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            if (juvenile) TuneJuvenile(instance);
        }

        /// <summary>Las crías caminan más despacio y se alejan menos de su familia.</summary>
        private static void TuneJuvenile(GameObject instance)
        {
            var wander = instance.GetComponent<CreatureWander>();
            if (wander == null) return;

            var serialized = new SerializedObject(wander);
            SerializedProperty speed = serialized.FindProperty("walkSpeed");
            if (speed != null) speed.floatValue *= 0.75f;

            SerializedProperty leash = serialized.FindProperty("leashRadius");
            if (leash != null) leash.floatValue *= 0.75f;

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Busca el centro de una manada en piso llano y lejos de las demás zonas. Con
        /// <paramref name="nearAnchor"/> prueba primero alrededor del punto de inicio.
        /// </summary>
        private static bool TryFindGroupCenter(Terrain terrain, List<Vector3> centers, float spacing,
            bool nearAnchor, Vector3 anchor, out Vector3 point)
        {
            Vector3 origin = terrain.transform.position;
            Vector3 size = terrain.terrainData.size;

            for (int attempt = 0; attempt < MaxPlacementAttempts; attempt++)
            {
                float x, z;
                if (nearAnchor)
                {
                    float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                    float radius = UnityEngine.Random.Range(12f, 50f);
                    x = anchor.x + Mathf.Cos(angle) * radius;
                    z = anchor.z + Mathf.Sin(angle) * radius;

                    // No bajar a otra altura: la familia debe quedar en el mismo prado.
                    if (Mathf.Abs(SampleWorldHeight(terrain, x, z) - anchor.y) > 6f) continue;
                }
                else
                {
                    x = UnityEngine.Random.Range(origin.x + TerrainMargin, origin.x + size.x - TerrainMargin);
                    z = UnityEngine.Random.Range(origin.z + TerrainMargin, origin.z + size.z - TerrainMargin);
                }

                var candidate = new Vector3(x, 0f, z);
                if (!IsFlatGround(terrain, candidate)) continue;
                if (IsTooClose(centers, x, z, spacing)) continue;
                if (IsBlocked(candidate)) continue;

                point = new Vector3(x, SampleWorldHeight(terrain, x, z) + 0.02f, z);
                return true;
            }

            point = default;
            return false;
        }

        /// <summary>Punto para un miembro de la manada, dentro de su radio y sin solaparse.</summary>
        private static bool TryFindMemberSpot(Terrain terrain, List<Vector3> placed, Vector3 center,
            float radius, float spacing, out Vector3 point)
        {
            for (int attempt = 0; attempt < 160; attempt++)
            {
                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float distance = Mathf.Sqrt(UnityEngine.Random.value) * radius;
                float x = center.x + Mathf.Cos(angle) * distance;
                float z = center.z + Mathf.Sin(angle) * distance;

                var candidate = new Vector3(x, 0f, z);
                if (!IsFlatGround(terrain, candidate)) continue;
                if (IsTooClose(placed, x, z, spacing)) continue;
                if (IsBlocked(candidate)) continue;

                point = new Vector3(x, SampleWorldHeight(terrain, x, z) + 0.02f, z);
                return true;
            }

            point = default;
            return false;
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

        /// <summary>
        /// Solo suelo llano: pendiente suave y un anillo alrededor transitable, para que el
        /// animal pueda pasear sin subir a una colina.
        /// </summary>
        private static bool IsFlatGround(Terrain terrain, Vector3 point)
        {
            Vector3 origin = terrain.transform.position;
            Vector3 size = terrain.terrainData.size;
            float localX = point.x - origin.x, localZ = point.z - origin.z;

            if (localX < TerrainMargin || localZ < TerrainMargin ||
                localX > size.x - TerrainMargin || localZ > size.z - TerrainMargin)
                return false;

            float center = SampleWorldHeight(terrain, point.x, point.z);
            if (center < 1.5f) return false;

            const float d = GroundProbeRadius;
            float riseX = SampleWorldHeight(terrain, point.x + d, point.z) -
                          SampleWorldHeight(terrain, point.x - d, point.z);
            float riseZ = SampleWorldHeight(terrain, point.x, point.z + d) -
                          SampleWorldHeight(terrain, point.x, point.z - d);
            float grade = Mathf.Sqrt(riseX * riseX + riseZ * riseZ) / (2f * d);
            if (grade > MaxGroundGrade) return false;

            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4f;
                float height = SampleWorldHeight(terrain,
                    point.x + Mathf.Cos(angle) * 6f,
                    point.z + Mathf.Sin(angle) * 6f);
                if (Mathf.Abs(height - center) > 1.6f) return false;
            }

            return true;
        }

        /// <summary>Descarta puntos dentro de edificios, rocas u otros colliders sólidos.</summary>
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

        private static Vector3 FindPlayerAnchor(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                PlayerMotor motor = root.GetComponentInChildren<PlayerMotor>(true);
                if (motor != null) return motor.transform.position;
            }

            return new Vector3(730f, 20f, 430f);
        }

        private static float SampleWorldHeight(Terrain terrain, float x, float z)
        {
            return terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;
        }

        /// <summary>
        /// El conejo usa materiales del pipeline Built-in y en URP se ve magenta. Se generan
        /// materiales URP/Lit propios copiando sus texturas.
        /// </summary>
        private static void ApplyRabbitMaterials(GameObject rabbit)
        {
            EnsureFolder(RabbitMaterialsFolder);
            Material body = null, eyes = null;

            foreach (Renderer renderer in rabbit.GetComponentsInChildren<Renderer>(true))
            {
                Material source = renderer.sharedMaterial;
                if (source == null) continue;

                bool isEyes = renderer.name.IndexOf("eye", StringComparison.OrdinalIgnoreCase) >= 0;
                if (isEyes) eyes ??= EnsureUrpMaterial(source, RabbitMaterialsFolder + "/ConejoBlanco_Ojos.mat");
                else body ??= EnsureUrpMaterial(source, RabbitMaterialsFolder + "/ConejoBlanco.mat");

                renderer.sharedMaterial = isEyes ? eyes : body;
            }
        }

        private static Material EnsureUrpMaterial(Material source, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = source.shader;

            var material = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
            if (source.HasProperty("_MainTex") && material.HasProperty("_BaseMap"))
                material.SetTexture("_BaseMap", source.GetTexture("_MainTex"));
            if (source.HasProperty("_BumpMap") && material.HasProperty("_BumpMap"))
                material.SetTexture("_BumpMap", source.GetTexture("_BumpMap"));
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white);
            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", 0.15f);

            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>
        /// Quita los scripts de demostración del pack. Se insiste en varias pasadas porque
        /// MovePlayerInput declara [RequireComponent(typeof(CreatureMover))] y Unity vuelve a
        /// crear CreatureMover si se destruye primero.
        /// </summary>
        private static void RemoveDemoControllers(GameObject root)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                bool removed = false;
                foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (behaviour == null) continue;
                    if (behaviour.GetType().Name == "MovePlayerInput")
                    {
                        UnityEngine.Object.DestroyImmediate(behaviour, true);
                        removed = true;
                    }
                }

                foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (behaviour == null) continue;
                    if (behaviour.GetType().Name == "CreatureMover")
                    {
                        UnityEngine.Object.DestroyImmediate(behaviour, true);
                        removed = true;
                    }
                }

                if (!removed) break;
            }
        }

        /// <summary>Bounds de los renderers, expresadas en el espacio local de la raíz.</summary>
        private static bool TryGetLocalBounds(GameObject root, out Bounds localBounds)
        {
            localBounds = default;
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return false;

            Bounds world = renderers[0].bounds;
            foreach (Renderer renderer in renderers)
                world.Encapsulate(renderer.bounds);

            Vector3 min = root.transform.InverseTransformPoint(world.min);
            Vector3 max = root.transform.InverseTransformPoint(world.max);
            localBounds = new Bounds((min + max) * 0.5f, max - min);
            return true;
        }

        private static float MeasureHeight(GameObject root)        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return 1f;

            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers)
                bounds.Encapsulate(renderer.bounds);
            return bounds.size.y;
        }

        private static AnimationClip LoadFirstClip(string path)
        {
            return AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<AnimationClip>()
                .FirstOrDefault(clip => !clip.name.StartsWith("__preview__", StringComparison.Ordinal));
        }

        private static string DisplayNameFor(string prefabPath)
        {
            WildlifeEntry entry = Entries.FirstOrDefault(item => item.PrefabPath == prefabPath);
            return entry != null ? entry.DisplayName : Path.GetFileNameWithoutExtension(prefabPath);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(leaf)) return;
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        private sealed class WildlifeEntry
        {
            public readonly string Name;
            public readonly string PrefabPath;
            public readonly string DisplayName;
            public readonly string FamilyLabel;
            public readonly int Groups;
            public readonly int MinPerGroup;
            public readonly int MaxPerGroup;
            public readonly int Solos;
            public readonly float GroupSpacing;
            public readonly float GroupRadius;

            public WildlifeEntry(string name, string prefabPath, string displayName, string familyLabel,
                int groups, int minPerGroup, int maxPerGroup, int solos, float groupSpacing, float groupRadius)
            {
                Name = name;
                PrefabPath = prefabPath;
                DisplayName = displayName;
                FamilyLabel = familyLabel;
                Groups = groups;
                MinPerGroup = minPerGroup;
                MaxPerGroup = maxPerGroup;
                Solos = solos;
                GroupSpacing = groupSpacing;
                GroupRadius = groupRadius;
            }
        }
    }
}
