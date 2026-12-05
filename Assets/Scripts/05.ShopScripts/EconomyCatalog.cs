using System;
using UnityEngine;

namespace TypingHero
{
    [CreateAssetMenu(menuName = "Typing Hero/Economy Catalog", fileName = "Economy")]
    public sealed class EconomyCatalog : ScriptableObject
    {
        public ActivityExchangeRate[] activityExchange =
        {
            Rate(CurrencyType.Money, 1, 5),
            Rate(CurrencyType.SkillPoints, 20, 1),
            Rate(CurrencyType.Exp, 10, 25),
            Rate(CurrencyType.EquipmentUpgradeMaterials, 8, 1)
        };

        public PowderShopOffer[] powderShop = Array.Empty<PowderShopOffer>();

        // Assign the two box pools in the Inspector or through the existing builder.
        public GoldShopOffer[] goldShop =
        {
            new GoldShopOffer { product = GoldShopProduct.EquipmentBox, goldPrice = 100 },
            new GoldShopOffer { product = GoldShopProduct.SkillBox, goldPrice = 150 },
            new GoldShopOffer {
                product = GoldShopProduct.LevelUpPotion, goldPrice = 60, potionExperience = 50
            }
        };

        private static ActivityExchangeRate Rate(CurrencyType output, int cost, int amount) =>
            new ActivityExchangeRate
            {
                output = output, activityCost = cost, outputAmount = amount
            };
    }
}