using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using Skyfall.Core;
using Skyfall.Survival;

namespace Skyfall.GameModes.Domination
{
    /// <summary>
    /// Estados de un punto de control.
    /// </summary>
    public enum ControlPointState
    {
        Neutral = 0,
        CapturingBlue = 1,
        CapturingRed = 2,
        ControlledByBlue = 3,
        ControlledByRed = 4,
        Contested = 5
    }

    /// <summary>
    /// Punto de control en Domination.
    /// </summary>
    public class ControlPoint : NetworkBehaviour
    {
        [Header("Configuracion")]
        [SerializeField] private string _pointId = "A";
        [SerializeField] private Collider _captureZone;
        [SerializeField] private float _captureTime = 5f;
        [SerializeField] private GameObject _pointVisual;
        [SerializeField] private Renderer _teamColorRenderer;

        private ControlPointState _currentState = ControlPointState.Neutral;
        private float _captureProgress = 0f;
        private TeamId _capturingTeam = TeamId.None;
        private readonly HashSet<ulong> _playersInZone = new HashSet<ulong>();
        private readonly Dictionary<TeamId, int> _teamPlayerCounts = new Dictionary<TeamId, int>
        {
            { TeamId.Blue, 0 },
            { TeamId.Red, 0 }
        };
        private DominationMode _gameMode;

        public string PointId => _pointId;
        public ControlPointState CurrentState => _currentState;
        public float CaptureProgress => _captureProgress;
        public TeamId CapturingTeam => _capturingTeam;
        public bool IsContested => _currentState == ControlPointState.Contested;
        public bool IsControlled => _currentState == ControlPointState.ControlledByBlue || _currentState == ControlPointState.ControlledByRed;
        public TeamId OwningTeam => _currentState == ControlPointState.ControlledByBlue ? TeamId.Blue :
            _currentState == ControlPointState.ControlledByRed ? TeamId.Red : TeamId.None;

