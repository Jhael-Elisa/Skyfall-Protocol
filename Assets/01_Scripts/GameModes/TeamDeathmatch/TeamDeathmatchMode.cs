using System;
using UnityEngine;
using Unity.Netcode;
using Skyfall.Core;
using Skyfall.Paintball;

namespace Skyfall.GameModes.TeamDeathmatch
{
    /// <summary>
    /// Modo Team Deathmatch: dos equipos compiten por el mayor número de eliminaciones.
    /// Gana el equipo que alcance el límite de puntuación o tenga más puntos al finalizar el tiempo.
    /// </summary>
    public class TeamDeathmatchMode : GameModeBase
    {
        [Header("Estado TDM")]
        [SerializeField] private int _blueScore = 0;
        [SerializeField] private int _redScore = 0;

        public event System.Action<int, int> OnScoresUpdated;
        public int BlueScore => _blueScore;
        public int RedScore => _redScore;

        protected override void InitializeMode()
        {
            base.InitializeMode();
            _blueScore = 0;
            _redScore = 0;
        }

        public override void OnPlayerEliminated(ulong victimId, ulong killerId)
        {
            base.OnPlayerEliminated(victimId, killerId);
            if (!IsServer) return;
            var victimTeam = TeamManager.Instance?.GetPlayerTeam(victimId) ?? TeamId.None;
            var killerTeam = TeamManager.Instance?.GetPlayerTeam(killerId) ?? TeamId.None;
            if (killerTeam != TeamId.None && killerTeam != victimTeam)
            {
                // Punto para el equipo del asesino
                if (killerTeam == TeamId.Blue)
                    _blueScore++;
                else if (killerTeam == TeamId.Red)
                    _redScore++;
                OnScoresUpdated?.Invoke(_blueScore, _redScore);
                // Verificar condición de victoria
                int scoreLimit = _config != null ? _config.ScoreLimit : 30;
                if (_blueScore >= scoreLimit || _redScore >= scoreLimit)
                {
                    EndMatch(_blueScore > _redScore ? TeamId.Blue : TeamId.Red);
                }
            }
        }

        protected override void OnTimeEnded()
        {
            base.OnTimeEnded();
            // Victoria por mayor puntuación al acabar el tiempo
            if (_blueScore != _redScore)
                EndMatch(_blueScore > _redScore ? TeamId.Blue : TeamId.Red);
            else
                EndMatch(TeamId.None); // Empate
        }

        protected override void StartMatch()
        {
            base.StartMatch();
            _blueScore = 0;
            _redScore = 0;
            OnScoresUpdated?.Invoke(0, 0);
        }

        /// <summary>
        /// Obtiene las puntuaciones actuales.
        /// </summary>
        public void GetScores(out int blue, out int red)
        {
            blue = _blueScore;
            red = _redScore;
        }
    }
}
