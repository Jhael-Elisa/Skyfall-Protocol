using UnityEngine;
using UnityEngine.InputSystem;

namespace Skyfall.Player.Input
{
    /// <summary>Owns the Unity Input System bindings; gameplay code depends on IPlayerInputSource.</summary>
    [DefaultExecutionOrder(-200)]
    public sealed class PlayerInputReader : MonoBehaviour, IPlayerInputSource
    {
        public Vector2 Move { get; private set; }
        public Vector2 Look { get; private set; }
        public bool SprintHeld { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool DivePressed { get; private set; }
        public bool InteractPressed { get; private set; }
        public bool ToggleViewPressed { get; private set; }

        private void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null)
            {
                Move = Vector2.zero;
                Look = Vector2.zero;
                SprintHeld = false;
                JumpPressed = false;
                DivePressed = false;
                InteractPressed = false;
                ToggleViewPressed = false;
                return;
            }

            Move = Vector2.ClampMagnitude(new Vector2(
                (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f),
                (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f)), 1f);
            Look = mouse != null && Cursor.lockState == CursorLockMode.Locked ? mouse.delta.ReadValue() : Vector2.zero;
            SprintHeld = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            JumpPressed = keyboard.spaceKey.wasPressedThisFrame;
            DivePressed = keyboard.fKey.wasPressedThisFrame;
            InteractPressed = keyboard.eKey.wasPressedThisFrame;
            ToggleViewPressed = keyboard.vKey.wasPressedThisFrame;

            if (keyboard.escapeKey.wasPressedThisFrame)
                Cursor.lockState = Cursor.lockState == CursorLockMode.Locked ? CursorLockMode.None : CursorLockMode.Locked;
        }
    }
}
