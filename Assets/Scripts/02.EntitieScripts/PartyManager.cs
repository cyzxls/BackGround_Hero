using System;
using System.Collections.Generic;
using UnityEngine;

namespace TypingHero
{
    [DisallowMultipleComponent]
    public sealed class PartyManager : MonoBehaviour
    {
        public const int MaxMembers = GameLimits.MaxPartyMembers;

        [SerializeField] private CharacterController[] startingParty =
            Array.Empty<CharacterController>();

        private readonly List<CharacterController> members =
            new List<CharacterController>(MaxMembers);

        private bool initialized;

        public event Action Changed;

        public int Count
        {
            get { Prepare(); return members.Count; }
        }

        private void Awake() => Prepare();

        private void Prepare()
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

            members.RemoveAll(IsDestroyed);
        }

        private static bool IsDestroyed(CharacterController hero) => hero == null;

        private bool ValidIndex(int index) => index >= 0 && index < members.Count;

        public CharacterController GetMember(int index)
        {
            Prepare();
            return ValidIndex(index) ? members[index] : null;
        }

        public bool TryAdd(CharacterController hero)
        {
            Prepare();
            if (hero == null || members.Count >= MaxMembers || members.Contains(hero))
                return false;

            members.Add(hero);
            return Commit();
        }

        public bool TryRemove(CharacterController hero)
        {
            Prepare();
            if (hero == null || !members.Remove(hero)) return false;
            return Commit();
        }

        public bool TryReplace(int index, CharacterController incoming)
        {
            Prepare();
            if (!ValidIndex(index) || incoming == null) return false;
            if (members[index] == incoming) return true;
            if (members.Contains(incoming)) return false;

            members[index] = incoming;
            return Commit();
        }

        public bool TrySwap(int first, int second)
        {
            Prepare();
            if (!ValidIndex(first) || !ValidIndex(second)) return false;
            if (first == second) return true;

            var previous = members[first];
            members[first] = members[second];
            members[second] = previous;
            return Commit();
        }

        public CharacterController[] Snapshot()
        {
            Prepare();
            return members.ToArray();
        }

        private bool Commit()
        {
            Changed?.Invoke();
            return true;
        }
    }
}