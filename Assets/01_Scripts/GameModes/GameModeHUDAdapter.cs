using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Skyfall.Core;
using Skyfall.Paintball;
using Skyfall.UI.PaintballHUD;
using Skyfall.GameModes.CaptureTheFlag;
using Skyfall.GameModes.Domination;
using Skyfall.GameModes.TeamDeathmatch;
using Skyfall.GameModes.LastSurvivor;

namespace Skyfall.GameModes
{
    public class GameModeHUDAdapter : MonoBehaviour
    {
        public static GameModeHUDAdapter Instance { get; private set; }

        [Header("Referencias HUD Existente")]
        [SerializeField] private PaintballHUDController _hudController;
        [SerializeField] private PaintballScoreboard _scoreboard;
        [SerializeField] private PaintballNotificationUI _notifications;

        [Header("Paneles Especificos por Modo")]
        [SerializeField] private GameObject _ctfPanel;
        [SerializeField] private TextMeshProUGUI _ctfBlueFlagStatus;
        [SerializeField] private TextMeshProUGUI _ctfRedFlagStatus;
        [SerializeField] private TextMeshProUGUI _ctfBlueCaptures;
        [SerializeField] private TextMeshProUGUI _ctfRedCaptures;
        [SerializeField] private Image _ctfBlueFlagIcon;
        [SerializeField] private Image _ctfRedFlagIcon;

        [SerializeField] private GameObject _dominationPanel;
        [SerializeField] private TextMeshProUGUI _domPointAStatus;
        [SerializeField] private TextMeshProUGUI _domPointBStatus;
        [SerializeField] private TextMeshProUGUI _domPointCStatus;
        [SerializeField] private Image _domPointAIcon;
        [SerializeField] private Image _domPointBIcon;
        [SerializeField] private Image _domPointCIcon;
        [SerializeField] private TextMeshProUGUI _domBlueScore;
        [SerializeField] private TextMeshProUGUI _domRedScore;

        [SerializeField] private GameObject _lastSurvivorPanel;
        [SerializeField] private TextMeshProUGUI _lsRoundInfo;
        [SerializeField] private TextMeshProUGUI _lsBlueAlive;
        [SerializeField] private TextMeshProUGUI _lsRedAlive;
        [SerializeField] private TextMeshProUGUI _lsBlueRounds;
        [SerializeField] private TextMeshProUGUI _lsRedRounds;
        [SerializeField] private TextMeshProUGUI _lsSpectatorStatus;

        private GameModeManager _modeManager;
        private GameModeBase _currentMode;
        private bool _isInitialized;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            _modeManager = GameModeManager.Instance;
            if (_modeManager != null)
            {
                _modeManager.OnModeInitialized += OnModeInitialized;
                _modeManager.OnMatchStarted += OnMatchStarted;
                _modeManager.OnMatchEnded += OnMatchEnded;
            }
            if (_hudController == null)
                _hudController = FindObjectOfType<PaintballHUDController>();
            if (_hudController != null)
            {
                _scoreboard = _hudController.Scoreboard;
                _notifications = _hudController.Notifications;
            }
            HideAllModePanels();
        }

