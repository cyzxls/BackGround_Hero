namespace TypingHero
{
    public enum StatType
    {
        STR, DEX, VIT, INT, SPR
    }

    public enum SkillType
    {
        Physical, Magic, Healing, Shield, Taunt, Buff
    }

    public enum TargetType
    {
        Enemy, AllEnemies, Self, Ally, AllAllies
    }

    public enum EquipmentSlot
    {
        Weapon, Armor, Accessory
    }

    public enum CurrencyType
    {
        Money,
        SkillPoints,
        LevelUpMaterials,
        EquipmentUpgradeMaterials
    }

    public enum RangeRule
    {
        EquipmentRange,
        FixedRange
    }
}
