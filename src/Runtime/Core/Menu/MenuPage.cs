using System;

namespace Lumera.ZRay
{
    public abstract class MenuPage
    {
        public string Category { get; }
        public string Name { get; }
        public string Path { get; }

        protected MenuPage(string category, string name)
        {
            if (category == null || (category.Length > 0 && (string.IsNullOrWhiteSpace(category) || category[0] == '/' || category[category.Length - 1] == '/' || category.Contains("//") || category[0] == '\u0001')))
            {
                throw new ArgumentException($"화면을 둘 분류 '{category}'는 비우거나 'A/B' 꼴이어야 합니다.", nameof(category));
            }

            if (string.IsNullOrWhiteSpace(name) || name.Contains("/"))
            {
                throw new ArgumentException($"화면 이름 '{name}'은 비어 있지 않고 '/'가 없어야 합니다.", nameof(name));
            }

            Category = category;
            Name = name;
            Path = category.Length == 0 ? name : category + "/" + name;
        }
    }
}
