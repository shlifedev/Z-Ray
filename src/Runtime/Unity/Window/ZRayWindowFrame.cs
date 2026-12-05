using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Lumera.ZRay
{
    [DisallowMultipleComponent]
    public sealed class ZRayWindowFrame : MonoBehaviour
    {
        private const string STORE_PREFIX = "Lumera.ZRay.Window.";
        private const string STORE_SUFFIX = ".v1";
        private const float HANDLE_SIZE = 12.0f;
        private const float KEEP_VISIBLE = 64.0f;
        private const float GRIP_DOT = 2.0f;

        [SerializeField] private RectTransform _header = null;
        [SerializeField] private string _storeKey = "";
        [SerializeField] private Vector2 _minSize = new Vector2(360.0f, 200.0f);

        private RectTransform _rect;
        private RectTransform _parent;
        private Vector2 _defaultAnchorMin;
        private Vector2 _defaultAnchorMax;
        private Vector2 _defaultOffsetMin;
        private Vector2 _defaultOffsetMax;
        private bool _bFloating;
        private Rect _floating;
        private Rect _dragStartRect;
        private Vector2 _dragStartPointer;
        private EWindowHandle _dragKind;
        private bool _bDragging;
        private Vector2 _shownParentSize;

        public bool IsFloating => _bFloating;

        private string StoreKey => STORE_PREFIX + _storeKey + STORE_SUFFIX;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _parent = (RectTransform)_rect.parent;
            _defaultAnchorMin = _rect.anchorMin;
            _defaultAnchorMax = _rect.anchorMax;
            _defaultOffsetMin = _rect.offsetMin;
            _defaultOffsetMax = _rect.offsetMax;
            if (_header != null)
            {
                Graphic headerGraphic = _header.GetComponent<Graphic>();
                if (headerGraphic != null)
                {
                    headerGraphic.raycastTarget = true;
                }

                _header.gameObject.AddComponent<ZRayWindowHandle>().Initialize(this, EWindowHandle.Move);
            }

            CreateCorner("ResizeTopLeft", EWindowHandle.ResizeTopLeft, new Vector2(0.0f, 1.0f));
            CreateCorner("ResizeTopRight", EWindowHandle.ResizeTopRight, new Vector2(1.0f, 1.0f));
            CreateCorner("ResizeBottomLeft", EWindowHandle.ResizeBottomLeft, new Vector2(0.0f, 0.0f));
            RectTransform bottomRight = CreateCorner("ResizeBottomRight", EWindowHandle.ResizeBottomRight, new Vector2(1.0f, 0.0f));
            CreateGrip(bottomRight);
            Load();
        }

        private void LateUpdate()
        {
            if (!_bFloating || _bDragging)
            {
                return;
            }

            Vector2 parentSize = _parent.rect.size;
            if (parentSize != _shownParentSize)
            {
                _floating = ClampMoved(_floating);
                Apply();
            }
        }

        public void BeginDrag(EWindowHandle kind, PointerEventData eventData)
        {
            if (!TryGetPointer(eventData, out _dragStartPointer))
            {
                return;
            }

            if (!_bFloating)
            {
                _floating = ReadCurrentRect();
                _bFloating = true;
            }

            _dragKind = kind;
            _dragStartRect = _floating;
            _bDragging = true;
        }

        public void Drag(PointerEventData eventData)
        {
            if (!_bDragging || !TryGetPointer(eventData, out Vector2 pointer))
            {
                return;
            }

            Vector2 delta = pointer - _dragStartPointer;
            _floating = _dragKind == EWindowHandle.Move ? ClampMoved(new Rect(_dragStartRect.position + delta, _dragStartRect.size)) : Resize(_dragStartRect, delta);
            Apply();
        }

        public void EndDrag()
        {
            if (!_bDragging)
            {
                return;
            }

            _bDragging = false;
            Save();
        }

        public void ResetToDefault()
        {
            _bDragging = false;
            _bFloating = false;
            _rect.anchorMin = _defaultAnchorMin;
            _rect.anchorMax = _defaultAnchorMax;
            _rect.offsetMin = _defaultOffsetMin;
            _rect.offsetMax = _defaultOffsetMax;
            PlayerPrefs.DeleteKey(StoreKey);
            PlayerPrefs.Save();
        }

        private Rect Resize(Rect start, Vector2 delta)
        {
            Vector2 parentSize = _parent.rect.size;
            float minWidth = Mathf.Min(_minSize.x, parentSize.x);
            float minHeight = Mathf.Min(_minSize.y, parentSize.y);
            float headerHeight = _header != null ? _header.rect.height : 0.0f;
            float xMin = start.xMin;
            float xMax = start.xMax;
            float yMin = start.yMin;
            float yMax = start.yMax;
            bool bLeft = _dragKind == EWindowHandle.ResizeTopLeft || _dragKind == EWindowHandle.ResizeBottomLeft;
            bool bTop = _dragKind == EWindowHandle.ResizeTopLeft || _dragKind == EWindowHandle.ResizeTopRight;
            if (bLeft)
            {
                xMin = Mathf.Min(Mathf.Max(xMin + delta.x, Mathf.Min(0.0f, start.xMin)), xMax - minWidth);
            }
            else
            {
                xMax = Mathf.Max(Mathf.Min(xMax + delta.x, Mathf.Max(parentSize.x, start.xMax)), xMin + minWidth);
            }

            if (bTop)
            {
                yMax = Mathf.Max(Mathf.Min(yMax + delta.y, parentSize.y), yMin + minHeight, headerHeight);
            }
            else
            {
                yMin = Mathf.Min(Mathf.Max(yMin + delta.y, Mathf.Min(0.0f, start.yMin)), yMax - minHeight);
            }

            return Rect.MinMaxRect(Mathf.Round(xMin), Mathf.Round(yMin), Mathf.Round(xMax), Mathf.Round(yMax));
        }

        private Rect ClampMoved(Rect rect)
        {
            Vector2 parentSize = _parent.rect.size;
            if (parentSize.x <= 0.0f || parentSize.y <= 0.0f)
            {
                return rect;
            }

            float width = Mathf.Clamp(rect.width, Mathf.Min(_minSize.x, parentSize.x), parentSize.x);
            float height = Mathf.Clamp(rect.height, Mathf.Min(_minSize.y, parentSize.y), parentSize.y);
            float headerHeight = _header != null ? _header.rect.height : 0.0f;
            float keep = Mathf.Min(KEEP_VISIBLE, width);
            float x = Mathf.Clamp(rect.x, keep - width, parentSize.x - keep);
            float top = Mathf.Clamp(rect.y + height, Mathf.Min(headerHeight, parentSize.y), parentSize.y);
            return new Rect(Mathf.Round(x), Mathf.Round(top - height), Mathf.Round(width), Mathf.Round(height));
        }

        private void Apply()
        {
            _shownParentSize = _parent.rect.size;
            _rect.anchorMin = Vector2.zero;
            _rect.anchorMax = Vector2.zero;
            _rect.offsetMin = _floating.min;
            _rect.offsetMax = _floating.max;
        }

        private Rect ReadCurrentRect()
        {
            Vector3[] corners = new Vector3[4];
            _rect.GetWorldCorners(corners);
            Vector2 min = (Vector2)_parent.InverseTransformPoint(corners[0]) - _parent.rect.min;
            Vector2 max = (Vector2)_parent.InverseTransformPoint(corners[2]) - _parent.rect.min;
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private bool TryGetPointer(PointerEventData eventData, out Vector2 pointer)
        {
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_parent, eventData.position, eventData.pressEventCamera, out pointer);
        }

        private void Load()
        {
            string storedOrNull = PlayerPrefs.GetString(StoreKey, "");
            string[] parts = storedOrNull.Split(',');
            if (parts.Length != 4)
            {
                return;
            }

            float[] values = new float[4];
            for (int index = 0; index < 4; index++)
            {
                if (!float.TryParse(parts[index], NumberStyles.Float, CultureInfo.InvariantCulture, out values[index]))
                {
                    return;
                }
            }

            _bFloating = true;
            _floating = ClampMoved(new Rect(values[0], values[1], values[2], values[3]));
            Apply();
        }

        private void Save()
        {
            string stored = string.Join(",",
                _floating.x.ToString(CultureInfo.InvariantCulture),
                _floating.y.ToString(CultureInfo.InvariantCulture),
                _floating.width.ToString(CultureInfo.InvariantCulture),
                _floating.height.ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.SetString(StoreKey, stored);
            PlayerPrefs.Save();
        }

        private RectTransform CreateCorner(string name, EWindowHandle kind, Vector2 anchor)
        {
            GameObject handle = new GameObject(name, typeof(RectTransform), typeof(Image));
            RectTransform rect = (RectTransform)handle.transform;
            rect.SetParent(_rect, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.sizeDelta = new Vector2(HANDLE_SIZE, HANDLE_SIZE);
            rect.anchoredPosition = Vector2.zero;
            Image image = handle.GetComponent<Image>();
            image.color = ZRayTheme.TRANSPARENT;
            handle.AddComponent<ZRayWindowHandle>().Initialize(this, kind);
            return rect;
        }

        private static void CreateGrip(RectTransform corner)
        {
            Vector2[] dots = { new Vector2(-3.0f, 3.0f), new Vector2(-7.0f, 3.0f), new Vector2(-3.0f, 7.0f) };
            foreach (Vector2 dot in dots)
            {
                GameObject grip = new GameObject("Grip", typeof(RectTransform), typeof(Image));
                RectTransform rect = (RectTransform)grip.transform;
                rect.SetParent(corner, false);
                rect.anchorMin = new Vector2(1.0f, 0.0f);
                rect.anchorMax = new Vector2(1.0f, 0.0f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(GRIP_DOT, GRIP_DOT);
                rect.anchoredPosition = dot;
                Image image = grip.GetComponent<Image>();
                image.color = ZRayTheme.BORDER;
                image.raycastTarget = false;
            }
        }
    }
}
