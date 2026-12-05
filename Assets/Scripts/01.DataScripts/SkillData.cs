using System;
using UnityEngine;

namespace TypingHero
{
    [CreateAssetMenu(menuName = "Typing Hero/Skill", fileName = "Skill_")]
    public sealed class SkillData : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea] public string description;
        public Sprite icon;

        public SkillType skillType;
        public TargetType targetType = TargetType.Enemy;
        public RangeRule rangeRule = RangeRule.EquipmentRange;

        [Min(0f)] public float fixedRange = 3f;
        [Min(0f)] public float basePower = 10f;
        public StatScaling[] scaling = Array.Empty<StatScaling>();
        [Min(0.05f)] public float cooldownSeconds = 1f;
        [Min(0f)] public float manaCost;
        [Min(0f)] public float durationSeconds;
        public StatBlock buffStats;
        [Min(0)] public int skillPointCost = 1;

        public SkillCategory Category
        {
            get
            {
                switch (skillType)
                {
                    case SkillType.Physical:
                    case SkillType.Magic:
                        return SkillCategory.Attack;
                    case SkillType.Shield:
                    case SkillType.Taunt:
                        return SkillCategory.Defense;
                    case SkillType.Healing:
                    case SkillType.Buff:
                        return SkillCategory.Support;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(skillType));
                }
            }
        }

        public float EvaluatePower(StatBlock stats)
        {
            float value = basePower;
            if (scaling != null)
                foreach (var term in scaling)
                    value += term.Evaluate(stats);

            return Mathf.Max(0f, value);
        }

        public float ResolveRange(float equipmentAttackRange) =>
            Mathf.Max(0f, rangeRule == RangeRule.FixedRange
                ? fixedRange : equipmentAttackRange);
    }
}