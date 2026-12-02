using UnityEngine.UIElements;

namespace Lumera.ZRay
{
    public abstract class ZRayPage : MenuPage
    {
        protected ZRayPage(string category) : base(category)
        {
        }

        public abstract VisualElement CreateView();
    }
}
