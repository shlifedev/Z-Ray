using UnityEngine;
using UnityEngine.EventSystems;

namespace Lumera.ZRay
{
    public enum EWindowHandle
    {
        Move,
        ResizeTopLeft,
        ResizeTopRight,
        ResizeBottomLeft,
        ResizeBottomRight
    }

    [DisallowMultipleComponent]
    public sealed class ZRayWindowHandle : MonoBehaviour, IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        private ZRayWindowFrame _frame;
        private EWindowHandle _kind;

        public void Initialize(ZRayWindowFrame frame, EWindowHandle kind)
        {
            _frame = frame;
            _kind = kind;
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            if (_kind != EWindowHandle.Move)
            {
                eventData.useDragThreshold = false;
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                _frame.BeginDrag(_kind, eventData);
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                _frame.Drag(eventData);
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                _frame.EndDrag();
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_kind == EWindowHandle.Move && eventData.button == PointerEventData.InputButton.Left && eventData.clickCount == 2 && !eventData.dragging)
            {
                _frame.ResetToDefault();
            }
        }
    }
}
