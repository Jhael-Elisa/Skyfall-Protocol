using System;
using UnityEngine;

namespace Skyfall.GameModes
{
    /// <summary>
    /// Temporizador compartido para la partida con eventos.
    /// </summary>
    public class MatchTimer : MonoBehaviour
    {
        public static MatchTimer Instance { get; private set; }

        [Header("Configuración")]
        [SerializeField, Min(10f)] private float _matchDuration = 300f;
        [SerializeField, Min(0f)] private float _overtimeDuration = 60f;

        private float _timeRemaining;
        private float _overtimeRemaining;
        private GameMatchState _currentState = GameMatchState.WaitingForPlayers;
        private bool _isRunning;
        private bool _inOvertime;

        public event System.Action<float> OnTimeChanged;
        public event System.Action OnMatchTimeEnded;
        public event System.Action OnOvertimeStarted;
        public event System.Action OnOvertimeEnded;
        public event System.Action<GameMatchState> OnStateChanged;

        public float TimeRemaining => _inOvertime ? _overtimeRemaining : _timeRemaining;
        public float TotalDuration => _matchDuration;
        public bool IsRunning => _isRunning;
        public bool InOvertime => _inOvertime;
        public GameMatchState CurrentState => _currentState;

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

        public void Configure(float matchDuration, float overtimeDuration = 60f)
        {
            _matchDuration = matchDuration;
            _overtimeDuration = overtimeDuration;
        }

        public void StartMatch()
        {
            _timeRemaining = _matchDuration;
            _overtimeRemaining = _overtimeDuration;
            _isRunning = true;
            _inOvertime = false;
            SetState(GameMatchState.InProgress);
        }

        public void StartCountdown(float countdownDuration = 5f)
        {
            _timeRemaining = countdownDuration;
            _isRunning = true;
            _inOvertime = false;
            SetState(GameMatchState.Countdown);
        }

        public void StartOvertime()
        {
            if (_inOvertime) return;
            _inOvertime = true;
            _overtimeRemaining = _overtimeDuration;
            SetState(GameMatchState.Overtime);
            OnOvertimeStarted?.Invoke();
        }

        public void EndMatch()
        {
            _isRunning = false;
            _timeRemaining = 0f;
            _overtimeRemaining = 0f;
            SetState(GameMatchState.Finished);
            OnMatchTimeEnded?.Invoke();
            if (_inOvertime) OnOvertimeEnded?.Invoke();
        }

        public void Pause()
        {
            _isRunning = false;
        }

        public void Resume()
        {
            _isRunning = true;
        }

        public void AddTime(float seconds)
        {
            if (_inOvertime)
            {
                _overtimeRemaining += seconds;
            }
            else
            {
                _timeRemaining += seconds;
            }
            OnTimeChanged?.Invoke(TimeRemaining);
        }

        private void Update()
        {
            if (!_isRunning) return;

            float dt = Time.deltaTime;
            if (_inOvertime)
            {
                _overtimeRemaining = Mathf.Max(0f, _overtimeRemaining - dt);
                OnTimeChanged?.Invoke(_overtimeRemaining);
                
                if (_overtimeRemaining <= 0f)
                {
                    EndMatch();
                }
            }
            else if (_currentState == GameMatchState.Countdown)
            {
                _timeRemaining = Mathf.Max(0f, _timeRemaining - dt);
                OnTimeChanged?.Invoke(_timeRemaining);
                
                if (_timeRemaining <= 0f)
                {
                    StartMatch();
                }
            }
            else
            {
                _timeRemaining = Mathf.Max(0f, _timeRemaining - dt);
                OnTimeChanged?.Invoke(_timeRemaining);
                
                if (_timeRemaining <= 0f)
                {
                    // Verificar si se debe iniciar tiempo extra
                    // Esto lo decide el modo de juego específico
                    OnMatchTimeEnded?.Invoke();
                }
            }
        }

        public void SetState(GameMatchState state)
        {
            if (_currentState == state) return;
            _currentState = state;
            OnStateChanged?.Invoke(state);
        }

        public string GetFormattedTime()
        {
            int total = Mathf.CeilToInt(TimeRemaining);
            int minutes = total / 60;
            int seconds = total % 60;
            return string.Format("{0:00}:{1:00}", minutes, seconds);
        }

        public float GetNormalizedTime()
        {
            if (_inOvertime)
            {
                return 1f - (_overtimeRemaining / _overtimeDuration);
            }
            return 1f - (_timeRemaining / _matchDuration);
        }
    }
}



