using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

namespace TypingHero
{
    [DisallowMultipleComponent]
    public sealed class EconomyManager : MonoBehaviour
    {
        [SerializeField] private EconomyCatalog catalog;

        private readonly Dictionary<CurrencyType, long> balances =
            new Dictionary<CurrencyType, long>();
        private readonly List<EquipmentInstance> equipment = new List<EquipmentInstance>();
        private readonly HashSet<SkillData> skills = new HashSet<SkillData>();
        private readonly Dictionary<int, long> potions = new Dictionary<int, long>();

        private ReadOnlyCollection<EquipmentInstance> equipmentView;
        private ReadOnlyDictionary<int, long> potionView;

        public event Action Changed;
        public EconomyCatalog Catalog => catalog;

        public IReadOnlyList<EquipmentInstance> Equipment =>
            equipmentView ?? (equipmentView = equipment.AsReadOnly());

        public IReadOnlyDictionary<int, long> Potions =>
            potionView ?? (potionView = new ReadOnlyDictionary<int, long>(potions));

        private static bool Known(CurrencyType type) =>
            (uint)type <= (uint)CurrencyType.EquipmentDust;

        public long Balance(CurrencyType type) =>
            balances.TryGetValue(type, out long amount) ? amount : 0L;

        private bool CanPay(CurrencyType type, long amount) =>
            Known(type) && amount >= 0 && Balance(type) >= amount;

        private bool CanCredit(CurrencyType type, long amount) =>
            Known(type) && amount > 0 && Balance(type) <= long.MaxValue - amount;

        private bool Commit()
        {
            Changed?.Invoke();
            return true;
        }

        public bool Credit(CurrencyType type, long amount)
        {
            if (!CanCredit(type, amount)) return false;
            balances[type] = Balance(type) + amount;
            return Commit();
        }

        public bool TrySpend(params CurrencyAmount[] costs)
        {
            if (costs == null) return false;
            var totals = new Dictionary<CurrencyType, long>();

            foreach (var cost in costs)
            {
                if (!Known(cost.type) || cost.amount < 0) return false;
                if (cost.amount == 0) continue;
                totals.TryGetValue(cost.type, out long previous);
                totals[cost.type] = previous + cost.amount;
            }

            foreach (var pair in totals)
                if (!CanPay(pair.Key, pair.Value)) return false;

            foreach (var pair in totals)
                balances[pair.Key] -= pair.Value;

            return totals.Count == 0 || Commit();
        }

        // Only configured, unambiguous rates can authorize a conversion.
        public bool TryExchange(CurrencyType destination, int batches = 1)
        {
            if (catalog == null || catalog.activityExchange == null) return false;

            ActivityExchangeRate? match = null;
            foreach (var rate in catalog.activityExchange)
            {
                if (rate.output != destination) continue;
                if (match.HasValue || !rate.IsValid) return false;
                match = rate;
            }

            if (!match.HasValue ||
                !match.Value.TryQuote(batches, out long debit, out long credit) ||
                !CanPay(CurrencyType.ActivityCurrency, debit) ||
                !CanCredit(destination, credit)) return false;

            balances[CurrencyType.ActivityCurrency] -= debit;
            balances[destination] = Balance(destination) + credit;
            return Commit();
        }

        private EquipmentInstance AddEquipment(EquipmentData data)
        {
            var item = new EquipmentInstance { data = data, upgradeLevel = 0 };
            equipment.Add(item);
            return item;
        }

        public EquipmentInstance GrantEquipment(EquipmentData data)
        {
            if (data == null) return null;
            var item = AddEquipment(data);
            Commit();
            return item;
        }

        public bool TryUpgrade(EquipmentInstance item)
        {
            if (item == null || item.data == null || !equipment.Contains(item)) return false;

            int level = item.upgradeLevel;
            if (level < 0 || level >= item.data.maxUpgradeLevel) return false;

            long cost = (level + 1L) * Math.Max(1, item.data.baseUpgradeMaterialCost);
            const CurrencyType material = CurrencyType.EquipmentUpgradeMaterials;
            if (!CanPay(material, cost)) return false;

            balances[material] -= cost;
            item.upgradeLevel++;
            return Commit();
        }

