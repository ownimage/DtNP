using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Dragging away cancels a button, including inside a scrolling menu. A second
// finger cannot overwrite the first pointer's press or click it on release.
public sealed class NorthPoleTouchButton : Button, IBeginDragHandler, IDragHandler, IEndDragHandler, INorthPoleLocalUI
{
    int pointer = int.MinValue;
    Vector2 down;
    bool cancelled;
    bool pendingClick;
    int releasedPointer;
    public override void OnPointerDown(PointerEventData e)
    {
        if (pointer != int.MinValue || !IsInteractable() || e.button != PointerEventData.InputButton.Left) return;
        pointer = e.pointerId; down = e.position; cancelled = false; pendingClick = false; base.OnPointerDown(e);
        if (e is UnityEngine.InputSystem.UI.ExtendedPointerEventData input && input.device is UnityEngine.InputSystem.Touchscreen screen)
            foreach (var touch in screen.touches)
                if (touch.touchId.ReadValue() == input.touchId)
                {
                    down = touch.startPosition.ReadValue();
                    cancelled = (e.position - down).sqrMagnitude > NorthPoleInput.TapSlop * NorthPoleInput.TapSlop ||
                        !RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, down, e.pressEventCamera);
                    break;
                }
    }
    public override void OnPointerExit(PointerEventData e)
    {
        if (pointer == e.pointerId) cancelled = true;
        base.OnPointerExit(e);
    }
    public override void OnPointerUp(PointerEventData e)
    {
        if (pointer != e.pointerId) return;
        if ((e.position - down).sqrMagnitude > NorthPoleInput.TapSlop * NorthPoleInput.TapSlop) cancelled = true;
        base.OnPointerUp(e);
        releasedPointer = pointer; pendingClick = true;
        // EventSystem invokes click immediately after up; retain cancellation.
        pointer = int.MinValue;
    }
    public override void OnPointerClick(PointerEventData e)
    {
        if (!pendingClick || releasedPointer != e.pointerId) return;
        pendingClick = false;
        if (cancelled || (e.position - down).sqrMagnitude > NorthPoleInput.TapSlop * NorthPoleInput.TapSlop) return;
        NorthPoleUIInput.ConsumeRelease(); base.OnPointerClick(e);
    }
    public void OnBeginDrag(PointerEventData e)
    {
        cancelled = true;
        ExecuteEvents.ExecuteHierarchy(transform.parent.gameObject, e, ExecuteEvents.beginDragHandler);
    }
    public void OnDrag(PointerEventData e) => ExecuteEvents.ExecuteHierarchy(transform.parent.gameObject, e, ExecuteEvents.dragHandler);
    public void OnEndDrag(PointerEventData e) => ExecuteEvents.ExecuteHierarchy(transform.parent.gameObject, e, ExecuteEvents.endDragHandler);
    protected override void OnDisable() { pointer = int.MinValue; cancelled = true; base.OnDisable(); }
}
