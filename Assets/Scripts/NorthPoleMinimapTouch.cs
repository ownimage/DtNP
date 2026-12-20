using UnityEngine;
using UnityEngine.EventSystems;

public sealed class NorthPoleMinimapTouch : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, INorthPoleLocalUI
{
    int pointer = int.MinValue;
    public void OnPointerDown(PointerEventData e) { if (pointer == int.MinValue) { pointer = e.pointerId; Move(e); } }
    public void OnDrag(PointerEventData e) { if (pointer == e.pointerId) Move(e); }
    public void OnPointerUp(PointerEventData e) { if (pointer == e.pointerId) { Move(e); pointer = int.MinValue; NorthPoleUIInput.ConsumeRelease(); } }
    void Move(PointerEventData e)
    {
        var rect = (RectTransform)transform;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out var p))
        {
            Vector2 uv = new((p.x - rect.rect.xMin) / rect.rect.width, 1 - (p.y - rect.rect.yMin) / rect.rect.height);
            Camera.main?.GetComponent<NorthPoleRtsCamera>()?.LookAtWorld(NorthPoleMinimap.MapToWorld(uv));
        }
    }
}
