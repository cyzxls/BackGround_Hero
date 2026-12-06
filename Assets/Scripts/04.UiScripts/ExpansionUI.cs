using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.UI;

namespace TypingHero
{
    [DisallowMultipleComponent]
    public sealed class ExpansionUI : MonoBehaviour
    {
        private enum Page { Party, Skills, Gear, Economy, Dungeons }

        [Header("Scene services")]
        [SerializeField] private EconomyManager wallet;
        [SerializeField] private ExchangeManager exchange;
        [SerializeField] private PartyManager party;
        [SerializeField] private SkillManager skills;
        [SerializeField] private DungeonManager dungeons;
        [SerializeField] private CharacterController[] roster;

        [Header("UGUI")]
        [SerializeField] private TMP_Text summary;
        [SerializeField] private TMP_Text feedback;
        [SerializeField] private Transform content;
        [SerializeField] private Button rowPrefab;

        private readonly List<Button> rows = new List<Button>();
        private readonly List<SkillData> filtered = new List<SkillData>();
        private CharacterController hero;
        private EquipmentInstance pendingDismantle;
        private SkillCategory category;
        private DungeonType dungeonType;
        private Page page;
        private int skillSlot;
        private bool dirty, subscribed;
        private float nextRefresh;

        private bool InBattle => dungeons.ActiveDungeon != null;

        private void OnEnable()
        {
            if (wallet == null || exchange == null || party == null || skills == null ||
                dungeons == null || summary == null || feedback == null || content == null ||
                rowPrefab == null || rowPrefab.GetComponentInChildren<TMP_Text>(true) == null ||
                exchange.GetComponent<EconomyManager>() != wallet)
            {
                Debug.LogError("ExpansionUI: check scene references and row prefab.", this);
                enabled = false;
                return;
            }

            wallet.Changed += MarkDirty;
            party.Changed += PartyChanged;
            dungeons.DungeonEnded += DungeonEnded;
            subscribed = true;
            PartyChanged();
        }

        private void OnDisable()
        {
            if (!subscribed) return;
            wallet.Changed -= MarkDirty;
            party.Changed -= PartyChanged;
            dungeons.DungeonEnded -= DungeonEnded;
            Select(null);
            pendingDismantle = null;
            subscribed = false;
        }

        private void MarkDirty() => dirty = true;

        private void PartyChanged()
        {
            var members = party.Snapshot();
            if (hero == null || Array.IndexOf(members, hero) < 0)
                Select(members.Length > 0 ? members[0] : null);
            MarkDirty();
        }

        private void Select(CharacterController value)
        {
            if (hero != null) hero.Changed -= MarkDirty;
            hero = value;
            if (hero != null) hero.Changed += MarkDirty;
            skillSlot = 0;
            pendingDismantle = null;
            MarkDirty();
        }

        private void DungeonEnded(DungeonData stage, bool won)
        {
            feedback.text = $"{stage.displayName}: {(won ? "Cleared" : "Not cleared")}";
            MarkDirty();
        }

        public void ShowParty() => Open(Page.Party);
        public void ShowSkills() => Open(Page.Skills);
        public void ShowGear() => Open(Page.Gear);
        public void ShowEconomy() => Open(Page.Economy);
        public void ShowDungeons() => Open(Page.Dungeons);

        private void Open(Page value)
        {
            page = value;
            pendingDismantle = null;
            nextRefresh = 0;
            MarkDirty();
        }

        private void LateUpdate()
        {
            if (!dirty || Time.unscaledTime < nextRefresh) return;
            dirty = false;
            nextRefresh = Time.unscaledTime + 0.15f;

            string who = hero == null ? "No hero selected" :
                $"{hero.CharacterName}  Lv.{hero.Level}  HP {hero.HP:0}/{hero.MaxHP:0}" +
                $"  MP {hero.MP:0}/{hero.MaxMP:0}  XP {hero.Experience}/{hero.ExperienceToLevel}";

            summary.text = $"{who}\nParty {party.Count}/{PartyManager.MaxMembers}" +
                $"  |  Activity {wallet.Balance(CurrencyType.ActivityCurrency)}" +
                $"  |  Gold {wallet.Balance(CurrencyType.Money)}" +
                $"  |  Dust {wallet.Balance(CurrencyType.EquipmentDust)}";

            // Do not rebuild an actionable list on every combat HP/MP event.
            if (InBattle && battleView) return;
            battleView = InBattle;
            used = 0;

            if (battleView)
            {
                Row(dungeons.ActiveDungeon.displayName, null);
                Row("Retreat", () => dungeons.Retreat());
            }
            else
            {
                switch (page)
                {
                    case Page.Party: DrawParty(); break;
                    case Page.Skills: DrawSkills(); break;
                    case Page.Gear: DrawGear(); break;
                    case Page.Economy: DrawEconomy(); break;
                    case Page.Dungeons: DrawDungeons(); break;
                }
            }

            for (int i = used; i < rows.Count; i++) rows[i].gameObject.SetActive(false);
        }

