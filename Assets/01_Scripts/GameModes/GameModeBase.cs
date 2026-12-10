using System;
using System.Linq;
using UnityEngine;
using Unity.Netcode;
using Skyfall.Core;
using Skyfall.Paintball;
using Skyfall.Survival;
using Skyfall.Player.Movement;

namespace Skyfall.GameModes
{
    /// <summary>
    /// Clase base abstracta para todos los modos de juego.
    /// Define la interfaz común y lógica compartida.
    /// </summary>
    public abstract class GameModeBase : NetworkBehaviour
    {
        [Header("Configuracion")]
        [SerializeField] protected GameModeConfig _config;

        protected TeamManager _teamManager;
        protected PlayerSpawnManager _spawnManager;
        protected MatchTimer _matchTimer;
        protected GameMatchState _currentState = GameMatchState.WaitingForPlayers;

        public GameModeConfig Config => _config;
        public GameModeType ModeType => _config != null ? _config.ModeType : GameModeType.None;
        public GameMatchState CurrentState => _currentState;
        public TeamManager TeamManager => _teamManager;
        public PlayerSpawnManager SpawnManager => _spawnManager;
        public MatchTimer MatchTimer => _matchTimer;

        public event System.Action<GameMatchState> OnStateChanged;
        public event System.Action OnMatchEnded;
        public event System.Action<TeamId> OnTeamWon;

        protected virtual void Awake()
        {
            // Buscar o crear gestores compartidos
            _teamManager = FindObjectOfType<TeamManager>();
            if (_teamManager == null)
            {
                var go = new GameObject("TeamManager");
                _teamManager = go.AddComponent<TeamManager>();
            }

            _spawnManager = FindObjectOfType<PlayerSpawnManager>();
            if (_spawnManager == null)
            {
                var go = new GameObject("PlayerSpawnManager");
                _spawnManager = go.AddComponent<PlayerSpawnManager>();
            }

            _matchTimer = FindObjectOfType<MatchTimer>();
            if (_matchTimer == null)
            {
                var go = new GameObject("MatchTimer");
                _matchTimer = go.AddComponent<MatchTimer>();
            }

            // Suscribirse a eventos del temporizador
            _matchTimer.OnStateChanged += OnTimerStateChanged;
            _matchTimer.OnMatchTimeEnded += OnTimeEnded;
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                InitializeMode();
            }
        }

        public override void OnNetworkDespawn()
        {
            _spawnManager.OnPlayerSpawned -= OnPlayerSpawnedHandler;
            _matchTimer.OnStateChanged -= OnTimerStateChanged;
            _matchTimer.OnMatchTimeEnded -= OnTimeEnded;
        }

        /// <summary>
        /// Inicializa el modo de juego con la configuración actual.
        /// </summary>
        public virtual void Initialize(GameModeConfig config = null)
        {
            if (config != null) _config = config;

            if (_config != null)
            {
                _matchTimer.Configure(_config.MatchDuration, _config.OvertimeDuration);
                _spawnManager.Initialize(_config, _teamManager);
            }

            InitializeMode();
        }

        /// <summary>
        /// Lógica de inicialización específica del modo.
        /// </summary>
        protected virtual void InitializeMode()
        {
            // Suscribirse a eventos de aparición
            _spawnManager.OnPlayerSpawned += OnPlayerSpawnedHandler;
            SetState(GameMatchState.WaitingForPlayers);
        }

        /// <summary>
        /// Inicia la cuenta regresiva antes de la partida.
        /// </summary>
        public virtual void StartCountdown()
        {
            if (_currentState != GameMatchState.WaitingForPlayers &&
                _currentState != GameMatchState.Preparing) return;

            SetState(GameMatchState.Preparing);

            // Preparar jugadores
            PreparePlayers();

            // Iniciar cuenta regresiva
            float countdown = _config != null ? PaintballMatchRules.CountdownSeconds : 5f;
            _matchTimer.StartCountdown(countdown);
        }

