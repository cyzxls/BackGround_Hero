#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TypingHero.Editor
{
    public static class ExpansionLibraryBuilder
    {
        private const string Root = "Assets/TypingHeroExpansionData";
        private const string Path = Root + "/ExpansionLibrary.asset";

        [MenuItem("Tools/Typing Hero/Build Expansion Library")]
        public static void Build()
        {
            ExpansionDataBuilder.Build();

            var library = AssetDatabase.LoadAssetAtPath<ExpansionLibrary>(Path);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<ExpansionLibrary>();
                AssetDatabase.CreateAsset(library, Path);
            }

            library.skills = Load<SkillData>();
            library.stages = Load<DungeonData>();
            Array.Sort(library.skills, (a, b) => string.CompareOrdinal(a.id, b.id));
            Array.Sort(library.stages, (a, b) =>
            {
                int typeOrder = a.type.CompareTo(b.type);
                return typeOrder != 0 ? typeOrder : a.tier.CompareTo(b.tier);
            });

            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            Selection.activeObject = library;
        }

        private static T[] Load<T>() where T : ScriptableObject
        {
            var result = new List<T>();
            foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name,
                         new[] { Root }))
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(
                    AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null) result.Add(asset);
            }
            return result.ToArray();
        }
    }
}
#endif
