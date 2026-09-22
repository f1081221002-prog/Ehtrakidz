using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Satu kotak pada minigame Remember (Pou Memory).
///
/// PASANG SCRIPT DI ROOT PREFAB "Kotak Remember".
///
/// Struktur prefab (semua children dari root, semua aktif sekaligus di
/// Prefab -- script inilah yang mengatur cuma SATU yang aktif saat
/// runtime):
/// - "Kotak"   = bingkai/base kotak, SELALU terlihat.
/// - "0"       = desain penutup (tertutup/cover).
/// - "1".."14" = 14 desain isi (nilai kotak untuk dicocokkan).
///
/// Referensi kotakBase + faces[0..14] diisi MANUAL di Inspector pada
/// PREFAB ini (bukan dicari lewat nama) -- sekali diisi di prefab,
/// otomatis ikut ke semua instance yang di-spawn RememberGameManager.
/// </summary>
public class KotakRememberPiece : MonoBehaviour, IPointerClickHandler
{
    [Tooltip("GameObject 'Kotak' (bingkai/base) -- selalu aktif.")]
    [SerializeField] private GameObject kotakBase;

    [Tooltip("GameObject '0'..'14' berurutan. Index 0 = penutup, 1-14 = desain isi.")]
    [SerializeField] private GameObject[] faces = new GameObject[15];

    private RememberGameManager manager;
    private RectTransform rect;
    private Coroutine flipRoutine;

    public int Column { get; private set; }
    public int Row { get; private set; }
    public int Value { get; private set; }
    public bool IsFaceUp { get; private set; }
    public bool IsMatched { get; private set; }

    private RectTransform Rect
    {
        get
        {
            if (rect == null)
                rect = transform as RectTransform;

            return rect;
        }
    }

    private void Awake()
    {
        if (kotakBase != null)
            kotakBase.SetActive(true);
    }

    public void Initialize(
        RememberGameManager gameManager,
        int column,
        int row,
        int value)
    {
        manager = gameManager;
        Column = column;
        Row = row;
        Value = value;
        IsMatched = false;

        if (flipRoutine != null)
        {
            StopCoroutine(flipRoutine);
            flipRoutine = null;
        }

        Rect.localScale = Vector3.one;
        SetFaceImmediate(0);
    }

    public void SetMatched(bool matched)
    {
        IsMatched = matched;
    }

    private void SetFaceImmediate(int index)
    {
        IsFaceUp = index != 0;

        for (int i = 0; i < faces.Length; i++)
        {
            if (faces[i] != null)
                faces[i].SetActive(i == index);
        }
    }

    /// <summary>
    /// Animasi "balik kartu": scale X 1 -> 0 (setengah durasi), ganti
    /// wajah kotak tepat saat gepeng, lalu scale X 0 -> 1 (setengah
    /// durasi berikutnya).
    /// </summary>
    public Coroutine FlipTo(int targetIndex, float halfDuration)
    {
        if (flipRoutine != null)
            StopCoroutine(flipRoutine);

        flipRoutine = StartCoroutine(FlipRoutine(targetIndex, halfDuration));
        return flipRoutine;
    }

    private IEnumerator FlipRoutine(int targetIndex, float halfDuration)
    {
        float duration = Mathf.Max(0.01f, halfDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float x = Mathf.Lerp(1f, 0f, elapsed / duration);
            Rect.localScale = new Vector3(x, 1f, 1f);

            yield return null;
        }

        Rect.localScale = new Vector3(0f, 1f, 1f);
        SetFaceImmediate(targetIndex);

        elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float x = Mathf.Lerp(0f, 1f, elapsed / duration);
            Rect.localScale = new Vector3(x, 1f, 1f);

            yield return null;
        }

        Rect.localScale = Vector3.one;
        flipRoutine = null;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (manager != null)
            manager.OnPieceClicked(this);
    }
}
