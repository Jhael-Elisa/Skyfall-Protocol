using System;

namespace Skyfall.GameModes
{
    /// <summary>
    /// Estados comunes de una partida para todos los modos de juego.
    /// </summary>
    public enum GameMatchState
    {
        WaitingForPlayers = 0,
        Preparing = 1,
        Countdown = 2,
        InProgress = 3,
        Overtime = 4,
        Finished = 5
    }

    /// <summary>
    /// Extensiones para GameMatchState.
    /// </summary>
    public static class GameMatchStateExtensions
    {
        public static string GetDisplayName(this GameMatchState state)
        {
            return state switch
            {
                GameMatchState.WaitingForPlayers => "ESPERANDO JUGADORES",
                GameMatchState.Preparing => "PREPARANDO",
                GameMatchState.Countdown => "CUENTA REGRESIVA",
                GameMatchState.InProgress => "EN JUEGO",
                GameMatchState.Overtime => "TIEMPO EXTRA",
                GameMatchState.Finished => "FINALIZADA",
                _ => "DESCONOCIDO"
            };
        }

        public static bool IsActive(this GameMatchState state)
        {
            return state == GameMatchState.InProgress || state == GameMatchState.Overtime;
        }

        public static bool CanRespawn(this GameMatchState state)
        {
            return state == GameMatchState.InProgress || state == GameMatchState.Overtime;
        }
    }
}