        private void OnModeInitialized(GameModeBase mode)
        {
            _currentMode = mode;
            // Suscribirse a eventos específicos del modo
            switch (mode.ModeType)
            {
                case GameModeType.TeamDeathmatch:
                    if (mode is TeamDeathmatchMode tdm)
                    {
                        tdm.OnScoresUpdated += OnTDMScoresUpdated;
                    }
                    break;
                case GameModeType.CaptureTheFlag:
                    if (mode is CaptureTheFlagMode ctf)
                    {
                        ctf.OnCapturesUpdated += OnCTFCapturesUpdated;
                        ctf.OnFlagPickedUp += OnCTFFlagPickedUp;
                        ctf.OnFlagDropped += OnCTFFlagDropped;
                        ctf.OnFlagReturned += OnCTFFlagReturned;
                        ctf.OnFlagCaptured += OnCTFFlagCaptured;
                    }
                    break;
                case GameModeType.Domination:
                    if (mode is DominationMode dom)
                    {
                        dom.OnScoresUpdated += OnDomScoresUpdated;
                        dom.OnPointCaptured += OnDomPointCaptured;
                        dom.OnPointStateChanged += OnDomPointStateChanged;
                    }
                    break;
                case GameModeType.LastSurvivor:
                    if (mode is LastSurvivorMode ls)
                    {
                        ls.OnPlayerEliminated += OnLSPlayerEliminated;
                        ls.OnRoundChanged += OnLSRoundChanged;
                        ls.OnRoundEnded += OnLSRoundEnded;
                    }
                    break;
            }
            ShowModePanel(mode.ModeType);
        }

        private void OnMatchStarted()
        {
            // La partida comenzó, el HUD ya debe estar visible
        }

        private void OnMatchEnded()
        {
            // Mostrar resultados
            if (_scoreboard != null)
                _scoreboard.Show();
        }

        private void ShowModePanel(GameModeType modeType)
        {
            HideAllModePanels();
            switch (modeType)
            {
                case GameModeType.TeamDeathmatch:
                    // TDM usa el scoreboard estándar
                    break;
                case GameModeType.CaptureTheFlag:
                    if (_ctfPanel != null) _ctfPanel.SetActive(true);
                    UpdateCTFPanel();
                    break;
                case GameModeType.Domination:
                    if (_dominationPanel != null) _dominationPanel.SetActive(true);
                    UpdateDominationPanel();
                    break;
                case GameModeType.LastSurvivor:
                    if (_lastSurvivorPanel != null) _lastSurvivorPanel.SetActive(true);
                    UpdateLastSurvivorPanel();
                    break;
            }
        }

        private void HideAllModePanels()
        {
            if (_ctfPanel != null) _ctfPanel.SetActive(false);
            if (_dominationPanel != null) _dominationPanel.SetActive(false);
            if (_lastSurvivorPanel != null) _lastSurvivorPanel.SetActive(false);
        }

        private void OnTDMScoresUpdated(int blue, int red)
        {
            UpdateTDMScoreboard();
        }

        private void UpdateTDMScoreboard()
        {
            if (_currentMode is TeamDeathmatchMode tdm)
            {
                tdm.GetScores(out int blue, out int red);
            }
        }

        private void OnCTFCapturesUpdated(int blue, int red)
        {
            UpdateCTFPanel();
        }

        private void OnCTFFlagPickedUp(CaptureFlag flag, ulong playerId)
        {
            UpdateCTFPanel();
            _notifications?.Post($"Bandera {flag.TeamId.GetDisplayName()} recogida!", PaintballPalette.WarningGlow);
        }

        private void OnCTFFlagDropped(CaptureFlag flag)
        {
            UpdateCTFPanel();
            _notifications?.Post($"Bandera {flag.TeamId.GetDisplayName()} soltada!", PaintballPalette.DangerGlow);
        }

        private void OnCTFFlagReturned(CaptureFlag flag)
        {
            UpdateCTFPanel();
            _notifications?.Post($"Bandera {flag.TeamId.GetDisplayName()} devuelta a su base!", PaintballPalette.ShieldGlow);
        }

        private void OnCTFFlagCaptured(CaptureFlag flag, ulong capturerId)
        {
            UpdateCTFPanel();
            _notifications?.Post($"Bandera {flag.TeamId.GetDisplayName()} capturada!", PaintballPalette.WarningGlow);
        }

