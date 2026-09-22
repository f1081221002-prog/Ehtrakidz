using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Satu kotak jawaban pada minigame Rumpang (prefab "Kotak Jawaban_Rumpang").
///
/// PASANG SCRIPT DI ROOT PREFAB "Kotak Jawaban_Rumpang".
///
/// Struktur prefab:
/// - "Kotak BG" berisi 3 tampilan: Normal / Benar / Salah. Hanya SATU yang
///   aktif. Awalnya Normal; Benar/Salah baru muncul setelah semua rumpang
///   terisi dan jawabannya dicek oleh RumpangGameManager.
/// - "Answer" = teks jawaban.
///
/// Semua reference diisi MANUAL di prefab (tidak mencari lewat nama).
/// Kotak hanya melaporkan event drag; logika snap ke rumpang ada di
/// RumpangGameManager.
/// </summary>
public class RumpangAnswerTile : MonoBehaviour,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler
{
    [Header("REFERENCE - ISI DI PREFAB")]
    [Tooltip("RectTransform 'Normal' (pusat visual kotak). Dipakai sebagai titik yang dipasangkan ke pusat rumpang.")]
    [SerializeField] private RectTransform visualCenter;

    [SerializeField] private GameObject normalState;
    [SerializeField] private GameObject benarState;
    [SerializeField] private GameObject salahState;

    [SerializeField] private TMP_Text answerLabel;

    [Header("ANIMASI HASIL")]
    [Tooltip("Scale puncak pop saat tampilan Benar/Salah muncul.")]
    [Min(1f)]
    [SerializeField] private float resultPopScale = 1.1f;

    [Min(0.01f)]
    [SerializeField] private float resultPopDuration = 0.28f;

    /// <summary>Kotak mulai di-drag.</summary>
    public event Action<RumpangAnswerTile> DragBegan;

    /// <summary>Kotak dilepas setelah di-drag.</summary>
    public event Action<RumpangAnswerTile> DragEnded;

    /// <summary>
    /// Diisi manager. Mengembalikan false bila kotak ini belum boleh
    /// di-drag (mis. kotak lain sedang di-drag).
    /// </summary>
    public Func<RumpangAnswerTile, bool> CanBeginDrag;

    public string Answer { get; private set; }
    public Vector2 HomePosition { get; private set; }
    public bool Interactable { get; private set; } = true;

    public Vector3 VisualCenterWorld
    {
        get
        {
            RectTransform reference = visualCenter != null ? visualCenter : Rect;
            return reference.TransformPoint(reference.rect.center);
        }
    }

    public RectTransform Rect => (RectTransform)transform;

    private RectTransform dragParent;
    private Vector2 dragOffset;
    private bool dragging;
    private Coroutine moveRoutine;
    private Coroutine resultRoutine;

    public void Initialize(string answer, Vector2 homeAnchoredPosition)
    {
        Answer = answer;
        HomePosition = homeAnchoredPosition;
        Interactable = true;

        if (answerLabel != null)
        {
            // Label prefab hanya 132px lebar; tanpa ini kata panjang
            // (mis. "Saturnus") bisa terpecah oleh word-wrap TMP.
            answerLabel.textWrappingMode = TextWrappingModes.NoWrap;
            answerLabel.text = answer;
        }

        ShowNormal();
    }

    public void SetHomePosition(Vector2 homeAnchoredPosition)
    {
        HomePosition = homeAnchoredPosition;
    }

    public void SetInteractable(bool value)
    {
        Interactable = value;
    }

    public void ShowNormal()
    {
        SetState(normalState, benarState, salahState);
    }

    /// <summary>Tampilkan BG Benar / Salah (dengan pop kecil setelah delay).</summary>
    public void ShowResult(bool correct, float delay)
    {
        if (resultRoutine != null)
            StopCoroutine(resultRoutine);

        resultRoutine = StartCoroutine(ResultRoutine(correct, delay));
    }

    private IEnumerator ResultRoutine(bool correct, float delay)
    {
        if (delay > 0f)
            yield return new WaitForSecondsRealtime(delay);

        if (correct)
            SetState(benarState, normalState, salahState);
        else
            SetState(salahState, normalState, benarState);

        float duration = Mathf.Max(0.01f, resultPopDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            // Naik ke puncak lalu kembali ke 1 (sin 0..PI).
            float pop = Mathf.Sin(t * Mathf.PI);
            Rect.localScale = Vector3.one * Mathf.Lerp(1f, resultPopScale, pop);

            yield return null;
        }

        Rect.localScale = Vector3.one;
        resultRoutine = null;
    }

    private static void SetState(GameObject active, GameObject other1, GameObject other2)
    {
        if (other1 != null)
            other1.SetActive(false);

        if (other2 != null)
            other2.SetActive(false);

        if (active != null)
            active.SetActive(true);
    }

    /// <summary>Geser halus ke posisi anchored (relatif parent) dengan ease-out.</summary>
    public Coroutine MoveTo(Vector2 anchoredPosition, float duration)
    {
        if (moveRoutine != null)
            StopCoroutine(moveRoutine);

        if (!gameObject.activeInHierarchy || duration <= 0f)
        {
            Rect.anchoredPosition = anchoredPosition;
            moveRoutine = null;
            return null;
        }

        moveRoutine = StartCoroutine(MoveRoutine(anchoredPosition, duration));
        return moveRoutine;
    }

    private IEnumerator MoveRoutine(Vector2 target, float duration)
    {
        Vector2 start = Rect.anchoredPosition;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            float inverse = 1f - t;
            float eased = 1f - inverse * inverse * inverse;

            Rect.anchoredPosition = Vector2.LerpUnclamped(start, target, eased);

            yield return null;
        }

        Rect.anchoredPosition = target;
        moveRoutine = null;
    }

    // ================================================================
    // DRAG
    // ================================================================

    public void OnBeginDrag(PointerEventData eventData)
    {
        dragging = false;

        if (!Interactable)
            return;

        if (CanBeginDrag != null && !CanBeginDrag(this))
            return;

        dragParent = Rect.parent as RectTransform;

        if (dragParent == null)
            return;

        if (moveRoutine != null)
        {
            StopCoroutine(moveRoutine);
            moveRoutine = null;
        }

        if (!TryGetPointerLocal(eventData, out Vector2 pointerLocal))
            return;

        dragging = true;
        dragOffset = Rect.anchoredPosition - pointerLocal;

        // Kotak yang sedang di-drag selalu tampil paling depan.
        transform.SetAsLastSibling();

        DragBegan?.Invoke(this);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!dragging)
            return;

        if (TryGetPointerLocal(eventData, out Vector2 pointerLocal))
            Rect.anchoredPosition = pointerLocal + dragOffset;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!dragging)
            return;

        dragging = false;
        DragEnded?.Invoke(this);
    }

    private bool TryGetPointerLocal(PointerEventData eventData, out Vector2 local)
    {
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(
            dragParent,
            eventData.position,
            eventData.pressEventCamera,
            out local
        );
    }

    private void OnDisable()
    {
        dragging = false;
        moveRoutine = null;
        resultRoutine = null;
    }
}
