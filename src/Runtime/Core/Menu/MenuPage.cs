using System;

namespace Lumera.ZRay
{
    public abstract class MenuPage
    {
        public string Category { get; }

        protected MenuPage(string category)
        {
            if (string.IsNullOrWhiteSpace(category) || category[0] == '/' || category[category.Length - 1] == '/' || category.Contains("//") || category[0] == '\u0001')
            {
                throw new ArgumentException($"화면 분류 '{category}'는 비어 있지 않은 'A/B' 꼴이어야 합니다.", nameof(category));
            }

            Category = category;
        }
    }
}
