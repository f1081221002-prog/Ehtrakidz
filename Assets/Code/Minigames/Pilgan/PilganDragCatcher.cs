using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Penangkap input gerak HORIZONTAL untuk "Penangkap" (Pou) pada minigame
/// Pilgan. DIBUAT DAN DIATUR LEWAT KODE oleh PilganGameManager -- satu
/// Image transparan seukuran area main; user menyeret di mana saja pada
/// area itu dan Penangkap ikut bergeser kiri-kanan sebesar selisih
/// geseran jari/mouse (delta, BUKAN melompat ke titik sentuh), dibatasi
/// minX..maxX.
/// </summary>
public class PilganDragCatcher : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    private RectTransform selfRect;
    private RectTransform target;
    private float minX;
    private float maxX;

    private float pointerStartX;
    private float targetStartX;
    private bool dragging;

    public void Configure(RectTransform targetToMove, float limitMinX, float limitMaxX)
    {
        selfRect = (RectTransform)transform;
        target = targetToMove;
        minX = limitMinX;
        maxX = limitMaxX;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        dragging = false;

        if (target == null || !TryGetLocalX(eventData, out float localX))
            return;

        pointerStartX = localX;
        targetStartX = target.anchoredPosition.x;
        dragging = true;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!dragging || target == null || !TryGetLocalX(eventData, out float localX))
            return;

        Vector2 anchored = target.anchoredPosition;
        anchored.x = Mathf.Clamp(targetStartX + (localX - pointerStartX), minX, maxX);
        target.anchoredPosition = anchored;
    }

    private bool TryGetLocalX(PointerEventData eventData, out float localX)
    {
        bool ok = RectTransformUtility.ScreenPointToLocalPointInRectangle(
            selfRect, eventData.position, eventData.pressEventCamera, out Vector2 local
        );

        localX = local.x;
        return ok;
    }
}
