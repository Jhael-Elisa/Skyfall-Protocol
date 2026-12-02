using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Skyfall.Animals;
using Skyfall.Interaction;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Skyfall.EditorTools
{
    /// <summary>
    /// Crea los prefabs de fauna (conejo blanco + pack Animals FREE) con la IA de paseo
    /// <see cref="CreatureWander"/> y los coloca en el Valle del Refugio junto al punto de
    /// aparición del jugador. Es idempotente: vuelve a generar los prefabs y reemplaza el
    /// grupo "Fauna" de la escena cada vez que se ejecuta.
    /// </summary>
    public static class BuildWildlifeScene
    {
        private const string ScenePath = "Assets/00_Scenes/Valle del Refugio.unity";
        private const string RabbitModelPath = "Assets/Rabbits/Prefabs/Rabbit 1.prefab";
        private const string RabbitControllerPath = "Assets/03_Models/Characters/Rabbit/Rabbit_Wander.controller";
        private const string RabbitMaterialsFolder = "Assets/03_Models/Characters/Rabbit/Materials";
        private const string FaunaRootName = "Fauna";

        private static readonly WildlifeEntry[] Entries =
        {
            new WildlifeEntry("Conejo blanco 1", "Assets/02_Prefabs/Animals/Conejo/ConejoBlanco.prefab",
                "Conejo blanco", 727f, 423f),
            new WildlifeEntry("Conejo blanco 2", "Assets/02_Prefabs/Animals/Conejo/ConejoBlanco.prefab",
                "Conejo blanco", 735f, 420f),
            new WildlifeEntry("Conejo blanco 3", "Assets/02_Prefabs/Animals/Conejo/ConejoBlanco.prefab",
                "Conejo blanco", 722f, 436f),
            new WildlifeEntry("Gallina", "Assets/02_Prefabs/Animals/Gallina/Gallina.prefab",
                "Gallina", 730f, 426f),
            new WildlifeEntry("Gato", "Assets/02_Prefabs/Animals/Gato/Gato.prefab",
                "Gato montés", 724f, 431f),
            new WildlifeEntry("Perro", "Assets/02_Prefabs/Animals/Perro/Perro.prefab",
                "Perro", 725f, 443f),
            new WildlifeEntry("Ciervo", "Assets/02_Prefabs/Animals/Ciervo/Ciervo.prefab",
                "Ciervo", 718f, 441f),
            new WildlifeEntry("Caballo", "Assets/02_Prefabs/Animals/Caballo/Caballo.prefab",
                "Caballo", 735f, 441f),
            new WildlifeEntry("Tigre", "Assets/02_Prefabs/Animals/Tigre/Tigre.prefab",
                "Tigre", 716f, 428f)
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

            GameObject previous = GameObject.Find(FaunaRootName);
            if (previous != null) UnityEngine.Object.DestroyImmediate(previous);

            var root = new GameObject(FaunaRootName);

            foreach (WildlifeEntry entry in Entries)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(entry.PrefabPath);
                if (prefab == null)
                {
                    Debug.LogWarning("[Skyfall] No se encontró el prefab de fauna: " + entry.PrefabPath);
                    continue;
                }

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                instance.name = entry.Name;
                instance.transform.position = FindTerrainPoint(entry.X, entry.Z);
                instance.transform.rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);
                instance.transform.SetParent(root.transform, true);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static Vector3 FindTerrainPoint(float x, float z)
        {
            var origin = new Vector3(x, 400f, z);
            RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, 900f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MinValue;
            bool foundTerrain = false;

            foreach (RaycastHit hit in hits)
            {
                if (hit.collider is TerrainCollider)
                {
                    if (!foundTerrain || hit.point.y > best) best = hit.point.y;
                    foundTerrain = true;
                }
            }

            if (!foundTerrain)
            {
                foreach (RaycastHit hit in hits)
                    if (hit.point.y > best) best = hit.point.y;
            }

            return foundTerrain || hits.Length > 0
                ? new Vector3(x, best + 0.02f, z)
                : new Vector3(x, 20f, z);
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
            public readonly float X;
            public readonly float Z;

            public WildlifeEntry(string name, string prefabPath, string displayName, float x, float z)
            {
                Name = name;
                PrefabPath = prefabPath;
                DisplayName = displayName;
                X = x;
                Z = z;
            }
        }
    }
}
