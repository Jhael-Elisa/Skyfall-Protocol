using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using Skyfall.Core;
using Skyfall.Paintball;

namespace Skyfall.GameModes.CaptureTheFlag
{
    /// <summary>
    /// Modo Capture the Flag: dos equipos, cada uno con una bandera.
    /// Objetivo: robar la bandera enemiga y llevarla a tu base.
    /// </summary>
    public class CaptureTheFlagMode : GameModeBase
    {
        [Header("Referencias CTF")]
        [SerializeField] private CaptureFlag _blueFlag;
        [SerializeField] private CaptureFlag _redFlag;
        [SerializeField] private FlagBase _blueBase;
        [SerializeField] private FlagBase _redBase;

        [Header("Estado CTF")]
        [SerializeField] private int _blueCaptures = 0;
        [SerializeField] private int _redCaptures = 0;

        public event System.Action<int, int> OnCapturesUpdated;
        public event System.Action<CaptureFlag, ulong> OnFlagPickedUp;
        public event System.Action<CaptureFlag> OnFlagDropped;
        public event System.Action<CaptureFlag> OnFlagReturned;
        public event System.Action<CaptureFlag, ulong> OnFlagCaptured;

        public int BlueCaptures => _blueCaptures;
        public int RedCaptures => _redCaptures;
        public CaptureFlag BlueFlag => _blueFlag;
        public CaptureFlag RedFlag => _redFlag;
        public FlagBase BlueBase => _blueBase;
        public FlagBase RedBase => _redBase;

        public override void Initialize(GameModeConfig config)
        {
            base.Initialize(config);
            if (_blueFlag != null) _blueFlag.TeamId = TeamId.Blue;
            if (_redFlag != null) _redFlag.TeamId = TeamId.Red;
            if (_blueBase != null) _blueBase.TeamId = TeamId.Blue;
            if (_redBase != null) _redBase.TeamId = TeamId.Red;

            if (_blueFlag != null)
            {
                _blueFlag.OnPickedUp += OnBlueFlagPickedUp;
                _blueFlag.OnDropped += OnBlueFlagDropped;
                _blueFlag.OnReturned += OnBlueFlagReturned;
                _blueFlag.OnCaptured += OnBlueFlagCaptured;
            }
            if (_redFlag != null)
            {
                _redFlag.OnPickedUp += OnRedFlagPickedUp;
                _redFlag.OnDropped += OnRedFlagDropped;
                _redFlag.OnReturned += OnRedFlagReturned;
                _redFlag.OnCaptured += OnRedFlagCaptured;
            }
            if (_blueBase != null)
                _blueBase.OnEnemyFlagCaptured += OnEnemyFlagCapturedAtBlueBase;
            if (_redBase != null)
                _redBase.OnEnemyFlagCaptured += OnEnemyFlagCapturedAtRedBase;
        }

        private void OnBlueFlagPickedUp(ulong playerId) => OnFlagPickedUp?.Invoke(_blueFlag, playerId);
        private void OnBlueFlagDropped() => OnFlagDropped?.Invoke(_blueFlag);
        private void OnBlueFlagReturned() => OnFlagReturned?.Invoke(_blueFlag);
        private void OnBlueFlagCaptured()
        {
            _redCaptures++;
            OnCapturesUpdated?.Invoke(_blueCaptures, _redCaptures);
            OnFlagCaptured?.Invoke(_blueFlag, 0);
            CheckWinCondition();
        }
        private void OnRedFlagPickedUp(ulong playerId) => OnFlagPickedUp?.Invoke(_redFlag, playerId);
        private void OnRedFlagDropped() => OnFlagDropped?.Invoke(_redFlag);
        private void OnRedFlagReturned() => OnFlagReturned?.Invoke(_redFlag);
        private void OnRedFlagCaptured()
        {
            _blueCaptures++;
            OnCapturesUpdated?.Invoke(_blueCaptures, _redCaptures);
            OnFlagCaptured?.Invoke(_redFlag, 0);
            CheckWinCondition();
        }
        private void OnEnemyFlagCapturedAtBlueBase(CaptureFlag flag, ulong playerId)
        {
            if (flag.TeamId == TeamId.Red)
            {
                _blueCaptures++;
                OnCapturesUpdated?.Invoke(_blueCaptures, _redCaptures);
                OnFlagCaptured?.Invoke(flag, playerId);
                CheckWinCondition();
            }
        }
        private void OnEnemyFlagCapturedAtRedBase(CaptureFlag flag, ulong playerId)
        {
            if (flag.TeamId == TeamId.Blue)
            {
                _redCaptures++;
                OnCapturesUpdated?.Invoke(_blueCaptures, _redCaptures);
                OnFlagCaptured?.Invoke(flag, playerId);
                CheckWinCondition();
            }
        }
        private void CheckWinCondition()
        {
            int capturesToWin = _config != null ? _config.CapturesToWin : 3;
            if (_blueCaptures >= capturesToWin || _redCaptures >= capturesToWin)
            {
                EndMatch(_blueCaptures > _redCaptures ? TeamId.Blue : TeamId.Red);
            }
        }
        protected override void StartMatch()
        {
            base.StartMatch();
            _blueCaptures = 0;
            _redCaptures = 0;
            OnCapturesUpdated?.Invoke(0, 0);
        }
        public void ForceFlagPickup(CaptureFlag flag, ulong playerId)
        {
            flag.PickUpFlagServerRpc(playerId);
        }
    }
}
