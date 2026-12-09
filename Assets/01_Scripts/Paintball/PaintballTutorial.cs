using Skyfall.Core;
using Skyfall.Player.Movement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Skyfall.Paintball
{
    /// <summary>Entrada y salida de la práctica inicial de paintball.</summary>
    public sealed class PaintballTutorial : MonoBehaviour
    {
        public const string SceneName = "Tutorial de Paintball";
        private const string NextScene = "Valle del Refugio";
        private bool leaving;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureInTutorial()
        {
            if (SceneManager.GetActiveScene().name != SceneName) return;
            if (FindAnyObjectByType<PaintballTutorial>() != null) return;
            new GameObject("PaintballTutorialFlow").AddComponent<PaintballTutorial>();
        }

        private void Start()
        {
            GameSettings.StartFreshSession();
            var arena = GameObject.Find("PaintballArena");
            var player = FindAnyObjectByType<PlayerMotor>();
            if (arena == null || player == null) return;

            // Start inside the fence perimeter, facing the practice targets.
            Vector3 spawn = arena.transform.position + arena.transform.forward * 3f;
            Terrain terrain = Terrain.activeTerrain;
            if (terrain != null)
                spawn.y = terrain.SampleHeight(spawn) + terrain.transform.position.y + 0.2f;
            else
                spawn.y = arena.transform.position.y + 1f;

            var character = player.GetComponent<CharacterController>();
            if (character != null) character.enabled = false;
            player.transform.position = spawn;
            Vector3 forward = Vector3.ProjectOnPlane(arena.transform.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude > 0.001f)
                player.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            if (character != null) character.enabled = true;
            player.SnapToGround();

            var rig = FindAnyObjectByType<Skyfall.Player.CameraRig.ThirdPersonCameraRig>();
            if (rig != null) rig.SnapBehindTarget();
        }

        private void Update()
        {
            if (Keyboard.current != null &&
                (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame))
                Finish();
        }

        private void Finish()
        {
            if (leaving || !Application.CanStreamedLevelBeLoaded(NextScene)) return;
            leaving = true;
            GameSettings.StartFreshSession();
            SceneManager.LoadScene(NextScene);
        }
    }
}
