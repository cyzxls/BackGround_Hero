using UnityEngine;

namespace TypingHero
{
    [CreateAssetMenu(menuName = "Typing Hero/Skill", fileName = "Skill_")]
    public sealed class SkillData : ScriptableObject
    {
        [Header("Identity")]
        public string id;
        public string displayName;
        [TextArea] public string description;
        public Sprite icon;

        [Header("Behavior")]
        public SkillType skillType;
        public TargetType targetType = TargetType.Enemy;

        [Header("Power")]
        [Min(0f)] public float basePower = 10f;
        public StatScaling[] scaling = new StatScaling[0];

        [Header("Timing / Cost")]
        [Min(0.05f)] public float cooldownSeconds = 1f;
        [Min(0f)] public float manaCost;
        [Min(0f)] public float durationSeconds;

        [Header("Range")]
        public RangeRule rangeRule = RangeRule.EquipmentRange;
        [Min(0f)] public float fixedRange = 3f;

        [Header("Buff")]
        public StatBlock buffStats;

        [Header("Unlock")]
        [Min(0)] public int skillPointCost = 1;

        public float EvaluatePower(StatBlock stats)
        {
            float power = basePower;

            if (scaling != null)
            {
                foreach (StatScaling term in scaling)
                    power += term.Evaluate(stats);
            }

            return Mathf.Max(0f, power);
        }

        public float ResolveRange(float equipmentAttackRange)
        {
            return Mathf.Max(
                0f,
                rangeRule == RangeRule.EquipmentRange
                    ? equipmentAttackRange
                    : fixedRange
            );
        }
    }
}
