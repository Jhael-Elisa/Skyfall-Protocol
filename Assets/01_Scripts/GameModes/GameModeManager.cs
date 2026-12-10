using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Skyfall.Core;
using Skyfall.Paintball;
using Skyfall.GameModes.TeamDeathmatch;
using Skyfall.GameModes.CaptureTheFlag;
using Skyfall.GameModes.Domination;
using Skyfall.GameModes.LastSurvivor;

namespace Skyfall.GameModes
{
    /// <summary>
    /// Gestor central de modos de juego. Maneja la selección, inicialización y cambio de modos.
    /// </summary>
    public class GameModeManager : MonoBehaviour
    {
        public static GameModeManager Instance { get; private set; }

        [Header("Configuraciones de Modos")]
        [SerializeField] private GameModeConfig _teamDeathmatchConfig;
        [SerializeField] private GameModeConfig _captureTheFlagConfig;
        [SerializeField] private GameModeConfig _dominationConfig;
        [SerializeField] private GameModeConfig _lastSurvivorConfig;

        private GameModeBase _currentMode;
        private GameModeType _selectedMode = GameModeType.TeamDeathmatch;
        private bool _isInitialized;

        public event System.Action<GameModeType> OnModeSelected;
        public event System.Action<GameModeBase> OnModeInitialized;
        public event System.Action OnMatchStarted;
        public event System.Action OnMatchEnded;

        public GameModeBase CurrentMode => _currentMode;
        public GameModeType SelectedMode => _selectedMode;
        public bool IsMatchRunning => _currentMode != null && _currentMode.CurrentState.IsActive();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            // Crear configuraciones por defecto si no existen
            CreateDefaultConfigs();
        }

        private void CreateDefaultConfigs()
        {
            if (_teamDeathmatchConfig == null)
                _teamDeathmatchConfig = GameModeConfig.CreateDefault(GameModeType.TeamDeathmatch);
            if (_captureTheFlagConfig == null)
                _captureTheFlagConfig = GameModeConfig.CreateDefault(GameModeType.CaptureTheFlag);
            if (_dominationConfig == null)
                _dominationConfig = GameModeConfig.CreateDefault(GameModeType.Domination);
            if (_lastSurvivorConfig == null)
                _lastSurvivorConfig = GameModeConfig.CreateDefault(GameModeType.LastSurvivor);
        }

        /// <summary>
        /// Selecciona un modo de juego.
        /// </summary>
        public void SelectMode(GameModeType modeType)
        {
            _selectedMode = modeType;
            OnModeSelected?.Invoke(modeType);
        }

        /// <summary>
        /// Obtiene la configuración para un tipo de modo.
        /// </summary>
        public GameModeConfig GetConfig(GameModeType modeType)
        {
            return modeType switch
            {
                GameModeType.TeamDeathmatch => _teamDeathmatchConfig,
                GameModeType.CaptureTheFlag => _captureTheFlagConfig,
                GameModeType.Domination => _dominationConfig,
                GameModeType.LastSurvivor => _lastSurvivorConfig,
                _ => _teamDeathmatchConfig
            };
        }

        /// <summary>
        /// Inicializa el modo seleccionado en la escena actual.
        /// </summary>
        public GameModeBase InitializeCurrentMode()
        {
            if (_currentMode != null)
            {
                Destroy(_currentMode.gameObject);
            }
            GameModeConfig config = GetConfig(_selectedMode);
            // Crear el modo apropiado
            GameObject modeObject = new GameObject("GameMode_" + _selectedMode.ToString());
            _currentMode = CreateModeInstance(modeObject, _selectedMode);
            if (_currentMode != null)
            {
                _currentMode.Initialize(config);
                _currentMode.OnMatchEnded += HandleMatchEnded;
                _currentMode.OnStateChanged += OnModeStateChanged;
                _isInitialized = true;
                OnModeInitialized?.Invoke(_currentMode);
            }
            return _currentMode;
        }

        private GameModeBase CreateModeInstance(GameObject parent, GameModeType type)
        {
            return type switch
            {
                GameModeType.TeamDeathmatch => parent.AddComponent<TeamDeathmatchMode>(),
                GameModeType.CaptureTheFlag => parent.AddComponent<CaptureTheFlagMode>(),
                GameModeType.Domination => parent.AddComponent<DominationMode>(),
                GameModeType.LastSurvivor => parent.AddComponent<LastSurvivorMode>(),
                _ => parent.AddComponent<TeamDeathmatchMode>()
            };
        }

        /// <summary>
        /// Inicia la cuenta regresiva para la partida.
        /// </summary>
        public void StartMatch()
        {
            if (_currentMode == null)
                InitializeCurrentMode();
            if (_currentMode != null)
            {
                _currentMode.StartCountdown();
            }
        }

        /// <summary>
        /// Termina la partida actual.
        /// </summary>
        public void EndMatch(TeamId winningTeam = TeamId.None)
        {
            if (_currentMode != null)
            {
                _currentMode.EndMatch(winningTeam);
            }
        }

        /// <summary>
        /// Reinicia para una revancha.
        /// </summary>
        public void ResetForRematch()
        {
            if (_currentMode != null)
            {
                _currentMode.ResetForRematch();
            }
        }

        /// <summary>
        /// Cambia el modo de juego (requiere reiniciar la partida).
        /// </summary>
        public void ChangeMode(GameModeType newMode)
        {
            SelectMode(newMode);
            if (_isInitialized)
            {
                InitializeCurrentMode();
            }
        }

        private void OnModeStateChanged(GameMatchState state)
        {
            if (state == GameMatchState.InProgress)
            {
                OnMatchStarted?.Invoke();
            }
        }

        private void HandleMatchEnded()
        {
            OnMatchEnded?.Invoke();
        }

        /// <summary>
        /// Registra una eliminación (delegado al modo actual).
        /// </summary>
        public void RegisterElimination(ulong victimId, ulong killerId)
        {
            _currentMode?.OnPlayerEliminated(victimId, killerId);
        }

        /// <summary>
        /// Registra una reaparición (delegado al modo actual).
        /// </summary>
        public void RegisterRespawn(ulong clientId)
        {
            _currentMode?.OnPlayerRespawn(clientId);
        }

        /// <summary>
        /// Obtiene el equipo ganador actual.
        /// </summary>
        public TeamId GetWinningTeam()
        {
            return _currentMode?.GetWinningTeam() ?? TeamId.None;
        }
    }
}
