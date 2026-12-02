using UnityEngine.UIElements;

namespace Lumera.ZRay.Editor
{
    public abstract class ZRayEditorPage : MenuPage
    {
        protected ZRayEditorPage(string category, string name) : base(category, name)
        {
        }

        public abstract VisualElement CreateView(ZRayHost hostOrNull);
    }
}
