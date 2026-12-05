using UnityEngine;

namespace TypingHero
{
    [CreateAssetMenu(menuName = "Typing Hero/Input Rewards", fileName = "InputRewards")]
    public sealed class InputRewardData : ScriptableObject
    {
        [Min(1)] public int typingReward = 1;
        [Min(2)] public int stepReward = 5;

        public CurrencyType rewardCurrency => CurrencyType.ActivityCurrency;
        public int PerKeystroke => Mathf.Clamp(typingReward, 1, int.MaxValue - 1);
        public int PerStep => Mathf.Max(PerKeystroke + 1, stepReward);

        private void OnValidate()
        {
            typingReward = PerKeystroke;
            stepReward = PerStep;
        }
    }
}