        public bool TryDismantle(EquipmentInstance item)
        {
            if (item == null || item.data == null || !equipment.Contains(item) ||
                EquipmentManager.IsEquipped(item)) return false;

            const CurrencyType dust = CurrencyType.EquipmentDust;
            long amount = item.DismantleYield;
            if (!CanCredit(dust, amount)) return false;

            equipment.Remove(item);
            balances[dust] = Balance(dust) + amount;
            return Commit();
        }

        public bool HasSkill(SkillData skill) => skill != null && skills.Contains(skill);

        public bool GrantSkill(SkillData skill)
        {
            if (skill == null || !skills.Add(skill)) return false;
            return Commit();
        }

        public bool TryBuySkill(SkillData skill)
        {
            if (skill == null || HasSkill(skill)) return false;

            const CurrencyType points = CurrencyType.SkillPoints;
            int price = skill.skillPointCost;
            if (!CanPay(points, price)) return false;

            balances[points] = Balance(points) - price;
            skills.Add(skill);
            return Commit();
        }

        public bool TryBuyWithPowder(int index, out EquipmentInstance purchased)
        {
            purchased = null;
            var offers = catalog != null ? catalog.powderShop : null;
            if (offers == null || index < 0 || index >= offers.Length) return false;

            var offer = offers[index];
            const CurrencyType dust = CurrencyType.EquipmentDust;
            if (offer.equipment == null || offer.dustPrice <= 0 ||
                !CanPay(dust, offer.dustPrice)) return false;

            purchased = AddEquipment(offer.equipment);
            balances[dust] -= offer.dustPrice;
            return Commit();
        }

        public bool TryBuyWithGold(int index, out GoldPurchase receipt)
        {
            receipt = default;
            var offers = catalog != null ? catalog.goldShop : null;
            if (offers == null || index < 0 || index >= offers.Length) return false;

            var offer = offers[index];
            const CurrencyType gold = CurrencyType.Money;
            if (offer.goldPrice <= 0 || !CanPay(gold, offer.goldPrice)) return false;

            switch (offer.product)
            {
                case GoldShopProduct.EquipmentBox:
                {
                    var data = Pick(offer.equipmentBoxPool, null);
                    if (data == null) return false;
                    receipt = new GoldPurchase(offer.product, AddEquipment(data), null, 0);
                    break;
                }
                case GoldShopProduct.SkillBox:
                {
                    var data = Pick(offer.skillBoxPool, skills);
                    if (data == null) return false;
                    skills.Add(data);
                    receipt = new GoldPurchase(offer.product, null, data, 0);
                    break;
                }
                case GoldShopProduct.LevelUpPotion:
                {
                    int xp = offer.potionExperience;
                    if (xp <= 0) return false;
                    potions.TryGetValue(xp, out long count);
                    if (count == long.MaxValue) return false;
                    potions[xp] = count + 1;
                    receipt = new GoldPurchase(offer.product, null, null, xp);
                    break;
                }
                default:
                    return false;
            }

            balances[gold] -= offer.goldPrice;
            return Commit();
        }

        private static T Pick<T>(T[] pool, HashSet<T> excluded) where T : UnityEngine.Object
        {
            if (pool == null) return null;
            var seen = new HashSet<T>();
            T selected = null;

            foreach (var entry in pool)
            {
                if (entry == null || (excluded != null && excluded.Contains(entry)) ||
                    !seen.Add(entry)) continue;

                if (UnityEngine.Random.Range(0, seen.Count) == 0) selected = entry;
            }
            return selected;
        }

        public bool TryConsumePotion(int potency, out int experience)
        {
            experience = 0;
            if (potency <= 0 || !potions.TryGetValue(potency, out long count) || count <= 0)
                return false;

            if (count == 1) potions.Remove(potency);
            else potions[potency] = count - 1;

            experience = potency;
            return Commit();
        }
    }
}