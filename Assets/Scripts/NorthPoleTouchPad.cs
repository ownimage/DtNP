using UnityEngine;
using UnityEngine.EventSystems;

public sealed class NorthPoleTouchPad : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IDragHandler, INorthPoleLocalUI
{
    public bool Work;
    int pointer = int.MinValue;
    UnityEngine.UI.Image image;
    Color idleColour;
    void Awake() { image = GetComponent<UnityEngine.UI.Image>(); if (image != null) idleColour = image.color; }
    public void OnPointerDown(PointerEventData e)
    {
        if (pointer != int.MinValue) return;
        pointer = e.pointerId;
        if (image != null) image.color = Color.Lerp(idleColour, Color.white, .25f);
        if (Work) NorthPoleUIInput.WorkHeld = true;
        else OnDrag(e);
    }
    public void OnDrag(PointerEventData e)
    {
        if (Work || pointer != e.pointerId) return;
        var rect = (RectTransform)transform;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out var p))
            NorthPoleUIInput.Movement = Vector2.ClampMagnitude(p / (rect.rect.width * .4f), 1);
    }
    public void OnPointerUp(PointerEventData e) { if (pointer == e.pointerId) Release(); }
    public void OnPointerExit(PointerEventData e) { if (Work && pointer == e.pointerId) Release(); }
    void Release()
    {
        pointer = int.MinValue;
        if (image != null) image.color = idleColour;
        if (Work) NorthPoleUIInput.WorkHeld = false; else NorthPoleUIInput.Movement = Vector2.zero;
        NorthPoleUIInput.ConsumeRelease();
    }
    void OnApplicationFocus(bool focused) { if (!focused) Release(); }
    void OnDisable() { Release(); }
}
