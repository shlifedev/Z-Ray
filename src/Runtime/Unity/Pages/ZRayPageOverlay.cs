using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumera.ZRay
{
    internal sealed class ZRayPageOverlay : IDisposable
    {
        private const float MIN_HEIGHT = 48.0f;
        private const float SCROLLER_WIDTH = 6.0f;
        private const float FRAME_BORDER = 1.0f;

        private readonly GameObject _gameObject;
        private readonly PanelSettings _settings;
        private readonly UIDocument _document;
        private readonly VisualElement _frame;
        private readonly ScrollView _scroll;
        private readonly Vector3[] _corners = new Vector3[4];
        private MenuPage _shownOrNull;

        public bool IsShown => _scroll.childCount > 0;
        public float ContentHeight => Mathf.Max(MIN_HEIGHT, Mathf.Ceil(_scroll.contentContainer.layout.height + FRAME_BORDER));

        public ZRayPageOverlay(Transform parent, ZRayCanvas canvas, int sortingOrder)
        {
            _settings = ScriptableObject.CreateInstance<PanelSettings>();
            _settings.name = "ZRay Pages";
            _settings.hideFlags = HideFlags.DontSave;
            _settings.scaleMode = PanelScaleMode.ConstantPixelSize;
            _settings.scale = canvas.Scale;
            _settings.sortingOrder = sortingOrder;
            _settings.clearColor = false;
            if (canvas.PageThemeOrNull != null)
            {
                _settings.themeStyleSheet = canvas.PageThemeOrNull;
            }
            else
            {
                Debug.LogWarning("[ZRay] 캔버스 프리팹에 화면 테마가 없어 화면의 기본 컨트롤 모양이 빠집니다. Tools/Lumera/ZRay/Build Prefabs를 다시 실행하세요.", canvas);
            }

            _gameObject = new GameObject("ZRayPages");
            _gameObject.SetActive(false);
            _gameObject.transform.SetParent(parent, false);
            _document = _gameObject.AddComponent<UIDocument>();
            _document.panelSettings = _settings;
            _gameObject.SetActive(true);

            VisualElement root = _document.rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            if (canvas.FontOrNull != null)
            {
                root.style.unityFontDefinition = FontDefinition.FromFont(canvas.FontOrNull);
            }

            root.style.fontSize = ZRayTheme.FONT_SIZE;
            root.style.color = ZRayTheme.TEXT;

            _frame = new VisualElement { name = "zray-page-frame" };
            _frame.style.position = Position.Absolute;
            _frame.style.overflow = Overflow.Hidden;
            _frame.style.backgroundColor = ZRayTheme.SURFACE;
            _frame.style.borderBottomWidth = FRAME_BORDER;
            _frame.style.borderBottomColor = ZRayTheme.BORDER;
            _frame.style.display = DisplayStyle.None;
            _scroll = new ScrollView(ScrollViewMode.Vertical);
            _scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            _scroll.style.flexGrow = 1.0f;
            StyleScroller(_scroll.verticalScroller);
            _frame.Add(_scroll);
            root.Add(_frame);
        }

        public void Show(MenuPage pageOrNull)
        {
            if (pageOrNull == _shownOrNull)
            {
                return;
            }

            _shownOrNull = pageOrNull;
            _scroll.Clear();
            if (pageOrNull is ZRayPage page)
            {
                _scroll.Add(CreateViewOrError(page));
                _scroll.scrollOffset = Vector2.zero;
            }

            _frame.style.display = IsShown ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void Place(RectTransform slot, float scale)
        {
            if (!Mathf.Approximately(_settings.scale, scale))
            {
                _settings.scale = scale;
            }

            IPanel panelOrNull = _document.rootVisualElement.panel;
            if (panelOrNull == null || !IsShown)
            {
                return;
            }

            slot.GetWorldCorners(_corners);
            Vector2 topLeft = RuntimePanelUtils.ScreenToPanel(panelOrNull, new Vector2(_corners[1].x, Screen.height - _corners[1].y));
            Vector2 bottomRight = RuntimePanelUtils.ScreenToPanel(panelOrNull, new Vector2(_corners[3].x, Screen.height - _corners[3].y));
            _frame.style.left = Mathf.Round(topLeft.x);
            _frame.style.top = Mathf.Round(topLeft.y);
            _frame.style.width = Mathf.Max(0.0f, Mathf.Round(bottomRight.x - topLeft.x));
            _frame.style.height = Mathf.Max(0.0f, Mathf.Round(bottomRight.y - topLeft.y));
        }

        public void Dispose()
        {
            _scroll.Clear();
            UnityEngine.Object.Destroy(_gameObject);
            UnityEngine.Object.Destroy(_settings);
        }

        private static void StyleScroller(Scroller scroller)
        {
            scroller.style.width = SCROLLER_WIDTH;
            scroller.style.minWidth = SCROLLER_WIDTH;
            scroller.style.borderLeftWidth = 0.0f;
            scroller.style.backgroundColor = ZRayTheme.SURFACE;
            scroller.lowButton.style.display = DisplayStyle.None;
            scroller.highButton.style.display = DisplayStyle.None;
            VisualElement tracker = scroller.slider.Q("unity-tracker");
            VisualElement dragger = scroller.slider.Q("unity-dragger");
            VisualElement dragArea = scroller.slider.Q("unity-drag-container");
            scroller.slider.style.marginTop = 0.0f;
            scroller.slider.style.marginBottom = 0.0f;
            if (tracker != null)
            {
                tracker.style.backgroundColor = ZRayTheme.SURFACE;
                tracker.style.borderLeftWidth = 0.0f;
                tracker.style.borderRightWidth = 0.0f;
                tracker.style.borderTopWidth = 0.0f;
                tracker.style.borderBottomWidth = 0.0f;
            }

            if (dragger != null)
            {
                dragger.style.backgroundColor = ZRayTheme.BORDER;
                dragger.style.borderLeftWidth = 0.0f;
                dragger.style.borderRightWidth = 0.0f;
                dragger.style.borderTopWidth = 0.0f;
                dragger.style.borderBottomWidth = 0.0f;
                dragger.style.left = 1.0f;
                dragger.style.right = 1.0f;
                dragger.style.width = StyleKeyword.Auto;
            }

            if (dragArea != null)
            {
                dragArea.style.marginLeft = 0.0f;
                dragArea.style.marginRight = 0.0f;
            }
        }

        private static VisualElement CreateViewOrError(ZRayPage page)
        {
            try
            {
                VisualElement viewOrNull = page.CreateView();
                return viewOrNull ?? new Label($"{page.Category} 화면이 아무것도 만들지 않았습니다.");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return new Label($"{page.Category} 화면을 만들지 못했습니다: {exception.Message}");
            }
        }
    }
}
