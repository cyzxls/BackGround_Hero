using System;
using UnityEngine;

namespace TypingHero
{
    [Serializable]
    public sealed class EnemyDefinition
    {
        public string displayName;
        public Sprite icon;

        public StatBlock stats = new StatBlock
        {
            STR = 5f,
            DEX = 5f,
            VIT = 10f,
            INT = 5f,
            SPR = 5f
        };

        [Min(0.1f)] public float attackRange = 1.5f;
        [Min(0.1f)] public float attackInterval = 1f;
        [Min(0.1f)] public float moveSpeed = 2f;

        public SkillData[] skills = new SkillData[0];
    }

    [Serializable]
    public sealed class DungeonWave
    {
        public EnemyDefinition[] enemies = new EnemyDefinition[0];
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

    [CreateAssetMenu(menuName = "Typing Hero/Dungeon", fileName = "Dungeon_")]
    public sealed class DungeonData : ScriptableObject
    {
        public string id;
        public string displayName;
        public Sprite icon;

        [Min(1)] public int tier = 1;

        public CurrencyAmount[] entryCosts = new CurrencyAmount[0];
        public DungeonWave[] waves = new DungeonWave[0];

        [Header("Clear Rewards")]
        public CurrencyAmount[] currencyRewards = new CurrencyAmount[0];
        public EquipmentDrop[] equipmentDrops = new EquipmentDrop[0];
        public SkillDrop[] skillDrops = new SkillDrop[0];
    }
}
