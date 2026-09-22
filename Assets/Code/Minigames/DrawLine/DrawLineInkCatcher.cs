using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Penangkap input gambar tinta bebas (freehand) untuk minigame Draw Line.
/// DIBUAT LEWAT KODE oleh DrawLineGameManager (bukan diisi manual di
/// Inspector) -- satu Image transparan penuh menutupi seluruh area
/// "Batas Tanah" supaya titik lokal yang didapat dari drag SAMA PERSIS
/// dengan ruang lokal yang dipakai GroundAlphaMask/posisi Ufo & Lubang
/// Hitam (lihat DrawLineGameManager.puzzleArea).
/// </summary>
public class DrawLineInkCatcher : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private DrawLineGameManager manager;
    private RectTransform rectTransform;

    public void Initialize(DrawLineGameManager owner)
    {
        manager = owner;
        rectTransform = (RectTransform)transform;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (manager != null && TryGetLocalPoint(eventData, out Vector2 local))
            manager.BeginDraw(local);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (manager != null && TryGetLocalPoint(eventData, out Vector2 local))
            manager.ContinueDraw(local);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (manager != null)
            manager.EndDraw();
    }

    private bool TryGetLocalPoint(PointerEventData eventData, out Vector2 localPoint)
    {
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rectTransform, eventData.position, eventData.pressEventCamera, out localPoint
        );
    }
}
