using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Interaksi DRAG-CONNECT untuk piece minigame Connect Pou.
///
/// Dipisah dari PuzzlePiece_PouTap (yang murni visual/data) supaya
/// prefab piece yang sama persis dipakai Tap Pou (lihat
/// PuzzlePieceTapInput) bisa dipakai ulang di sini dengan cara
/// interaksi yang sama sekali berbeda (drag, bukan tap), tanpa
/// PuzzlePiece_PouTap atau TapPouPuzzleManager perlu diubah sama
/// sekali.
///
/// ConnectPouPuzzleManager memanggil SetManager(this) sendiri setelah
/// membuat/menempatkan piece -- lihat SpawnPiece() di
/// ConnectPouPuzzleManager.cs.
/// </summary>
public class PuzzlePieceDragInput : MonoBehaviour,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler,
    IPointerEnterHandler
{
    private ConnectPouPuzzleManager manager;
    private PuzzlePiece_PouTap piece;

    public void SetManager(ConnectPouPuzzleManager puzzleManager)
    {
        manager = puzzleManager;

        if (piece == null)
            piece = GetComponent<PuzzlePiece_PouTap>();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (manager == null)
            return;

        if (piece == null)
            piece = GetComponent<PuzzlePiece_PouTap>();

        manager.BeginChain(piece, eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        manager?.UpdateDragPointer(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        manager?.EndChain();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (manager == null)
            return;

        if (piece == null)
            piece = GetComponent<PuzzlePiece_PouTap>();

        manager.TryExtendChain(piece);
    }
}
