using System;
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

    [Serializable]
    public struct CurrencyAmount
    {
        public CurrencyType type;
        [Min(0)] public int amount;
    }
}
