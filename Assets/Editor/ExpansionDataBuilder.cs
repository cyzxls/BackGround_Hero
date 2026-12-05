#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using static TypingHero.SkillType;
using static TypingHero.StatType;
using static TypingHero.TargetType;

namespace TypingHero.Editor
{
    public static class ExpansionDataBuilder
    {
        private const string Root = "Assets/TypingHeroExpansionData";

        private static T Asset<T>(string id, Action<T> init) where T : ScriptableObject
        {
            string path = $"{Root}/{id}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var value = ScriptableObject.CreateInstance<T>();
            init(value);
            AssetDatabase.CreateAsset(value, path);
            return value;
        }

        [MenuItem("Tools/Typing Hero/Create Missing Expansion Data")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Root))
                AssetDatabase.CreateFolder("Assets", "TypingHeroExpansionData");

            foreach (CurrencyType type in Enum.GetValues(typeof(CurrencyType)))
                Asset<CurrencyData>("Currency_" + type, c =>
                {
                    c.type = type;
                    c.displayName = type == CurrencyType.Money ? "Gold" : type.ToString();
                });

            SkillData S(string id, SkillType effect, TargetType target, StatType stat,
                float scaling, float power, float cooldown, float mana, float range = -1,
                float duration = 0, StatBlock bonus = default)
            {
                return Asset<SkillData>("Skill_" + id, s =>
                {
                    s.id = id;
                    s.displayName = ObjectNames.NicifyVariableName(id);
                    s.skillType = effect;
                    s.targetType = target;
                    s.scaling = new[] { new StatScaling { stat = stat, multiplier = scaling } };
                    s.basePower = power;
                    s.cooldownSeconds = cooldown;
                    s.manaCost = mana;
                    s.rangeRule = range < 0 ? RangeRule.EquipmentRange : RangeRule.FixedRange;
                    s.fixedRange = Mathf.Max(0, range);
                    s.durationSeconds = duration;
                    s.buffStats = bonus;
                });
            }

            SkillData[] skills =
            {
                S("QuickCut", Physical, Enemy, DEX, 1, 4, 1, 1),
                S("HeavyCleave", Physical, AllEnemies, STR, 1.5f, 8, 5, 5),
                S("PiercingShot", Physical, Enemy, DEX, 1.7f, 8, 3, 4, 8),
                S("ShieldBash", Physical, Enemy, VIT, 1.2f, 5, 3, 2, 2),
                S("Meteor", Magic, AllEnemies, INT, 2, 14, 9, 10, 7),
                S("FrostNeedle", Magic, Enemy, INT, 1.1f, 5, 2, 2, 6),
                S("SpiritBolt", Magic, Enemy, SPR, 1.5f, 6, 3, 3, 5),
                S("ArcaneSweep", Magic, AllEnemies, INT, 1, 5, 4, 4, 3),
                S("IronGuard", Shield, Self, VIT, 2, 8, 7, 4, 0, 5),
                S("WardAlly", Shield, Ally, INT, 1.5f, 6, 5, 4, 6, 4),
                S("PartyAegis", Shield, AllAllies, SPR, 1, 5, 10, 8, 8, 5),
                S("Challenge", Taunt, Enemy, STR, 0, 0, 5, 2, 6, 3),
                S("WarCry", Taunt, AllEnemies, VIT, 0, 0, 9, 5, 4, 4),
                S("FirstAid", Healing, Ally, DEX, 0.8f, 8, 3, 2, 3),
                S("GreaterMend", Healing, Ally, SPR, 2, 14, 6, 6, 7),
                S("HealingRain", Healing, AllAllies, SPR, 1.2f, 6, 8, 8, 6),
                S("SecondWind", Healing, Self, VIT, 1.4f, 8, 8, 3, 0),
                S("BattleHymn", Buff, AllAllies, SPR, 0, 0, 12, 6, 7, 7,
                    new StatBlock { STR = 4 }),
                S("Quickstep", Buff, Self, DEX, 0, 0, 9, 3, 0, 6,
                    new StatBlock { DEX = 8 }),
                S("FocusMind", Buff, Ally, INT, 0, 0, 9, 4, 6, 6,
                    new StatBlock { INT = 5, SPR = 2 }),
                S("StoneSkin", Buff, Self, VIT, 0, 0, 10, 4, 0, 7,
                    new StatBlock { VIT = 6 })
            };

            var gear = new EquipmentData[DungeonData.StagesPerType];
            for (int i = 0; i < gear.Length; i++)
            {
                int tier = i + 1;
                gear[i] = Asset<EquipmentData>("Blade_" + tier, e =>
                {
                    e.id = "blade_" + tier;
                    e.displayName = "Tier " + tier + " Blade";
                    e.baseStats = new StatBlock { STR = tier * 2 };
                    e.statsPerUpgrade = new StatBlock { STR = 1 };
                    e.overridesBaseAttackRange = true;
                    e.baseAttackRange = 1.5f + 0.1f * tier;
                    e.baseDustYield = tier * 2;
                });
            }

            Asset<InputRewardData>("InputRewards", _ => { });
            Asset<EconomyCatalog>("Economy", e =>
            {
                e.goldShop[0].equipmentBoxPool = gear;
                e.goldShop[1].skillBoxPool = skills;
                e.powderShop = new PowderShopOffer[gear.Length];
                for (int i = 0; i < gear.Length; i++)
                    e.powderShop[i] = new PowderShopOffer
                    {
                        equipment = gear[i], dustPrice = 8 * (i + 1)
                    };
            });

            foreach (DungeonType type in Enum.GetValues(typeof(DungeonType)))
            for (int stage = 1; stage <= DungeonData.StagesPerType; stage++)
            {
                int n = stage;
                Asset<DungeonData>($"Dungeon_{type}_{n}", d =>
                {
                    d.id = $"{type}_{n}";
                    d.displayName = $"{type} Dungeon {n}";
                    d.type = type;
                    d.tier = n;
                    d.waves = new[] { new DungeonWave { enemies = new[] {
                        new EnemyDefinition {
                            displayName = $"Stage {n} Guardian",
                            stats = new StatBlock {
                                STR = 2 + n * 2, VIT = 3 + n * 3,
                                DEX = n * 2, INT = n, SPR = n
                            }
                        }
                    } } };

                    CurrencyAmount reward;
                    switch (type)
                    {
                        case DungeonType.Equipment:
                            reward = new CurrencyAmount(CurrencyType.EquipmentUpgradeMaterials, 2 * n);
                            d.equipmentDrops = new[] { new EquipmentDrop {
                                equipment = gear[n - 1], chance = 0.4f } };
                            break;
                        case DungeonType.Money:
                            reward = new CurrencyAmount(CurrencyType.Money, 25 * n);
                            break;
                        case DungeonType.Skill:
                            reward = new CurrencyAmount(CurrencyType.SkillPoints, n);
                            d.skillDrops = new[] { new SkillDrop {
                                skill = skills[(n - 1) * 4], chance = 0.25f } };
                            break;
                        case DungeonType.LevelUp:
                            reward = new CurrencyAmount(CurrencyType.EquipmentUpgradeMaterials , 2 * n);
                            d.experienceReward = 15 * n;
                            break;
                        case DungeonType.Resource:
                            // Reuse the exchangeable resource instead of adding a seventh currency.
                            reward = new CurrencyAmount(CurrencyType.ActivityCurrency, 5 * n);
                            break;
                        default: throw new ArgumentOutOfRangeException();
                    }
                    d.currencyRewards = new[] { reward };
                });
            }

            AssetDatabase.SaveAssets();
        }
    }
}
#endif