        private bool battleView;
        private int used;

        private void Row(string label, Action click, bool allowed = true)
        {
            if (used == rows.Count) rows.Add(Instantiate(rowPrefab, content));
            Button button = rows[used++];
            button.gameObject.SetActive(true);
            button.GetComponentInChildren<TMP_Text>(true).text = label;
            button.onClick.RemoveAllListeners();
            button.interactable = click != null && allowed;
            if (click != null) button.onClick.AddListener(() =>
            {
                // An input reward or another UI can change state between draws.
                if (InBattle != battleView) { MarkDirty(); return; }
                click();
                MarkDirty();
            });
        }

        private void Result(bool ok, string success)
        {
            feedback.text = ok ? success : "Action unavailable. Check resources and selection.";
            MarkDirty();
        }

        private void DrawParty()
        {
            var members = party.Snapshot();
            foreach (var member in members)
                Row((hero == member ? "Selected: " : "Select: ") + member.CharacterName,
                    () => Select(member));

            if (roster != null)
                foreach (var candidate in roster)
                    if (candidate != null && Array.IndexOf(members, candidate) < 0)
                        Row("Add: " + candidate.CharacterName,
                            () => Result(party.TryAdd(candidate), "Hero added."),
                            members.Length < PartyManager.MaxMembers);

            if (hero == null) return;
            var selected = hero;
            int index = Array.IndexOf(members, selected);
            Row("Move earlier", () => Result(party.TrySwap(index, index - 1), "Party reordered."),
                index > 0);
            Row("Move later", () => Result(party.TrySwap(index, index + 1), "Party reordered."),
                index >= 0 && index + 1 < members.Length);
            Row("Remove from party", () => Result(party.TryRemove(selected), "Hero removed."));

            foreach (StatType stat in Enum.GetValues(typeof(StatType)))
            {
                Row($"+1 {stat} | {selected.Level} level materials",
                    () => Result(selected.TryLevelUp(stat), $"{stat} increased."),
                    wallet.Balance(CurrencyType.EquipmentUpgradeMaterials ) >= selected.Level);
                Row($"+1 {stat} | {selected.ExperienceToLevel} XP",
                    () => Result(selected.TryLevelWithExperience(stat), $"{stat} increased."),
                    selected.Experience >= selected.ExperienceToLevel);
            }

            foreach (var pair in wallet.Potions)
            {
                int potency = pair.Key;
                Row($"Use potion: +{potency} XP ({pair.Value} owned)",
                    () => Result(selected.TryUsePotion(wallet, potency), "Potion used."));
            }
        }

        private void DrawSkills()
        {
            if (!skills.Ready) { Row("Skill library unavailable", null); return; }
            foreach (SkillCategory value in Enum.GetValues(typeof(SkillCategory)))
                Row((value == category ? "• " : "") + value, () => category = value);

            var selected = hero;
            if (selected != null)
            {
                for (int i = 0; i < selected.SkillSlotCount; i++)
                {
                    int slot = i;
                    var equipped = selected.GetSkill(i);
                    Row($"{(skillSlot == i ? "• " : "")}Slot {i + 1}: " +
                        (equipped == null ? "Empty" : equipped.displayName),
                        () => skillSlot = slot);
                }
                Row("Clear selected slot", () =>
                    Result(skills.TryClearSlot(selected, skillSlot), "Slot cleared."));
            }

            skills.GetByCategory(category, filtered);
            foreach (var skill in filtered)
            {
                if (!wallet.HasSkill(skill))
                    Row($"Learn {skill.displayName} | {skill.skillPointCost} SP",
                        () => Result(skills.TryLearn(skill.id), "Skill learned."),
                        wallet.Balance(CurrencyType.SkillPoints) >= skill.skillPointCost);
                else
                    Row($"Equip {skill.displayName} → slot {skillSlot + 1}",
                        () => Result(skills.TryEquip(selected, skillSlot, skill.id), "Skill equipped."),
                        selected != null);
            }
        }

