using System;
using System.Collections.Generic;

namespace Lumera.ZRay
{
    public sealed class MenuPageRegistry
    {
        private readonly List<MenuPage> _pages = new List<MenuPage>();

        public int Version { get; private set; }
        public IReadOnlyList<MenuPage> Pages => _pages;

        public IDisposable Register(MenuPage page)
        {
            if (page == null)
            {
                throw new ArgumentNullException(nameof(page));
            }

            _pages.Add(page);
            Version++;
            return new Registration(this, page);
        }

        public MenuPage? FindOrNull(string category)
        {
            for (int index = _pages.Count - 1; index >= 0; index--)
            {
                if (_pages[index].Category == category)
                {
                    return _pages[index];
                }
            }

            return null;
        }

        private void Remove(MenuPage page)
        {
            if (_pages.Remove(page))
            {
                Version++;
            }
        }

        private sealed class Registration : IDisposable
        {
            private MenuPageRegistry? _registryOrNull;
            private readonly MenuPage _page;

            public Registration(MenuPageRegistry registry, MenuPage page)
            {
                _registryOrNull = registry;
                _page = page;
            }

            public void Dispose()
            {
                _registryOrNull?.Remove(_page);
                _registryOrNull = null;
            }
        }
    }
}
