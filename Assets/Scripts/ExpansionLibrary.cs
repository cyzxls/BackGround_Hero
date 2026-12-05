using System;
using UnityEngine;

namespace TypingHero
{
    [CreateAssetMenu(menuName = "Typing Hero/Expansion Library", fileName = "ExpansionLibrary")]
    public sealed class ExpansionLibrary : ScriptableObject
    {
        public SkillData[] skills = Array.Empty<SkillData>();
        public DungeonData[] stages = Array.Empty<DungeonData>();
    }
}