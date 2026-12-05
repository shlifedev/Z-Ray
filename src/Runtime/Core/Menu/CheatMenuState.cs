using System;
using System.Collections.Generic;

namespace Lumera.ZRay
{
    public sealed class CheatMenuState
    {
        private const string CATEGORY_KEY = "Lumera.ZRay.MenuCategory.v1";
        private const string COLLAPSED_KEY = "Lumera.ZRay.CollapsedGroups.v1";
        private const string COLLAPSED_CATEGORIES_KEY = "Lumera.ZRay.CollapsedCategories.v1";

        private readonly HashSet<string> _collapsed = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _collapsedCategories = new HashSet<string>(StringComparer.Ordinal);
        private string _category = CheatMenuModel.ALL_KEY;

        public int Version { get; private set; }

        public string Category
        {
            get => _category;
            set
            {
                string category = value ?? CheatMenuModel.ALL_KEY;
                if (_category != category)
                {
                    _category = category;
                    Version++;
                }
            }
        }

        public bool IsCollapsed(string groupKey)
        {
            return _collapsed.Contains(groupKey);
        }

        public void SetCollapsed(string groupKey, bool bCollapsed)
        {
            if (bCollapsed ? _collapsed.Add(groupKey) : _collapsed.Remove(groupKey))
            {
                Version++;
            }
        }

        public bool IsCategoryCollapsed(string path)
        {
            return _collapsedCategories.Contains(path);
        }

        public void SetCategoryCollapsed(string path, bool bCollapsed)
        {
            if (bCollapsed ? _collapsedCategories.Add(path) : _collapsedCategories.Remove(path))
            {
                Version++;
            }
        }

        public void Load(IKeyValueStore store)
        {
            _category = Uri.UnescapeDataString(store.GetStringOrNull(CATEGORY_KEY) ?? "");
            ReadSet(store, COLLAPSED_KEY, _collapsed);
            ReadSet(store, COLLAPSED_CATEGORIES_KEY, _collapsedCategories);
            Version++;
        }

        public void Save(IKeyValueStore store)
        {
            store.SetString(CATEGORY_KEY, Uri.EscapeDataString(_category));
            WriteSet(store, COLLAPSED_KEY, _collapsed);
            WriteSet(store, COLLAPSED_CATEGORIES_KEY, _collapsedCategories);
        }

        private static void ReadSet(IKeyValueStore store, string storeKey, HashSet<string> output)
        {
            List<string> keys = new List<string>();
            CommandHistory.ReadLines(store.GetStringOrNull(storeKey), keys, int.MaxValue);
            output.Clear();
            foreach (string key in keys)
            {
                output.Add(Uri.UnescapeDataString(key));
            }
        }

        private static void WriteSet(IKeyValueStore store, string storeKey, HashSet<string> values)
        {
            List<string> keys = new List<string>(values.Count);
            foreach (string key in values)
            {
                keys.Add(Uri.EscapeDataString(key));
            }

            keys.Sort(string.CompareOrdinal);
            store.SetString(storeKey, string.Join("\n", keys));
        }
    }
}
