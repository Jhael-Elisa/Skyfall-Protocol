using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using Skyfall.Core;

namespace Skyfall.GameModes
{
    /// <summary>
    /// Equipo en una partida.
    /// </summary>
    public enum TeamId
    {
        None = 0,
        Blue = 1,
        Red = 2
    }

    /// <summary>
    /// Extensiones para TeamId.
    /// </summary>
    public static class TeamIdExtensions
    {
        public static string GetDisplayName(this TeamId team)
        {
            return team switch
            {
                TeamId.Blue => "BLUE TEAM",
                TeamId.Red => "RED TEAM",
                _ => "SIN EQUIPO"
            };
        }

        public static Color GetColor(this TeamId team)
        {
            return team switch
            {
                TeamId.Blue => new Color(0.18f, 0.55f, 1f),
                TeamId.Red => new Color(1f, 0.24f, 0.24f),
                _ => Color.gray
            };
        }

        public static TeamId GetOpposite(this TeamId team)
        {
            return team == TeamId.Blue ? TeamId.Red : TeamId.Blue;
        }
    }

    /// <summary>
    /// Información de un jugador en un equipo.
    /// </summary>
    [System.Serializable]
    public class TeamPlayer
    {
        public ulong ClientId;
        public string CharacterName;
        public TeamId Team;
        public int Score;
        public int Deaths;
        public bool IsAlive;
        public bool IsConnected;
    }

    /// <summary>
    /// Gestiona los equipos de la partida: asignación, balanceo, puntuaciones.
    /// </summary>
    public class TeamManager : MonoBehaviour
    {
        public static TeamManager Instance { get; private set; }

        [Header("Configuracion")]
        [SerializeField] private int _maxPlayersPerTeam = 4;

        private readonly Dictionary<ulong, TeamPlayer> _players = new Dictionary<ulong, TeamPlayer>();
        private readonly Dictionary<TeamId, int> _teamScores = new Dictionary<TeamId, int>
        {
            { TeamId.Blue, 0 },
            { TeamId.Red, 0 }
        };

        public event System.Action<TeamId, int> OnTeamScoreChanged;
        public event System.Action<ulong, TeamId> OnPlayerTeamAssigned;
        public event System.Action<ulong> OnPlayerRemoved;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Asigna un jugador a un equipo (balanceando automáticamente).
        /// </summary>
        public TeamId AssignPlayerToTeam(ulong clientId, string characterName)
        {
            int blueCount = CountPlayersInTeam(TeamId.Blue);
            int redCount = CountPlayersInTeam(TeamId.Red);
            TeamId assignedTeam = blueCount <= redCount ? TeamId.Blue : TeamId.Red;
            var player = new TeamPlayer
            {
                ClientId = clientId,
                CharacterName = characterName,
                Team = assignedTeam,
                Score = 0,
                Deaths = 0,
                IsAlive = true,
                IsConnected = true
            };
            _players[clientId] = player;
            OnPlayerTeamAssigned?.Invoke(clientId, assignedTeam);
            return assignedTeam;
        }

        /// <summary>
        /// Obtiene el equipo de un jugador.
        /// </summary>
        public TeamId GetPlayerTeam(ulong clientId)
        {
            return _players.TryGetValue(clientId, out var player) ? player.Team : TeamId.None;
        }

        /// <summary>
        /// Obtiene la información de un jugador.
        /// </summary>
        public TeamPlayer GetPlayer(ulong clientId)
        {
            return _players.TryGetValue(clientId, out var player) ? player : null;
        }

        /// <summary>
        /// Obtiene todos los jugadores de un equipo.
        /// </summary>
        public List<TeamPlayer> GetTeamPlayers(TeamId team)
        {
            var result = new List<TeamPlayer>();
            foreach (var kvp in _players)
            {
                if (kvp.Value.Team == team) result.Add(kvp.Value);
            }
            return result;
        }

        /// <summary>
        /// Obtiene todos los jugadores vivos de un equipo.
        /// </summary>
        public List<TeamPlayer> GetAliveTeamPlayers(TeamId team)
        {
            var result = new List<TeamPlayer>();
            foreach (var kvp in _players)
            {
                if (kvp.Value.Team == team && kvp.Value.IsAlive && kvp.Value.IsConnected)
                    result.Add(kvp.Value);
            }
            return result;
        }

