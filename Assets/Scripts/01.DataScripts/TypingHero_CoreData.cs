using System;
using UnityEngine;

namespace TypingHero
{
    public enum CurrencyType
    {
        Money = 0,
        SkillPoints = 1,
        Exp = 2,
        EquipmentUpgradeMaterials = 3,
        ActivityCurrency = 4,
        EquipmentDust = 5
    }

    public enum StatType { STR = 0, DEX = 1, VIT = 2, INT = 3, SPR = 4 }

    public enum SkillType
    {
        Physical = 0, Magic = 1, Healing = 2,
        Shield = 3, Taunt = 4, Buff = 5
    }

    public enum SkillCategory { Attack = 0, Defense = 1, Support = 2 }

    public enum TargetType
    {
        Enemy = 0, AllEnemies = 1, Self = 2, Ally = 3, AllAllies = 4
    }

    public enum RangeRule { EquipmentRange = 0, FixedRange = 1 }

    public enum EquipmentSlot
    {
        MainHand = 0, Armor = 1, Ring = 2, OffHand = 3, Helmet = 4,
        Legs = 5, Boots = 6, Necklace = 7, Bracelet = 8
    }

    public enum DungeonType
    {
        Equipment = 0, Money = 1, Skill = 2, LevelUp = 3, Resource = 4
    }

    public enum GoldShopProduct
    {
        EquipmentBox = 0, SkillBox = 1, LevelUpPotion = 2
    }

    public static class GameLimits
    {
        public const int MaxPartyMembers = 4;
        public const int StagesPerDungeon = 5;
    }

    [Serializable]
    public struct StatBlock
    {
        public float STR, DEX, VIT, INT, SPR;

        public float Get(StatType stat)
        {
            switch (stat)
            {
                case StatType.STR: return STR;
                case StatType.DEX: return DEX;
                case StatType.VIT: return VIT;
                case StatType.INT: return INT;
                case StatType.SPR: return SPR;
                default: throw new ArgumentOutOfRangeException(nameof(stat), stat, null);
            }
        }

        public static StatBlock operator +(StatBlock a, StatBlock b) =>
            new StatBlock
            {
                STR = a.STR + b.STR, DEX = a.DEX + b.DEX, VIT = a.VIT + b.VIT,
                INT = a.INT + b.INT, SPR = a.SPR + b.SPR
            };

        public static StatBlock operator *(StatBlock a, float factor) =>
            new StatBlock
            {
                STR = a.STR * factor, DEX = a.DEX * factor, VIT = a.VIT * factor,
                INT = a.INT * factor, SPR = a.SPR * factor
            };
    }

    [Serializable]
    public struct StatScaling
    {
        public StatType stat;
        public float multiplier;

        public float Evaluate(StatBlock stats) => stats.Get(stat) * multiplier;
    }

    [Serializable]
    public struct CurrencyAmount
    {
        public CurrencyType type;
        [Min(0)] public int amount;

        public CurrencyAmount(CurrencyType type, int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            this.type = type;
            this.amount = amount;
        }
    }

    [Serializable]
    public struct ActivityExchangeRate
    {
        public CurrencyType output;
        [Min(1)] public int activityCost;
        [Min(1)] public int outputAmount;

        public bool IsValid =>
            activityCost > 0 && outputAmount > 0 &&
            (output == CurrencyType.Money || output == CurrencyType.SkillPoints ||
             output == CurrencyType.Exp || output == CurrencyType.EquipmentUpgradeMaterials);

        public bool TryQuote(int batches, out long debit, out long credit)
        {
            debit = credit = 0;
            if (batches < 1 || !IsValid) return false;
            debit = (long)activityCost * batches;
            credit = (long)outputAmount * batches;
            return true;
        }
    }

    [Serializable]
    public sealed class EquipmentInstance
    {
        public EquipmentData data;
        [Min(0)] public int upgradeLevel;

        public int EffectiveLevel => data == null ? 0 :
            Mathf.Clamp(upgradeLevel, 0, Mathf.Max(0, data.maxUpgradeLevel));

        public StatBlock GetStats() => data == null ? default(StatBlock) :
            data.baseStats + data.statsPerUpgrade * EffectiveLevel;

        public long DismantleYield => data == null ? 0L :
            Math.Max(1, data.baseDustYield) +
            (long)EffectiveLevel * Math.Max(0, data.dustPerUpgrade);
    }

    [Serializable]
    public struct PowderShopOffer
    {
        public EquipmentData equipment;
        [Min(1)] public int dustPrice;
    }

    [Serializable]
    public struct GoldShopOffer
    {
        public GoldShopProduct product;
        [Min(1)] public int goldPrice;
        public EquipmentData[] equipmentBoxPool;
        public SkillData[] skillBoxPool;
        [Min(1)] public int potionExperience;
    }


    public readonly struct GoldPurchase
    {
        public GoldShopProduct Product { get; }
        public EquipmentInstance Equipment { get; }
        public SkillData Skill { get; }
        public int PotionExperience { get; }

        internal GoldPurchase(GoldShopProduct product, EquipmentInstance equipment,
            SkillData skill, int potionExperience)
        {
            Product = product;
            Equipment = equipment;
            Skill = skill;
            PotionExperience = potionExperience;
        }
    }

    [Serializable]
    public sealed class EnemyDefinition
    {
        public string displayName;
        public Sprite icon;
        public StatBlock stats = new StatBlock
        {
            STR = 5f, DEX = 5f, VIT = 10f, INT = 5f, SPR = 5f
        };

        [Min(0.1f)] public float attackRange = 1.5f;
        [Min(0.1f)] public float attackInterval = 1f;
        [Min(0.1f)] public float moveSpeed = 2f;
        public SkillData[] skills = Array.Empty<SkillData>();
    }

    [Serializable]
    public sealed class DungeonWave
    {
        public EnemyDefinition[] enemies = Array.Empty<EnemyDefinition>();
    }

    [Serializable]
    public struct EquipmentDrop
    {
        public EquipmentData equipment;
        [Range(0f, 1f)] public float chance;
    }

    [Serializable]
    public struct SkillDrop
    {
        public SkillData skill;
        [Range(0f, 1f)] public float chance;
    }

    public readonly struct RoleProfile
    {
        public float Physical { get; }
        public float Magic { get; }
        public float Healing { get; }
        public float Defense { get; }
        public float Support { get; }

        public RoleProfile(float physical, float magic, float healing,
            float defense, float support)
        {
            Physical = Mathf.Max(0f, physical);
            Magic = Mathf.Max(0f, magic);
            Healing = Mathf.Max(0f, healing);
            Defense = Mathf.Max(0f, defense);
            Support = Mathf.Max(0f, support);
        }
    }
}