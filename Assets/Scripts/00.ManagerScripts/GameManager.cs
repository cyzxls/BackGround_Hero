using System;
using UnityEngine;

namespace TypingHero
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EconomyManager), typeof(InputProvider), typeof(ExchangeManager))]
    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private InputRewardData inputRewards;

        public EconomyManager Economy { get; private set; }
        public InputProvider Input { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Economy = GetComponent<EconomyManager>();
            Input = GetComponent<InputProvider>();

            if (transform.parent == null) DontDestroyOnLoad(gameObject);

            if (inputRewards == null)
                Debug.LogError("Assign InputRewardData to GameManager.", this);
        }

        private void OnEnable()
        {
            if (Instance != this) return;
            Input.Typed += RewardTyping;
            Input.Stepped += RewardWalking;
        }

        private void OnDisable()
        {
            if (Input == null) return;
            Input.Typed -= RewardTyping;
            Input.Stepped -= RewardWalking;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void RewardTyping(int count)
        {
            if (inputRewards != null) Reward(count, inputRewards.PerKeystroke);
        }

        private void RewardWalking(int count)
        {
            if (inputRewards != null) Reward(count, inputRewards.PerStep);
        }

        private void Reward(int count, int rate)
        {
            if (count <= 0) return;
            if (!Economy.Credit(CurrencyType.ActivityCurrency, (long)count * rate))
                Debug.LogWarning("Activity reward exceeds the wallet limit.", this);
        }
    }
}