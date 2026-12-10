using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Skyfall.Core;
using Skyfall.UI.PaintballHUD;

namespace Skyfall.GameModes
{
    /// <summary>
    /// Pantalla de selección de modo de juego en el lobby.
    /// </summary>
    public class GameModeSelectionUI : MonoBehaviour
    {
        public static GameModeSelectionUI Instance { get; private set; }

        [Header("Referencias UI")]
        [SerializeField] private RectTransform _cardsContainer;
        [SerializeField] private GameModeCard _cardPrefab;
        [SerializeField] private TextMeshProUGUI _selectedModeTitle;
        [SerializeField] private TextMeshProUGUI _selectedModeDescription;
        [SerializeField] private TextMeshProUGUI _selectedModePlayers;
        [SerializeField] private TextMeshProUGUI _selectedModeDuration;
        [SerializeField] private TextMeshProUGUI _selectedModeObjective;
        [SerializeField] private Button _startMatchButton;
        [SerializeField] private Button _backButton;
        [SerializeField] private RectTransform _configPanel;
        [SerializeField] private Slider _durationSlider;
        [SerializeField] private TextMeshProUGUI _durationValue;
        [SerializeField] private Slider _scoreLimitSlider;
        [SerializeField] private TextMeshProUGUI _scoreLimitValue;
        [SerializeField] private Slider _teamSizeSlider;
        [SerializeField] private TextMeshProUGUI _teamSizeValue;

        private GameModeCard[] _cards;
        private GameModeType _selectedMode = GameModeType.TeamDeathmatch;
        private GameModeConfig _currentConfig;
        private GameModeManager _modeManager;

        public event System.Action<GameModeType> OnModeSelected;
        public event System.Action OnMatchStartRequested;
        public event System.Action OnBackRequested;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _modeManager = GameModeManager.Instance;
        }

        private void Start()
        {
            CreateModeCards();
            SelectMode(GameModeType.TeamDeathmatch);
            
            if (_startMatchButton != null)
                _startMatchButton.onClick.AddListener(() => OnMatchStartRequested?.Invoke());
            
            if (_backButton != null)
                _backButton.onClick.AddListener(() => OnBackRequested?.Invoke());

            if (_durationSlider != null)
                _durationSlider.onValueChanged.AddListener(OnDurationChanged);
            
            if (_scoreLimitSlider != null)
                _scoreLimitSlider.onValueChanged.AddListener(OnScoreLimitChanged);
            
            if (_teamSizeSlider != null)
                _teamSizeSlider.onValueChanged.AddListener(OnTeamSizeChanged);
        }

        private void CreateModeCards()
        {
            if (_cardPrefab == null || _cardsContainer == null) return;

            GameModeType[] modes = new GameModeType[]
            {
                GameModeType.TeamDeathmatch,
                GameModeType.CaptureTheFlag,
                GameModeType.Domination,
                GameModeType.LastSurvivor
            };

            _cards = new GameModeCard[modes.Length];
            
            for (int i = 0; i < modes.Length; i++)
            {
                var card = Instantiate(_cardPrefab, _cardsContainer);
                var config = _modeManager?.GetConfig(modes[i]);
                card.Setup(config);
                card.OnSelected += OnCardSelected;
                _cards[i] = card;
            }
        }

        private void OnCardSelected(GameModeType modeType)
        {
            SelectMode(modeType);
        }

        public void SelectMode(GameModeType modeType)
        {
            _selectedMode = modeType;
            _currentConfig = _modeManager?.GetConfig(modeType);

            // Actualizar tarjetas
            if (_cards != null)
            {
                foreach (var card in _cards)
                {
                    card.SetSelected(card.ModeType == modeType);
                }
            }

            // Actualizar panel de detalles
            UpdateDetailsPanel();

            // Actualizar sliders de configuración
            UpdateConfigSliders();

            OnModeSelected?.Invoke(modeType);
        }

        private void UpdateDetailsPanel()
        {
            if (_currentConfig == null) return;

            if (_selectedModeTitle != null) _selectedModeTitle.text = _currentConfig.DisplayName;
            if (_selectedModeDescription != null) _selectedModeDescription.text = _currentConfig.Description;
            if (_selectedModePlayers != null) _selectedModePlayers.text = $"{_currentConfig.MaxPlayers} JUGADORES ({_currentConfig.PlayersPerTeam} VS {_currentConfig.PlayersPerTeam})";
            if (_selectedModeDuration != null) _selectedModeDuration.text = $"{Mathf.RoundToInt(_currentConfig.MatchDuration / 60f)} MINUTOS";
            
            string objective = _currentConfig.ModeType switch
            {
                GameModeType.TeamDeathmatch => $"ALCANZAR {_currentConfig.ScoreLimit} ELIMINACIONES",
                GameModeType.CaptureTheFlag => $"CAPTURAR {_currentConfig.CapturesToWin} BANDERAS",
                GameModeType.Domination => $"ALCANZAR {_currentConfig.ScoreLimit} PUNTOS DE CONTROL",
                GameModeType.LastSurvivor => $"SER EL ÚLTIMO SUPERVIVIENTE",
                _ => ""
            };
            if (_selectedModeObjective != null) _selectedModeObjective.text = objective;
        }

        private void UpdateConfigSliders()
        {
            if (_currentConfig == null) return;

            if (_durationSlider != null)
            {
                _durationSlider.minValue = 60f;
                _durationSlider.maxValue = 1200f;
                _durationSlider.value = _currentConfig.MatchDuration;
                _durationValue.text = $"{Mathf.RoundToInt(_currentConfig.MatchDuration / 60f)} MIN";
            }

            if (_scoreLimitSlider != null)
            {
                _scoreLimitSlider.minValue = 5;
                _scoreLimitSlider.maxValue = 100;
                _scoreLimitSlider.value = _currentConfig.ScoreLimit;
                _scoreLimitValue.text = _currentConfig.ScoreLimit.ToString();
            }

            if (_teamSizeSlider != null)
            {
                _teamSizeSlider.minValue = 1;
                _teamSizeSlider.maxValue = 8;
                _teamSizeSlider.value = _currentConfig.PlayersPerTeam;
                _teamSizeValue.text = $"{_currentConfig.PlayersPerTeam} VS {_currentConfig.PlayersPerTeam}";
            }
        }

        private void OnDurationChanged(float value)
        {
            if (_currentConfig == null) return;
            _currentConfig.MatchDuration = value;
            _durationValue.text = $"{Mathf.RoundToInt(value / 60f)} MIN";
            UpdateDetailsPanel();
        }

        private void OnScoreLimitChanged(float value)
        {
            if (_currentConfig == null) return;
            _currentConfig.ScoreLimit = Mathf.RoundToInt(value);
            _scoreLimitValue.text = _currentConfig.ScoreLimit.ToString();
            UpdateDetailsPanel();
        }

        private void OnTeamSizeChanged(float value)
        {
            if (_currentConfig == null) return;
            _currentConfig.PlayersPerTeam = Mathf.RoundToInt(value);
            _currentConfig.MaxPlayers = _currentConfig.PlayersPerTeam * 2;
            _teamSizeValue.text = $"{_currentConfig.PlayersPerTeam} VS {_currentConfig.PlayersPerTeam}";
            UpdateDetailsPanel();
        }

        public GameModeConfig GetCurrentConfig()
        {
            return _currentConfig;
        }

        public GameModeType GetSelectedMode()
        {
            return _selectedMode;
        }
    }
}