        private void DrawGear()
        {
            var selected = hero;
            if (selected != null)
                foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
                {
                    var item = selected.GetEquipment(slot);
                    Row($"{slot}: {(item == null ? "Empty" : item.data.displayName + " — unequip")}",
                        () => Result(selected.TryUnequip(slot), "Item unequipped."), item != null);
                }

            foreach (var item in wallet.Equipment)
            {
                bool equipped = CharacterController.IsEquipped(item);
                string name = $"{item.data.displayName} +{item.upgradeLevel}";
                Row($"Equip {name}", () => Result(selected != null && selected.TryEquip(item),
                    "Item equipped."), selected != null && !equipped);

                long cost = (item.upgradeLevel + 1L) * Math.Max(1, item.data.baseUpgradeMaterialCost);
                Row($"Upgrade {name} | {cost} materials",
                    () => Result(wallet.TryUpgrade(item), "Item upgraded."),
                    item.upgradeLevel < item.data.maxUpgradeLevel &&
                    wallet.Balance(CurrencyType.EquipmentUpgradeMaterials) >= cost);

                if (!ReferenceEquals(pendingDismantle, item))
                    Row($"Dismantle {name} → {item.DismantleYield} dust",
                        () => pendingDismantle = item, !equipped);
                else
                {
                    Row($"Confirm destruction: {name}", () =>
                    {
                        pendingDismantle = null;
                        Result(wallet.TryDismantle(item), "Item dismantled.");
                    }, !equipped);
                    Row("Cancel dismantling", () => pendingDismantle = null);
                }
            }
        }

        private void DrawEconomy()
        {
            foreach (CurrencyType type in Enum.GetValues(typeof(CurrencyType)))
                Row($"{type}: {wallet.Balance(type)}", null);

            var catalog = wallet.Catalog;
            if (catalog == null) { Row("Economy catalog unavailable", null); return; }

            if (catalog.activityExchange != null)
                foreach (var rate in catalog.activityExchange)
                    Row($"{rate.activityCost} activity → {rate.outputAmount} {rate.output}",
                        () => Result(exchange.TryExchange(rate.output), "Exchange completed."),
                        rate.IsValid && wallet.Balance(CurrencyType.ActivityCurrency) >= rate.activityCost);

            if (catalog.goldShop != null)
                for (int i = 0; i < catalog.goldShop.Length; i++)
                {
                    int index = i;
                    var offer = catalog.goldShop[i];
                    Row($"Buy {offer.product} | {offer.goldPrice} gold", () =>
                    {
                        bool ok = wallet.TryBuyWithGold(index, out var receipt);
                        string received = receipt.Equipment != null ? receipt.Equipment.data.displayName :
                            receipt.Skill != null ? receipt.Skill.displayName :
                            $"Potion (+{receipt.PotionExperience} XP)";
                        Result(ok, "Received: " + received);
                    }, offer.goldPrice > 0 && wallet.Balance(CurrencyType.Money) >= offer.goldPrice);
                }

            if (catalog.powderShop == null) return;
            for (int i = 0; i < catalog.powderShop.Length; i++)
            {
                int index = i;
                var offer = catalog.powderShop[i];
                if (offer.equipment == null) continue;
                Row($"Buy {offer.equipment.displayName} | {offer.dustPrice} dust",
                    () => Result(wallet.TryBuyWithPowder(index, out _), "Equipment purchased."),
                    offer.dustPrice > 0 && wallet.Balance(CurrencyType.EquipmentDust) >= offer.dustPrice);
            }
        }

        private void DrawDungeons()
        {
            if (!dungeons.Ready) { Row("Dungeon library unavailable", null); return; }

            foreach (DungeonType type in Enum.GetValues(typeof(DungeonType)))
                Row((type == dungeonType ? "• " : "") + type, () => dungeonType = type);

            for (int i = 1; i <= DungeonData.StagesPerType; i++)
            {
                var stage = dungeons.GetStage(dungeonType, i);
                if (stage == null) continue;

                bool unlocked = dungeons.IsUnlocked(dungeonType, i);
                string state = !unlocked ? "Locked" :
                    i <= dungeons.HighestCleared(dungeonType) ? "Replay" : "Enter";

                Row($"{state}: {stage.displayName}",
                    () => Result(dungeons.TryEnter(stage), "Dungeon entered."),
                    unlocked && party.Count > 0);
            }
        }
    }
}