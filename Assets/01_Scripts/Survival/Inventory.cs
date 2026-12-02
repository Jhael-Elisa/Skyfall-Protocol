using System;
using System.Collections.Generic;
using UnityEngine;

namespace Skyfall.Survival
{
    /// <summary>Una pila de objetos dentro de la mochila.</summary>
    [Serializable]
    public struct InventorySlot
    {
        public ItemDefinition Item;
        public int Amount;

        public bool IsEmpty => Item == null || Amount <= 0;
    }

    /// <summary>
    /// Mochila del jugador: veinte ranuras con apilado automático. Las cinco primeras forman la
    /// barra rápida (teclas 1-5). No es un singleton: se puede guardar y cargar sin estado global.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Inventory : MonoBehaviour
    {
        public const int SlotCount = 20;
        public const int HotbarSize = 5;

        [SerializeField] private List<InventorySlot> slots = new();

        /// <summary>Se dispara cada vez que cambia cualquier ranura.</summary>
        public event Action Changed;

        public IReadOnlyList<InventorySlot> Slots => slots;

        private void Awake()
        {
            ResetSlots();
        }

        public void ResetSlots()
        {
            slots = new List<InventorySlot>(SlotCount);
            for (int i = 0; i < SlotCount; i++) slots.Add(default);
            Changed?.Invoke();
        }

        public InventorySlot GetSlot(int index)
        {
            if (index < 0 || index >= slots.Count) return default;
            return slots[index];
        }

        /// <summary>Añade objetos y devuelve cuántos no caben.</summary>
        public int Add(ItemDefinition item, int amount)
        {
            if (item == null || amount <= 0) return amount;

            int remaining = amount;
            EnsureSize();

            for (int i = 0; i < slots.Count && remaining > 0; i++)
            {
                InventorySlot slot = slots[i];
                if (slot.IsEmpty || slot.Item != item || slot.Amount >= item.MaxStack) continue;

                int moved = Mathf.Min(item.MaxStack - slot.Amount, remaining);
                slot.Amount += moved;
                remaining -= moved;
                slots[i] = slot;
            }

            for (int i = 0; i < slots.Count && remaining > 0; i++)
            {
                if (!slots[i].IsEmpty) continue;

                int moved = Mathf.Min(item.MaxStack, remaining);
                slots[i] = new InventorySlot { Item = item, Amount = moved };
                remaining -= moved;
            }

            if (remaining != amount) Changed?.Invoke();
            return remaining;
        }

        public int CountOf(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return 0;

            int total = 0;
            foreach (InventorySlot slot in slots)
            {
                if (slot.IsEmpty) continue;
                if (string.Equals(slot.Item.Id, itemId, StringComparison.OrdinalIgnoreCase)) total += slot.Amount;
            }

            return total;
        }

        public int CountOf(ItemDefinition item)
        {
            if (item == null) return 0;

            int total = 0;
            foreach (InventorySlot slot in slots)
                if (!slot.IsEmpty && slot.Item == item) total += slot.Amount;

            return total;
        }

        public bool Remove(string itemId, int amount)
        {
            if (string.IsNullOrEmpty(itemId) || amount <= 0) return false;
            if (CountOf(itemId) < amount) return false;

            int remaining = amount;
            for (int i = 0; i < slots.Count && remaining > 0; i++)
            {
                InventorySlot slot = slots[i];
                if (slot.IsEmpty) continue;
                if (!string.Equals(slot.Item.Id, itemId, StringComparison.OrdinalIgnoreCase)) continue;

                int taken = Mathf.Min(slot.Amount, remaining);
                slot.Amount -= taken;
                remaining -= taken;
                slots[i] = slot.Amount <= 0 ? default : slot;
            }

            Changed?.Invoke();
            return true;
        }

        /// <summary>Consume un objeto de la ranura indicada y devuelve su definición.</summary>
        public ItemDefinition ConsumeSlot(int index)
        {
            if (index < 0 || index >= slots.Count) return null;

            InventorySlot slot = slots[index];
            if (slot.IsEmpty) return null;

            ItemDefinition item = slot.Item;
            slot.Amount--;
            slots[index] = slot.Amount <= 0 ? default : slot;
            Changed?.Invoke();
            return item;
        }

        public List<SaveSlot> ToSave()
        {
            var data = new List<SaveSlot>();
            foreach (InventorySlot slot in slots)
            {
                if (slot.IsEmpty) continue;
                data.Add(new SaveSlot { itemId = slot.Item.Id, amount = slot.Amount });
            }

            return data;
        }

        public void LoadFrom(List<SaveSlot> data)
        {
            ResetSlots();
            if (data == null) return;

            foreach (SaveSlot saved in data)
            {
                ItemDefinition item = ItemDatabase.Get(saved.itemId);
                if (item != null && saved.amount > 0) Add(item, saved.amount);
            }

            Changed?.Invoke();
        }

        private void EnsureSize()
        {
            if (slots == null) slots = new List<InventorySlot>(SlotCount);
            while (slots.Count < SlotCount) slots.Add(default);
        }
    }
}
