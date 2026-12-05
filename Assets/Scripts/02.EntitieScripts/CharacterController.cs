using System;
using System.Collections.Generic;
using UnityEngine;

namespace TypingHero
{
    [DisallowMultipleComponent]
    public sealed class CharacterController : MonoBehaviour
    {
        [SerializeField] private string characterName = "Hero";
        [SerializeField] private IconData selectedIcon;
        [SerializeField, Min(1)] private int level = 1;

        [SerializeField] private StatBlock baseStats = new StatBlock
        {
            STR = 5, DEX = 5, VIT = 5, INT = 5, SPR = 5
        };

        [SerializeField, Min(0.1f)] private float unarmedRange = 1.5f;
        [SerializeField, Min(0.1f)] private float moveSpeed = 2f;
        [SerializeField, Min(1)] private int skillSlotCount = 4;

        private SkillData[] skills;
        private readonly Dictionary<EquipmentSlot, EquipmentInstance> gear =
            new Dictionary<EquipmentSlot, EquipmentInstance>();

        // EquipmentInstance is a runtime item, not its shared EquipmentData asset.
        private static readonly Dictionary<EquipmentInstance, CharacterController> owners =
            new Dictionary<EquipmentInstance, CharacterController>();

        private StatBlock combatBonus;
        private float hp;
        private float mp;
        private bool initialized;

        public event Action Changed;
        public string CharacterName => characterName;
        public IconData SelectedIcon => selectedIcon;
        public int Level => level;
        public float MoveSpeed => moveSpeed;
        public int SkillSlotCount { get { EnsureInitialized(); return skills.Length; } }

        public StatBlock Stats
        {
            get
            {
                StatBlock result = baseStats + combatBonus;
                foreach (var item in gear.Values)
                    result += item.GetStats();
                return result;
            }
        }

        public float MaxHP => Mathf.Max(1f, 50f + Stats.VIT * 10f);
        public float MaxMP => Mathf.Max(0f, 10f + Stats.INT * 5f);
        public float MPRegenPerSecond => Mathf.Max(0f, Stats.SPR * 0.2f);
        public float HP { get { EnsureInitialized(); return Mathf.Min(hp, MaxHP); } }
        public float MP { get { EnsureInitialized(); return Mathf.Min(mp, MaxMP); } }
        public bool IsAlive => HP > 0f;

        public float AttackRange
        {
            get
            {
                float range = unarmedRange;
                float bonus = 0f;
                foreach (var pair in gear)
                {
                    EquipmentData item = pair.Value.data;
                    if (pair.Key == EquipmentSlot.Weapon && item.overridesBaseAttackRange)
                        range = item.baseAttackRange;
                    bonus += item.additiveAttackRange;
                }
                return Mathf.Max(0.1f, range + bonus);
            }
        }

        private void Awake() => EnsureInitialized();

        private void EnsureInitialized()
        {
            if (initialized) return;
            skills = new SkillData[Mathf.Max(1, skillSlotCount)];
            hp = MaxHP;
            mp = MaxMP;
            initialized = true;
        }

        private static EconomyManager Economy =>
            GameManager.Instance != null ? GameManager.Instance.Economy : null;

        public void AssignIcon(IconData icon)
        {
            if (selectedIcon == icon) return;
            selectedIcon = icon;
            Changed?.Invoke();
        }

        public SkillData GetSkill(int slot)
        {
            EnsureInitialized();
            return slot >= 0 && slot < skills.Length ? skills[slot] : null;
        }

        public bool TrySetSkill(int slot, SkillData skill)
        {
            EnsureInitialized();
            if (slot < 0 || slot >= skills.Length) return false;
            if (skills[slot] == skill) return true;

            if (skill != null)
            {
                if (Economy == null || !Economy.HasSkill(skill)) return false;
                if (Array.IndexOf(skills, skill) >= 0) return false;
            }

            skills[slot] = skill; // null clears the slot
            Changed?.Invoke();
            return true;
        }

