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
        [Tooltip("Al recogerlo, el objeto se destruye de la escena.")]
        [SerializeField] private bool destroyOnPickup = true;
        [Tooltip("Si está desactivado solo se muestra el nombre (animales, carteles...), sin recogerlo con E.")]
        [SerializeField] private bool pickable = true;

        public string ItemName => string.IsNullOrWhiteSpace(itemName) ? gameObject.name : itemName;
        public bool DestroyOnPickup => destroyOnPickup;
        public bool Pickable => pickable;

        /// <summary>Configura el objeto desde código o desde el editor de escenas.</summary>
        public void Configure(string displayName, bool destroy = true, bool canPickUp = true)
        {
            itemName = displayName;
            destroyOnPickup = destroy;
            pickable = canPickUp;
        }
    }
}
