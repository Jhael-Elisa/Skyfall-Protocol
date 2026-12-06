using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Skyfall.Editor
{
    /// <summary>
    /// Editor tool to add missing Falling and Landing states to player animator controllers.
    /// Run from: Tools > Skyfall > Fix Animator Controllers
    /// </summary>
    public static class FixAnimatorController
    {
        private const string ArianaControllerPath = "Assets/03_Models/Characters/Ariana_Locomotion.controller";
        private const string ElaraControllerPath = "Assets/02_Prefabs/Player/Online/CharacterLocomotion02.controller";

        [MenuItem("Tools/Skyfall/Fix Animator Controllers (Add Falling/Landing)")]
        public static void FixAllControllers()
        {
            FixController(ArianaControllerPath, "Ariana");
            FixController(ElaraControllerPath, "Elara");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[FixAnimatorController] Done. Check controllers for new Falling/Landing states.");
        }

        private static void FixController(string controllerPath, string characterName)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null)
            {
                Debug.LogError($"[FixAnimatorController] Controller not found: {controllerPath}");
                return;
            }

            var stateMachine = controller.layers[0].stateMachine;
            var parameters = controller.parameters.ToList();

            // Ensure Grounded parameter exists
            if (!parameters.Any(p => p.name == "Grounded" && p.type == AnimatorControllerParameterType.Bool))
            {
                controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
                Debug.Log($"[FixAnimatorController] Added Grounded parameter to {characterName}");
            }

            // Find existing states
            var idleState = stateMachine.states.FirstOrDefault(s => s.state.name.Contains("Idle")).state;
            var jumpState = stateMachine.states.FirstOrDefault(s => s.state.name.Contains("Jumping")).state;
            var runState = stateMachine.states.FirstOrDefault(s => s.state.name.Contains("Running")).state;
            var walkState = stateMachine.states.FirstOrDefault(s => s.state.name.Contains("Walk")).state;

            if (idleState == null || jumpState == null)
            {
                Debug.LogError($"[FixAnimatorController] Missing Idle or Jumping state in {characterName}");
                return;
            }

            // Find or create Falling state
            var fallingState = stateMachine.states.FirstOrDefault(s => s.state.name == "Falling").state;
            if (fallingState == null)
            {
                fallingState = stateMachine.AddState("Falling", new Vector3(300, 100, 0));
                fallingState.writeDefaultValues = false;
                // Try to assign Falling animation clip
                var fallingClip = FindFallingClip(characterName);
                if (fallingClip != null)
                {
                    fallingState.motion = fallingClip;
                    fallingState.cycleOffset = 0f;
                    fallingState.timeParameterActive = false;
                    Debug.Log($"[FixAnimatorController] Assigned Falling clip to {characterName}: {fallingClip.name}");
                }
                else
                {
                    // Fallback: use Jumping clip as falling loop
                    fallingState.motion = jumpState.motion;
                    Debug.LogWarning($"[FixAnimatorController] No Falling clip found for {characterName}, using Jumping clip as fallback");
                }
            }

            // Find or create Landing state
            var landingState = stateMachine.states.FirstOrDefault(s => s.state.name == "Landing").state;
            if (landingState == null)
            {
                landingState = stateMachine.AddState("Landing", new Vector3(500, 100, 0));
                landingState.writeDefaultValues = false;
                // Landing is a one-shot, use Idle clip but we'll transition quickly
                landingState.motion = idleState.motion;
            }

            // ---- TRANSITIONS ----

            // 1. Jumping -> Falling (when !Grounded)
            AddTransitionIfMissing(jumpState, fallingState, "JumpToFalling", new[]
            {
                new AnimatorCondition { mode = AnimatorConditionMode.IfNot, parameter = "Grounded", threshold = 0f }
            }, hasExitTime: false, exitTime: 0f, duration: 0.1f);

            // 2. Falling -> Landing (when Grounded becomes true)
            AddTransitionIfMissing(fallingState, landingState, "FallingToLanding", new[]
            {
                new AnimatorCondition { mode = AnimatorConditionMode.If, parameter = "Grounded", threshold = 0f }
            }, hasExitTime: false, exitTime: 0f, duration: 0.1f);

            // 3. Landing -> Idle (exit time ~0.9)
            AddTransitionIfMissing(landingState, idleState, "LandingToIdle", new AnimatorCondition[0],
                hasExitTime: true, exitTime: 0.9f, duration: 0.15f);

            // 4. Landing -> Running (if moving fast)
            if (runState != null)
            {
                AddTransitionIfMissing(landingState, runState, "LandingToRun", new[]
                {
                    new AnimatorCondition { mode = AnimatorConditionMode.Greater, parameter = "MoveSpeed", threshold = 0.3f }
                }, hasExitTime: true, exitTime: 0.9f, duration: 0.15f);
            }

            // 5. Landing -> Walk (if moving slow)
            if (walkState != null)
            {
                AddTransitionIfMissing(landingState, walkState, "LandingToWalk", new[]
                {
                    new AnimatorCondition { mode = AnimatorConditionMode.Greater, parameter = "MoveSpeed", threshold = 0.05f },
                    new AnimatorCondition { mode = AnimatorConditionMode.Less, parameter = "MoveSpeed", threshold = 0.3f }
                }, hasExitTime: true, exitTime: 0.9f, duration: 0.15f);
            }

            // Also add transition from Jumping directly to Landing (for short hops)
            AddTransitionIfMissing(jumpState, landingState, "JumpToLanding", new[]
            {
                new AnimatorCondition { mode = AnimatorConditionMode.If, parameter = "Grounded", threshold = 0f }
            }, hasExitTime: false, exitTime: 0f, duration: 0.1f);

            // Also add transition from Falling to Idle (if no movement)
            AddTransitionIfMissing(fallingState, idleState, "FallingToIdle", new[]
            {
                new AnimatorCondition { mode = AnimatorConditionMode.If, parameter = "Grounded", threshold = 0f },
                new AnimatorCondition { mode = AnimatorConditionMode.Less, parameter = "MoveSpeed", threshold = 0.05f }
            }, hasExitTime: false, exitTime: 0f, duration: 0.1f);

            EditorUtility.SetDirty(controller);
            Debug.Log($"[FixAnimatorController] Fixed {characterName} controller at {controllerPath}");
        }

        private static AnimationClip FindFallingClip(string characterName)
        {
            // Search for falling animation clips in the project
            string[] guids = AssetDatabase.FindAssets($"t:AnimationClip {characterName} Falling");
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (clip != null && clip.name.ToLower().Contains("fall"))
                    return clip;
            }

            // Try "Falling Back Death" which exists for both characters
            guids = AssetDatabase.FindAssets($"t:AnimationClip {characterName} Falling Back Death");
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (clip != null)
                    return clip;
            }

            // Search more broadly
            guids = AssetDatabase.FindAssets("t:AnimationClip Falling Back Death");
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (clip != null && (clip.name.Contains(characterName) || clip.name.Contains("Lyra")))
                    return clip;
            }

            return null;
        }

        private static void AddTransitionIfMissing(AnimatorState from, AnimatorState to, string name, AnimatorCondition[] conditions,
            bool hasExitTime, float exitTime, float duration)
        {
            // Check if transition already exists
            bool exists = from.transitions.Any(t => t.destinationState == to);
            if (exists) return;

            var transition = from.AddTransition(to);
            transition.name = name;
            transition.hasExitTime = hasExitTime;
            transition.exitTime = exitTime;
            transition.duration = duration;
            transition.conditions = conditions;
            transition.interruptionSource = TransitionInterruptionSource.Destination;
            transition.canTransitionToSelf = false;
        }
    }
}
