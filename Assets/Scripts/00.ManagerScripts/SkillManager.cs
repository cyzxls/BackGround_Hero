using System;
using System.Collections.Generic;
using UnityEngine;

namespace TypingHero
{
    [DisallowMultipleComponent]
    public sealed class SkillManager : MonoBehaviour
    {
        [SerializeField] private ExpansionLibrary library;
        private readonly Dictionary<string, SkillData> byId =
            new Dictionary<string, SkillData>(StringComparer.Ordinal);

        public bool Ready { get; private set; }
        public int Count => byId.Count;

        private void Awake() => Rebuild();

        public bool Rebuild()
        {
            Ready = false;
            byId.Clear();
            var source = library != null ? library.skills : null;

            if (source == null || source.Length < 20)
                return Invalid("Assign a library with at least 20 unique skills.");

            foreach (var skill in source)
            {
                if (skill == null || string.IsNullOrWhiteSpace(skill.id))
                    return Invalid("A skill or skill ID is missing.");
                if (byId.ContainsKey(skill.id))
                    return Invalid("Duplicate skill ID: " + skill.id);
                byId.Add(skill.id, skill);
            }

            Ready = true;
            return true;
        }

        private bool Invalid(string message)
        {
            byId.Clear();
            Debug.LogError(message, this);
            return false;
        }

        public bool TryGet(string id, out SkillData skill)
        {
            skill = null;
            return Ready && id != null && byId.TryGetValue(id, out skill);
        }

        public void GetByCategory(SkillCategory category, List<SkillData> result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            result.Clear();
            if (!Ready) return;

            foreach (var skill in byId.Values)
                if (skill.Category == category) result.Add(skill);

            result.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
        }

        public bool TryLearn(string id)
        {
            var game = GameManager.Instance;
            return game != null && game.Economy != null &&
                   TryGet(id, out var skill) && game.Economy.TryBuySkill(skill);
        }

        public bool TryEquip(CharacterController hero, int slot, string id) =>
            hero != null && TryGet(id, out var skill) && hero.TrySetSkill(slot, skill);

        public bool TryClearSlot(CharacterController hero, int slot) =>
            hero != null && hero.TrySetSkill(slot, null);
    }
}