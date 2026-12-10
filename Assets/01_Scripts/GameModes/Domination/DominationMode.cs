using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using Skyfall.Core;
using Skyfall.Paintball;

namespace Skyfall.GameModes.Domination
{
    /// <summary>
    /// Modo Domination: tres puntos de control (A, B, C) que generan puntos para el equipo que los controle.
    /// </summary>
    public class DominationMode : GameModeBase
    {
        [Header("Referencias Domination")]
        [SerializeField] private ControlPoint _pointA;
        [SerializeField] private ControlPoint _pointB;
        [SerializeField] private ControlPoint _pointC;

        [Header("Estado Domination")]
        [SerializeField] private int _blueScore = 0;
        [SerializeField] private int _redScore = 0;

        private readonly Dictionary<ControlPoint, TeamId> _pointOwners = new Dictionary<ControlPoint, TeamId>();
        private float _scoreTickTimer = 0f;

        public event System.Action<int, int> OnScoresUpdated;
        public event System.Action<ControlPoint, TeamId> OnPointCaptured;
        public event System.Action<ControlPoint> OnPointStateChanged;

        public int BlueScore => _blueScore;
        public int RedScore => _redScore;
        public ControlPoint PointA => _pointA;
        public ControlPoint PointB => _pointB;
        public ControlPoint PointC => _pointC;

        public override void Initialize(GameModeConfig config)
        {
            base.Initialize(config);
            var points = new ControlPoint[] { _pointA, _pointB, _pointC };
            foreach (var point in points)
            {
                if (point != null)
                {
                    point.OnCaptured += OnPointCapturedHandler;
                    point.OnStateChanged += OnPointStateChangedHandler;
                    _pointOwners[point] = TeamId.None;
                }
            }
        }

        private void Update()
        {
            if (!IsServer || CurrentState != GameMatchState.InProgress) return;
            // Generar puntos por segundo por cada punto controlado
            _scoreTickTimer += Time.deltaTime;
            if (_scoreTickTimer >= 1f)
            {
                _scoreTickTimer = 0f;
                TickScores();
            }
        }

        private void TickScores()
        {
            var points = new ControlPoint[] { _pointA, _pointB, _pointC };
            foreach (var point in points)
            {
                if (point != null && point.IsControlled)
                {
                    var owner = point.OwningTeam;
                    if (owner == TeamId.Blue)
                        _blueScore++;
                    else if (owner == TeamId.Red)
                        _redScore++;
                    OnScoresUpdated?.Invoke(_blueScore, _redScore);
                    // Verificar condición de victoria
                    int scoreLimit = _config != null ? _config.ScoreLimit : 100;
                    if (_blueScore >= scoreLimit || _redScore >= scoreLimit)
                    {
                        EndMatch(_blueScore > _redScore ? TeamId.Blue : TeamId.Red);
                    }
                }
            }
        }

        private void OnPointCapturedHandler(TeamId team)
        {
            // Called when a point is fully captured
        }

        private void OnPointStateChangedHandler(ControlPointState state)
        {
            OnPointStateChanged?.Invoke(_pointA); // We don't know which point, but UI can check all
        }

        public void OnPointProgressChanged(ControlPoint point)
        {
            OnPointStateChanged?.Invoke(point);
        }

        protected override void StartMatch()
        {
            base.StartMatch();
            _blueScore = 0;
            _redScore = 0;
            _scoreTickTimer = 0f;
            OnScoresUpdated?.Invoke(0, 0);
        }
    }
}
