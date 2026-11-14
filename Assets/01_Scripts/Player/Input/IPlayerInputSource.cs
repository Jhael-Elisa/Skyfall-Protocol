using UnityEngine;

namespace Skyfall.Player.Input
{
    /// <summary>Small input contract consumed by player systems.</summary>
    public interface IPlayerInputSource
    {
        Vector2 Move { get; }
        Vector2 Look { get; }
        bool SprintHeld { get; }
        bool JumpPressed { get; }
    }
}
