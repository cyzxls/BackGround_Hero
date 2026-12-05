using UnityEngine;

namespace TypingHero
{
    [CreateAssetMenu(menuName = "Typing Hero/Currency", fileName = "Currency_")]
    public sealed class CurrencyData : ScriptableObject
    {
        public CurrencyType type;
        public string displayName;
        public Sprite icon;
    }
}