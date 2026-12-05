using System;
using System.Collections.Generic;
using UnityEngine;

namespace TypingHero
{
    [DisallowMultipleComponent]
    public sealed class PartyManager : MonoBehaviour
    {
        public const int MaxMembers = 4;

        [SerializeField] private CharacterController[] startingParty =
            new CharacterController[0];

        private readonly List<CharacterController> members =
            new List<CharacterController>(MaxMembers);

        private bool initialized;
        public event Action Changed;

        private void Awake() => EnsureInitialized();

        private void EnsureInitialized()
        {
            if (!initialized)
            {
                initialized = true;
                if (startingParty != null)
                    foreach (var hero in startingParty)
                    {
                        if (members.Count == MaxMembers) break;
                        if (hero != null && !members.Contains(hero))
                            members.Add(hero);
                    }
            }
            members.RemoveAll(hero => hero == null);
        }

        public int Count
        {
            get { EnsureInitialized(); return members.Count; }
        }

        public CharacterController GetMember(int index)
        {
            EnsureInitialized();
            return index >= 0 && index < members.Count ? members[index] : null;
        }

        public bool TryAdd(CharacterController hero)
        {
            EnsureInitialized();
            if (hero == null || members.Count >= MaxMembers || members.Contains(hero))
                return false;

            members.Add(hero);
            Changed?.Invoke();
            return true;
        }

        public bool TryRemove(CharacterController hero)
        {
            EnsureInitialized();
            if (!members.Remove(hero)) return false;
            Changed?.Invoke();
            return true;
        }

        public bool TrySwap(int first, int second)
        {
            EnsureInitialized();
            if (first < 0 || second < 0 ||
                first >= members.Count || second >= members.Count) return false;
            if (first == second) return true;

            var temp = members[first];
            members[first] = members[second];
            members[second] = temp;
            Changed?.Invoke();
            return true;
        }

        public CharacterController[] Snapshot()
        {
            EnsureInitialized();
            return members.ToArray();
        }
    }
}