        private void UpdateCTFPanel()
        {
            if (_currentMode is CaptureTheFlagMode ctf)
            {
                if (_ctfBlueCaptures != null) _ctfBlueCaptures.text = ctf.BlueCaptures.ToString();
                if (_ctfRedCaptures != null) _ctfRedCaptures.text = ctf.RedCaptures.ToString();
                if (_ctfBlueFlagStatus != null)
                    _ctfBlueFlagStatus.text = ctf.BlueFlag != null ? ctf.BlueFlag.CurrentState.ToString() : "?";
                if (_ctfRedFlagStatus != null)
                    _ctfRedFlagStatus.text = ctf.RedFlag != null ? ctf.RedFlag.CurrentState.ToString() : "?";
            }
        }

        private void OnDomScoresUpdated(int blue, int red)
        {
            UpdateDominationPanel();
        }

        private void OnDomPointCaptured(ControlPoint point, TeamId team)
        {
            UpdateDominationPanel();
            _notifications?.Post($"Punto {point.PointId} capturado por {team.GetDisplayName()}!", PaintballPalette.WarningGlow);
        }

        private void OnDomPointStateChanged(ControlPoint point)
        {
            UpdateDominationPanel();
        }

        private void UpdateDominationPanel()
        {
            if (_currentMode is DominationMode dom)
            {
                if (_domBlueScore != null) _domBlueScore.text = dom.BlueScore.ToString();
                if (_domRedScore != null) _domRedScore.text = dom.RedScore.ToString();
                // Actualizar indicadores de puntos A, B, C
                UpdatePointIndicator(_domPointAStatus, _domPointAIcon, dom.PointA);
                UpdatePointIndicator(_domPointBStatus, _domPointBIcon, dom.PointB);
                UpdatePointIndicator(_domPointCStatus, _domPointCIcon, dom.PointC);
            }
        }

        private void UpdatePointIndicator(TextMeshProUGUI statusText, Image icon, ControlPoint point)
        {
            if (point == null) return;
            if (statusText != null)
                statusText.text = point.CurrentState.ToString();
            if (icon != null)
            {
                switch (point.OwningTeam)
                {
                    case TeamId.Blue:
                        icon.color = Color.blue;
                        break;
                    case TeamId.Red:
                        icon.color = Color.red;
                        break;
                    default:
                        icon.color = Color.gray;
                        break;
                }
            }
        }

        private void OnLSPlayerEliminated(ulong playerId)
        {
            UpdateLastSurvivorPanel();
        }

        private void OnLSRoundChanged(int round)
        {
            UpdateLastSurvivorPanel();
        }

        private void OnLSRoundEnded(TeamId winner)
        {
            UpdateLastSurvivorPanel();
            if (winner != TeamId.None)
                _notifications?.Post($"Ronda ganada por {winner.GetDisplayName()}!", PaintballPalette.WarningGlow);
        }

        private void UpdateLastSurvivorPanel()
        {
            if (_currentMode is LastSurvivorMode ls)
            {
                if (_lsRoundInfo != null) _lsRoundInfo.text = $"Ronda {ls.CurrentRound} / {ls.MaxRounds}";
                if (_lsBlueRounds != null) _lsBlueRounds.text = ls.BlueRoundsWon.ToString();
                if (_lsRedRounds != null) _lsRedRounds.text = ls.RedRoundsWon.ToString();
                if (_lsBlueAlive != null) _lsBlueAlive.text = $"Vivos: {ls.CountAlivePlayers(TeamId.Blue)}";
                if (_lsRedAlive != null) _lsRedAlive.text = $"Vivos: {ls.CountAlivePlayers(TeamId.Red)}";
            }
        }

        // Helper methods for TeamDeathmatchMode
        public void GetScores(out int blue, out int red)
        {
            blue = 0;
            red = 0;
            if (_currentMode is TeamDeathmatchMode tdm)
            {
                blue = tdm.BlueScore;
                red = tdm.RedScore;
            }
        }

        // Helper methods for LastSurvivorMode
        public int CountAlivePlayers(TeamId team)
        {
            int count = 0;
            if (_currentMode is LastSurvivorMode ls)
            {
                count = ls.CountAlivePlayers(team);
            }
            return count;
        }
    }
}
