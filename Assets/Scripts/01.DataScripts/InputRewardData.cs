using UnityEngine;

namespace TypingHero
{
    [CreateAssetMenu(
        menuName = "Typing Hero/Input Rewards",
        fileName = "InputRewards")]
    public sealed class InputRewardData : ScriptableObject
    {
        public CurrencyType rewardCurrency = CurrencyType.Money;

        [Min(1)] public int typingReward = 1;
        [Min(2)] public int stepReward = 5;

        private void OnValidate()
        {
            typingReward = Mathf.Clamp(typingReward, 1, 1000000);
            stepReward = Mathf.Clamp(
                stepReward, typingReward + 1, int.MaxValue);
        }
    }
}
