using System;
using Skyfall.Core;
using Skyfall.Player.Input;
using UnityEngine;

namespace Skyfall.Interaction
{
    /// <summary>
    /// Sistema de selección por raycast del tutorial, adaptado a la cámara en tercera persona:
    /// lanza un rayo desde el centro de la cámara, muestra el nombre del objeto apuntado y lo
    /// recoge con E. Vive en el mismo objeto que PlayerMotor.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerInteraction : MonoBehaviour
    {
        [Header("Detección")]
        [Tooltip("Origen del rayo. Si se deja vacío se usa la cámara principal.")]
        [SerializeField] private Transform rayOrigin;
        [Tooltip("Distancia máxima de interacción en metros.")]
        [SerializeField, Min(0.5f)] private float interactionRange = 5f;
        [Tooltip("Capas que pueden contener objetos interactuables. La capa del jugador se excluye sola.")]
        [SerializeField] private LayerMask interactionMask = ~0;
        [SerializeField] private bool showDebugRay;

        /// <summary>Se dispara justo antes de destruir/desactivar el objeto recogido.</summary>
        public static event Action<InteractableItem> ItemPickedUp;

        public InteractableItem CurrentItem { get; private set; }

        private IPlayerInputSource _input;
        private InteractionPromptUI _prompt;
        private int _mask;

        private void Awake()
        {
            _input = GetComponent<IPlayerInputSource>();
            if (_input == null) _input = GetComponentInParent<IPlayerInputSource>();
            _mask = interactionMask.value & ~(1 << gameObject.layer);
        }

        private void Start()
        {
            if (rayOrigin == null && Camera.main != null) rayOrigin = Camera.main.transform;
            _prompt = InteractionPromptUI.Ensure();
        }

        private void OnDisable()
        {
            SetCurrent(null);
        }

        private void Update()
        {
            if (GameUIState.BlocksGameplay)
            {
                SetCurrent(null);
                return;
            }

            if (rayOrigin == null)
            {
                if (Camera.main != null) rayOrigin = Camera.main.transform;
                if (rayOrigin == null) return;
            }

            var ray = new Ray(rayOrigin.position, rayOrigin.forward);
            InteractableItem target = null;
            if (Physics.Raycast(ray, out RaycastHit hit, interactionRange, _mask, QueryTriggerInteraction.Collide))
                target = hit.collider.GetComponentInParent<InteractableItem>();

            if (showDebugRay)
                Debug.DrawRay(ray.origin, ray.direction * interactionRange,
                    target != null ? Color.green : Color.yellow);

            SetCurrent(target);

            if (CurrentItem != null && CurrentItem.Pickable && _input != null && _input.InteractPressed)
                PickUp(CurrentItem);
        }

        private void SetCurrent(InteractableItem item)
        {
            if (item == CurrentItem) return;
            CurrentItem = item;

            if (_prompt == null) return;
            if (item != null) _prompt.Show(item.ItemName, item.Pickable);
            else _prompt.Hide();
        }

        private void PickUp(InteractableItem item)
        {
            if (OnlineRoom.Active)
            {
                OnlinePlayer.Local?.RequestPickup(item);
                return;
            }
            CompletePickup(item);
        }

        public void CompletePickup(InteractableItem item)
        {
            SetCurrent(null);
            ItemPickedUp?.Invoke(item);

            if (_prompt != null) _prompt.Toast($"Recogido: {item.ItemName}");

            if (item.DestroyOnPickup) Destroy(item.gameObject);
            else if (item.DeactivateOnPickup) item.gameObject.SetActive(false);
        }
    }
}
