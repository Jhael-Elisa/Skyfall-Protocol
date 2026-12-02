using UnityEngine;

namespace Skyfall.Survival
{
    /// <summary>Tipo de objeto que puede guardarse en la mochila.</summary>
    public enum ItemCategory
    {
        Material,
        Food,
        Medicine
    }

    /// <summary>
    /// Definición de un objeto recolectable. Los assets viven en
    /// <c>Assets/Resources/Items</c> y se cargan solos al arrancar, así que el inventario no
    /// necesita referencias cableadas en la escena.
    /// </summary>
    [CreateAssetMenu(menuName = "Skyfall/Objeto", fileName = "NuevoObjeto")]
    public sealed class ItemDefinition : ScriptableObject
    {
        [SerializeField] private string id = "objeto";
        [SerializeField] private string displayName = "Objeto";
        [SerializeField] private ItemCategory category = ItemCategory.Material;
        [SerializeField, TextArea(1, 3)] private string description;

        [Header("Mochila")]
        [SerializeField, Min(1)] private int maxStack = 20;

        [Header("Consumo")]
        [SerializeField] private float hungerRestore;
        [SerializeField] private float thirstRestore;
        [SerializeField] private float healthRestore;
        [Tooltip("Color del acento en la barra rápida y en la mochila.")]
        [SerializeField] private Color tint = Color.white;

        public string Id => string.IsNullOrWhiteSpace(id) ? name : id;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
        public ItemCategory Category => category;
        public string Description => description;
        public int MaxStack => Mathf.Max(1, maxStack);
        public float HungerRestore => hungerRestore;
        public float ThirstRestore => thirstRestore;
        public float HealthRestore => healthRestore;
        public Color Tint => tint;

        public bool IsConsumable => category == ItemCategory.Food || category == ItemCategory.Medicine;

        /// <summary>Resumen corto de lo que aporta al consumirlo.</summary>
        public string EffectSummary
        {
            get
            {
                if (!IsConsumable) return string.Empty;

                var parts = new System.Collections.Generic.List<string>(3);
                if (hungerRestore > 0f) parts.Add($"+{Mathf.RoundToInt(hungerRestore)} hambre");
                if (thirstRestore > 0f) parts.Add($"+{Mathf.RoundToInt(thirstRestore)} sed");
                if (healthRestore > 0f) parts.Add($"+{Mathf.RoundToInt(healthRestore)} salud");
                return string.Join("   ", parts);
            }
        }

        /// <summary>Configura el asset desde el instalador del editor.</summary>
        public void Configure(string itemId, string itemName, ItemCategory itemCategory, string itemDescription,
            int stack, float hunger, float thirst, float health, Color color)
        {
            id = itemId;
            displayName = itemName;
            category = itemCategory;
            description = itemDescription;
            maxStack = Mathf.Max(1, stack);
            hungerRestore = hunger;
            thirstRestore = thirst;
            healthRestore = health;
            tint = color;
        }
    }
}
