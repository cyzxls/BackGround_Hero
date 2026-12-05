using System;
using UnityEngine;

namespace TypingHero
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EquipmentManager))]
    public sealed class CharacterController : MonoBehaviour
    {
        [Header("Identity")]
        [SerializeField] private string characterName = "Hero";
        [SerializeField] private IconData selectedIcon;

        [Header("Progression")]
        [SerializeField, Min(1)] private int level = 1;
        [SerializeField, Min(0)] private long experience;
        [SerializeField] private StatBlock baseStats = new StatBlock
        {
            STR = 5f, DEX = 5f, VIT = 5f, INT = 5f, SPR = 5f
        };

        [Header("Loadout")]
        [SerializeField, Min(1)] private int skillSlotCount = 4;
        [SerializeField, Min(0.1f)] private float unarmedRange = 1.5f;
        [SerializeField, Min(0.1f)] private float moveSpeed = 2f;

        private EquipmentManager gear;
        private SkillData[] slots;
        private StatBlock combatBonus;
        private float hp, mp;
        private bool initialized;
        private bool progressionBusy;

        public event Action Changed;

        public string CharacterName => characterName;
        public IconData SelectedIcon => selectedIcon;
        public int Level => level;
        public long Experience => experience;
        public long ExperienceToLevel => 50L * Math.Max(1, level);
        public float MoveSpeed => Mathf.Max(0.1f, moveSpeed);

        private static EconomyManager Wallet =>
            GameManager.Instance != null ? GameManager.Instance.Economy : null;

        private EquipmentManager Gear
        {
            get
            {
                if (gear != null) return gear;
                gear = GetComponent<EquipmentManager>();
                if (gear == null)
                    throw new MissingComponentException(
                        $"{name}: add EquipmentManager to this existing hero prefab.");
                gear.Changed += OnEquipmentChanged;
                return gear;
            }
        }

        // Temporary buffs affect combat but do not redefine the character's build.
        public StatBlock BuildStats => baseStats + Gear.TotalStats();
        public StatBlock Stats => BuildStats + combatBonus;
        public float AttackRange => Gear.ResolveAttackRange(unarmedRange);
        public float MaxHP => Mathf.Max(1f, 50f + 10f * Stats.VIT);
        public float MaxMP => Mathf.Max(0f, 10f + 5f * Stats.INT);
        public float MPRegenPerSecond => Mathf.Max(0f, Stats.SPR * 0.2f);

        public float HP { get { Initialize(); return Mathf.Clamp(hp, 0f, MaxHP); } }
        public float MP { get { Initialize(); return Mathf.Clamp(mp, 0f, MaxMP); } }
        public bool IsAlive => HP > 0f;
        public int SkillSlotCount { get { Initialize(); return slots.Length; } }

        private void Awake() => Initialize();

        private void Initialize()
        {
            if (initialized) return;
            level = Math.Max(1, level);
            experience = Math.Max(0L, experience);
            slots = new SkillData[Mathf.Max(1, skillSlotCount)];
            hp = MaxHP;
            mp = MaxMP;
            initialized = true;
        }

        private void OnDestroy()
        {
            if (gear != null) gear.Changed -= OnEquipmentChanged;
        }

        private void OnEquipmentChanged()
        {
            Initialize();
            ClampVitals();
            Changed?.Invoke();
        }

        private void ClampVitals()
        {
            hp = Mathf.Clamp(hp, 0f, MaxHP);
            mp = Mathf.Clamp(mp, 0f, MaxMP);
        }

        public void AssignIcon(IconData icon)
        {
            if (selectedIcon == icon) return;
            selectedIcon = icon;
            Changed?.Invoke();
        }

        public EquipmentInstance GetEquipment(EquipmentSlot slot) => Gear.GetEquipment(slot);
        public bool TryEquip(EquipmentInstance item) => Gear.TryEquip(item);
        public bool TryUnequip(EquipmentSlot slot) => Gear.TryUnequip(slot);
        public static bool IsEquipped(EquipmentInstance item) => EquipmentManager.IsEquipped(item);

        public SkillData GetSkill(int slot)
        {
            Initialize();
            return slot >= 0 && slot < slots.Length ? slots[slot] : null;
        }

        public bool TrySetSkill(int slot, SkillData skill)
        {
            Initialize();
            if (slot < 0 || slot >= slots.Length) return false;
            if (slots[slot] == skill) return true;

            if (skill != null &&
                (Wallet == null || !Wallet.HasSkill(skill) || Array.IndexOf(slots, skill) >= 0))
                return false;

            slots[slot] = skill;
            Changed?.Invoke();
            return true;
        }

        public float SkillPower(int slot)
        {
            var skill = GetSkill(slot);
            return skill != null ? skill.EvaluatePower(Stats) : 0f;
        }

        public float SkillRange(int slot)
        {
            var skill = GetSkill(slot);
            return skill != null ? skill.ResolveRange(AttackRange) : 0f;
        }

        // Independent affinities, not classes. Only equipped skills contribute.
        // A healing skill that scales with INT therefore gains healing affinity
        // as INT increases; a mixed build may score highly in multiple roles.
        public RoleProfile Role
        {
            get
            {
                Initialize();
                StatBlock stats = BuildStats;
                float physical = 0, magic = 0, healing = 0, defense = 0, support = 0;

                foreach (var skill in slots)
                {
                    if (skill == null) continue;
                    float output = skill.EvaluatePower(stats);
                    float interval = Mathf.Max(0.05f, skill.cooldownSeconds);
                    float uptime = Mathf.Clamp01(skill.durationSeconds / interval);

                    switch (skill.skillType)
                    {
                        case SkillType.Physical: physical += output / interval; break;
                        case SkillType.Magic:    magic += output / interval; break;
                        case SkillType.Healing:  healing += output / interval; break;
                        case SkillType.Shield:   defense += output * uptime; break;
                        case SkillType.Taunt:
                            defense += (1f + Mathf.Max(0f, stats.VIT)) * uptime;
                            break;
                        case SkillType.Buff:
                            StatBlock b = skill.buffStats;
                            support += uptime * (Mathf.Abs(b.STR) + Mathf.Abs(b.DEX) +
                                Mathf.Abs(b.VIT) + Mathf.Abs(b.INT) + Mathf.Abs(b.SPR));
                            break;
                    }
                }
                return new RoleProfile(physical, magic, healing, defense, support);
            }
        }

        public void GrantExperience(int amount)
        {
            if (amount <= 0) return;
            Initialize();
            experience = Math.Min(experience, long.MaxValue - amount) + amount;
            Changed?.Invoke();
        }

        public bool TryUsePotion(EconomyManager wallet, int potency)
        {
            Initialize();
            if (progressionBusy || wallet == null || wallet != Wallet ||
                potency <= 0 || experience > long.MaxValue - potency) return false;

            progressionBusy = true;
            try
            {
                if (!wallet.TryConsumePotion(potency, out int gained)) return false;
                GrantExperience(gained);
                return true;
            }
            finally { progressionBusy = false; }
        }

        // Personal XP comes from potions or direct participant rewards.
        public bool TryLevelWithExperience(StatType chosen)
        {
            Initialize();
            long price = ExperienceToLevel;
            if (!CanLevel(chosen) || experience < price) return false;

            progressionBusy = true;
            try
            {
                experience -= price;
                ApplyLevel(chosen);
                return true;
            }
            finally { progressionBusy = false; }
        }

        // Wallet XP comes from activity exchange or wallet-currency dungeon rewards.
        // CurrencyAmount uses int; split very large prices without narrowing the cost.
        public bool TryLevelUp(StatType chosen)
        {
            Initialize();
            var wallet = Wallet;
            long price = ExperienceToLevel;
            if (!CanLevel(chosen) || wallet == null ||
                wallet.Balance(CurrencyType.Exp) < price) return false;

            int count = (int)((price - 1) / int.MaxValue + 1);
            var costs = new CurrencyAmount[count];
            long remaining = price;
            for (int i = 0; i < count; i++)
            {
                int amount = (int)Math.Min(remaining, int.MaxValue);
                costs[i] = new CurrencyAmount(CurrencyType.Exp, amount);
                remaining -= amount;
            }

            progressionBusy = true;
            try
            {
                if (!wallet.TrySpend(costs)) return false;
                ApplyLevel(chosen);
                return true;
            }
            finally { progressionBusy = false; }
        }

        private bool CanLevel(StatType stat) =>
            !progressionBusy && level < int.MaxValue && (uint)stat <= (uint)StatType.SPR;

        private void ApplyLevel(StatType stat)
        {
            switch (stat)
            {
                case StatType.STR: baseStats.STR++; break;
                case StatType.DEX: baseStats.DEX++; break;
                case StatType.VIT: baseStats.VIT++; break;
                case StatType.INT: baseStats.INT++; break;
                case StatType.SPR: baseStats.SPR++; break;
            }
            level++;
            Changed?.Invoke();
        }

        public void ResetForBattle()
        {
            Initialize();
            combatBonus = default;
            hp = MaxHP;
            mp = MaxMP;
            Changed?.Invoke();
        }

        public void SetCombatBonus(StatBlock bonus)
        {
            Initialize();
            combatBonus = bonus;
            ClampVitals();
            Changed?.Invoke();
        }

        // CombatEngine passes damage after defense and shield absorption.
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

        public void RegenerateMana(float seconds)
        {
            if (!(seconds > 0f) || !IsAlive || MP >= MaxMP) return;
            float next = Mathf.Min(MaxMP, MP + MPRegenPerSecond * seconds);
            if (next <= MP) return;
            mp = next;
            Changed?.Invoke();
        }
    }
}