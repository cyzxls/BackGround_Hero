using System;
using System.Collections.Generic;
using UnityEngine;

namespace TypingHero
{
    [DisallowMultipleComponent]
    public sealed class EconomyManager : MonoBehaviour
    {
        private readonly Dictionary<CurrencyType, long> balances =
            new Dictionary<CurrencyType, long>();

        private readonly List<EquipmentInstance> equipment =
            new List<EquipmentInstance>();

        private readonly HashSet<SkillData> unlockedSkills =
            new HashSet<SkillData>();

        public event Action Changed;

        public IReadOnlyList<EquipmentInstance> Equipment => equipment.AsReadOnly();

        public long Balance(CurrencyType type) =>
            balances.TryGetValue(type, out long amount) ? amount : 0L;

        public bool Credit(CurrencyType type, long amount)
        {
            if (amount <= 0) return false;
            long old = Balance(type);
            if (old > long.MaxValue - amount) return false;

            balances[type] = old + amount;
            Changed?.Invoke();
            return true;
        }

        // Aggregate duplicate currency entries before deducting anything.
        public bool TrySpend(params CurrencyAmount[] costs)
        {
            if (costs == null) return false;
            var totals = new Dictionary<CurrencyType, long>();

            foreach (var cost in costs)
            {
                if (cost.amount < 0) return false;
                if (cost.amount == 0) continue;

                totals.TryGetValue(cost.type, out long subtotal);
                totals[cost.type] = subtotal + cost.amount;
            }

            foreach (var pair in totals)
                if (Balance(pair.Key) < pair.Value) return false;

            foreach (var pair in totals)
                balances[pair.Key] -= pair.Value;

            if (totals.Count != 0) Changed?.Invoke();
            return true;
        }

        public EquipmentInstance GrantEquipment(EquipmentData data)
        {
            if (data == null) return null;

            var item = new EquipmentInstance { data = data, upgradeLevel = 0 };
            equipment.Add(item);
            Changed?.Invoke();
            return item;
        }

        public bool TryUpgrade(EquipmentInstance item)
        {
            if (item == null || item.data == null || !equipment.Contains(item))
                return false;

            int level = item.upgradeLevel;
            if (level < 0 || level >= item.data.maxUpgradeLevel) return false;

            long cost = (level + 1L) * Math.Max(1, item.data.baseUpgradeMaterialCost);
            var type = CurrencyType.EquipmentUpgradeMaterials;
            if (Balance(type) < cost) return false;

            balances[type] -= cost;
            item.upgradeLevel++;
            Changed?.Invoke();
            return true;
        }

        public bool HasSkill(SkillData skill) =>
            skill != null && unlockedSkills.Contains(skill);

        public bool GrantSkill(SkillData skill)
        {
            if (skill == null || !unlockedSkills.Add(skill)) return false;
            Changed?.Invoke();
            return true;
        }

        public bool TryBuySkill(SkillData skill)
        {
            if (skill == null || HasSkill(skill) || skill.skillPointCost < 0)
                return false;

            var type = CurrencyType.SkillPoints;
            if (Balance(type) < skill.skillPointCost) return false;

            balances[type] = Balance(type) - skill.skillPointCost;
            unlockedSkills.Add(skill);
            Changed?.Invoke();
            return true;
        }
    }
}
