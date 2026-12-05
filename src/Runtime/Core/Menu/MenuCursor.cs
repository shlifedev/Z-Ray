using System;
using System.Collections.Generic;

namespace Lumera.ZRay
{
    public enum EMenuKey
    {
        Up,
        Down,
        Left,
        Right,
        Confirm
    }

    public enum EMenuPane
    {
        Categories,
        Entries
    }

    public enum EMenuKeyResult
    {
        Ignored,
        Handled,
        Activate,
        Open
    }

    public sealed class MenuCursor
    {
        private const int NONE = -1;

        private readonly CheatMenuModel _model;
        private EMenuPane _pane = EMenuPane.Categories;
        private int _entry = NONE;
        private string _entryGroupKey = "";
        private string? _entryIdOrNull;
        private string _category;
        private string _query;
        private int _version;

        public EMenuPane Pane => _model.IsSearching ? EMenuPane.Entries : _pane;
        public int CategoryIndex => FindCategoryIndex();
        public int EntryIndex => Pane == EMenuPane.Entries ? _entry : NONE;
        public CheatDefinition? CheatOrNull => EntryIndex == NONE ? null : _model.Entries[EntryIndex].DefinitionOrNull;

        public MenuCursor(CheatMenuModel model)
        {
            _model = model ?? throw new ArgumentNullException(nameof(model));
            _model.Refresh();
            _category = _model.Category;
            _query = _model.Query;
            _version = _model.Version;
        }

        public void Reset()
        {
            _pane = EMenuPane.Categories;
            _entry = NONE;
            _entryGroupKey = "";
            _entryIdOrNull = null;
        }

        public void Sync()
        {
            _model.Refresh();
            if (_model.Version == _version)
            {
                return;
            }

            _version = _model.Version;
            if (_model.Category != _category || _model.Query != _query)
            {
                _category = _model.Category;
                _query = _model.Query;
                Reset();
                return;
            }

            if (_entry == NONE)
            {
                return;
            }

            if (_model.Entries.Count == 0)
            {
                Reset();
                return;
            }

            int found = FindEntry(_entryGroupKey, _entryIdOrNull);
            if (found == NONE && _entryIdOrNull != null)
            {
                found = FindEntry(_entryGroupKey, null);
            }

            SetEntry(found == NONE ? Math.Min(_entry, _model.Entries.Count - 1) : found);
        }

        public EMenuKeyResult HandleKey(EMenuKey key)
        {
            Sync();
            EMenuKeyResult result;
            if (_model.IsSearching)
            {
                result = HandleSearchKey(key);
            }
            else if (_pane == EMenuPane.Categories)
            {
                result = HandleCategoryKey(key);
            }
            else
            {
                result = HandleEntryKey(key);
            }

            Sync();
            return result;
        }

        public void MoveToEntry(int index)
        {
            if (index < 0 || index >= _model.Entries.Count)
            {
                return;
            }

            SetEntry(index);
            _pane = EMenuPane.Entries;
        }

        private EMenuKeyResult HandleSearchKey(EMenuKey key)
        {
            int count = _model.Entries.Count;
            if (count == 0)
            {
                return EMenuKeyResult.Ignored;
            }

            switch (key)
            {
                case EMenuKey.Up:
                    return MoveEntry(_entry == NONE ? count - 1 : _entry - 1);
                case EMenuKey.Down:
                    return MoveEntry(_entry + 1);
                case EMenuKey.Confirm:
                    if (_entry == NONE)
                    {
                        SetEntry(0);
                    }

                    return EMenuKeyResult.Activate;
                default:
                    return EMenuKeyResult.Ignored;
            }
        }

        private EMenuKeyResult HandleCategoryKey(EMenuKey key)
        {
            IReadOnlyList<MenuCategory> categories = _model.Categories;
            int index = FindCategoryIndex();
            switch (key)
            {
                case EMenuKey.Up:
                    return SelectCategory(index - 1);
                case EMenuKey.Down:
                    return SelectCategory(index + 1);
                case EMenuKey.Right:
                    if (index != NONE && categories[index].IsCollapsed)
                    {
                        _model.ToggleCategoryCollapsed(categories[index].Key);
                        return EMenuKeyResult.Handled;
                    }

                    return EnterEntries();
                case EMenuKey.Left:
                    if (index == NONE)
                    {
                        return EMenuKeyResult.Ignored;
                    }

                    if (categories[index].HasChildren && !categories[index].IsCollapsed)
                    {
                        _model.ToggleCategoryCollapsed(categories[index].Key);
                        return EMenuKeyResult.Handled;
                    }

                    return SelectCategory(FindParentCategory(index));
                case EMenuKey.Confirm:
                    if (EnterEntries() == EMenuKeyResult.Handled)
                    {
                        return EMenuKeyResult.Handled;
                    }

                    if (index == NONE || !categories[index].HasChildren)
                    {
                        return EMenuKeyResult.Ignored;
                    }

                    _model.ToggleCategoryCollapsed(categories[index].Key);
                    return EMenuKeyResult.Handled;
                default:
                    return EMenuKeyResult.Ignored;
            }
        }

