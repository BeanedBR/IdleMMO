using NUnit.Framework;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts.Core.Data
{
    public abstract class Database<T> : ScriptableObject where T : ScriptableObject, IHasId
    {
        [SerializeField, Tooltip("Every asset of this type")]
        private List<T> entries = new List<T>();

        // ID -> asset
        private Dictionary<string, T> lookup;

        // Every entry, read-only
        public IReadOnlyList<T> All => entries;

        public bool TryGet(string id, out T entry)
        {
            if (string.IsNullOrEmpty(id))
            {
                entry = null;
                return false;
            }

            if (lookup == null) BuildLookup();
            return lookup.TryGetValue(id, out entry);
        }

        private void BuildLookup()
        {
            lookup = new Dictionary<string, T>();

            foreach (T entry in entries)
            {
                if (entry == null || string.IsNullOrEmpty(entry.Id)) continue;
                if (!lookup.ContainsKey(entry.Id)) lookup.Add(entry.Id, entry);
            }
        }

        // Unity calls this in the editor whenever this asset is changed in the inspector.
        // This will check for mistakes they can be sorted straight away:
        protected void OnValidate()
        {
            lookup = null; // The list may have changed so rebuild the lookup next time

            HashSet<string> seenIds = new HashSet<string>();

            foreach (T entry in entries)
            {
                if (entry == null)
                {
                    Debug.LogWarning($"{name}: has an empty slot in its list.", this);
                    continue;
                }

                if (string.IsNullOrEmpty(entry.Id))
                {
                    Debug.LogWarning($"{name}: '{entry.name}' has no ID.", entry);
                    continue;
                }

                if (!seenIds.Add(entry.Id))
                {
                    Debug.LogWarning($"{name}: duplicate ID '{entry.Id}' on '{entry.name}'. Every ID must be unique.", entry);
                }
            }
        }

#if UNITY_EDITOR
        // Editor only:
        // Fills the list with every asset of this type in the project so I never forget to add a new item or tree
        protected void FindAllInProject()
        {
            entries.Clear();

            string[] guids = UnityEditor.AssetDatabase.FindAssets($"t:{typeof(T).Name}");
            foreach (string guid in guids)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                T asset = UnityEditor.AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset != null) entries.Add(asset);
            }

            UnityEditor.EditorUtility.SetDirty(this); // tell Unity to save the change
            OnValidate();
            Debug.Log($"{name}: found {entries.Count} {typeof(T).Name} assets.");
        }
#endif
    }
}

