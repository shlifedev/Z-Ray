using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Lumera.ZRay
{
    public sealed class CategoryRowView : MonoBehaviour
    {
        public const float TWISTY_WIDTH = 14.0f;
        private const float INDENT = 12.0f;
        private const float LEFT_PADDING = 4.0f;
        private const string PAGE_BADGE = "화면";

        [SerializeField] private Button _button = null;
        [SerializeField] private Image _marker = null;
        [SerializeField] private TextMeshProUGUI _label = null;
        [SerializeField] private TextMeshProUGUI _count = null;
        [SerializeField] private Button _twisty = null;
        [SerializeField] private TextMeshProUGUI _twistyLabel = null;

        private Action<string> _clickedOrNull;
        private Action<string> _toggledOrNull;
        private string _key = "";

        public void Set(MenuCategory category, bool bSelected, Action<string> clicked, Action<string> toggled)
        {
            if (_clickedOrNull == null)
            {
                _button.onClick.AddListener(OnClicked);
                if (_twisty != null)
                {
                    _twisty.onClick.AddListener(OnToggled);
                }
            }

            _key = category.Key;
            _clickedOrNull = clicked;
            _toggledOrNull = toggled;
            float indent = LEFT_PADDING + (category.Depth * INDENT);
            _label.text = category.Key == CheatMenuModel.FAVORITES_KEY ? "★ " + category.Title : category.Title;
            _label.margin = new Vector4(indent + TWISTY_WIDTH, 0.0f, 0.0f, 0.0f);
            _label.color = bSelected ? ZRayTheme.TEXT : (category.Depth == 0 ? ZRayTheme.TEXT : ZRayTheme.MUTED);
            _count.text = category.IsPage ? PAGE_BADGE : category.Count.ToString();
            _count.color = category.IsPage ? ZRayTheme.ACCENT : ZRayTheme.MUTED;
            _marker.enabled = bSelected;
            if (_twisty != null)
            {
                _twisty.gameObject.SetActive(category.HasChildren);
                RectTransform twistyRect = (RectTransform)_twisty.transform;
                twistyRect.anchoredPosition = new Vector2(indent, twistyRect.anchoredPosition.y);
                _twistyLabel.text = category.IsCollapsed ? "▸" : "▾";
            }
        }

        public void SetCursor(bool bCursor, bool bPaneActive)
        {
            _button.image.color = bCursor ? (bPaneActive ? ZRayTheme.ROW_SELECTED : ZRayTheme.ROW_HOVER) : ZRayTheme.TRANSPARENT;
        }

        private void OnClicked()
        {
            _clickedOrNull?.Invoke(_key);
        }

        private void OnToggled()
        {
            _toggledOrNull?.Invoke(_key);
        }
    }
}
