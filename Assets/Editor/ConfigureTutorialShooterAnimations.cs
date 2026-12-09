using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Skyfall.Player.CameraRig;
using Skyfall.Paintball;

namespace Skyfall.Editor
{
    public static class ConfigureTutorialShooterAnimations
    {
        [MenuItem("Skyfall/Player/Fix Shooter Pack Clip Roots")]
        public static void FixClipRoots()
        {
            int count = 0;
            Avatar lyraAvatar = LoadShooterAvatar();
            if (lyraAvatar == null || !lyraAvatar.isValid || !lyraAvatar.isHuman)
            {
                Debug.LogError("Lyra's valid Humanoid avatar was not found.");
                return;
            }
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { Pack.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".fbx") || path.EndsWith("Elara Zenin.fbx")) continue;
                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) continue;
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                importer.sourceAvatar = lyraAvatar;
                ModelImporterClipAnimation[] animations = importer.clipAnimations;
                if (animations == null || animations.Length == 0)
                    animations = importer.defaultClipAnimations;
                if (animations == null || animations.Length == 0) continue;
                foreach (ModelImporterClipAnimation clip in animations)
                {
                    clip.lockRootPositionXZ = true;
                    clip.lockRootHeightY = true;
                    clip.keepOriginalPositionXZ = false;
                    clip.keepOriginalPositionY = false;
                }
                importer.clipAnimations = animations;
                importer.SaveAndReimport();
                count++;
            }
            Debug.Log($"Shooter Pack: {count} clips retargeted to Lyra's Humanoid avatar with root motion baked.");
        }
        [MenuItem("Skyfall/Player/Report Tutorial Camera")]
        public static void ReportCamera()
        {
            var rig = Object.FindAnyObjectByType<ThirdPersonCameraRig>();
            var player = GameObject.Find("Lyra Vance");
            if (rig == null || player == null) { Debug.LogError("Camera or Lyra was not found."); return; }
            int hidden = 0;
            int total = 0;
            foreach (Renderer renderer in player.GetComponentsInChildren<Renderer>(true))
            { total++; if (renderer.forceRenderingOff) hidden++; }
            Debug.Log($"Tutorial camera: first person={rig.IsFirstPerson}, camera={rig.transform.position}, " +
                $"player={player.transform.position}, separation={Vector3.Distance(rig.transform.position, player.transform.position):F2} m, " +
                $"hidden renderers={hidden}/{total}.");
            Camera camera = rig.GetComponent<Camera>();
            var details = new List<string>();
            Animator avatarAnimator = player.GetComponentInChildren<Animator>();
            if (avatarAnimator != null)
            {
                Transform hips = avatarAnimator.isHuman ? avatarAnimator.GetBoneTransform(HumanBodyBones.Hips) : null;
                details.Add($"Animator world={avatarAnimator.transform.position}, local={avatarAnimator.transform.localPosition}, " +
                    $"hips={(hips != null ? hips.position.ToString() : "none")}, human={avatarAnimator.isHuman}.");
            }
            foreach (Renderer renderer in player.GetComponentsInChildren<Renderer>(true))
            {
                string line = $"Player renderer {renderer.name}: enabled={renderer.enabled}, active={renderer.gameObject.activeInHierarchy}, " +
                    $"layer={renderer.gameObject.layer}, bounds={renderer.bounds.center}, viewport=" +
                    $"{(camera != null ? camera.WorldToViewportPoint(renderer.bounds.center) : Vector3.zero)}, " +
                    $"scale={renderer.transform.lossyScale}, size={renderer.bounds.size}.";
                details.Add(line);
                Debug.Log($"Player renderer {renderer.name}: enabled={renderer.enabled}, active={renderer.gameObject.activeInHierarchy}, " +
                    $"layer={renderer.gameObject.layer}, bounds={renderer.bounds.center}, viewport=" +
                    $"{(camera != null ? camera.WorldToViewportPoint(renderer.bounds.center) : Vector3.zero)}, " +
                    $"scale={renderer.transform.lossyScale}.");
            }
            File.WriteAllLines("Library/TutorialCameraAudit.txt", details);
        }
        private const string ScenePath = "Assets/00_Scenes/Tutorial de Paintball.unity";
        private const string BaseController = "Assets/02_Prefabs/Player/Lyra/LyraAnimations/Lyra_Locomotion.controller";
        private const string OutputController = "Assets/02_Prefabs/Player/Shooter Pack/ShooterPack_Tutorial.controller";
        private const string Pack = "Assets/02_Prefabs/Player/Shooter Pack/";
        private const string PlayerPrefab = "Assets/02_Prefabs/Player/Tutorial Paintball Player.prefab";
        private const string ElaraModel = Pack + "Elara Zenin.fbx";
        private const string UpperBodyMask = Pack + "ShooterPack_UpperBody.mask";

        [MenuItem("Skyfall/Player/Rebuild Shooter Pack Controller")]
        public static void RebuildShooterPackController()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath || EditorApplication.isPlaying) return;
            GameObject player = GameObject.Find("Lyra Vance");
            Animator animator = player != null ? player.GetComponentInChildren<Animator>() : null;
            if (animator == null || !animator.isHuman)
            { Debug.LogError("The active Shooter Pack Humanoid is missing."); return; }

            string[] looping = { "rifle aiming idle", "walking", "rifle run", "walking backwards",
                "run backwards", "strafe", "strafe (2)" };
            var clips = new Dictionary<string, AnimationClip>();
            foreach (string name in looping)
            {
                string path = Pack + name + ".fbx";
                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) { Debug.LogError("Missing Shooter Pack clip: " + name); return; }
                ModelImporterClipAnimation[] settings = importer.clipAnimations;
                if (settings == null || settings.Length == 0) settings = importer.defaultClipAnimations;
                bool changed = false;
                foreach (ModelImporterClipAnimation clip in settings)
                    if (!clip.loopTime) { clip.loopTime = true; changed = true; }
                if (changed) { importer.clipAnimations = settings; importer.SaveAndReimport(); }
                clips[name] = LoadClip(path);
            }
            clips["jump forward"] = BuildShooterJumpClip();
            clips["firing rifle"] = LoadClip(Pack + "firing rifle.fbx");
            foreach (var pair in clips)
                if (pair.Value == null) { Debug.LogError("Cannot load Shooter Pack clip: " + pair.Key); return; }

            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(OutputController);
            if (controller == null)
                controller = AnimatorController.CreateAnimatorControllerAtPath(OutputController);
            foreach (AnimatorControllerParameter parameter in controller.parameters)
                controller.RemoveParameter(parameter);
            controller.AddParameter("MoveX", AnimatorControllerParameterType.Float);
            controller.AddParameter("MoveY", AnimatorControllerParameterType.Float);
            controller.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
            controller.AddParameter("VerticalSpeed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Sprinting", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Aiming", AnimatorControllerParameterType.Bool);
            controller.AddParameter("WalkPlayback", AnimatorControllerParameterType.Float);
            controller.AddParameter("RunPlayback", AnimatorControllerParameterType.Float);
            controller.AddParameter("Sliding", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Diving", AnimatorControllerParameterType.Bool);
            controller.AddParameter("SlidePlayback", AnimatorControllerParameterType.Float);
            controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Dive", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Fire", AnimatorControllerParameterType.Trigger);

            var locomotionMachine = new AnimatorStateMachine { name = "Shooter Locomotion" };
            AssetDatabase.AddObjectToAsset(locomotionMachine, controller);
            var blend = new BlendTree
            {
                name = "Shooter Movement",
                blendType = BlendTreeType.FreeformCartesian2D,
                blendParameter = "MoveX",
                blendParameterY = "MoveY",
                useAutomaticThresholds = false
            };
            AssetDatabase.AddObjectToAsset(blend, controller);
            blend.AddChild(clips["rifle aiming idle"], Vector2.zero);
            blend.AddChild(clips["walking"], new Vector2(0f, 1f));
            blend.AddChild(clips["walking backwards"], new Vector2(0f, -1f));
            blend.AddChild(clips["strafe"], new Vector2(-1f, 0f));
            blend.AddChild(clips["strafe (2)"], new Vector2(1f, 0f));
            ChildMotion[] movementClips = blend.children;
            for (int i = 0; i < movementClips.Length; i++)
                movementClips[i].timeScale = i == 0 ? 1f : 1.5f;
            blend.children = movementClips;
            AnimatorState move = locomotionMachine.AddState("Move with Rifle");
            move.motion = blend;
            AnimatorState idle = locomotionMachine.AddState("Idle with Rifle");
            idle.motion = clips["rifle aiming idle"];
            locomotionMachine.defaultState = idle;
            AnimatorState run = locomotionMachine.AddState("Run with Rifle");
            run.motion = clips["rifle run"];
            run.speedParameterActive = true;
            run.speedParameter = "RunPlayback";
            AnimatorStateTransition idleToMove = idle.AddTransition(move);
            idleToMove.hasExitTime = false;
            idleToMove.duration = 0.08f;
            idleToMove.AddCondition(AnimatorConditionMode.Greater, 0.08f, "MoveSpeed");
            AnimatorStateTransition moveToIdle = move.AddTransition(idle);
            moveToIdle.hasExitTime = false;
            moveToIdle.duration = 0.15f;
            moveToIdle.AddCondition(AnimatorConditionMode.Less, 0.08f, "MoveSpeed");
            AnimatorStateTransition startRun = move.AddTransition(run);
            startRun.hasExitTime = false;
            startRun.duration = 0.1f;
            startRun.AddCondition(AnimatorConditionMode.If, 0f, "Sprinting");
            startRun.AddCondition(AnimatorConditionMode.Greater, 0.15f, "MoveSpeed");
            AnimatorStateTransition idleToRun = idle.AddTransition(run);
            idleToRun.hasExitTime = false;
            idleToRun.duration = 0.08f;
            idleToRun.AddCondition(AnimatorConditionMode.If, 0f, "Sprinting");
            idleToRun.AddCondition(AnimatorConditionMode.Greater, 0.15f, "MoveSpeed");
            AnimatorStateTransition stopRun = run.AddTransition(move);
            stopRun.hasExitTime = false;
            stopRun.duration = 0.1f;
            stopRun.AddCondition(AnimatorConditionMode.IfNot, 0f, "Sprinting");
            AnimatorStateTransition runToIdle = run.AddTransition(idle);
            runToIdle.hasExitTime = false;
            runToIdle.duration = 0.1f;
            runToIdle.AddCondition(AnimatorConditionMode.Less, 0.08f, "MoveSpeed");
            AnimatorState jump = locomotionMachine.AddState("Jump Forward");
            jump.motion = clips["jump forward"];
            AnimatorStateTransition toJump = locomotionMachine.AddAnyStateTransition(jump);
            toJump.hasExitTime = false;
            toJump.duration = 0.08f;
            toJump.canTransitionToSelf = false;
            toJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");
            AnimatorStateTransition land = jump.AddTransition(move);
            land.hasExitTime = false;
            land.duration = 0.12f;
            land.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");

            AvatarMask mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(UpperBodyMask);
            if (mask == null)
            {
                mask = new AvatarMask();
                AssetDatabase.CreateAsset(mask, UpperBodyMask);
            }
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
                mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Body, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);

            var shootingMachine = new AnimatorStateMachine { name = "Shooter Upper Body" };
            AssetDatabase.AddObjectToAsset(shootingMachine, controller);
            AnimatorState aim = shootingMachine.AddState("Hold Rifle");
            aim.motion = clips["rifle aiming idle"];
            shootingMachine.defaultState = aim;
            AnimatorState fire = shootingMachine.AddState("Fire Rifle");
            fire.motion = clips["firing rifle"];
            AnimatorStateTransition fireStart = shootingMachine.AddAnyStateTransition(fire);
            fireStart.hasExitTime = false;
            fireStart.duration = 0.04f;
            fireStart.canTransitionToSelf = false;
            fireStart.AddCondition(AnimatorConditionMode.If, 0f, "Fire");
            AnimatorStateTransition fireEnd = fire.AddTransition(aim);
            fireEnd.hasExitTime = true;
            fireEnd.exitTime = 0.5f;
            fireEnd.duration = 0.1f;

            controller.layers = new[]
            {
                new AnimatorControllerLayer { name = "Movement", stateMachine = locomotionMachine,
                    defaultWeight = 1f, iKPass = true },
                new AnimatorControllerLayer { name = "Rifle Upper Body", stateMachine = shootingMachine,
                    avatarMask = mask, defaultWeight = 1f, iKPass = false }
            };
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            EditorUtility.SetDirty(controller);
            EditorUtility.SetDirty(mask);
            AssetDatabase.SaveAssets();
            PrefabUtility.ApplyPrefabInstance(player, InteractionMode.AutomatedAction);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Shooter Pack controller rebuilt: rifle run, directional movement, custom jump, masked rifle firing.");
        }

        private const string JumpClipPath = Pack + "Shooter Jump.anim";

        /// <summary>
        /// Construye el clip de salto a partir del "Standing Jump" de Lyra: recorta la
        /// anticipación y el aterrizaje, lo reajusta al tiempo en el aire del motor y
        /// reduce a la mitad el desplazamiento vertical horneado para que no duplique
        /// la altura del CharacterController.
        /// </summary>
        [MenuItem("Skyfall/Player/Rebuild Shooter Jump Clip")]
        public static AnimationClip BuildShooterJumpClip()
        {
            AnimationClip source = LoadClip("Assets/02_Prefabs/Player/Lyra/LyraAnimations/Lyra Vance@Standing Jump.fbx");
            if (source == null)
            {
                Debug.LogError("Lyra's Standing Jump clip was not found.");
                return null;
            }

            const float start = 0.28f;
            const float end = 1.78f;
            const float target = 0.72f;
            const float baseline = 0.98f;
            const float verticalScale = 0.5f;
            float speed = target / (end - start);

            var clip = new AnimationClip
            {
                name = "Shooter Jump",
                frameRate = 60f,
                legacy = false,
                wrapMode = WrapMode.Clamp
            };
            int copied = 0;
            foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(source))
            {
                AnimationCurve curve = AnimationUtility.GetEditorCurve(source, binding);
                if (curve == null) continue;
                bool rootVertical = binding.type == typeof(Animator) && binding.path.Length == 0 &&
                                    binding.propertyName == "RootT.y";
                var retimed = new AnimationCurve();
                retimed.AddKey(new Keyframe(0f, Fit(curve.Evaluate(start), rootVertical)));
                foreach (Keyframe key in curve.keys)
                {
                    if (key.time <= start + 0.0001f || key.time >= end - 0.0001f) continue;
                    retimed.AddKey(new Keyframe((key.time - start) * speed, Fit(key.value, rootVertical),
                        key.inTangent / speed, key.outTangent / speed, key.inWeight, key.outWeight));
                }
                retimed.AddKey(new Keyframe(target, Fit(curve.Evaluate(end), rootVertical)));
                AnimationUtility.SetEditorCurve(clip, binding, retimed);
                copied++;
            }
            clip.EnsureQuaternionContinuity();
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = false;
            settings.loopBlend = false;
            settings.stopTime = target;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(JumpClipPath);
            if (existing == null)
                AssetDatabase.CreateAsset(clip, JumpClipPath);
            else
            {
                // Se reemplazan las curvas conservando el GUID del asset.
                foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(existing))
                    AnimationUtility.SetEditorCurve(existing, binding, null);
                foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(clip))
                    AnimationUtility.SetEditorCurve(existing, binding, AnimationUtility.GetEditorCurve(clip, binding));
                Object.DestroyImmediate(clip);
                clip = existing;
            }
            EditorUtility.SetDirty(clip);
            AssetDatabase.SaveAssets();
            Debug.Log($"Shooter Jump rebuilt: {copied} curves, {target:F2} s.");
            return clip;

            float Fit(float value, bool vertical) => vertical ? baseline + (value - baseline) * verticalScale : value;
        }

        /// <summary>
        /// Aplica los cambios de locomoción al controller ya generado, sin depender de la
        /// escena abierta: elimina los estados Start/Stop Walking y usa el salto propio.
        /// </summary>
        [MenuItem("Skyfall/Player/Remove Walk Start-Stop And Apply Jump")]
        public static void RemoveWalkTransitionsAndApplyJump()
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(OutputController);
            if (controller == null)
            {
                Debug.LogError("Shooter Pack controller not found: " + OutputController);
                return;
            }
            AnimationClip jumpClip = BuildShooterJumpClip();
            if (jumpClip == null) return;

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            RemoveStates(machine, "Start Walking", "Stop Walking");

            AnimatorState idle = null, move = null, jump = null;
            foreach (ChildAnimatorState child in machine.states)
            {
                if (child.state.name == "Idle with Rifle") idle = child.state;
                else if (child.state.name == "Move with Rifle") move = child.state;
                else if (child.state.name == "Jump Forward") jump = child.state;
            }
            if (idle == null || move == null)
            {
                Debug.LogError("The Shooter Pack locomotion states were not found.");
                return;
            }

            bool moveReturnsToIdle = false;
            foreach (AnimatorStateTransition transition in move.transitions)
                if (transition.destinationState == idle) moveReturnsToIdle = true;
            if (!moveReturnsToIdle)
            {
                AnimatorStateTransition back = move.AddTransition(idle);
                back.hasExitTime = false;
                back.duration = 0.15f;
                back.AddCondition(AnimatorConditionMode.Less, 0.08f, "MoveSpeed");
            }

            if (jump == null)
            {
                jump = machine.AddState("Jump Forward");
                AnimatorStateTransition toJump = machine.AddAnyStateTransition(jump);
                toJump.hasExitTime = false;
                toJump.duration = 0.08f;
                toJump.canTransitionToSelf = false;
                toJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");
                AnimatorStateTransition land = jump.AddTransition(move);
                land.hasExitTime = false;
                land.duration = 0.12f;
                land.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
            }
            jump.motion = jumpClip;

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log("Shooter Pack: Start/Stop Walking eliminados y salto propio aplicado.");
        }

        private static void RemoveStates(AnimatorStateMachine machine, params string[] names)
        {
            var doomed = new List<AnimatorState>();
            foreach (ChildAnimatorState child in machine.states)
                if (System.Array.IndexOf(names, child.state.name) >= 0) doomed.Add(child.state);
            if (doomed.Count == 0) return;
            foreach (ChildAnimatorState child in machine.states)
            {
                if (doomed.Contains(child.state)) continue;
                foreach (AnimatorStateTransition transition in child.state.transitions)
                    if (doomed.Contains(transition.destinationState)) child.state.RemoveTransition(transition);
            }
            foreach (AnimatorStateTransition transition in machine.anyStateTransitions)
                if (doomed.Contains(transition.destinationState)) machine.RemoveAnyStateTransition(transition);
            foreach (AnimatorTransition transition in machine.entryTransitions)
                if (doomed.Contains(transition.destinationState)) machine.RemoveEntryTransition(transition);
            foreach (AnimatorState state in doomed) machine.RemoveState(state);
        }

        private static AnimationClip LoadClip(string path)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__")) return clip;
            return null;
        }

        [MenuItem("Skyfall/Player/Save Tutorial Player Prefab Changes")]
        public static void SaveTutorialPlayerPrefabChanges()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath || EditorApplication.isPlaying) return;
            GameObject player = GameObject.Find("Lyra Vance");
            if (player == null || !PrefabUtility.IsPartOfPrefabInstance(player)) return;
            PrefabUtility.ApplyPrefabInstance(player, InteractionMode.AutomatedAction);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Tutorial player prefab changes applied and scene saved.");
        }

        [MenuItem("Skyfall/Player/Try Shooter Pack Character")]
        public static void TryShooterPackCharacter()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath || EditorApplication.isPlaying) return;
            ModelImporter modelImporter = AssetImporter.GetAtPath(ElaraModel) as ModelImporter;
            if (modelImporter == null) { Debug.LogError("Elara model is missing."); return; }
            modelImporter.animationType = ModelImporterAnimationType.Human;
            modelImporter.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            modelImporter.SaveAndReimport();
            Avatar avatar = null;
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(ElaraModel))
                if (asset is Avatar found) { avatar = found; break; }
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
            { Debug.LogError("Elara could not be imported as Humanoid."); return; }
            int imported = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { Pack.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".fbx") || path == ElaraModel) continue;
                ModelImporter clipImporter = AssetImporter.GetAtPath(path) as ModelImporter;
                if (clipImporter == null) continue;
                clipImporter.animationType = ModelImporterAnimationType.Human;
                clipImporter.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                clipImporter.sourceAvatar = avatar;
                clipImporter.SaveAndReimport();
                imported++;
            }
            GameObject player = GameObject.Find("Lyra Vance");
            if (player == null) return;
            GameObject oldVisual = player.transform.Find("Visuals")?.gameObject;
            GameObject existing = player.transform.Find("ShooterPack_Elara")?.gameObject;
            if (existing != null) Object.DestroyImmediate(existing);
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ElaraModel);
            GameObject visual = PrefabUtility.InstantiatePrefab(model, scene) as GameObject;
            if (visual == null) return;
            visual.name = "ShooterPack_Elara";
            visual.transform.SetParent(player.transform, false);
            Animator animator = visual.GetComponent<Animator>();
            if (animator == null) animator = visual.AddComponent<Animator>();
            animator.avatar = avatar;
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(OutputController);
            animator.applyRootMotion = false;
            if (oldVisual != null)
            {
                foreach (MonoBehaviour component in oldVisual.GetComponents<MonoBehaviour>())
                {
                    if (component is Skyfall.Player.Animation.PlayerAnimationDriver ||
                        component is Skyfall.Player.Animation.PlayerSlideGrounding ||
                        component is TutorialShooterAvatar)
                    {
                        Component copy = visual.AddComponent(component.GetType());
                        EditorUtility.CopySerialized(component, copy);
                        if (copy is TutorialShooterAvatar tutorialAvatar)
                            tutorialAvatar.NormalizeLegacyVisual = false;
                    }
                }
                oldVisual.SetActive(false);
            }
            SkinnedMeshRenderer renderer = visual.GetComponentInChildren<SkinnedMeshRenderer>();
            if (renderer != null && renderer.bounds.size.y > 0.01f)
            {
                visual.transform.localScale *= 1.75f / renderer.bounds.size.y;
                renderer.updateWhenOffscreen = true;
                visual.transform.position += player.transform.position - new Vector3(
                    renderer.bounds.center.x, renderer.bounds.min.y, renderer.bounds.center.z);
            }
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"Elara added to tutorial with Humanoid avatar and {imported} Shooter Pack clips; Lyra visual disabled for comparison.");
        }

        [MenuItem("Skyfall/Player/Create Tutorial Player Prefab")]
        public static void CreateTutorialPlayerPrefab()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath || EditorApplication.isPlaying)
            {
                Debug.LogError("Open Tutorial de Paintball in Edit Mode first.");
                return;
            }
            GameObject player = GameObject.Find("Lyra Vance");
            if (player == null || player.GetComponent<Skyfall.Player.Movement.PlayerMotor>() == null)
            {
                Debug.LogError("The tutorial player was not found.");
                return;
            }
            bool success;
            GameObject prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(
                player, PlayerPrefab, InteractionMode.AutomatedAction, out success);
            if (!success || prefab == null)
            {
                Debug.LogError("Could not create the tutorial player prefab.");
                return;
            }
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"Tutorial player prefab created and connected: {PlayerPrefab}");
        }

        [MenuItem("Skyfall/Player/Apply Shooter Pack to Tutorial Player")]
        public static void Apply()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath || EditorApplication.isPlaying)
            {
                Debug.LogError("Open Tutorial de Paintball in Edit Mode first.");
                return;
            }
            GameObject player = GameObject.Find("Lyra Vance");
            Animator animator = player != null ? player.GetComponentInChildren<Animator>() : null;
            if (animator == null)
            {
                Debug.LogError("The tutorial player's Animator was not found.");
                return;
            }
            Avatar lyraAvatar = animator.avatar != null ? animator.avatar : LoadShooterAvatar();
            if (lyraAvatar == null || !lyraAvatar.isValid || !lyraAvatar.isHuman)
            {
                Debug.LogError("Lyra's valid Humanoid avatar was not found.");
                return;
            }

            var clips = new Dictionary<string, AnimationClip>();
            foreach (string name in new[] { "rifle aiming idle", "walking", "rifle run", "jump forward",
                         "firing rifle", "walking backwards", "run backwards", "strafe", "strafe (2)" })
            {
                string path = Pack + name + ".fbx";
                foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    {
                        clips[name] = clip;
                        break;
                    }
            }
            AnimationClip customJump = BuildShooterJumpClip();
            if (customJump != null) clips["jump forward"] = customJump;
            foreach (string required in new[] { "rifle aiming idle", "walking", "rifle run", "jump forward", "firing rifle" })
                if (!clips.ContainsKey(required))
                {
                    Debug.LogError("Shooter Pack clip missing: " + required);
                    return;
                }

            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(OutputController) == null &&
                !AssetDatabase.CopyAsset(BaseController, OutputController))
            {
                Debug.LogError("Could not copy the Lyra controller.");
                return;
            }
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(OutputController);
            int replaced = 0;
            foreach (AnimatorControllerLayer layer in controller.layers)
                ReplaceMotions(layer.stateMachine, clips, ref replaced);

            EnsureParameter(controller, "Sliding", AnimatorControllerParameterType.Bool);
            EnsureParameter(controller, "Diving", AnimatorControllerParameterType.Bool);
            EnsureParameter(controller, "SlidePlayback", AnimatorControllerParameterType.Float);
            EnsureParameter(controller, "Fire", AnimatorControllerParameterType.Trigger);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState firing = null;
            foreach (ChildAnimatorState child in machine.states)
                if (child.state.name == "Firing Rifle") { firing = child.state; break; }
            if (firing == null)
            {
                firing = machine.AddState("Firing Rifle");
                firing.writeDefaultValues = true;
                AnimatorStateTransition enter = machine.AddAnyStateTransition(firing);
                enter.hasExitTime = false;
                enter.duration = 0.08f;
                enter.canTransitionToSelf = false;
                enter.AddCondition(AnimatorConditionMode.If, 0, "Fire");
                AnimatorStateTransition leave = firing.AddExitTransition();
                leave.hasExitTime = true;
                leave.exitTime = 0.9f;
                leave.duration = 0.1f;
            }
            firing.motion = clips["firing rifle"];

            AnimatorControllerLayer[] layers = controller.layers;
            layers[0].iKPass = true;
            controller.layers = layers;

            animator.runtimeAnimatorController = controller;
            animator.avatar = lyraAvatar;
            animator.applyRootMotion = false;
            if (animator.GetComponent<TutorialShooterAvatar>() == null)
                animator.gameObject.AddComponent<TutorialShooterAvatar>();
            EditorUtility.SetDirty(controller);
            EditorUtility.SetDirty(animator);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"Shooter Pack applied to tutorial Lyra: {replaced} motions replaced, firing state added.");
        }

        private static Avatar LoadLyraAvatar()
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(
                         "Assets/02_Prefabs/Player/Lyra/Lyra Vance.fbx"))
                if (asset is Avatar avatar) return avatar;
            return null;
        }

        private static Avatar LoadShooterAvatar()
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(ElaraModel))
                if (asset is Avatar avatar && avatar.isValid && avatar.isHuman) return avatar;
            return LoadLyraAvatar();
        }

        private static void EnsureParameter(AnimatorController controller, string name,
            AnimatorControllerParameterType type)
        {
            foreach (AnimatorControllerParameter parameter in controller.parameters)
                if (parameter.name == name) return;
            controller.AddParameter(name, type);
        }

        private static void ReplaceMotions(AnimatorStateMachine machine, Dictionary<string, AnimationClip> clips,
            ref int replaced)
        {
            foreach (ChildAnimatorState child in machine.states)
            {
                AnimatorState state = child.state;
                string name = state.name.ToLowerInvariant();
                if (name.Contains("idle")) { state.motion = clips["rifle aiming idle"]; replaced++; }
                else if (name.Contains("jump")) { state.motion = clips["jump forward"]; replaced++; }
                else if (state.motion is BlendTree tree) ReplaceBlendTree(tree, clips, ref replaced);
                else if (name.Contains("run")) { state.motion = clips["rifle run"]; replaced++; }
                else if (name.Contains("walk")) { state.motion = clips["walking"]; replaced++; }
            }
            foreach (ChildAnimatorStateMachine child in machine.stateMachines)
                ReplaceMotions(child.stateMachine, clips, ref replaced);
        }

        private static void ReplaceBlendTree(BlendTree tree, Dictionary<string, AnimationClip> clips, ref int replaced)
        {
            ChildMotion[] children = tree.children;
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i].motion is BlendTree nested)
                    ReplaceBlendTree(nested, clips, ref replaced);
                else if (children[i].motion is AnimationClip previous)
                {
                    string name = previous.name.ToLowerInvariant();
                    if (name.Contains("idle")) children[i].motion = clips["rifle aiming idle"];
                    else if (name.Contains("back") && name.Contains("run") && clips.ContainsKey("run backwards"))
                        children[i].motion = clips["run backwards"];
                    else if (name.Contains("back") && clips.ContainsKey("walking backwards"))
                        children[i].motion = clips["walking backwards"];
                    else if (name.Contains("strafe") && clips.ContainsKey("strafe"))
                        children[i].motion = clips["strafe"];
                    else if (name.Contains("run")) children[i].motion = clips["rifle run"];
                    else if (name.Contains("walk")) children[i].motion = clips["walking"];
                    else continue;
                    replaced++;
                }
            }
            tree.children = children;
        }
    }
}
