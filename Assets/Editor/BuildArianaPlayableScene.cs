using System;
using System.Linq;
using Skyfall.Player.Animation;
using Skyfall.Player.CameraRig;
using Skyfall.Player.Input;
using Skyfall.Player.Movement;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildArianaPlayableScene
{
    private const string ScenePath = "Assets/00_Scenes/BiomeNature.unity";
    private const string CharacterFolder = "Assets/03_Models/Characters";
    private const string RiggedModelPath = CharacterFolder + "/Ariana_Rigged.fbx";
    private const string AnimationFolder = "Assets/02_Prefabs/Player/PlayerAnimations";
    private const string IdleSourcePath = AnimationFolder + "/Ariana@Idle 1.fbx";
    private const string WalkSourcePath = AnimationFolder + "/Ariana@Standard Walk.fbx";
    private const string RunSourcePath = AnimationFolder + "/Ariana@Running.fbx";
    private const string RunToStopSourcePath = AnimationFolder + "/Ariana@Run To Stop.fbx";
    private const string RunToDiveSourcePath = AnimationFolder + "/Ariana@Run To Dive.fbx";
    private const string RunningSlideSourcePath = AnimationFolder + "/Ariana@Running Slide.fbx";
    private const string JumpSourcePath = AnimationFolder + "/Ariana@Jumping.fbx";
    private const string ControllerPath = CharacterFolder + "/Ariana_Locomotion.controller";
    private const string PrefabPath = "Assets/02_Prefabs/Player/ArianaPlayable.prefab";
    private const string ProfilePath = "Assets/05_ScriptableObjects/Player/Ariana_Movement.asset";

    [MenuItem("Skyfall/Player/Build Ariana Playable Scene")]
    public static void Build()
    {
        ConfigureHumanoidImport(RiggedModelPath);
        ConfigureAnimationImport(IdleSourcePath, true);
        ConfigureAnimationImport(WalkSourcePath, true);
        ConfigureAnimationImport(RunSourcePath, true);
        ConfigureAnimationImport(RunToStopSourcePath, false);
        ConfigureAnimationImport(RunToDiveSourcePath, false);
        ConfigureAnimationImport(RunningSlideSourcePath, false);
        ConfigureAnimationImport(JumpSourcePath, false);
        AssetDatabase.Refresh();

        AnimationClip idleClip = LoadClip(IdleSourcePath);
        AnimationClip walkClip = LoadClip(WalkSourcePath);
        AnimationClip runClip = LoadClip(RunSourcePath);
        AnimationClip stopClip = LoadClip(RunToStopSourcePath);
        AnimationClip diveClip = LoadClip(RunToDiveSourcePath);
        AnimationClip slideClip = LoadClip(RunningSlideSourcePath);
        AnimationClip jumpClip = LoadClip(JumpSourcePath);
        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(RiggedModelPath);
        if (idleClip == null || walkClip == null || runClip == null || stopClip == null || diveClip == null || slideClip == null || jumpClip == null || modelAsset == null)
            throw new InvalidOperationException("Unity no pudo importar el rig de Ariana o alguno de sus clips de locomoción.");

        AnimatorController animatorController = BuildController(idleClip, walkClip, runClip, stopClip, diveClip, slideClip, jumpClip);
        PlayerMovementProfile profile = AssetDatabase.LoadAssetAtPath<PlayerMovementProfile>(ProfilePath);
        if (profile == null) throw new InvalidOperationException("No se encontró Ariana_Movement.asset.");

        GameObject prefab = BuildPrefab(modelAsset, animatorController, profile);
        AlignFeetToGround();
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        if (!scene.IsValid() || !scene.isLoaded)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameObject[] sceneRoots = scene.GetRootGameObjects();
        GameObject existingPlayable = sceneRoots.FirstOrDefault(root => root.GetComponent<PlayerMotor>() != null);
        GameObject previousAriana = sceneRoots.FirstOrDefault(root => root.name.StartsWith("Ariana", StringComparison.OrdinalIgnoreCase));
        Vector3 spawn = existingPlayable != null
            ? existingPlayable.transform.position
            : previousAriana != null ? previousAriana.transform.position : new Vector3(750f, 10f, 590f);

        foreach (GameObject oldRoot in sceneRoots)
            if (oldRoot.name.StartsWith("Ariana", StringComparison.OrdinalIgnoreCase))
                UnityEngine.Object.DestroyImmediate(oldRoot);

        GameObject player = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
        if (player == null) throw new InvalidOperationException("No se pudo instanciar ArianaPlayable.prefab.");
        player.name = "Ariana";
        PlaceOnTerrain(ref spawn);
        player.transform.position = spawn;

        PlayerInputReader input = player.GetComponent<PlayerInputReader>();
        PlayerMotor motor = player.GetComponent<PlayerMotor>();
        Camera mainCamera = Camera.main;
        ThirdPersonCameraRig cameraRig = mainCamera != null ? mainCamera.GetComponent<ThirdPersonCameraRig>() : null;
        if (cameraRig != null) cameraRig.Configure(player.transform, input);
        motor.Configure(profile, mainCamera != null ? mainCamera.transform : null, input);

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Unity no pudo guardar BiomeNature.unity.");
        AssetDatabase.SaveAssets();
        Debug.Log("Ariana ya es controlable en BiomeNature. WASD camina; Shift corre; Espacio salta.");
    }

    /// <summary>
    /// Reajusta la cápsula del prefab ArianaPlayable y sus ajustes de sondeo de suelo al tamaño real
    /// de la malla. No toca la escena ni las animaciones.
    /// </summary>
    [MenuItem("Skyfall/Player/Fit Ariana Character Collider")]
    public static void FitArianaCollider()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Sal del modo Play antes de reajustar el collider.");

        GameObject contents = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            CharacterController controller = contents.GetComponent<CharacterController>();
            PlayerMotor motor = contents.GetComponent<PlayerMotor>();
            if (controller == null || motor == null)
                throw new InvalidOperationException("ArianaPlayable.prefab no tiene CharacterController o PlayerMotor.");

            FitCharacterController(controller, GetLocalBounds(contents), true);
            ApplyGroundProbeSettings(motor, contents);
            EditorUtility.SetDirty(controller);
            EditorUtility.SetDirty(motor);
            PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Cápsula de Ariana ajustada al tamaño real del modelo.");
    }

    /// <summary>
    /// Activa el speed matching en el controlador existente: el estado Running escala su
    /// velocidad de reproducción según la velocidad real del personaje para que los pies no patinen.
    /// </summary>
    [MenuItem("Skyfall/Player/Apply Locomotion Speed Matching")]
    public static void ApplyLocomotionSpeedMatching()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null) throw new InvalidOperationException("No se encontró Ariana_Locomotion.controller.");

        bool needRun = !controller.parameters.Any(parameter => parameter.name == "RunPlayback");
        if (needRun) controller.AddParameter("RunPlayback", AnimatorControllerParameterType.Float);

        // Valor por defecto 1 (velocidad normal del clip) para que nunca arranque congelado.
        AnimatorControllerParameter[] parameters = controller.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            if (parameters[i].name == "RunPlayback")
                parameters[i].defaultFloat = 1f;
        }
        controller.parameters = parameters;

        AnimatorControllerLayer[] layers = controller.layers;
        int patched = 0;
        foreach (var child in layers[0].stateMachine.states)
        {
            AnimatorState state = child.state;
            if (state.name == "Running")
            {
                state.speedParameterActive = true;
                state.speedParameter = "RunPlayback";
                patched++;
            }
        }

        controller.layers = layers;
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        Debug.Log("Speed matching aplicado a " + patched + " estados de Ariana.");
    }

    /// <summary>
    /// Activa el pase de IK en el controlador y añade el componente PlayerFootIK al prefab,
    /// para que los pies se adapten al terreno (cuestas, escalones, bordes).
    /// </summary>
    [MenuItem("Skyfall/Player/Enable Ariana Procedural Foot IK")]
    public static void EnableProceduralFootIK()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null) throw new InvalidOperationException("No se encontró Ariana_Locomotion.controller.");

        AnimatorControllerLayer[] layers = controller.layers;
        bool changed = false;
        for (int i = 0; i < layers.Length; i++)
        {
            if (layers[i].iKPass) continue;
            layers[i].iKPass = true;
            changed = true;
        }
        if (changed)
        {
            controller.layers = layers;
            EditorUtility.SetDirty(controller);
        }

        GameObject contents = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            PlayerMotor motor = contents.GetComponent<PlayerMotor>();
            Animator animator = contents.GetComponentInChildren<Animator>(true);
            if (motor == null || animator == null)
                throw new InvalidOperationException("ArianaPlayable.prefab no tiene PlayerMotor o Animator.");

            PlayerFootIK footIK = animator.GetComponent<PlayerFootIK>();
            if (footIK == null) footIK = animator.gameObject.AddComponent<PlayerFootIK>();
            footIK.Configure(motor);
            EditorUtility.SetDirty(footIK);

            PlayerArmIK armIK = animator.GetComponent<PlayerArmIK>();
            if (armIK == null) armIK = animator.gameObject.AddComponent<PlayerArmIK>();
            armIK.Configure(motor);
            EditorUtility.SetDirty(armIK);

            PlayerDeathAnimation deathAnimation = animator.GetComponent<PlayerDeathAnimation>();
            if (deathAnimation == null) deathAnimation = animator.gameObject.AddComponent<PlayerDeathAnimation>();
            deathAnimation.Configure(motor);
            EditorUtility.SetDirty(deathAnimation);

            PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("Animaciones procedurales activadas en Ariana (pase IK + PlayerFootIK + PlayerArmIK + PlayerDeathAnimation).");
    }

    [MenuItem("Skyfall/Player/Apply Ariana Animation Set")]
    public static void ApplyArianaAnimationSet()
    {
        ConfigureAnimationImport(IdleSourcePath, true);
        ConfigureAnimationImport(WalkSourcePath, true);
        ConfigureAnimationImport(RunSourcePath, true);
        ConfigureAnimationImport(RunToStopSourcePath, false);
        ConfigureAnimationImport(RunToDiveSourcePath, false);
        ConfigureAnimationImport(RunningSlideSourcePath, false);
        ConfigureAnimationImport(JumpSourcePath, false);
        AssetDatabase.Refresh();

        AnimationClip idleClip = LoadClip(IdleSourcePath);
        AnimationClip walkClip = LoadClip(WalkSourcePath);
        AnimationClip runClip = LoadClip(RunSourcePath);
        AnimationClip stopClip = LoadClip(RunToStopSourcePath);
        AnimationClip diveClip = LoadClip(RunToDiveSourcePath);
        AnimationClip slideClip = LoadClip(RunningSlideSourcePath);
        AnimationClip jumpClip = LoadClip(JumpSourcePath);
        if (idleClip == null || walkClip == null || runClip == null || stopClip == null || diveClip == null || slideClip == null || jumpClip == null)
            throw new InvalidOperationException("No se encontraron todos los clips de locomoción de Ariana en Assets.");

        BuildController(idleClip, walkClip, runClip, stopClip, diveClip, slideClip, jumpClip);
        AssetDatabase.SaveAssets();
        Debug.Log("Animator de Ariana actualizado: Idle 1, Standard Walk, Running, Run To Stop, Running Slide y Jumping.");
    }

    private static void ConfigureHumanoidImport(string path)
    {
        ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null) throw new InvalidOperationException("No se encontró el FBX: " + path);
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = false;
        importer.SaveAndReimport();
    }

    /// <summary>
    /// Los clips de Mixamo se importan como Humanoid generando un Avatar propio a partir del propio
    /// clip. Copiar el Avatar del rig falla porque la jerarquía de los clips empieza en mixamorig:Hips
    /// y la del rig en Ariana_Rig, así que Unity descarta todos los clips.
    /// </summary>
    private static void ConfigureAnimationImport(string path, bool loop)
    {
        ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null) throw new InvalidOperationException("No se encontró el FBX de animación: " + path);
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        importer.SaveAndReimport();

        // Las animaciones por defecto sólo aparecen después del primer reimport con importAnimation activo.
        importer = AssetImporter.GetAtPath(path) as ModelImporter;
        ModelImporterClipAnimation[] clips = importer.clipAnimations;
        if (clips == null || clips.Length == 0) clips = importer.defaultClipAnimations;
        if (clips == null || clips.Length == 0)
            throw new InvalidOperationException("El FBX no contiene un clip importable: " + path);
        for (int i = 0; i < clips.Length; i++) clips[i].loopTime = loop;
        importer.clipAnimations = clips;
        importer.SaveAndReimport();
    }

    private static AnimationClip LoadClip(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<AnimationClip>()
            .FirstOrDefault(clip => !clip.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase));
    }

    private static AnimatorController BuildController(
        AnimationClip idleClip, AnimationClip walkClip, AnimationClip runClip,
        AnimationClip stopClip, AnimationClip diveClip, AnimationClip slideClip, AnimationClip jumpClip)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        AnimatorControllerLayer[] layers = controller.layers;
        layers[0].defaultWeight = 1f;
        // Necesario para que OnAnimatorIK (Foot IK y ajuste del slide al suelo) se ejecute.
        layers[0].iKPass = true;
        controller.layers = layers;
        controller.parameters = Array.Empty<AnimatorControllerParameter>();
        controller.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Sprinting", AnimatorControllerParameterType.Bool);
        controller.AddParameter("WalkPlayback", AnimatorControllerParameterType.Float);
        controller.AddParameter("RunPlayback", AnimatorControllerParameterType.Float);
        controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Dive", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Sliding", AnimatorControllerParameterType.Bool);
        controller.AddParameter("SlidePlayback", AnimatorControllerParameterType.Float);
        controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
        AnimatorControllerParameter[] defaultedParameters = controller.parameters;
        for (int i = 0; i < defaultedParameters.Length; i++)
            if (defaultedParameters[i].name == "WalkPlayback" || defaultedParameters[i].name == "RunPlayback" || defaultedParameters[i].name == "SlidePlayback")
                defaultedParameters[i].defaultFloat = 1f;
        controller.parameters = defaultedParameters;

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        foreach (AnimatorStateTransition transition in machine.anyStateTransitions)
            machine.RemoveAnyStateTransition(transition);
        foreach (AnimatorTransition transition in machine.entryTransitions)
            machine.RemoveEntryTransition(transition);
        foreach (var child in machine.stateMachines)
            machine.RemoveStateMachine(child.stateMachine);
        foreach (AnimatorState state in machine.states.Select(child => child.state).ToArray())
        {
            foreach (AnimatorStateTransition transition in state.transitions)
                state.RemoveTransition(transition);
            machine.RemoveState(state);
        }
        foreach (var parameterName in new[] { "Sliding", "Diving", "SlidePlayback" })
        {
            if (controller.parameters.Any(parameter => parameter.name == parameterName)) continue;
            controller.AddParameter(parameterName, parameterName == "SlidePlayback"
                ? AnimatorControllerParameterType.Float
                : AnimatorControllerParameterType.Bool);
        }

        AnimatorState idle = machine.AddState("Idle 1");
        AnimatorState walk = machine.AddState("Standard Walk");
        AnimatorState run = machine.AddState("Running");
        AnimatorState stop = machine.AddState("Run To Stop");
        AnimatorState dive = machine.AddState("Run To Dive");
        AnimatorState slide = machine.AddState("Running Slide");
        AnimatorState jump = machine.AddState("Jumping");
        idle.motion = idleClip;
        walk.motion = walkClip;
        run.motion = runClip;
        stop.motion = stopClip;
        dive.motion = diveClip;
        slide.motion = slideClip;
        jump.motion = jumpClip;
        slide.speedParameterActive = true;
        slide.speedParameter = "SlidePlayback";
        walk.speedParameterActive = true;
        walk.speedParameter = "WalkPlayback";
        run.speedParameterActive = true;
        run.speedParameter = "RunPlayback";
        machine.defaultState = idle;

        AddTransition(idle, walk, 0.12f,
            (AnimatorConditionMode.Greater, 0.1f, "MoveSpeed"),
            (AnimatorConditionMode.IfNot, 0f, "Sprinting"));
        AddTransition(idle, run, 0.12f,
            (AnimatorConditionMode.Greater, 0.1f, "MoveSpeed"),
            (AnimatorConditionMode.If, 0f, "Sprinting"));
        AddTransition(walk, idle, 0.15f,
            (AnimatorConditionMode.Less, 0.1f, "MoveSpeed"));
        AddTransition(walk, run, 0.15f,
            (AnimatorConditionMode.If, 0f, "Sprinting"),
            (AnimatorConditionMode.Greater, 0.1f, "MoveSpeed"));
        AddTransition(run, walk, 0.15f,
            (AnimatorConditionMode.IfNot, 0f, "Sprinting"),
            (AnimatorConditionMode.Greater, 0.6f, "MoveSpeed"));
        AddTransition(run, stop, 0.1f,
            (AnimatorConditionMode.Less, 0.15f, "MoveSpeed"));

        AnimatorStateTransition stopToIdle = stop.AddTransition(idle);
        stopToIdle.hasExitTime = true;
        stopToIdle.exitTime = 0.85f;
        stopToIdle.duration = 0.2f;
        AddTransition(stop, walk, 0.12f,
            (AnimatorConditionMode.Greater, 0.1f, "MoveSpeed"),
            (AnimatorConditionMode.IfNot, 0f, "Sprinting"));
        AddTransition(stop, run, 0.12f,
            (AnimatorConditionMode.Greater, 0.1f, "MoveSpeed"),
            (AnimatorConditionMode.If, 0f, "Sprinting"));

        AnimatorStateTransition anyToJump = machine.AddAnyStateTransition(jump);
        anyToJump.hasExitTime = false;
        anyToJump.duration = 0.1f;
        anyToJump.canTransitionToSelf = false;
        anyToJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");

        AnimatorStateTransition anyToDive = machine.AddAnyStateTransition(dive);
        anyToDive.hasExitTime = false;
        anyToDive.duration = 0.1f;
        anyToDive.canTransitionToSelf = false;
        anyToDive.AddCondition(AnimatorConditionMode.If, 0f, "Dive");

        AnimatorStateTransition diveToSlide = dive.AddTransition(slide);
        diveToSlide.hasExitTime = true;
        diveToSlide.exitTime = 0.9f;
        diveToSlide.duration = 0.08f;

        AnimatorStateTransition anyToDiveEntry = machine.AddAnyStateTransition(dive);
        anyToDiveEntry.hasExitTime = false;
        anyToDiveEntry.duration = 0.08f;
        anyToDiveEntry.canTransitionToSelf = false;
        anyToDiveEntry.AddCondition(AnimatorConditionMode.If, 0f, "Dive");

        AddSlideExit(slide, idle,
            (AnimatorConditionMode.Less, 0.1f, "MoveSpeed"));
        AddSlideExit(slide, walk,
            (AnimatorConditionMode.Greater, 0.1f, "MoveSpeed"),
            (AnimatorConditionMode.IfNot, 0f, "Sprinting"));
        AddSlideExit(slide, run,
            (AnimatorConditionMode.Greater, 0.1f, "MoveSpeed"),
            (AnimatorConditionMode.If, 0f, "Sprinting"));

        AddLandingTransition(jump, idle, 0.18f,
            (AnimatorConditionMode.Less, 0.1f, "MoveSpeed"));
        AddLandingTransition(jump, walk, 0.15f,
            (AnimatorConditionMode.Greater, 0.1f, "MoveSpeed"),
            (AnimatorConditionMode.IfNot, 0f, "Sprinting"));
        AddLandingTransition(jump, run, 0.15f,
            (AnimatorConditionMode.Greater, 0.1f, "MoveSpeed"),
            (AnimatorConditionMode.If, 0f, "Sprinting"));

        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void AddTransition(AnimatorState from, AnimatorState to, float duration,
        params (AnimatorConditionMode mode, float threshold, string parameter)[] conditions)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = false;
        transition.duration = duration;
        foreach (var condition in conditions)
            transition.AddCondition(condition.mode, condition.threshold, condition.parameter);
    }

    private static void AddLandingTransition(AnimatorState from, AnimatorState to, float duration,
        params (AnimatorConditionMode mode, float threshold, string parameter)[] conditions)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = false;
        transition.duration = duration;
        transition.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
        foreach (var condition in conditions)
            transition.AddCondition(condition.mode, condition.threshold, condition.parameter);
    }

    private static void AddDiveExit(AnimatorState from, AnimatorState to, float exitTime,
        params (AnimatorConditionMode mode, float threshold, string parameter)[] conditions)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = true;
        transition.exitTime = exitTime;
        transition.duration = 0.15f;
        foreach (var condition in conditions)
            transition.AddCondition(condition.mode, condition.threshold, condition.parameter);
    }

    private static void AddSlideExit(AnimatorState from, AnimatorState to,
        params (AnimatorConditionMode mode, float threshold, string parameter)[] conditions)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = false;
        transition.duration = 0.15f;
        transition.AddCondition(AnimatorConditionMode.IfNot, 0f, "Sliding");
        foreach (var condition in conditions)
            transition.AddCondition(condition.mode, condition.threshold, condition.parameter);
    }

    private static GameObject BuildPrefab(GameObject modelAsset, AnimatorController controller, PlayerMovementProfile profile)
    {
        GameObject root = new GameObject("Ariana");
        root.layer = 2;
        GameObject visuals = PrefabUtility.InstantiatePrefab(modelAsset) as GameObject;
        if (visuals == null) visuals = UnityEngine.Object.Instantiate(modelAsset);
        visuals.name = "Visuals";
        visuals.transform.SetParent(root.transform, false);
        SetLayerRecursively(visuals, 2);

        Animator animator = visuals.GetComponent<Animator>();
        if (animator == null) animator = visuals.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        Avatar rigAvatar = AssetDatabase.LoadAllAssetsAtPath(RiggedModelPath)
            .OfType<Avatar>()
            .FirstOrDefault(avatar => avatar.isValid && avatar.isHuman);
        animator.avatar = rigAvatar;
        if (animator.avatar == null)
            throw new InvalidOperationException("El rig de Ariana no generó un Avatar Humanoid válido.");
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        Bounds bounds = GetBounds(visuals);
        if (bounds.size.y < 0.1f)
            throw new InvalidOperationException("La malla OBJ no tiene una altura válida para el personaje.");
        visuals.transform.localPosition += Vector3.up * -bounds.min.y;

        PlayerInputReader input = root.AddComponent<PlayerInputReader>();
        CharacterController characterController = root.AddComponent<CharacterController>();
        PlayerMotor motor = root.AddComponent<PlayerMotor>();
        FitCharacterController(characterController, GetLocalBounds(root), true);
        ApplyGroundProbeSettings(motor, root);
        motor.Configure(profile, null, input);
        PlayerAnimationDriver animationDriver = visuals.AddComponent<PlayerAnimationDriver>();
        animationDriver.Configure(motor);
        PlayerFootIK footIK = visuals.AddComponent<PlayerFootIK>();
        footIK.Configure(motor);
        PlayerSlideGrounding slideGrounding = visuals.AddComponent<PlayerSlideGrounding>();
        slideGrounding.Configure(motor);
        PlayerArmIK armIK = visuals.AddComponent<PlayerArmIK>();
        armIK.Configure(motor);
        PlayerDeathAnimation deathAnimation = visuals.AddComponent<PlayerDeathAnimation>();
        deathAnimation.Configure(motor);

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        if (savedPrefab == null) throw new InvalidOperationException("No se pudo guardar ArianaPlayable.prefab.");
        return savedPrefab;
    }

    /// <summary>
    /// Ajusta la cápsula del CharacterController al tamaño real de la malla: altura = alto del
    /// personaje, radio = mitad de su anchura/profundidad, stepOffset proporcional y skinWidth fino.
    /// </summary>
    private static void FitCharacterController(CharacterController controller, Bounds localBounds, bool snapFeetToOrigin)
    {
        float height = Mathf.Max(0.4f, localBounds.size.y);
        float width = Mathf.Max(0.1f, Mathf.Max(localBounds.size.x, localBounds.size.z));
        float radius = Mathf.Clamp(width * 0.42f, 0.06f, height * 0.45f);
        float bottom = snapFeetToOrigin ? 0f : localBounds.min.y;

        controller.height = height;
        controller.radius = radius;
        controller.center = new Vector3(localBounds.center.x, bottom + height * 0.5f, localBounds.center.z);
        controller.slopeLimit = 50f;
        controller.stepOffset = Mathf.Min(height * 0.18f, height - radius * 2f);
        controller.skinWidth = Mathf.Max(0.008f, radius * 0.08f);
        controller.minMoveDistance = 0f;
    }

    /// <summary>
    /// Baja el modelo hasta que la planta real del pie (vértices de la malla en Idle, no el
    /// bounding box) coincide con el fondo de la cápsula, compensando además el skinWidth del
    /// CharacterController, que lo mantiene separado del suelo.
    /// </summary>
    [MenuItem("Skyfall/Player/Align Ariana Feet To Ground")]
    public static void AlignFeetToGround()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Sal del modo Play antes de alinear los pies.");

        GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefabAsset == null) throw new InvalidOperationException("No se encontró ArianaPlayable.prefab.");

        float offset = MeasureFeetOffset(prefabAsset);
        GameObject contents = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            Transform visuals = contents.transform.Find("Visuals");
            if (visuals == null) throw new InvalidOperationException("ArianaPlayable.prefab no tiene el hijo Visuals.");
            visuals.localPosition -= Vector3.up * offset;
            EditorUtility.SetDirty(visuals);
            PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Pies de Ariana alineados con el suelo (corrección: " + offset.ToString("F3") + " m).");
    }

    /// <summary>
    /// Distancia entre la planta del pie (vértice más bajo en la pose de Idle) y el fondo de la
    /// cápsula, más el skinWidth del CharacterController, que hace flotar la cápsula unos milímetros.
    /// </summary>
    private static float MeasureFeetOffset(GameObject prefab)
    {
        Scene preview = EditorSceneManager.NewPreviewScene();
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview);
        try
        {
            Animator animator = instance.GetComponentInChildren<Animator>(true);
            CharacterController controller = instance.GetComponent<CharacterController>();
            SkinnedMeshRenderer skinned = instance.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (animator == null || controller == null || skinned == null)
                throw new InvalidOperationException("El prefab de Ariana no tiene Animator, CharacterController o SkinnedMeshRenderer.");

            animator.SetFloat("MoveSpeed", 0f);
            for (int i = 0; i < 12; i++) animator.Update(0.2f);

            UnityEngine.Mesh baked = new UnityEngine.Mesh();
            try
            {
                skinned.BakeMesh(baked, true);
                Vector3[] vertices = baked.vertices;
                float lowest = float.PositiveInfinity;
                for (int i = 0; i < vertices.Length; i++)
                {
                    float localY = skinned.transform.TransformPoint(vertices[i]).y - instance.transform.position.y;
                    if (localY < lowest) lowest = localY;
                }

                float capsuleBottom = controller.center.y - controller.height * 0.5f;
                return Mathf.Max(0f, lowest - capsuleBottom + controller.skinWidth);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(baked);
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(instance);
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    /// <summary>Variables de sondeo de suelo proporcionales al tamaño del personaje.</summary>
    private static void ApplyGroundProbeSettings(PlayerMotor motor, GameObject target)
    {
        CharacterController controller = target.GetComponent<CharacterController>();
        if (controller == null) return;
        SerializedObject serialized = new SerializedObject(motor);
        serialized.FindProperty("groundMask").intValue = ~0;
        serialized.FindProperty("groundProbeDistance").floatValue = Mathf.Max(0.06f, controller.radius * 0.5f);
        serialized.FindProperty("groundSnapDistance").floatValue = Mathf.Max(0.25f, controller.height * 0.3f);
        serialized.FindProperty("maxGroundSlope").floatValue = controller.slopeLimit + 5f;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Bounds GetBounds(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds(root.transform.position, Vector3.zero);
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    /// <summary>Bounds combinados de todos los renderers expresados en el espacio local del objeto.</summary>
    private static Bounds GetLocalBounds(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds(Vector3.zero, Vector3.zero);
        Bounds local = default;
        bool hasBounds = false;
        foreach (Renderer renderer in renderers)
        {
            Bounds worldBounds = renderer.bounds;
            Vector3 min = root.transform.InverseTransformPoint(worldBounds.min);
            Vector3 max = root.transform.InverseTransformPoint(worldBounds.max);
            Bounds rendererBounds = new Bounds(
                (min + max) * 0.5f,
                new Vector3(Mathf.Abs(max.x - min.x), Mathf.Abs(max.y - min.y), Mathf.Abs(max.z - min.z)));
            if (!hasBounds) { local = rendererBounds; hasBounds = true; }
            else local.Encapsulate(rendererBounds);
        }
        return local;
    }

    private static void PlaceOnTerrain(ref Vector3 position)
    {
        float bestHeight = float.NegativeInfinity;
        foreach (Terrain terrain in Terrain.activeTerrains)
        {
            if (terrain == null || terrain.terrainData == null) continue;
            Vector3 origin = terrain.transform.position;
            Vector3 size = terrain.terrainData.size;
            if (position.x < origin.x || position.x > origin.x + size.x
                || position.z < origin.z || position.z > origin.z + size.z) continue;
            bestHeight = Mathf.Max(bestHeight, origin.y + terrain.SampleHeight(position));
        }
        if (!float.IsNegativeInfinity(bestHeight)) position.y = bestHeight + 0.05f;
    }

    private static void SetLayerRecursively(GameObject obj, int layer)
    {
        obj.layer = layer;
        foreach (Transform child in obj.transform) SetLayerRecursively(child.gameObject, layer);
    }
}
