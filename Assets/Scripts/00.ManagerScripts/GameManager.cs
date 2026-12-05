using UnityEngine;

namespace TypingHero
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EconomyManager), typeof(InputProvider))]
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
            DontDestroyOnLoad(gameObject);

            Economy = GetComponent<EconomyManager>();
            Input = GetComponent<InputProvider>();
        }

        private void OnEnable()
        {
            if (Instance != this) return;
            Input.Typed += OnTyped;
            Input.Stepped += OnStepped;
        }

        private void OnDisable()
        {
            if (Input == null) return;
            Input.Typed -= OnTyped;
            Input.Stepped -= OnStepped;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnTyped(int count) => Reward(count, false);
        private void OnStepped(int count) => Reward(count, true);

        private void Reward(int count, bool walking)
        {
            if (inputRewards == null || count <= 0) return;

            long typingRate = System.Math.Max(1, inputRewards.typingReward);
            long rate = walking
                ? System.Math.Max(typingRate + 1, inputRewards.stepReward)
                : typingRate;

            Economy.Credit(inputRewards.rewardCurrency, count * rate);
        }
    }
}
