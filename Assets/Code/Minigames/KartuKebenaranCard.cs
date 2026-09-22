using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Satu kartu pada minigame Kartu Kebenaran (prefab "Kartu Benar" dan
/// "Kartu Salah" -- script yang sama, dibedakan lewat isBenar).
///
/// PASANG SCRIPT DI ROOT KEDUA PREFAB. Prefab punya 3 anak gambar yang
/// merupakan desain kartu alternatif per budaya (Dayak / Tionghoa /
/// Melayu) dan SEMUANYA aktif bertumpuk -- SetVariant() menyalakan satu
/// saja. Posisi/gerak kartu dikendalikan KartuKebenaranGameManager; script
/// ini mengurus drag oleh user + animasi (disebar, kembali, melesat ke
/// atas sambil di-flip bolak-balik).
///
/// KEMIRINGAN: gambar kartu (PNG) sudah membawa kemiringan bawaan
/// (BakedTilt, ~15.9 derajat) di dalam gambarnya. Rotasi RectTransform
/// (localEulerAngles.z) hanyalah TAMBAHAN di atasnya -- kartu terlihat
/// tegak lurus persis saat z = -BakedTilt.
/// </summary>
public class KartuKebenaranCard : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Tooltip("True = Kartu Benar, false = Kartu Salah.")]
    [SerializeField] private bool isBenar;

    [Header("VARIAN DESAIN (SEMUA AKTIF BERTUMPUK DI PREFAB)")]
    [SerializeField] private GameObject variantDayak;
    [SerializeField] private GameObject variantTionghoa;
    [SerializeField] private GameObject variantMelayu;

    public bool IsBenar => isBenar;
    public RectTransform Rect => (RectTransform)transform;

    /// <summary>Hanya kartu yang Interactable yang bisa diseret user.</summary>
    public bool Interactable { get; set; }

    public Vector2 HomePosition { get; set; }
    public float HomeRotation { get; set; }
    public int HomeSiblingIndex { get; set; }

    /// <summary>Posisi & sudut kartu saat masih menumpuk (sebelum mengembang jadi kipas).</summary>
    public Vector2 PilePosition { get; set; }
    public float PileRotation { get; set; }

    /// <summary>Kemiringan yang sudah ada di dalam gambar kartu (bertanda: + = miring ke kiri/CCW).</summary>
    public float BakedTilt { get; set; }

    /// <summary>Titik tengah layar (ruang lokal parent) -- saat kartu diseret makin dekat titik ini, kartu makin tegak.</summary>
    public Vector2 CenterPoint { get; set; }

    /// <summary>Jarak dari CenterPoint (px) di dalamnya kartu sudah benar-benar tegak (0 derajat terlihat).</summary>
    public float UprightRadius { get; set; } = 120f;

    public event Action<KartuKebenaranCard> DragBegan;
    public event Action<KartuKebenaranCard> DragEnded;

    private CanvasGroup canvasGroup;
    private RectTransform dragParent;
    private Vector2 dragOffset;
    private bool dragging;
    private Image[] faceImages;
    private Coroutine motion;
    private Coroutine liftRoutine;

    private void Awake()
    {
        EnsureCanvasGroup();
    }

    private void EnsureCanvasGroup()
    {
        if (canvasGroup != null)
            return;

        canvasGroup = GetComponent<CanvasGroup>();

        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    /// <summary>0 = Dayak, 1 = Tionghoa, 2 = Melayu -- hanya satu desain yang dinyalakan.</summary>
    public void SetVariant(int index)
    {
        if (variantDayak != null) variantDayak.SetActive(index == 0);
        if (variantTionghoa != null) variantTionghoa.SetActive(index == 1);
        if (variantMelayu != null) variantMelayu.SetActive(index == 2);
    }

    // ================================================================
    // DRAG
    // ================================================================

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!Interactable)
            return;

        dragParent = Rect.parent as RectTransform;

        if (!TryGetPointerLocal(eventData, out Vector2 pointer))
            return;

        StopMotion();
        dragging = true;
        dragOffset = Rect.anchoredPosition - pointer;

        DragBegan?.Invoke(this);

        liftRoutine = StartCoroutine(ScaleRoutine(1.06f, 0.15f));
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!dragging || !TryGetPointerLocal(eventData, out Vector2 pointer))
            return;

        Rect.anchoredPosition = pointer + dragOffset;
        UpdateDragTilt();
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!dragging)
            return;

        dragging = false;
        DragEnded?.Invoke(this);
    }

    /// <summary>
    /// Rotasi z yang membuat kemiringan TERLIHAT kartu sesuai posisi
    /// horizontalnya terhadap tengah ('dx' = selisih x dari tengah): di sisi
    /// asal kartu (kiri untuk Kartu Salah, kanan untuk Kartu Benar) miringnya
    /// sama seperti di kipas; makin ke tengah makin tegak; tepat 0 derajat
    /// begitu |dx| di dalam UprightRadius; dan kalau kartu diseret MELEWATI
    /// tengah ke sisi lawan, miringnya berlanjut mengikuti arah miring sisi
    /// lawan itu (bukan balik lagi ke miring asalnya).
    /// </summary>
    public float TiltForOffset(float dx)
    {
        float sideTilt = Mathf.Abs(BakedTilt);
        float homeOffset = Mathf.Abs(HomePosition.x - CenterPoint.x);
        float span = Mathf.Max(1f, homeOffset - UprightRadius);
        float progress = Mathf.Clamp01((Mathf.Abs(dx) - UprightRadius) / span);
        float smooth = progress * progress * (3f - 2f * progress);

        // Kiri (dx < 0) -> miring bawaan sisi kiri (+), kanan (dx > 0) -> sisi kanan (-).
        float visibleTilt = -Mathf.Sign(dx) * sideTilt * smooth;

        return visibleTilt - BakedTilt;
    }

    private void UpdateDragTilt()
    {
        float target = TiltForOffset(Rect.anchoredPosition.x - CenterPoint.x);
        float current = NormalizeAngle(Rect.localEulerAngles.z);
        float follow = 1f - Mathf.Exp(-30f * Mathf.Max(Time.deltaTime, 0.0001f));

        Rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(current, target, follow));
    }

    private bool TryGetPointerLocal(PointerEventData eventData, out Vector2 local)
    {
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(
            dragParent, eventData.position, eventData.pressEventCamera, out local
        );
    }

    // ================================================================
    // ANIMASI
    // ================================================================

    public void StopMotion()
    {
        if (motion != null)
        {
            StopCoroutine(motion);
            motion = null;
        }

        if (liftRoutine != null)
        {
            StopCoroutine(liftRoutine);
            liftRoutine = null;
        }
    }

    /// <summary>
    /// Kartu DIBAGIKAN seperti kartu Truth/Dare: muncul kecil & transparan
    /// di 'origin', terbang (sambil berputar sedikit & membesar) menumpuk
    /// di PilePosition -- lalu, di 'fanStartTime' (detik sejak dipanggil),
    /// tumpukan mengembang jadi kipas ke HomePosition/HomeRotation.
    /// </summary>
    public Coroutine DealFrom(Vector2 origin, float startTilt, float arriveDelay, float arriveDuration, float fanStartTime, float fanDuration)
    {
        EnsureCanvasGroup();
        StopMotion();

        Rect.anchoredPosition = origin;
        Rect.localRotation = Quaternion.Euler(0f, 0f, startTilt);
        Rect.localScale = Vector3.one * 0.35f;
        canvasGroup.alpha = 0f;

        motion = StartCoroutine(DealRoutine(arriveDelay, arriveDuration, fanStartTime, fanDuration));
        return motion;
    }

    private IEnumerator DealRoutine(float arriveDelay, float arriveDuration, float fanStartTime, float fanDuration)
    {
        if (arriveDelay > 0f)
            yield return new WaitForSeconds(arriveDelay);

        yield return StartCoroutine(TweenRoutine(PilePosition, PileRotation, 1f, 1f, arriveDuration, 0f, false));

        float wait = fanStartTime - (arriveDelay + arriveDuration);

        if (wait > 0f)
            yield return new WaitForSeconds(wait);

        yield return StartCoroutine(TweenRoutine(HomePosition, HomeRotation, 1f, 1f, fanDuration, 0f, true));

        motion = null;
    }

    public Coroutine ReturnHome(float duration)
    {
        StopMotion();
        motion = StartCoroutine(TweenRoutine(HomePosition, HomeRotation, 1f, 1f, duration, 0f, false));
        return motion;
    }

    /// <summary>
    /// Kartu melesat ke atas sambil di-FLIP BOLAK-BALIK (dibalik ke sisi
    /// belakang lalu ke depan lagi, 'flipCount' kali -- berputar pada
    /// sumbu tegaknya seperti membalik kartu, BUKAN berputar terus seperti
    /// gasing dan BUKAN bergoyang), mengecil & memudar di ujungnya.
    /// </summary>
    public Coroutine FlipAway(float flyUpDistance, int flipCount, float duration)
    {
        StopMotion();
        motion = StartCoroutine(FlipAwayRoutine(flyUpDistance, flipCount, duration));
        return motion;
    }

    private IEnumerator TweenRoutine(Vector2 toPos, float toRot, float toScale, float toAlpha, float duration, float delay, bool overshoot)
    {
        EnsureCanvasGroup();

        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        Vector2 fromPos = Rect.anchoredPosition;
        float fromRot = Rect.localEulerAngles.z;
        float fromScale = Rect.localScale.x;
        float fromAlpha = canvasGroup.alpha;
        float elapsed = 0f;
        float safeDuration = Mathf.Max(0.01f, duration);

        while (elapsed < safeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / safeDuration);
            float eased = overshoot ? EaseOutBack(t) : EaseOutCubic(t);

            Rect.anchoredPosition = Vector2.LerpUnclamped(fromPos, toPos, eased);
            Rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(fromRot, toRot, Mathf.Clamp01(eased)));
            Rect.localScale = Vector3.one * Mathf.LerpUnclamped(fromScale, toScale, EaseOutCubic(t));
            canvasGroup.alpha = Mathf.Lerp(fromAlpha, toAlpha, Mathf.Clamp01(t * 2f));

            yield return null;
        }

        Rect.anchoredPosition = toPos;
        Rect.localRotation = Quaternion.Euler(0f, 0f, toRot);
        Rect.localScale = Vector3.one * toScale;
        canvasGroup.alpha = toAlpha;
    }

    private IEnumerator FlipAwayRoutine(float flyUpDistance, int flipCount, float duration)
    {
        EnsureCanvasGroup();

        Vector2 fromPos = Rect.anchoredPosition;
        Vector2 toPos = fromPos + new Vector2(0f, flyUpDistance);
        float baseRot = NormalizeAngle(Rect.localEulerAngles.z);
        float fromScale = Rect.localScale.x;
        float elapsed = 0f;
        float safeDuration = Mathf.Max(0.05f, duration);
        int flips = Mathf.Max(1, flipCount);

        while (elapsed < safeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / safeDuration);
            float rise = t * t;

            // Sudut flip mengayun halus 0 -> 180 -> 0 -> 180 ... (bolak-balik).
            float flipAngle = 90f * (1f - Mathf.Cos(Mathf.PI * flips * t));

            Rect.anchoredPosition = Vector2.Lerp(fromPos, toPos, rise);
            Rect.localRotation = Quaternion.Euler(0f, flipAngle, baseRot);
            Rect.localScale = Vector3.one * Mathf.Lerp(fromScale, fromScale * 0.8f, t);
            canvasGroup.alpha = 1f - Mathf.Clamp01((t - 0.65f) / 0.35f);

            // Saat menghadap "belakang" (lewat 90 derajat) gambar tampak
            // terbalik-cermin -- digelapkan sedikit supaya terbaca sebagai
            // sisi belakang kartu, bukan gambar depan yang terbalik.
            SetFaceTint(flipAngle > 90f ? new Color(0.55f, 0.5f, 0.5f, 1f) : Color.white);

            yield return null;
        }

        canvasGroup.alpha = 0f;
        motion = null;
    }

    private void SetFaceTint(Color color)
    {
        if (faceImages == null)
            faceImages = GetComponentsInChildren<Image>(true);

        for (int i = 0; i < faceImages.Length; i++)
        {
            if (faceImages[i] != null)
                faceImages[i].color = color;
        }
    }

    private IEnumerator ScaleRoutine(float toScale, float duration)
    {
        float fromScale = Rect.localScale.x;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            Rect.localScale = Vector3.one * Mathf.Lerp(fromScale, toScale, EaseOutCubic(Mathf.Clamp01(elapsed / duration)));
            yield return null;
        }

        Rect.localScale = Vector3.one * toScale;
        liftRoutine = null;
    }

    public void ResetVisual()
    {
        EnsureCanvasGroup();
        StopMotion();
        dragging = false;
        Rect.localScale = Vector3.one;
        canvasGroup.alpha = 1f;
        SetFaceTint(Color.white);
    }

    private static float NormalizeAngle(float angle)
    {
        angle %= 360f;

        if (angle > 180f) angle -= 360f;
        else if (angle < -180f) angle += 360f;

        return angle;
    }

    private static float EaseOutCubic(float t)
    {
        return 1f - Mathf.Pow(1f - t, 3f);
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.15f;
        const float c3 = c1 + 1f;
        float x = t - 1f;

        return 1f + c3 * x * x * x + c1 * x * x;
    }
}
