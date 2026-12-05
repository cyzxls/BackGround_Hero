using System;
using System.Collections.Generic;
using UnityEngine;

namespace TypingHero
{
    [DisallowMultipleComponent]
    public sealed class EquipmentManager : MonoBehaviour
    {
        private readonly Dictionary<EquipmentSlot, EquipmentInstance> equipped =
            new Dictionary<EquipmentSlot, EquipmentInstance>();

        private static readonly Dictionary<EquipmentInstance, EquipmentManager> owners =
            new Dictionary<EquipmentInstance, EquipmentManager>();

        public event Action Changed;

        public static bool IsEquipped(EquipmentInstance item) =>
            item != null &&
            owners.TryGetValue(item, out var owner) &&
            owner != null;

        public EquipmentInstance GetEquipment(EquipmentSlot slot)
        {
            if (slot == EquipmentSlot.OffHand &&
                equipped.TryGetValue(EquipmentSlot.MainHand, out var main) &&
                main.data.UsesBothHands)
                return main;

            return equipped.TryGetValue(slot, out var item) ? item : null;
        }

        public bool TryEquip(EquipmentInstance item)
        {
            if (item == null || item.data == null) return false;

            EquipmentSlot primary = item.data.slot;
            if (!Enum.IsDefined(typeof(EquipmentSlot), primary)) return false;

            var game = GameManager.Instance;
            if (game == null || game.Economy == null ||
                !InInventory(game.Economy.Equipment, item)) return false;

            if (owners.TryGetValue(item, out var owner) && owner != null)
                return owner == this && ReferenceEquals(GetEquipment(primary), item);

            var first = GetEquipment(primary);
            var second = item.data.UsesBothHands ? GetEquipment(EquipmentSlot.OffHand) : null;

            RemoveItem(first);
            if (!ReferenceEquals(first, second)) RemoveItem(second);

            equipped[primary] = item;
            owners[item] = this;
            Changed?.Invoke();
            return true;
        }

        public bool TryUnequip(EquipmentSlot slot)
        {
            var item = GetEquipment(slot);
            if (item == null) return false;

            RemoveItem(item);
            Changed?.Invoke();
            return true;
        }

        public StatBlock TotalStats()
        {
            StatBlock total = default;
            foreach (var item in equipped.Values)
                total += item.GetStats();
            return total;
        }

        public float ResolveAttackRange(float unarmedRange)
        {
            float range = unarmedRange;
            if (equipped.TryGetValue(EquipmentSlot.MainHand, out var main) &&
                main.data.overridesBaseAttackRange)
                range = main.data.baseAttackRange;

            foreach (var item in equipped.Values)
                range += item.data.additiveAttackRange;

            return Mathf.Max(0.1f, range);
        }

        private static bool InInventory(
            IReadOnlyList<EquipmentInstance> inventory, EquipmentInstance item)
        {
            for (int i = 0; i < inventory.Count; i++)
                if (ReferenceEquals(inventory[i], item)) return true;
            return false;
        }

        private void RemoveItem(EquipmentInstance item)
        {
            if (item == null) return;
            equipped.Remove(item.data.slot);
            owners.Remove(item);
        }

        private void OnDestroy()
        {
            foreach (var item in equipped.Values)
                owners.Remove(item);
            equipped.Clear();
        }
    }
}