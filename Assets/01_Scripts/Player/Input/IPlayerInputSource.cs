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
        bool DivePressed { get; }
        bool InteractPressed { get; }
        bool ToggleViewPressed { get; }
        bool FirePressed { get; }
        bool FireHeld { get; }
        bool AimHeld { get; }
        bool ReloadPressed { get; }
        bool CyclePaintColorPressed { get; }
        bool ThrowGrenadePressed { get; }

        /// <summary>Ranura de la barra rápida pulsada este frame (1-5); 0 si ninguna.</summary>
        int HotbarPressed { get; }
    }
}
