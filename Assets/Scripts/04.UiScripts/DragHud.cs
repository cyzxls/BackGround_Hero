using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class DragHud : MonoBehaviour, IBeginDragHandler, IDragHandler
{
    [SerializeField] RectTransform hudRoot;
    [SerializeField] Toggle moveToggle;

    RectTransform parent;
    Vector2 offset;
    bool dragging;

    public void OnBeginDrag(PointerEventData e)
    {
        dragging = false;
        if (!moveToggle.isOn || e.button != PointerEventData.InputButton.Left) return;

        parent = hudRoot.parent as RectTransform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parent, e.position, e.pressEventCamera, out var point)) return;

        offset = hudRoot.anchoredPosition - point;
        dragging = true;
    }

    public void OnDrag(PointerEventData e)
    {
        if (dragging && moveToggle.isOn &&
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parent, e.position, e.pressEventCamera, out var point))
            hudRoot.anchoredPosition = point + offset;
    }
}