        /// <summary>
        /// Añade puntos a un equipo.
        /// </summary>
        public void AddTeamScore(TeamId team, int amount)
        {
            if (team == TeamId.None) return;
            _teamScores[team] = _teamScores.GetValueOrDefault(team, 0) + amount;
            OnTeamScoreChanged?.Invoke(team, _teamScores[team]);
        }

        /// <summary>
        /// Obtiene la puntuación de un equipo.
        /// </summary>
        public int GetTeamScore(TeamId team)
        {
            return _teamScores.GetValueOrDefault(team, 0);
        }

        /// <summary>
        /// Registra una eliminación para un jugador.
        /// </summary>
        public void RegisterKill(ulong killerId, ulong victimId)
        {
            if (_players.TryGetValue(killerId, out var killer))
            {
                killer.Score++;
            }
            if (_players.TryGetValue(victimId, out var victim))
            {
                victim.Deaths++;
                victim.IsAlive = false;
            }
        }

        /// <summary>
        /// Marca un jugador como vivo (reaparición).
        /// </summary>
        public void SetPlayerAlive(ulong clientId, bool alive)
        {
            if (_players.TryGetValue(clientId, out var player))
            {
                player.IsAlive = alive;
            }
        }

        /// <summary>
        /// Marca un jugador como desconectado.
        /// </summary>
        public void SetPlayerConnected(ulong clientId, bool connected)
        {
            if (_players.TryGetValue(clientId, out var player))
            {
                player.IsConnected = connected;
            }
        }

        /// <summary>
        /// Elimina un jugador (desconexión).
        /// </summary>
        public void RemovePlayer(ulong clientId)
        {
            if (_players.Remove(clientId))
            {
                OnPlayerRemoved?.Invoke(clientId);
            }
        }

        /// <summary>
        /// Cuenta jugadores en un equipo.
        /// </summary>
        public int CountPlayersInTeam(TeamId team)
        {
            int count = 0;
            foreach (var kvp in _players)
            {
                if (kvp.Value.Team == team && kvp.Value.IsConnected) count++;
            }
            return count;
        }

        /// <summary>
        /// Cuenta jugadores vivos en un equipo.
        /// </summary>
        public int CountAlivePlayersInTeam(TeamId team)
        {
            int count = 0;
            foreach (var kvp in _players)
            {
                if (kvp.Value.Team == team && kvp.Value.IsAlive && kvp.Value.IsConnected) count++;
            }
            return count;
        }

        /// <summary>
        /// Verifica si los equipos están balanceados.
        /// </summary>
        public bool AreTeamsBalanced()
        {
            int blue = CountPlayersInTeam(TeamId.Blue);
            int red = CountPlayersInTeam(TeamId.Red);
            return Mathf.Abs(blue - red) <= 1;
        }

        /// <summary>
        /// Reinicia las puntuaciones.
        /// </summary>
        public void ResetScores()
        {
            _teamScores[TeamId.Blue] = 0;
            _teamScores[TeamId.Red] = 0;
            OnTeamScoreChanged?.Invoke(TeamId.Blue, 0);
            OnTeamScoreChanged?.Invoke(TeamId.Red, 0);
            foreach (var kvp in _players)
            {
                kvp.Value.Score = 0;
                kvp.Value.Deaths = 0;
                kvp.Value.IsAlive = true;
            }
        }

        /// <summary>
        /// Obtiene el equipo ganador basado en puntuación.
        /// </summary>
        public TeamId GetWinningTeam()
        {
            int blue = _teamScores.GetValueOrDefault(TeamId.Blue, 0);
            int red = _teamScores.GetValueOrDefault(TeamId.Red, 0);
            if (blue > red) return TeamId.Blue;
            if (red > blue) return TeamId.Red;
            return TeamId.None;
        }

        /// <summary>
        /// Obtiene todos los jugadores.
        /// </summary>
        public IReadOnlyDictionary<ulong, TeamPlayer> GetAllPlayers() => _players;
    }
}
