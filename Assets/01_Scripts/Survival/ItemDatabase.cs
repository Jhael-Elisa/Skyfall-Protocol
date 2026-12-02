using System.Collections.Generic;
using UnityEngine;

namespace Skyfall.Survival
{
    /// <summary>
    /// Catálogo de objetos cargado desde <c>Resources/Items</c>. Se resuelve por id y, como
    /// respaldo, por nombre visible para los objetos que ya estaban en la escena.
    /// </summary>
    public static class ItemDatabase
    {
        private static readonly Dictionary<string, ItemDefinition> ById = new();
        private static readonly Dictionary<string, ItemDefinition> ByName = new();
        private static bool loaded;

        public static IReadOnlyCollection<ItemDefinition> All
        {
            get
            {
                EnsureLoaded();
                return ById.Values;
            }
        }

        public static ItemDefinition Get(string id)
        {
            EnsureLoaded();
            if (string.IsNullOrWhiteSpace(id)) return null;
            return ById.TryGetValue(id.Trim(), out ItemDefinition item) ? item : null;
        }

        public static ItemDefinition FindByName(string displayName)
        {
            EnsureLoaded();
            if (string.IsNullOrWhiteSpace(displayName)) return null;
            return ByName.TryGetValue(displayName.Trim(), out ItemDefinition item) ? item : null;
        }

        /// <summary>Fuerza una recarga; útil tras crear o editar los assets en el editor.</summary>
        public static void Reload()
        {
            loaded = false;
            ById.Clear();
            ByName.Clear();
            EnsureLoaded();
        }

        private static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;

            ItemDefinition[] items = Resources.LoadAll<ItemDefinition>("Items");
            foreach (ItemDefinition item in items)
            {
                if (item == null) continue;
                ById[item.Id] = item;
                ByName[item.DisplayName] = item;
            }
        }
    }
}
