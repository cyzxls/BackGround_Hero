using System;
using UnityEngine;

namespace TypingHero
{
    [Serializable]
    public struct StatBlock
    {
        [Min(0f)] public float STR;
        [Min(0f)] public float DEX;
        [Min(0f)] public float VIT;
        [Min(0f)] public float INT;
        [Min(0f)] public float SPR;

        public float Get(StatType stat)
        {
            switch (stat)
            {
                case StatType.STR: return STR;
                case StatType.DEX: return DEX;
                case StatType.VIT: return VIT;
                case StatType.INT: return INT;
                case StatType.SPR: return SPR;
                default: throw new ArgumentOutOfRangeException(nameof(stat));
            }
        }

        public static StatBlock operator +(StatBlock a, StatBlock b)
        {
            return new StatBlock
            {
                STR = a.STR + b.STR,
                DEX = a.DEX + b.DEX,
                VIT = a.VIT + b.VIT,
                INT = a.INT + b.INT,
                SPR = a.SPR + b.SPR
            };
        }
    }

    [Serializable]
    public struct StatScaling
    {
        public StatType stat;
        public float multiplier;

        public float Evaluate(StatBlock stats)
        {
            return stats.Get(stat) * multiplier;
        }
    }
}
