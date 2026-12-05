using UnityEngine;

namespace TypingHero
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EconomyManager))]
    public sealed class ExchangeManager : MonoBehaviour
    {
        private EconomyManager wallet;

        public bool TryExchange(CurrencyType destination, int batches = 1)
        {
            if (wallet == null) wallet = GetComponent<EconomyManager>();
            return wallet.TryExchange(destination, batches);
        }
    }
}