using System;
using System.Collections.Generic;
using UnityEngine;

namespace TypingHero
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CombatEngine))]
    public sealed class DungeonManager : MonoBehaviour
    {
        [SerializeField] private PartyManager party;

        public DungeonData ActiveDungeon { get; private set; }
        public event Action<DungeonData, bool> DungeonEnded;

        private CombatEngine combat;
        private EconomyManager wallet;
        private bool entering;

        private void Awake() => combat = GetComponent<CombatEngine>();
        private void OnEnable() => combat.BattleEnded += OnBattleEnded;

        private void OnDisable()
        {
            if (ActiveDungeon != null) combat.Cancel();
            combat.BattleEnded -= OnBattleEnded;
        }

        public bool TryEnter(DungeonData dungeon)
        {
            if (!isActiveAndEnabled || entering || ActiveDungeon != null ||
                combat.Running || dungeon == null || party == null ||
                GameManager.Instance == null) return false;

            var economy = GameManager.Instance.Economy;
            var members = party.Snapshot();
            if (economy == null || !CombatEngine.CanStart(members, dungeon.waves))
                return false;

            entering = true;
            try
            {
                var costs = dungeon.entryCosts ?? Array.Empty<CurrencyAmount>();
                if (!economy.TrySpend(costs)) return false;

                wallet = economy;
                ActiveDungeon = dungeon;
                if (isActiveAndEnabled && combat.TryStart(members, dungeon.waves))
                    return true;

                ActiveDungeon = null;
                wallet = null;
                foreach (var cost in costs)
                    if (cost.amount > 0) economy.Credit(cost.type, cost.amount);
                return false;
            }
            finally { entering = false; }
        }

        public void Retreat()
        {
            if (ActiveDungeon != null) combat.Cancel();
        }

        private void OnBattleEnded(bool won)
        {
            var dungeon = ActiveDungeon;
            var economy = wallet;
            ActiveDungeon = null;
            wallet = null;
            if (dungeon == null) return;

            if (won && economy != null)
            {
                if (dungeon.currencyRewards != null)
                    foreach (var reward in dungeon.currencyRewards)
                        if (reward.amount > 0)
                            economy.Credit(reward.type, reward.amount);

                if (dungeon.equipmentDrops != null)
                    foreach (var drop in dungeon.equipmentDrops)
                        if (drop.equipment != null && Roll(drop.chance))
                            economy.GrantEquipment(drop.equipment);

                if (dungeon.skillDrops != null)
                    foreach (var drop in dungeon.skillDrops)
                        if (drop.skill != null && Roll(drop.chance))
                            economy.GrantSkill(drop.skill);
            }

            DungeonEnded?.Invoke(dungeon, won);
        }

        private static bool Roll(float chance) =>
            chance >= 1f || (chance > 0f && UnityEngine.Random.value < chance);
    }
}