        private EMenuKeyResult HandleEntryKey(EMenuKey key)
        {
            MenuEntry entry = _model.Entries[_entry];
            CheatDefinition? definition = entry.DefinitionOrNull;
            switch (key)
            {
                case EMenuKey.Up:
                    return MoveEntry(_entry - 1);
                case EMenuKey.Down:
                    return MoveEntry(_entry + 1);
                case EMenuKey.Left:
                    if (definition == null && !entry.IsGroupCollapsed)
                    {
                        _model.ToggleCollapsed(entry.GroupKey);
                    }
                    else if (definition != null && IsEditorOpen(definition))
                    {
                        _model.ToggleExpanded(definition);
                    }
                    else
                    {
                        _pane = EMenuPane.Categories;
                    }

                    return EMenuKeyResult.Handled;
                case EMenuKey.Right:
                    if (definition != null)
                    {
                        return EMenuKeyResult.Open;
                    }

                    if (!entry.IsGroupCollapsed)
                    {
                        return MoveEntry(_entry + 1);
                    }

                    _model.ToggleCollapsed(entry.GroupKey);
                    return EMenuKeyResult.Handled;
                case EMenuKey.Confirm:
                    if (definition != null)
                    {
                        return EMenuKeyResult.Activate;
                    }

                    _model.ToggleCollapsed(entry.GroupKey);
                    return EMenuKeyResult.Handled;
                default:
                    return EMenuKeyResult.Ignored;
            }
        }

        private bool IsEditorOpen(CheatDefinition definition)
        {
            return definition.Kind != ECheatKind.Value && definition.HasParameters && _model.IsExpanded(definition);
        }

        private EMenuKeyResult SelectCategory(int index)
        {
            IReadOnlyList<MenuCategory> categories = _model.Categories;
            if (index < 0 || index >= categories.Count)
            {
                return EMenuKeyResult.Ignored;
            }

            _model.Category = categories[index].Key;
            return EMenuKeyResult.Handled;
        }

        private EMenuKeyResult EnterEntries()
        {
            IReadOnlyList<MenuEntry> entries = _model.Entries;
            if (entries.Count == 0)
            {
                return EMenuKeyResult.Ignored;
            }

            if (_entry == NONE)
            {
                int first = 0;
                while (first < entries.Count && entries[first].IsGroup)
                {
                    first++;
                }

                SetEntry(first < entries.Count ? first : 0);
            }

            _pane = EMenuPane.Entries;
            return EMenuKeyResult.Handled;
        }

        private EMenuKeyResult MoveEntry(int index)
        {
            if (index < 0 || index >= _model.Entries.Count)
            {
                return EMenuKeyResult.Ignored;
            }

            SetEntry(index);
            return EMenuKeyResult.Handled;
        }

        private void SetEntry(int index)
        {
            IReadOnlyList<MenuEntry> entries = _model.Entries;
            _entry = index;
            _entryIdOrNull = entries[index].DefinitionOrNull?.Id;
            _entryGroupKey = "";
            for (int owner = index; owner >= 0; owner--)
            {
                if (entries[owner].IsGroup)
                {
                    _entryGroupKey = entries[owner].GroupKey;
                    break;
                }
            }
        }

        private int FindEntry(string groupKey, string? idOrNull)
        {
            IReadOnlyList<MenuEntry> entries = _model.Entries;
            string owner = "";
            for (int index = 0; index < entries.Count; index++)
            {
                CheatDefinition? definition = entries[index].DefinitionOrNull;
                if (definition == null)
                {
                    owner = entries[index].GroupKey;
                }

                if (owner == groupKey && string.Equals(definition?.Id, idOrNull, StringComparison.OrdinalIgnoreCase))
                {
                    return index;
                }
            }

            return NONE;
        }

        private int FindCategoryIndex()
        {
            string key = _model.Category;
            int index = IndexOfCategory(key);
            string path = key.StartsWith(CheatMenuModel.PAGE_KEY_PREFIX, StringComparison.Ordinal) ? key.Substring(CheatMenuModel.PAGE_KEY_PREFIX.Length) : key;
            for (int slash = path.LastIndexOf('/'); index == NONE && slash >= 0; slash = path.LastIndexOf('/'))
            {
                path = path.Substring(0, slash);
                index = IndexOfCategory(path);
            }

            return index;
        }

        private int IndexOfCategory(string key)
        {
            IReadOnlyList<MenuCategory> categories = _model.Categories;
            for (int index = 0; index < categories.Count; index++)
            {
                if (categories[index].Key == key)
                {
                    return index;
                }
            }

            return NONE;
        }

        private int FindParentCategory(int index)
        {
            IReadOnlyList<MenuCategory> categories = _model.Categories;
            for (int parent = index - 1; parent >= 0; parent--)
            {
                if (categories[parent].Depth < categories[index].Depth)
                {
                    return parent;
                }
            }

            return NONE;
        }
    }
}
