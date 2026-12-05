using UnityEngine;
using UnityEngine.Serialization;

namespace TypingHero
{
    [CreateAssetMenu(menuName = "Typing Hero/Equipment", fileName = "Equipment_")]
    public sealed class EquipmentData : ScriptableObject
    {
        public string id;
        public string displayName;
        public Sprite icon;

        [FormerlySerializedAs("slot")]
        [SerializeField] private EquipmentSlot primarySlot = EquipmentSlot.MainHand;
        [SerializeField] private bool twoHanded;

        public StatBlock baseStats;
        public StatBlock statsPerUpgrade;
        public bool overridesBaseAttackRange;
        [Min(0.1f)] public float baseAttackRange = 1.5f;
        public float additiveAttackRange;

        [Min(0)] public int maxUpgradeLevel = 20;
        [Min(1)] public int baseUpgradeMaterialCost = 5;
        [Min(1)] public int baseDustYield = 1;
        [Min(0)] public int dustPerUpgrade = 1;

        public EquipmentSlot slot => primarySlot;
        public bool UsesBothHands => primarySlot == EquipmentSlot.MainHand && twoHanded;

        public bool Occupies(EquipmentSlot candidate) =>
            candidate == primarySlot || (UsesBothHands && candidate == EquipmentSlot.OffHand);

        private void OnValidate()
        {
            if (primarySlot != EquipmentSlot.MainHand) twoHanded = false;
        }
    }
}