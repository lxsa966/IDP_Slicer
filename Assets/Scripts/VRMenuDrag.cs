using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit.UI;

public sealed class VRMenuDrag : MonoBehaviour, IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private RectTransform menu;
    private Vector3 origin;
    private Vector2 offset;
    private Vector3 grabOffset;
    private Plane dragPlane;
    private int? pointerId;

    public void Initialize(RectTransform target)
    {
        menu = target;
        origin = target.position;
    }

    public void RestorePosition()
    {
        origin = menu.position;
        ApplyOffset();
    }

    public void OnInitializePotentialDrag(PointerEventData eventData)
    {
        eventData.useDragThreshold = false;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (pointerId.HasValue)
            return;

        dragPlane = new Plane(menu.forward, menu.position);
        if (!TryGetPoint(eventData, out Vector3 point))
            return;

        // Start from the press point so the panel does not jump when it is grabbed.
        if (eventData.pointerPressRaycast.gameObject == gameObject)
            point = dragPlane.ClosestPointOnPlane(eventData.pointerPressRaycast.worldPosition);

        pointerId = eventData.pointerId;
        grabOffset = menu.position - point;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (pointerId != eventData.pointerId || !TryGetPoint(eventData, out Vector3 point))
            return;

        Vector3 movement = point + grabOffset - origin;
        offset = new Vector2(
            Mathf.Clamp(Vector3.Dot(movement, menu.right), -0.85f, 0.85f),
            Mathf.Clamp(Vector3.Dot(movement, menu.up), -0.32f, 0.32f));
        ApplyOffset();
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (pointerId == eventData.pointerId)
            pointerId = null;
    }

    private void OnDisable()
    {
        pointerId = null;
    }

    private void ApplyOffset()
    {
        menu.position = origin + menu.right * offset.x + menu.up * offset.y;
    }

    private bool TryGetPoint(PointerEventData eventData, out Vector3 point)
    {
        if (eventData is TrackedDeviceEventData tracked)
        {
            var points = tracked.rayPoints;
            if (points != null)
            {
                for (int i = 1; i < points.Count; i++)
                {
                    Vector3 segment = points[i] - points[i - 1];
                    float length = segment.magnitude;
                    if (length <= Mathf.Epsilon)
                        continue;

                    var ray = new Ray(points[i - 1], segment / length);
                    if (dragPlane.Raycast(ray, out float distance) && distance <= length + 0.001f)
                    {
                        point = ray.GetPoint(distance);
                        return true;
                    }
                }
            }

            point = default;
            return false;
        }

        return RectTransformUtility.ScreenPointToWorldPointInRectangle(
            menu, eventData.position, eventData.pressEventCamera, out point);
    }
}
