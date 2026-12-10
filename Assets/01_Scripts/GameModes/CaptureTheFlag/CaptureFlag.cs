using System;
using UnityEngine;
using Unity.Netcode;
using Skyfall.Core;

namespace Skyfall.GameModes.CaptureTheFlag
{
    public enum FlagState
    {
        AtBase = 0,
        Carried = 1,
        Dropped = 2,
        Returning = 3
    }

    public class CaptureFlag : NetworkBehaviour
    {
        [Header("Configuracion")]
        [SerializeField] private TeamId _teamId = TeamId.Blue;
        [SerializeField] private Transform _homePosition;
        [SerializeField] private float _returnTime = 15f;
        [SerializeField] private GameObject _flagVisual;
        [SerializeField] private GameObject _carriedVisual;

        private FlagState _currentState = FlagState.AtBase;
        private ulong _carrierId = 0;
        private float _returnTimer = 0f;
        private Vector3 _dropPosition;

        public TeamId TeamId 
        { 
            get => _teamId; 
            set => _teamId = value; 
        }
        public FlagState CurrentState => _currentState;
        public ulong CarrierId => _carrierId;
        public bool IsAtBase => _currentState == FlagState.AtBase;
        public bool IsCarried => _currentState == FlagState.Carried;
        public Vector3 HomePosition => _homePosition != null ? _homePosition.position : transform.position;

        public event System.Action<FlagState> OnStateChanged;
        public event System.Action<ulong> OnPickedUp;
        public event System.Action OnDropped;
        public event System.Action OnReturned;
        public event System.Action OnCaptured;

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                ResetToBase();
            }
            UpdateVisuals();
        }

        private void Update()
        {
            if (!IsServer) return;
            if (_currentState == FlagState.Carried && _carrierId != 0)
            {
                var carrier = FindCarrier();
                if (carrier != null)
                {
                    transform.position = carrier.transform.position + Vector3.up * 1.5f + carrier.transform.forward * 0.5f;
                }
                else
                {
                    DropFlag();
                }
            }
            if (_currentState == FlagState.Returning)
            {
                _returnTimer -= Time.deltaTime;
                if (_returnTimer <= 0f)
                {
                    ReturnToBase();
                }
            }
        }

        private OnlinePlayer FindCarrier()
        {
            var players = FindObjectsOfType<OnlinePlayer>();
            foreach (var p in players)
            {
                if (p.OwnerClientId == _carrierId)
                    return p;
            }
            return null;
        }

        [ServerRpc(RequireOwnership = false)]
        public void PickUpFlagServerRpc(ulong playerId)
        {
            if (!IsServer) return;
            if (_currentState != FlagState.AtBase && _currentState != FlagState.Returning) return;
            _currentState = FlagState.Carried;
            _carrierId = playerId;
            _returnTimer = 0f;
            UpdateVisualsClientRpc();
            OnPickedUp?.Invoke(playerId);
        }

        public void DropFlag()
        {
            if (!IsServer) return;
            if (_currentState != FlagState.Carried) return;
            _currentState = FlagState.Dropped;
            _dropPosition = transform.position;
            _carrierId = 0;
            _returnTimer = _returnTime;
            UpdateVisualsClientRpc();
            OnDropped?.Invoke();
        }

        public void ReturnToBase()
        {
            if (!IsServer) return;
            if (_currentState != FlagState.Dropped && _currentState != FlagState.Returning) return;
            _currentState = FlagState.AtBase;
            transform.position = HomePosition;
            _returnTimer = 0f;
            UpdateVisualsClientRpc();
            OnReturned?.Invoke();
        }

        public void Capture()
        {
            if (!IsServer) return;
            if (_currentState != FlagState.Carried) return;
            _currentState = FlagState.AtBase;
            transform.position = HomePosition;
            _carrierId = 0;
            UpdateVisualsClientRpc();
            OnCaptured?.Invoke();
        }

        private void ResetToBase()
        {
            _currentState = FlagState.AtBase;
            transform.position = HomePosition;
            _carrierId = 0;
            _returnTimer = 0f;
        }

        [ClientRpc]
        private void UpdateVisualsClientRpc()
        {
            UpdateVisuals();
        }

        private void UpdateVisuals()
        {
            if (_flagVisual != null)
                _flagVisual.SetActive(_currentState == FlagState.AtBase || _currentState == FlagState.Dropped || _currentState == FlagState.Returning);
            if (_carriedVisual != null)
                _carriedVisual.SetActive(_currentState == FlagState.Carried);
        }
    }
}
