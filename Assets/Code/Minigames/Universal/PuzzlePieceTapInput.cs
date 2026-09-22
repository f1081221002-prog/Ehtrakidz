using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Interaksi TAP untuk piece minigame Tap Pou.
///
/// Dipisah dari PuzzlePiece_PouTap (yang murni visual/data) supaya
/// prefab piece bisa dipakai bersama minigame lain dengan cara
/// interaksi berbeda (lihat PuzzlePieceDragInput untuk Connect Pou)
/// tanpa PuzzlePiece_PouTap perlu tahu manager mana yang memakainya.
///
/// TapPouPuzzleManager memanggil SetManager(this) sendiri setelah
/// membuat/menempatkan piece -- lihat PlacePiece() dan bagian smart
/// refill di TapPouPuzzleManager.cs.
/// </summary>
public class PuzzlePieceTapInput : MonoBehaviour, IPointerClickHandler
{
    private TapPouPuzzleManager manager;
    private PuzzlePiece_PouTap piece;

    public void SetManager(TapPouPuzzleManager puzzleManager)
    {
        manager = puzzleManager;

        if (piece == null)
            piece = GetComponent<PuzzlePiece_PouTap>();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (manager == null)
            return;

        if (piece == null)
            piece = GetComponent<PuzzlePiece_PouTap>();

        manager.OnPuzzleTapped(piece);
    }
}
