using UnityEngine.UIElements;

namespace Lumera.ZRay
{
    public abstract class ZRayPage : MenuPage
    {
        protected ZRayPage(string category, string name) : base(category, name)
        {
        }

        public abstract VisualElement CreateView();
    }
}
