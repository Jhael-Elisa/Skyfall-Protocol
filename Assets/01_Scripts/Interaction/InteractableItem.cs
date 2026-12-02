using UnityEngine;

namespace Skyfall.Interaction
{
    /// <summary>
    /// Marca un objeto del mundo como seleccionable (equivalente al InteractableObject del tutorial).
    /// El nombre se muestra en pantalla cuando la cámara lo apunta y se puede recoger con E.
    /// </summary>
    public sealed class InteractableItem : MonoBehaviour
    {
        [SerializeField] private string itemName = "Objeto";
        [Tooltip("Id del objeto en el catálogo (Resources/Items). Si está vacío se busca por nombre.")]
        [SerializeField] private string itemId;
        [Tooltip("Al recogerlo, el objeto se destruye de la escena.")]
        [SerializeField] private bool destroyOnPickup = true;
        [Tooltip("Si está desactivado solo se muestra el nombre (animales, carteles...), sin recogerlo con E.")]
        [SerializeField] private bool pickable = true;
        [Tooltip("Al recogerlo se desactiva el GameObject. Los nodos con respawn lo controlan ellos mismos.")]
        [SerializeField] private bool deactivateOnPickup = true;

        public string ItemName => string.IsNullOrWhiteSpace(itemName) ? gameObject.name : itemName;
        public string ItemId => itemId;
        public bool DestroyOnPickup => destroyOnPickup;
        public bool Pickable => pickable;
        public bool DeactivateOnPickup => deactivateOnPickup;

        /// <summary>Configura el objeto desde código o desde el editor de escenas.</summary>
        public void Configure(string displayName, bool destroy = true, bool canPickUp = true,
            string catalogId = null, bool deactivate = true)
        {
            itemName = displayName;
            destroyOnPickup = destroy;
            pickable = canPickUp;
            itemId = catalogId;
            deactivateOnPickup = deactivate;
        }
    }
}
