using System;
using UnityEngine;

namespace TypingHero
{
    [CreateAssetMenu(menuName = "Typing Hero/Equipment", fileName = "Equipment_")]
    public sealed class EquipmentData : ScriptableObject
    {
        public string id;
        public string displayName;
        public Sprite icon;
        public EquipmentSlot slot;

        [Header("Stats")]
        public StatBlock baseStats;
        public StatBlock statsPerUpgrade;

        [Header("Attack Range")]
        public bool overridesBaseAttackRange;
        [Min(0f)] public float baseAttackRange = 1.5f;
        public float additiveAttackRange;

        [Header("Upgrade")]
        [Min(0)] public int maxUpgradeLevel = 20;
        [Min(1)] public int baseUpgradeMaterialCost = 5;
    }

    [Serializable]
    public sealed class EquipmentInstance
    {
        public EquipmentData data;
        [Min(0)] public int upgradeLevel;

        public StatBlock GetStats()
        {
            if (data == null)
                return default(StatBlock);

            int level = Mathf.Clamp(upgradeLevel, 0, data.maxUpgradeLevel);
            StatBlock step = data.statsPerUpgrade;

            return data.baseStats + new StatBlock
            {
                STR = step.STR * level,
                DEX = step.DEX * level,
                VIT = step.VIT * level,
                INT = step.INT * level,
                SPR = step.SPR * level
            };
        }
    }
}
