using UnityEditor;
using UnityEngine;

public static class RepairLyraLocomotion
{
    private const string AvatarModel = "Assets/02_Prefabs/Player/Lyra/Lyra Vance.fbx";

    private static readonly string[] LyraAnimationModels =
    {
        "Assets/02_Prefabs/Player/Lyra/LyraAnimations/Lyra Vance@Idle.fbx",
        "Assets/02_Prefabs/Player/Lyra/LyraAnimations/Lyra Vance@Standard Walk.fbx",
        "Assets/02_Prefabs/Player/Lyra/LyraAnimations/Lyra Vance@Running.fbx",
        "Assets/02_Prefabs/Player/Lyra/LyraAnimations/Lyra Vance@Run To Stop.fbx",
        "Assets/02_Prefabs/Player/Lyra/LyraAnimations/Lyra Vance@Run To Dive.fbx",
        "Assets/02_Prefabs/Player/Lyra/LyraAnimations/Lyra Vance@Running Slide.fbx",
        "Assets/02_Prefabs/Player/Lyra/LyraAnimations/Lyra Vance@Standing Jump.fbx",
        "Assets/02_Prefabs/Player/Lyra/LyraAnimations/Lyra Vance@Falling Back Death.fbx"
    };

    private static readonly string[] LoopingClips =
    {
        "Assets/02_Prefabs/Player/Lyra/LyraAnimations/Lyra Vance@Idle.fbx",
        "Assets/02_Prefabs/Player/Lyra/LyraAnimations/Lyra Vance@Standard Walk.fbx",
        "Assets/02_Prefabs/Player/Lyra/LyraAnimations/Lyra Vance@Running.fbx"
    };

    [MenuItem("Skyfall/Fix Lyra Animation Direction and Grounding")]
    private static void FixRetargetingAndGrounding()
    {
        var modelImporter = AssetImporter.GetAtPath(AvatarModel) as ModelImporter;
        if (modelImporter == null)
        {
            Debug.LogError($"Lyra model importer was not found: {AvatarModel}");
            return;
        }

        modelImporter.animationType = ModelImporterAnimationType.Human;
        // The character FBX is the source of its own rig; only animation FBXs
        // should use CopyFromOther with this Avatar.
        modelImporter.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        modelImporter.sourceAvatar = null;
        modelImporter.SaveAndReimport();

        Avatar lyraAvatar = null;
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(AvatarModel))
        {
            if (asset is Avatar avatar)
            {
                lyraAvatar = avatar;
                break;
            }
        }

        if (lyraAvatar == null || !lyraAvatar.isValid || !lyraAvatar.isHuman)
        {
            Debug.LogError($"Lyra Avatar is missing, invalid, or not Humanoid in {AvatarModel}; animation import settings were not changed.");
            return;
        }

        int updated = 0;
        foreach (string path in LyraAnimationModels)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError($"Lyra animation importer was not found: {path}");
                continue;
            }

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = lyraAvatar;

            ModelImporterClipAnimation[] clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0)
                clips = importer.defaultClipAnimations;

            if (clips == null || clips.Length == 0)
            {
                Debug.LogError($"No animation clips were found in {path}; retargeting was skipped.");
                continue;
            }

            bool isLocomotion = path == LoopingClips[0] || path == LoopingClips[1] || path == LoopingClips[2];
            foreach (var clip in clips)
            {
                if (!isLocomotion) continue;
                clip.heightFromFeet = true;
                clip.keepOriginalPositionY = false;
            }

            if (clips != null && clips.Length > 0)
                importer.clipAnimations = clips;

            importer.SaveAndReimport();
            updated++;
            Debug.Log($"Retargeted Lyra animation to Lyra Avatar{(isLocomotion ? " and aligned locomotion feet" : string.Empty)}: {path}");
        }

        Debug.Log($"Lyra animation retargeting and grounding finished: {updated}/{LyraAnimationModels.Length} files updated.");
    }

    [MenuItem("Skyfall/Fix Lyra Locomotion Loops")]
    private static void FixLoopingClips()
    {
        int changed = 0;
        foreach (string path in LoopingClips)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError($"Lyra animation importer was not found: {path}");
                continue;
            }

            ModelImporterClipAnimation[] clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0)
                clips = importer.defaultClipAnimations;

            if (clips == null || clips.Length == 0)
            {
                Debug.LogError($"No animation clips were found in {path}");
                continue;
            }

            foreach (var clip in clips)
            {
                clip.loopTime = true;
                clip.loopPose = true;
            }

            importer.clipAnimations = clips;
            importer.SaveAndReimport();
            changed += clips.Length;
            Debug.Log($"Enabled looping for {clips.Length} Lyra locomotion clip(s): {path}");
        }

        Debug.Log($"Lyra locomotion loop repair finished: {changed} clips updated.");
    }

    [MenuItem("Skyfall/Validate Lyra Humanoid Animations")]
    private static void ValidateHumanoidAnimations()
    {
        Avatar avatar = null;
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(AvatarModel))
        {
            if (asset is Avatar candidate)
            {
                avatar = candidate;
                break;
            }
        }

        Debug.Log($"Lyra source Avatar: present={avatar != null}, valid={avatar != null && avatar.isValid}, humanoid={avatar != null && avatar.isHuman}");

        int total = 0;
        int humanoid = 0;
        foreach (string path in LyraAnimationModels)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (!(asset is AnimationClip clip) || clip.name.StartsWith("__preview__")) continue;
                total++;
                if (clip.humanMotion) humanoid++;
                Debug.Log($"Lyra clip '{clip.name}': humanMotion={clip.humanMotion}, length={clip.length:F2}s, source={path}");
            }
        }

        Debug.Log($"Lyra humanoid animation validation: {humanoid}/{total} clips contain humanoid motion.");
    }
}