        /// <summary>
        /// Prepara a los jugadores para la partida (asigna equipos, aparece, etc.).
        /// </summary>
        protected virtual void PreparePlayers()
        {
            if (!IsServer) return;

            var players = OnlinePlayer.ActivePlayers;
            foreach (var player in players)
            {
                if (player == null || !player.IsSpawned) continue;

                var team = _teamManager.GetPlayerTeam(player.OwnerClientId);
                if (team == TeamId.None)
                {
                    string charName = player.CharacterId.Value.ToString();
                    team = _teamManager.AssignPlayerToTeam(player.OwnerClientId, charName);
                }

                // Hacer aparecer al jugador
                _spawnManager.SpawnPlayer(player.OwnerClientId, team);

                // Resetear estado del jugador
                var controller = player.GetComponent<SurvivalController>();
                if (controller != null) controller.ResetForRematch();

                var shooter = player.GetComponent<PaintballShooter>();
                if (shooter != null) shooter.ResetLoadout();
            }
        }

        /// <summary>
        /// Inicia la partida (llamado al terminar la cuenta regresiva).
        /// </summary>
        protected virtual void StartMatch()
        {
            SetState(GameMatchState.InProgress);
            _matchTimer.StartMatch();
        }

        /// <summary>
        /// Termina la partida con un equipo ganador.
        /// </summary>
        public virtual void EndMatch(TeamId winningTeam = TeamId.None)
        {
            if (_currentState == GameMatchState.Finished) return;

            _matchTimer.EndMatch();
            SetState(GameMatchState.Finished);

            OnMatchEnded?.Invoke();
            if (winningTeam != TeamId.None)
            {
                OnTeamWon?.Invoke(winningTeam);
            }
        }

        /// <summary>
        /// Maneja la eliminación de un jugador.
        /// </summary>
        public virtual void OnPlayerEliminated(ulong victimId, ulong killerId)
        {
            if (!IsServer) return;

            _teamManager.RegisterKill(killerId, victimId);

            // Actualizar puntuaciones en OnlinePlayer (el servidor ya lo hace en OnlinePlayer)
            // Pero notificamos al modo para lógica específica
            HandleElimination(victimId, killerId);

            // Verificar condiciones de victoria
            CheckVictoryConditions();
        }

        /// <summary>
        /// Lógica específica de eliminación para cada modo.
        /// </summary>
        protected virtual void HandleElimination(ulong victimId, ulong killerId) { }

        /// <summary>
        /// Verifica si se cumplen las condiciones de victoria.
        /// </summary>
        protected virtual void CheckVictoryConditions() { }

        /// <summary>
        /// Maneja la reaparición de un jugador.
        /// </summary>
        public virtual void OnPlayerRespawn(ulong clientId)
        {
            if (!IsServer) return;

            var team = _teamManager.GetPlayerTeam(clientId);
            if (team != TeamId.None)
            {
                _teamManager.SetPlayerAlive(clientId, true);
                _spawnManager.SpawnPlayer(clientId, team);
            }
        }

        /// <summary>
        /// Maneja la aparición de un jugador (teletransporta a la posición de aparición).
        /// </summary>
        protected virtual void OnPlayerSpawnedHandler(ulong clientId, Vector3 position, Quaternion rotation)
        {
            if (!IsServer) return;

            var player = OnlinePlayer.ActivePlayers.FirstOrDefault(p => p != null && p.OwnerClientId == clientId);
            if (player != null)
            {
                var motor = player.GetComponent<PlayerMotor>();
                if (motor != null)
                {
                    motor.Teleport(position, rotation);
                }
            }
        }

        /// <summary>
        /// Cambia el estado de la partida.
        /// </summary>
        protected void SetState(GameMatchState newState)
        {
            if (_currentState == newState) return;
            _currentState = newState;
            _matchTimer.SetState(newState);
            OnStateChanged?.Invoke(newState);
        }

        /// <summary>
        /// Callback cuando cambia el estado del temporizador.
        /// </summary>
        protected virtual void OnTimerStateChanged(GameMatchState state)
        {
            if (state == GameMatchState.InProgress && _currentState == GameMatchState.Countdown)
            {
                StartMatch();
            }
        }

        /// <summary>
        /// Callback cuando se acaba el tiempo.
        /// </summary>
        protected virtual void OnTimeEnded()
        {
            // Por defecto, terminar la partida
            // Los modos específicos pueden sobrescribir para tiempo extra
            EndMatch();
        }

        /// <summary>
        /// Obtiene el equipo ganador actual.
        /// </summary>
        public virtual TeamId GetWinningTeam()
        {
            return _teamManager.GetWinningTeam();
        }

        /// <summary>
        /// Reinicia la partida para una revancha.
        /// </summary>
        public virtual void ResetForRematch()
        {
            _teamManager.ResetScores();
            SetState(GameMatchState.WaitingForPlayers);
        }
    }
}
