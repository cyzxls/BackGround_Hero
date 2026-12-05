using UnityEngine;

namespace TypingHero
{
    [CreateAssetMenu(menuName = "Typing Hero/Role Icon", fileName = "Icon_")]
    public sealed class IconData : ScriptableObject
    {
        public string id;
        public string displayName;
        public Sprite sprite;
        public Color tint = Color.white;
    }
}