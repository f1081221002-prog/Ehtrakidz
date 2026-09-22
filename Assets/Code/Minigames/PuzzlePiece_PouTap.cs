using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Data + visual piece grid Pou (sprite warna, posisi Column/Row).
///
/// SENGAJA tidak menangani input sama sekali -- dipakai bersama oleh
/// beberapa minigame dengan cara interaksi berbeda (Tap Pou = tap,
/// lihat PuzzlePieceTapInput; Connect Pou = drag, lihat
/// PuzzlePieceDragInput), supaya satu prefab bisa dipakai ulang tanpa
/// satu minigame tahu-menahu soal manager minigame lain.
/// </summary>
public class PuzzlePiece_PouTap : MonoBehaviour
{
    public enum PuzzleColor
    {
        AbuAbu,
        Biru,
        Hijau,
        Merah,
        Jingga,
        Pelangi
    }

    [Header("PUZZLE")]
    [SerializeField] private PuzzleColor puzzleColor = PuzzleColor.Hijau;

    [Header("REFERENSI")]
    [SerializeField] private Image puzzleImage;
    [SerializeField] private Image bubbleImage;

    [Header("SPRITE")]
    [SerializeField] private Sprite abuAbu;
    [SerializeField] private Sprite biru;
    [SerializeField] private Sprite hijau;
    [SerializeField] private Sprite merah;
    [SerializeField] private Sprite jingga;
    [SerializeField] private Sprite pelangi;

    public int Column { get; private set; }
    public int Row { get; private set; }
    public string ColorName => GetColorName(puzzleColor);

    private void Awake()
    {
        UpdatePuzzleSprite();

        if (bubbleImage != null)
            bubbleImage.raycastTarget = false;

        if (puzzleImage != null)
            puzzleImage.raycastTarget = true;
    }

    private void OnValidate()
    {
        UpdatePuzzleSprite();
    }

    public void Initialize(
        int column,
        int row,
        string colorName)
    {
        SetGridPosition(column, row);
        SetPuzzleColor(colorName);
    }

    public void SetGridPosition(int column, int row)
    {
        Column = column;
        Row = row;
    }

    public void SetPuzzleColor(string colorName)
    {
        if (string.IsNullOrWhiteSpace(colorName))
            return;

        switch (colorName.Trim())
        {
            case "Abu-abu":
                puzzleColor = PuzzleColor.AbuAbu;
                break;

            case "Biru":
                puzzleColor = PuzzleColor.Biru;
                break;

            case "Hijau":
                puzzleColor = PuzzleColor.Hijau;
                break;

            case "Merah":
                puzzleColor = PuzzleColor.Merah;
                break;

            case "Jingga":
                puzzleColor = PuzzleColor.Jingga;
                break;

            case "Pelangi":
                puzzleColor = PuzzleColor.Pelangi;
                break;

            default:
                Debug.LogWarning(
                    $"[{gameObject.name}] Warna tidak dikenali: '{colorName}'."
                );
                return;
        }

        UpdatePuzzleSprite();
    }

    private void UpdatePuzzleSprite()
    {
        if (puzzleImage == null)
            return;

        Sprite selectedSprite = null;

        switch (puzzleColor)
        {
            case PuzzleColor.AbuAbu:
                selectedSprite = abuAbu;
                break;

            case PuzzleColor.Biru:
                selectedSprite = biru;
                break;

            case PuzzleColor.Hijau:
                selectedSprite = hijau;
                break;

            case PuzzleColor.Merah:
                selectedSprite = merah;
                break;

            case PuzzleColor.Jingga:
                selectedSprite = jingga;
                break;

            case PuzzleColor.Pelangi:
                selectedSprite = pelangi;
                break;
        }

        if (selectedSprite == null)
            return;

        puzzleImage.sprite = selectedSprite;
        puzzleImage.rectTransform.sizeDelta = new Vector2(76f, 90f);
    }

    private string GetColorName(PuzzleColor color)
    {
        return color switch
        {
            PuzzleColor.AbuAbu => "Abu-abu",
            PuzzleColor.Biru => "Biru",
            PuzzleColor.Hijau => "Hijau",
            PuzzleColor.Merah => "Merah",
            PuzzleColor.Jingga => "Jingga",
            PuzzleColor.Pelangi => "Pelangi",
            _ => "Hijau"
        };
    }
}
