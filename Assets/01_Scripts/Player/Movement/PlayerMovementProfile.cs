using UnityEngine;

namespace Skyfall.Player.Movement
{
    /// <summary>Data-only movement tuning, suitable for balancing without changing motor code.</summary>
    [CreateAssetMenu(menuName = "Skyfall/Player/Movement Profile", fileName = "PlayerMovementProfile")]
    public sealed class PlayerMovementProfile : ScriptableObject
    {
        [Min(0.1f)] public float walkSpeed = 2.4f;
        [Min(0.1f)] public float runSpeed = 4.8f;
        [Min(0.1f)] public float rotationSpeed = 12f;
        [Min(0.1f)] public float gravity = 22f;
        [Min(0f)] public float jumpHeight = 1.15f;
        [Min(0f)] public float groundStickForce = 3f;
    }
}
