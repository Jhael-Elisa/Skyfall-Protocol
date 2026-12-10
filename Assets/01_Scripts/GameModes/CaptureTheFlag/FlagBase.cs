using UnityEngine;
using Unity.Netcode;
using Skyfall.Core;

namespace Skyfall.GameModes.CaptureTheFlag
{
    /// <summary>
    /// Base de la bandera: zona donde se captura la bandera enemiga.
    /// </summary>
    public class FlagBase : NetworkBehaviour
    {
        [Header("Configuracion")]
        [SerializeField] private TeamId _teamId = TeamId.Blue;
        [SerializeField] private Collider _captureZone;
        [SerializeField] private CaptureFlag _ownFlag;
        [SerializeField] private GameObject _baseVisual;

        public TeamId TeamId 
        { 
            get => _teamId; 
            set => _teamId = value; 
        }
        public CaptureFlag OwnFlag => _ownFlag;
        public bool IsOwnFlagAtBase => _ownFlag != null && _ownFlag.IsAtBase;

        public event System.Action<CaptureFlag, ulong> OnEnemyFlagCaptured;

        private void Awake()
        {
            if (_captureZone == null) _captureZone = GetComponent<Collider>();
            if (_captureZone != null) _captureZone.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsServer) return;
            var carrier = other.GetComponent<OnlinePlayer>();
            if (carrier == null) return;
            // Verificar si el jugador lleva una bandera enemiga
            var enemyFlag = carrier.GetComponentInChildren<CaptureFlag>();
            if (enemyFlag != null && enemyFlag.TeamId != _teamId && enemyFlag.CurrentState == FlagState.Carried)
            {
                // Verificar que sea la propia bandera del equipo del portador
                if (enemyFlag.CarrierId == carrier.OwnerClientId)
                {
                    // Capturar la bandera
                    enemyFlag.Capture();
                    OnEnemyFlagCaptured?.Invoke(enemyFlag, carrier.OwnerClientId);
                }
            }
        }
    }
}