        public event System.Action<ControlPointState> OnStateChanged;
        public event System.Action<float> OnProgressChanged;
        public event System.Action<TeamId> OnCaptured;

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                _gameMode = FindObjectOfType<DominationMode>();
                if (_captureZone == null) _captureZone = GetComponent<Collider>();
                if (_captureZone != null) _captureZone.isTrigger = true;
            }
            UpdateVisuals();
        }

        private void Update()
        {
            if (!IsServer) return;
            UpdateCaptureLogic();
        }

        private void UpdateCaptureLogic()
        {
            // Contar jugadores por equipo en la zona
            _teamPlayerCounts[TeamId.Blue] = 0;
            _teamPlayerCounts[TeamId.Red] = 0;
            foreach (var playerId in _playersInZone)
            {
                var player = FindPlayer(playerId);
                if (player != null && IsPlayerAlive(player))
                {
                    var team = TeamManager.Instance?.GetPlayerTeam(playerId);
                    if (team.HasValue && team.Value != TeamId.None)
                        _teamPlayerCounts[team.Value]++;
                }
            }

            int blueCount = _teamPlayerCounts[TeamId.Blue];
            int redCount = _teamPlayerCounts[TeamId.Red];

            if (blueCount > 0 && redCount > 0)
            {
                // Zona disputada - progreso se detiene
                SetState(ControlPointState.Contested);
            }
            else if (blueCount > 0)
            {
                // Equipo azul capturando
                if (_currentState == ControlPointState.ControlledByRed)
                {
                    // Neutralizar primero
                    _captureProgress -= Time.deltaTime / _captureTime;
                    if (_captureProgress <= 0f)
                    {
                        _captureProgress = 0f;
                        SetState(ControlPointState.Neutral);
                    }
                    else
                    {
                        SetState(ControlPointState.CapturingBlue);
                    }
                }
                else if (_currentState == ControlPointState.Neutral || _currentState == ControlPointState.CapturingBlue)
                {
                    _captureProgress += Time.deltaTime / _captureTime;
                    if (_captureProgress >= 1f)
                    {
                        _captureProgress = 1f;
                        SetState(ControlPointState.ControlledByBlue);
                        OnCaptured?.Invoke(TeamId.Blue);
                    }
                    else
                    {
                        SetState(ControlPointState.CapturingBlue);
                    }
                }
                OnProgressChanged?.Invoke(_captureProgress);
            }
            else if (redCount > 0)
            {
                // Equipo rojo capturando
                if (_currentState == ControlPointState.ControlledByBlue)
                {
                    // Neutralizar primero
                    _captureProgress -= Time.deltaTime / _captureTime;
                    if (_captureProgress <= 0f)
                    {
                        _captureProgress = 0f;
                        SetState(ControlPointState.Neutral);
                    }
                    else
                    {
                        SetState(ControlPointState.CapturingRed);
                    }
                }
                else if (_currentState == ControlPointState.Neutral || _currentState == ControlPointState.CapturingRed)
                {
                    _captureProgress += Time.deltaTime / _captureTime;
                    if (_captureProgress >= 1f)
                    {
                        _captureProgress = 1f;
                        SetState(ControlPointState.ControlledByRed);
                        OnCaptured?.Invoke(TeamId.Red);
                    }
                    else
                    {
                        SetState(ControlPointState.CapturingRed);
                    }
                }
                OnProgressChanged?.Invoke(_captureProgress);
            }
            else
            {
                // Nadie en la zona - progreso vuelve a neutral
                if (_currentState == ControlPointState.CapturingBlue || _currentState == ControlPointState.CapturingRed)
                {
                    _captureProgress -= Time.deltaTime / _captureTime;
                    if (_captureProgress <= 0f)
                    {
                        _captureProgress = 0f;
                        SetState(ControlPointState.Neutral);
                    }
                    OnProgressChanged?.Invoke(_captureProgress);
                }
            }
            _gameMode?.OnPointProgressChanged(this);
        }

        private OnlinePlayer FindPlayer(ulong clientId)
        {
            var players = FindObjectsOfType<OnlinePlayer>();
            foreach (var p in players)
            {
                if (p.OwnerClientId == clientId)
                    return p;
            }
            return null;
        }

        private bool IsPlayerAlive(OnlinePlayer player)
        {
            var stats = player.GetComponent<SurvivalStats>();
            return stats != null && !stats.IsDead;
        }

        private void SetState(ControlPointState newState)
        {
            if (_currentState != newState)
            {
                _currentState = newState;
                OnStateChanged?.Invoke(newState);
                UpdateVisuals();
            }
        }

        private void UpdateVisuals()
        {
            if (_teamColorRenderer != null)
            {
                switch (_currentState)
                {
                    case ControlPointState.ControlledByBlue:
                        _teamColorRenderer.material.color = Color.blue;
                        break;
                    case ControlPointState.ControlledByRed:
                        _teamColorRenderer.material.color = Color.red;
                        break;
                    case ControlPointState.CapturingBlue:
                        _teamColorRenderer.material.color = Color.Lerp(Color.gray, Color.blue, _captureProgress);
                        break;
                    case ControlPointState.CapturingRed:
                        _teamColorRenderer.material.color = Color.Lerp(Color.gray, Color.red, _captureProgress);
                        break;
                    case ControlPointState.Contested:
                        _teamColorRenderer.material.color = Color.yellow;
                        break;
                    default:
                        _teamColorRenderer.material.color = Color.gray;
                        break;
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsServer) return;
            var player = other.GetComponent<OnlinePlayer>();
            if (player != null && IsPlayerAlive(player))
            {
                _playersInZone.Add(player.OwnerClientId);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (!IsServer) return;
            var player = other.GetComponent<OnlinePlayer>();
            if (player != null)
            {
                _playersInZone.Remove(player.OwnerClientId);
            }
        }
    }
}
