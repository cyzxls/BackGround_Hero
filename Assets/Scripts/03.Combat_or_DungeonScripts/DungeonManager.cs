using System;
using System.Collections.Generic;
using UnityEngine;

namespace TypingHero
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CombatEngine))]
    public sealed class DungeonManager : MonoBehaviour
    {
        [SerializeField] private ExpansionLibrary library;
        [SerializeField] private PartyManager party;

        private readonly Dictionary<DungeonType, DungeonData[]> index =
            new Dictionary<DungeonType, DungeonData[]>();

        // Session progression. Each dungeon type advances independently.
        private readonly Dictionary<DungeonType, int> highestCleared =
            new Dictionary<DungeonType, int>();

        private CombatEngine combat;
        private EconomyManager wallet;
        private CharacterController[] participants;
        private bool busy;

        public bool Ready { get; private set; }
        public DungeonData ActiveDungeon { get; private set; }
        public event Action<DungeonData, bool> DungeonEnded;

        private void Awake()
        {
            combat = GetComponent<CombatEngine>();
            Ready = BuildIndex();
        }

        private void OnEnable() => combat.BattleEnded += OnBattleEnded;

        private void OnDisable()
        {
            if (ActiveDungeon != null) combat.Cancel();
            combat.BattleEnded -= OnBattleEnded;
        }

        private bool BuildIndex()
        {
            if (library == null || library.stages == null)
                return Invalid("Dungeon library missing.");

            foreach (DungeonType type in Enum.GetValues(typeof(DungeonType)))
                index.Add(type, new DungeonData[DungeonData.StagesPerType]);

            foreach (var stage in library.stages)
            {
                if (stage == null || !index.TryGetValue(stage.type, out var slots) ||
                    stage.tier < 1 || stage.tier > slots.Length)
                    return Invalid("Invalid dungeon type or tier.");

                int i = stage.tier - 1;
                if (slots[i] != null)
                    return Invalid($"Duplicate dungeon: {stage.type} stage {stage.tier}.");
                slots[i] = stage;
            }

            foreach (var pair in index)
                for (int i = 0; i < pair.Value.Length; i++)
                    if (pair.Value[i] == null)
                        return Invalid($"Missing dungeon: {pair.Key} stage {i + 1}.");

            return true;
        }

        private bool Invalid(string message)
        {
            index.Clear();
            Debug.LogError(message, this);
            return false;
        }

        public DungeonData GetStage(DungeonType type, int tier) =>
            Ready && index.TryGetValue(type, out var stages) &&
            tier >= 1 && tier <= stages.Length ? stages[tier - 1] : null;

        public int HighestCleared(DungeonType type) =>
            highestCleared.TryGetValue(type, out int tier) ? tier : 0;

        public bool IsUnlocked(DungeonType type, int tier) =>
            GetStage(type, tier) != null && tier <= HighestCleared(type) + 1;

        public bool TryEnter(DungeonType type, int tier) => TryEnter(GetStage(type, tier));

        public bool TryEnter(DungeonData dungeon)
        {
            if (!isActiveAndEnabled || busy || ActiveDungeon != null ||
                !combat.isActiveAndEnabled || combat.Running || dungeon == null ||
                GetStage(dungeon.type, dungeon.tier) != dungeon ||
                !IsUnlocked(dungeon.type, dungeon.tier) || party == null)
                return false;

            var game = GameManager.Instance;
            var economy = game != null ? game.Economy : null;
            var team = party.Snapshot();
            if (economy == null || !CombatEngine.CanStart(team, dungeon.waves))
                return false;

            busy = true;
            try
            {
                var costs = dungeon.entryCosts ?? Array.Empty<CurrencyAmount>();
                if (!economy.TrySpend(costs)) return false;

                if (isActiveAndEnabled && combat.isActiveAndEnabled && !combat.Running)
                {
                    wallet = economy;
                    participants = team;
                    ActiveDungeon = dungeon;

                    if (combat.TryStart(team, dungeon.waves)) return true;
                    ClearRun();
                }

                // Roll back only a failed start, not a retreat from an active battle.
                foreach (var cost in costs)
                    if (cost.amount > 0) economy.Credit(cost.type, cost.amount);
                return false;
            }
            finally { busy = false; }
        }

        public void Retreat()
        {
            if (!busy && ActiveDungeon != null) combat.Cancel();
        }

        private void OnBattleEnded(bool won)
        {
            var stage = ActiveDungeon;
            if (stage == null) return;

            var economy = wallet;
            var team = participants;
            bool wasBusy = busy;
            busy = true;
            ClearRun();

            try
            {
                if (won)
                {
                    highestCleared[stage.type] = Mathf.Max(HighestCleared(stage.type), stage.tier);
                    GrantRewards(stage, economy, team);
                }
            }
            finally { busy = wasBusy; }

            DungeonEnded?.Invoke(stage, won);
        }

        private void ClearRun()
        {
            ActiveDungeon = null;
            participants = null;
            wallet = null;
        }

        private static void GrantRewards(DungeonData stage, EconomyManager economy,
            CharacterController[] team)
        {
            if (team != null && stage.experienceReward > 0)
                foreach (var hero in team)
                    if (hero != null) hero.GrantExperience(stage.experienceReward);

            if (economy == null) return;

            if (stage.currencyRewards != null)
                foreach (var reward in stage.currencyRewards)
                    if (reward.amount > 0 && !economy.Credit(reward.type, reward.amount))
                        Debug.LogWarning($"Reward rejected: {stage.id}, {reward.type}.", stage);

            if (stage.equipmentDrops != null)
                foreach (var drop in stage.equipmentDrops)
                    if (drop.equipment != null && Roll(drop.chance))
                        economy.GrantEquipment(drop.equipment);

            if (stage.skillDrops != null)
                foreach (var drop in stage.skillDrops)
                    if (drop.skill != null && !economy.HasSkill(drop.skill) && Roll(drop.chance))
                        economy.GrantSkill(drop.skill);
        }

        private static bool Roll(float chance) =>
            chance >= 1f || (chance > 0f && UnityEngine.Random.value < chance);
    }
}