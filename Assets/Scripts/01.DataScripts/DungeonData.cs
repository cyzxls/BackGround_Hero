using System;
using UnityEngine;

namespace TypingHero
{
    [CreateAssetMenu(menuName = "Typing Hero/Dungeon Stage", fileName = "Dungeon_")]
    public sealed class DungeonData : ScriptableObject
    {
        public const int StagesPerType = GameLimits.StagesPerDungeon;

        public string id;
        public string displayName;
        public Sprite icon;
        public DungeonType type;
        [Range(1, StagesPerType)] public int tier = 1;

        public CurrencyAmount[] entryCosts = Array.Empty<CurrencyAmount>();
        public DungeonWave[] waves = Array.Empty<DungeonWave>();

        // Spendable wallet XP is awarded here as CurrencyType.Exp.
        public CurrencyAmount[] currencyRewards = Array.Empty<CurrencyAmount>();
        public EquipmentDrop[] equipmentDrops = Array.Empty<EquipmentDrop>();
        public SkillDrop[] skillDrops = Array.Empty<SkillDrop>();

        // Existing assets used this field for direct XP per participating hero.
        // Do not also credit this amount to the wallet during settlement.
        [Min(0)] public int experienceReward;
    }
}