        public float SkillPower(int slot)
        {
            SkillData skill = GetSkill(slot);
            return skill != null ? skill.EvaluatePower(Stats) : 0f;
        }

        public float SkillRange(int slot)
        {
            SkillData skill = GetSkill(slot);
            return skill != null ? skill.ResolveRange(AttackRange) : 0f;
        }

        public EquipmentInstance GetEquipment(EquipmentSlot slot) =>
            gear.TryGetValue(slot, out var item) ? item : null;

        public bool TryEquip(EquipmentInstance item)
        {
            EnsureInitialized();
            if (item == null || item.data == null || Economy == null) return false;
            if (owners.TryGetValue(item, out var owner) && owner != null && owner != this)
                return false;

            bool owned = false;
            foreach (var candidate in Economy.Equipment)
                if (ReferenceEquals(candidate, item)) { owned = true; break; }
            if (!owned) return false;

            EquipmentSlot slot = item.data.slot;
            if (gear.TryGetValue(slot, out var old))
            {
                if (ReferenceEquals(old, item)) return true;
                owners.Remove(old);
            }

            gear[slot] = item;
            owners[item] = this;
            ClampVitals();
            Changed?.Invoke();
            return true;
        }

        public bool TryUnequip(EquipmentSlot slot)
        {
            if (!gear.TryGetValue(slot, out var item)) return false;
            gear.Remove(slot);
            owners.Remove(item);
            ClampVitals();
            Changed?.Invoke();
            return true;
        }

        public bool TryLevelUp(StatType chosenStat)
        {
            EnsureInitialized();
            if (Economy == null || level < 1 || level == int.MaxValue) return false;
            if (!Enum.IsDefined(typeof(StatType), chosenStat)) return false;

            if (!Economy.TrySpend(new CurrencyAmount
            {
                type = CurrencyType.LevelUpMaterials,
                amount = level
            })) return false;

            level++;
            switch (chosenStat)
            {
                case StatType.STR: baseStats.STR++; break;
                case StatType.DEX: baseStats.DEX++; break;
                case StatType.VIT: baseStats.VIT++; break;
                case StatType.INT: baseStats.INT++; break;
                case StatType.SPR: baseStats.SPR++; break;
            }
            Changed?.Invoke();
            return true;
        }

        // CombatEngine supplies the sum of currently active buffs.
        public void SetCombatBonus(StatBlock total)
        {
            EnsureInitialized();
            combatBonus = total;
            ClampVitals();
            Changed?.Invoke();
        }

        public void ResetForBattle()
        {
            EnsureInitialized();
            combatBonus = default(StatBlock);
            hp = MaxHP;
            mp = MaxMP;
            Changed?.Invoke();
        }

        public void TakeDamage(float finalDamage)
        {
            if (!(finalDamage > 0f) || !IsAlive) return;
            hp = Mathf.Max(0f, HP - finalDamage);
            Changed?.Invoke();
        }

        public void Heal(float amount)
        {
            if (!(amount > 0f) || !IsAlive || HP >= MaxHP) return;
            hp = Mathf.Min(MaxHP, HP + amount);
            Changed?.Invoke();
        }

        public bool TrySpendMana(float amount)
        {
            if (!(amount >= 0f) || !IsAlive || amount > MP) return false;
            if (amount == 0f) return true;
            mp = MP - amount;
            Changed?.Invoke();
            return true;
        }

        public void RegenerateMana(float elapsedSeconds)
        {
            if (!(elapsedSeconds > 0f) || !IsAlive || MP >= MaxMP) return;
            mp = Mathf.Min(MaxMP, MP + MPRegenPerSecond * elapsedSeconds);
            Changed?.Invoke();
        }

        private void ClampVitals()
        {
            hp = Mathf.Clamp(hp, 0f, MaxHP);
            mp = Mathf.Clamp(mp, 0f, MaxMP);
        }

        private void OnDestroy()
        {
            foreach (var item in gear.Values)
                owners.Remove(item);
        }
    }
}
