using Skyfall.Core;
using Unity.Netcode;
using UnityEngine;

namespace Skyfall.Paintball
{
    /// <summary>Fase de la partida online. <see cref="Offline"/> = práctica sin sala (no hay partida).</summary>
    public enum PaintballMatchPhase
    {
        Offline = -1,
        Waiting = 0,
        Countdown = 1,
        Live = 2,
        Ended = 3
    }

    /// <summary>
    /// Reglas de la partida online (duelo). Antes del HUD no existía una condición de fin de partida;
    /// estos valores son los únicos que decide el servidor en <see cref="OnlinePlayer"/>.
    /// </summary>
    public static class PaintballMatchRules
    {
        public const float CountdownSeconds = 5f;
        public const float MatchSeconds = 300f;
        /// <summary>Eliminaciones que terminan la partida antes de tiempo (0 = sin límite).</summary>
        public const int ScoreLimit = 10;
    }

    /// <summary>
    /// Vista de solo lectura del estado de la partida. Toda la información proviene de las
    /// NetworkVariables que escribe el servidor en el OnlinePlayer del anfitrión; ningún cliente
    /// puede modificarla desde aquí.
    /// </summary>
    public static class PaintballMatch
    {
        public static bool IsOnline => OnlineRoom.Active && OnlinePlayer.Host != null;

        public static PaintballMatchPhase Phase
        {
            get
            {
                OnlinePlayer host = OnlinePlayer.Host;
                if (!OnlineRoom.Active || host == null || !host.IsSpawned) return PaintballMatchPhase.Offline;
                return (PaintballMatchPhase)host.MatchPhase.Value;
            }
        }

        private static double ServerNow =>
            NetworkManager.Singleton != null ? NetworkManager.Singleton.ServerTime.Time : 0d;

        private static float PhaseElapsed
        {
            get
            {
                OnlinePlayer host = OnlinePlayer.Host;
                return host == null ? 0f : Mathf.Max(0f, (float)(ServerNow - host.MatchPhaseStart.Value));
            }
        }

        public static float CountdownRemaining =>
            Phase == PaintballMatchPhase.Countdown
                ? Mathf.Max(0f, PaintballMatchRules.CountdownSeconds - PhaseElapsed)
                : 0f;

        /// <summary>Segundos jugados (se congela al terminar la partida).</summary>
        public static float Elapsed
        {
            get
            {
                switch (Phase)
                {
                    case PaintballMatchPhase.Live: return Mathf.Min(PhaseElapsed, PaintballMatchRules.MatchSeconds);
                    case PaintballMatchPhase.Ended: return OnlinePlayer.Host.MatchDuration.Value;
                    default: return 0f;
                }
            }
        }

        public static float TimeRemaining => Mathf.Max(0f, PaintballMatchRules.MatchSeconds - Elapsed);

        /// <summary>Id de cliente ganador; -1 si es empate o la partida no ha terminado.</summary>
        public static long WinnerClientId =>
            Phase == PaintballMatchPhase.Ended ? OnlinePlayer.Host.MatchWinner.Value : -1L;

        /// <summary>Votos de revancha emitidos (se sincroniza desde el servidor).</summary>
        public static int RematchVotes => OnlinePlayer.Host != null ? OnlinePlayer.Host.RematchVotes.Value : 0;
    }
}
