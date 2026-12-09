using Skyfall.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Skyfall.Player.Input
{
    /// <summary>Owns the Unity Input System bindings; gameplay code depends on IPlayerInputSource.</summary>
    [DefaultExecutionOrder(-200)]
    public sealed class PlayerInputReader : MonoBehaviour, IPlayerInputSource
    {
        // Etiquetas de las teclas tal y como están enlazadas en Update(); la interfaz las usa para no inventar atajos.
        public const string GrenadeKeyLabel = "G";
        public const string GrenadeAltKeyLabel = "Q";
        public const string ReloadKeyLabel = "R";
        public const string SlideKeyLabel = "F";
        public const string CycleColorKeyLabel = "C";
        public Vector2 Move { get; private set; }
        public Vector2 Look { get; private set; }
        public bool SprintHeld { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool DivePressed { get; private set; }
        public bool InteractPressed { get; private set; }
        public bool ToggleViewPressed { get; private set; }
        public bool FirePressed { get; private set; }
        public bool FireHeld { get; private set; }
        public bool AimHeld { get; private set; }
        public bool ReloadPressed { get; private set; }
        public bool CyclePaintColorPressed { get; private set; }
        public bool ThrowGrenadePressed { get; private set; }
        public int HotbarPressed { get; private set; }

        private void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null)
            {
                Clear();
                return;
            }

            // Con un panel abierto (pausa, mochila, muerte) el personaje no debe moverse.
            if (GameUIState.BlocksGameplay)
            {
                Clear();
                return;
            }

            Move = Vector2.ClampMagnitude(new Vector2(
                (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f),
                (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f)), 1f);
            bool pointerLocked = Cursor.lockState == CursorLockMode.Locked;
            Look = mouse != null && pointerLocked ? mouse.delta.ReadValue() : Vector2.zero;
            SprintHeld = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            JumpPressed = keyboard.spaceKey.wasPressedThisFrame;
            DivePressed = keyboard.fKey.wasPressedThisFrame;
            InteractPressed = keyboard.eKey.wasPressedThisFrame;
            ToggleViewPressed = keyboard.vKey.wasPressedThisFrame;
            FirePressed = mouse != null && pointerLocked && mouse.leftButton.wasPressedThisFrame;
            FireHeld = mouse != null && pointerLocked && mouse.leftButton.isPressed;
            AimHeld = mouse != null && pointerLocked && mouse.rightButton.isPressed;
            ReloadPressed = keyboard.rKey.wasPressedThisFrame;
            CyclePaintColorPressed = keyboard.cKey.wasPressedThisFrame;
            ThrowGrenadePressed = keyboard.gKey.wasPressedThisFrame || keyboard.qKey.wasPressedThisFrame ||
                                  (mouse != null && pointerLocked && mouse.middleButton.wasPressedThisFrame);

            HotbarPressed = 0;
            if (keyboard.digit1Key.wasPressedThisFrame) HotbarPressed = 1;
            else if (keyboard.digit2Key.wasPressedThisFrame) HotbarPressed = 2;
            else if (keyboard.digit3Key.wasPressedThisFrame) HotbarPressed = 3;
            else if (keyboard.digit4Key.wasPressedThisFrame) HotbarPressed = 4;
            else if (keyboard.digit5Key.wasPressedThisFrame) HotbarPressed = 5;
        }

        private void Clear()
        {
            Move = Vector2.zero;
            Look = Vector2.zero;
            SprintHeld = false;
            JumpPressed = false;
            DivePressed = false;
            InteractPressed = false;
            ToggleViewPressed = false;
            FirePressed = false;
            FireHeld = false;
            AimHeld = false;
            ReloadPressed = false;
            CyclePaintColorPressed = false;
            ThrowGrenadePressed = false;
            HotbarPressed = 0;
        }
    }
}
