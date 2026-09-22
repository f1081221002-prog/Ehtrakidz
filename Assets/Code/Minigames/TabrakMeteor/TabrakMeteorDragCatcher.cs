using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Area transparan yang menangkap drag jari/mouse user untuk menggerakkan
/// Y roket pada minigame Tabrak Meteor. X roket TIDAK pernah berubah --
/// hanya Y yang mengikuti GERAKAN pointer (diklem ke rentang yang aman).
///
/// PENTING: roket bergerak berdasarkan SELISIH gerakan pointer (delta),
/// BUKAN langsung disamakan dengan posisi pointer -- kalau langsung
/// disamakan, begitu user menekan di sembarang titik (mis. jauh di bawah),
/// roket akan LONCAT seketika ke titik itu. Dengan delta, menekan saja
/// (tanpa menggeser) TIDAK memindah roket sama sekali; roket baru bergerak
/// PERSIS sebanyak jari/mouse itu benar-benar digeser, dari posisi roket
/// saat itu -- seolah roket "dicengkeram" dari mana pun jari menyentuh.
///
/// Dibuat & dikonfigurasi lewat kode oleh TabrakMeteorGameManager
/// (AddComponent + Configure), bukan lewat Inspector.
/// </summary>
public class TabrakMeteorDragCatcher : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    private RectTransform selfRect;
    private RectTransform rocketRect;
    private float minY;
    private float maxY;

    private bool dragging;
    private float pointerStartY;
    private float rocketStartY;

    public void Configure(RectTransform rocket, float allowedMinY, float allowedMaxY)
    {
        rocketRect = rocket;
        minY = allowedMinY;
        maxY = allowedMaxY;
    }

    private void Awake()
    {
        selfRect = (RectTransform)transform;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        dragging = false;

        if (rocketRect == null)
            return;

        if (!TryGetLocalY(eventData, out float localY))
            return;

        // Hanya MEREKAM titik awal -- roket SENGAJA belum digerakkan sama
        // sekali di sini (itulah yang menyebabkan "loncat" sebelumnya).
        pointerStartY = localY;
        rocketStartY = rocketRect.anchoredPosition.y;
        dragging = true;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!dragging || rocketRect == null)
            return;

        if (!TryGetLocalY(eventData, out float localY))
            return;

        float deltaY = localY - pointerStartY;

        Vector2 anchored = rocketRect.anchoredPosition;
        anchored.y = Mathf.Clamp(rocketStartY + deltaY, minY, maxY);
        rocketRect.anchoredPosition = anchored;
    }

    private bool TryGetLocalY(PointerEventData eventData, out float y)
    {
        y = 0f;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                selfRect,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 local))
        {
            return false;
        }

        y = local.y;
        return true;
    }
}
