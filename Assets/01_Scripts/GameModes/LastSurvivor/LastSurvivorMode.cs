using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using Skyfall.Core;
using Skyfall.Survival;

namespace Skyfall.GameModes.LastSurvivor
{
    /// <summary>
    /// Modo Last Survivor: batalla real sin reapariciones.
    /// Gana el último jugador o equipo vivo.
    /// </summary>
    public class LastSurvivorMode : GameModeBase
    {
        [Header("Configuracion Last Survivor")]
        [SerializeField] private int _maxRounds = 3;
        [SerializeField] private float _preRoundTime = 5f;
        [SerializeField] private float _roundTime = 180f;
        [SerializeField] private bool _teamBased = true;

        [Header("Estado")]
        private int _currentRound = 0;
        private int _blueRoundsWon = 0;
        private int _redRoundsWon = 0;
        private readonly HashSet<ulong> _alivePlayers = new HashSet<ulong>();
        private readonly HashSet<ulong> _eliminatedPlayers = new HashSet<ulong>();

        public event System.Action<ulong> OnPlayerEliminated;
        public event System.Action<ulong> OnPlayerRevived;
        public event System.Action<int> OnRoundChanged;
        public event System.Action<TeamId> OnRoundEnded;

        public int CurrentRound => _currentRound;
        public int MaxRounds => _maxRounds;
        public int BlueRoundsWon => _blueRoundsWon;
        public int RedRoundsWon => _redRoundsWon;
        public int AliveCount => _alivePlayers.Count;

        public override void Initialize(GameModeConfig config)
        {
            base.Initialize(config);

            _maxRounds = config != null ? config.MaxRounds : 3;
            _roundTime = config != null ? config.MatchDuration : 180f;
            _teamBased = config != null ? config.IsTeamBased : true;
        }

        protected override void StartMatch()
        {
            base.StartMatch();
            StartNewRound();
        }

        private void StartNewRound()
        {
            _currentRound++;
            _alivePlayers.Clear();
            _eliminatedPlayers.Clear();

            // Registrar todos los jugadores vivos
            var players = FindObjectsOfType<OnlinePlayer>();
            foreach (var p in players)
            {
                if (IsPlayerAlive(p))
                {
                    _alivePlayers.Add(p.OwnerClientId);
                    // Deshabilitar reaparición
                    var stats = p.GetComponent<SurvivalStats>();
                    if (stats != null) stats.enabled = false; // Prevent auto-respawn
                }
            }

            OnRoundChanged?.Invoke(_currentRound);
            SetState(GameMatchState.InProgress);
        }

        public void OnPlayerDeath(OnlinePlayer victim, OnlinePlayer killer)
        {
            if (!_alivePlayers.Contains(victim.OwnerClientId)) return;

            _alivePlayers.Remove(victim.OwnerClientId);
            _eliminatedPlayers.Add(victim.OwnerClientId);
            OnPlayerEliminated?.Invoke(victim.OwnerClientId);

            // Cambiar a modo espectador
            var stats = victim.GetComponent<SurvivalStats>();
            if (stats != null) stats.enabled = false;

            CheckRoundEnd();
        }

        private void CheckRoundEnd()
        {
            if (_teamBased)
            {
                // Verificar por equipos
                bool blueAlive = false;
                bool redAlive = false;

                foreach (var playerId in _alivePlayers)
                {
                    var team = TeamManager.Instance?.GetPlayerTeam(playerId);
                    if (team == TeamId.Blue) blueAlive = true;
                    else if (team == TeamId.Red) redAlive = true;
                }

                if (!blueAlive || !redAlive)
                {
                    TeamId winner = blueAlive ? TeamId.Blue : TeamId.Red;
                    if (winner == TeamId.Blue) _blueRoundsWon++;
                    else _redRoundsWon++;

                    OnRoundEnded?.Invoke(winner);
                    EndRound();
                }
            }
            else
            {
                // Free for all - solo un superviviente
                if (_alivePlayers.Count <= 1)
                {
                    ulong winner = 0;
                    foreach (var id in _alivePlayers) winner = id;
                    OnRoundEnded?.Invoke(TeamId.None); // No team winner
                    EndRound();
                }
            }
        }

        private void EndRound()
        {
            SetState(GameMatchState.Finished);

            if (_currentRound >= _maxRounds)
            {
                // Fin del partido
                TeamId matchWinner = _blueRoundsWon > _redRoundsWon ? TeamId.Blue :
                                     _redRoundsWon > _blueRoundsWon ? TeamId.Red : TeamId.None;
                EndMatch(matchWinner);
            }
            else
            {
                // Preparar siguiente ronda
                Invoke(nameof(StartNewRound), _preRoundTime);
            }
        }

        private bool IsPlayerAlive(OnlinePlayer player)
        {
            var stats = player.GetComponent<SurvivalStats>();
            return stats != null && !stats.IsDead;
        }

        /// <summary>
        /// Cuenta jugadores vivos en un equipo.
        /// </summary>
        public int CountAlivePlayers(TeamId team)
        {
            int count = 0;
            foreach (var playerId in _alivePlayers)
            {
                var playerTeam = TeamManager.Instance?.GetPlayerTeam(playerId);
                if (playerTeam == team)
                    count++;
            }
            return count;
        }
    }
}
