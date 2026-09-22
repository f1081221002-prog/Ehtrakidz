using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controller visual untuk prefab FindPouCup.
///
/// Struktur prefab:
///
/// FindPouCup
/// ├── Cup   (UI Image)
/// └── Isi   (UI Image)
///
/// Semua sprite diisi MANUAL melalui Inspector.
/// Script tidak mencari object berdasarkan nama.
///
/// Cup:
/// - Chinese
/// - Dayak
/// - Melayu
///
/// Isi:
/// - Utuh  = 219 x 251
/// - Pecah = 282 x 247
/// </summary>
public class FindPouCup : MonoBehaviour
{
    public enum CupType
    {
        Chinese,
        Dayak,
        Melayu
    }

    public enum IsiType
    {
        Utuh,
        Pecah
    }

    [Header("REFERENCE - ISI MANUAL")]
    [Tooltip("Image pada child Cup.")]
    [SerializeField] private Image cupImage;

    [Tooltip("Image pada child Isi.")]
    [SerializeField] private Image isiImage;

    [Header("CUP")]
    [SerializeField] private CupType cupType = CupType.Chinese;

    [Tooltip("Sprite desain Cup Chinese.")]
    [SerializeField] private Sprite cupChinese;

    [Tooltip("Sprite desain Cup Dayak.")]
    [SerializeField] private Sprite cupDayak;

    [Tooltip("Sprite desain Cup Melayu.")]
    [SerializeField] private Sprite cupMelayu;

    [Header("ISI")]
    [SerializeField] private IsiType isiType = IsiType.Utuh;

    [Tooltip("Sprite Isi Utuh.")]
    [SerializeField] private Sprite isiUtuh;

    [Tooltip("Sprite Isi Pecah.")]
    [SerializeField] private Sprite isiPecah;

    [Header("UKURAN ISI")]
    [Tooltip("Ukuran Isi Utuh.")]
    [SerializeField] private Vector2 isiUtuhSize =
        new Vector2(219f, 251f);

    [Tooltip("Ukuran Isi Pecah.")]
    [SerializeField] private Vector2 isiPecahSize =
        new Vector2(282f, 247f);

    [Header("POSISI ISI")]
    [Tooltip("Posisi lokal Isi saat Utuh.")]
    [SerializeField] private Vector2 isiUtuhPosition =
        Vector2.zero;

    [Tooltip("Posisi lokal Isi saat Pecah.")]
    [SerializeField] private Vector2 isiPecahPosition =
        Vector2.zero;

    [Header("PRESERVE")]
    [Tooltip("Mempertahankan scale asli Cup dan Isi.")]
    [SerializeField] private bool preserveOriginalScale = true;

    [Header("BUKA / TUTUP CUP (REVEAL ISI)")]
    [Tooltip(
        "Jarak geser Cup ke atas (dari Y 0 ke Y > 230) untuk " +
        "menampilkan Isi di bawahnya. Nilai ini dalam local space " +
        "Cup (anak dari root FindPouCup), sehingga otomatis ikut " +
        "mengecil/membesar mengikuti scale cup saat FindPouGameManager " +
        "menata 2/3/4/5 cup dalam satu ronde."
    )]
    [SerializeField] private float cupOpenLiftHeight = 300f;

    [Tooltip("Durasi animasi Cup naik/turun.")]
    [Min(0.01f)]
    [SerializeField] private float cupOpenDuration = 3f;

    private Vector3 originalCupScale = Vector3.one;
    private Vector3 originalIsiScale = Vector3.one;

    private RectTransform cupRect;
    private Vector2 cupClosedPosition;
    private Coroutine cupMoveRoutine;
    private bool cupIsOpen;

    public bool IsCupOpen
    {
        get { return cupIsOpen; }
    }

    /// <summary>
    /// Mengganti durasi animasi Cup naik/turun secara runtime.
    /// Dipakai FindPouGameManager agar durasi bisa dikontrol
    /// terpusat dari satu tempat (Inspector GameManager),
    /// bukan dari tiap instance prefab Cup.
    /// </summary>
    public void SetCupOpenDuration(float duration)
    {
        cupOpenDuration = Mathf.Max(0.01f, duration);
    }

    private void Awake()
    {
        CacheOriginalScale();
        CacheCupClosedPosition();
        ApplyVisual();
    }

    private void Start()
    {
        ApplyVisual();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (!Application.isPlaying)
        {
            ApplyVisual();
        }
    }
#endif

    private void CacheOriginalScale()
    {
        if (cupImage != null)
            originalCupScale = cupImage.rectTransform.localScale;

        if (isiImage != null)
            originalIsiScale = isiImage.rectTransform.localScale;
    }

    private void CacheCupClosedPosition()
    {
        if (cupImage == null)
            return;

        cupRect = cupImage.rectTransform;
        cupClosedPosition = cupRect.anchoredPosition;
        cupIsOpen = false;
    }

    // ============================================================
    // BUKA / TUTUP CUP
    //
    // Cup digeser ke atas untuk menampilkan Isi yang berada
    // di bawahnya, lalu digeser turun kembali ke posisi semula
    // untuk menutupi Isi.
    // ============================================================

    /// <summary>
    /// Langsung set Cup ke posisi terbuka/tertutup tanpa animasi.
    /// </summary>
    public void SetCupOpenImmediately(bool open)
    {
        if (cupMoveRoutine != null)
        {
            StopCoroutine(cupMoveRoutine);
            cupMoveRoutine = null;
        }

        if (cupRect == null)
            return;

        cupIsOpen = open;

        cupRect.anchoredPosition =
            open
                ? cupClosedPosition + Vector2.up * cupOpenLiftHeight
                : cupClosedPosition;
    }

    /// <summary>
    /// Menggeser Cup ke atas untuk menampilkan Isi.
    /// </summary>
    public Coroutine OpenCup(Action onComplete = null)
    {
        return AnimateCup(true, onComplete);
    }

    /// <summary>
    /// Menggeser Cup kembali turun untuk menutupi Isi.
    /// </summary>
    public Coroutine CloseCup(Action onComplete = null)
    {
        return AnimateCup(false, onComplete);
    }

    private Coroutine AnimateCup(bool open, Action onComplete)
    {
        if (cupRect == null)
        {
            onComplete?.Invoke();
            return null;
        }

        if (cupMoveRoutine != null)
            StopCoroutine(cupMoveRoutine);

        cupMoveRoutine =
            StartCoroutine(
                AnimateCupRoutine(open, onComplete)
            );

        return cupMoveRoutine;
    }

    private IEnumerator AnimateCupRoutine(bool open, Action onComplete)
    {
        Vector2 start = cupRect.anchoredPosition;

        Vector2 target =
            open
                ? cupClosedPosition + Vector2.up * cupOpenLiftHeight
                : cupClosedPosition;

        float duration = Mathf.Max(0.01f, cupOpenDuration);
        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(timer / duration);

            // Ease in-out agar gerakan naik/turun mulai dan
            // berhenti secara halus, tidak terkesan menyentak.
            float eased =
                t < 0.5f
                    ? 4f * t * t * t
                    : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;

            cupRect.anchoredPosition =
                Vector2.Lerp(start, target, eased);

            yield return null;
        }

        cupRect.anchoredPosition = target;
        cupIsOpen = open;
        cupMoveRoutine = null;

        onComplete?.Invoke();
    }

    public void ApplyVisual()
    {
        ApplyCup();
        ApplyIsi();
    }

    private void ApplyCup()
    {
        if (cupImage == null)
            return;

        cupImage.sprite = GetCupSprite();

        if (preserveOriginalScale)
            cupImage.rectTransform.localScale =
                originalCupScale;
    }

    private void ApplyIsi()
    {
        if (isiImage == null)
            return;

        RectTransform rect =
            isiImage.rectTransform;

        isiImage.sprite = GetIsiSprite();

        if (isiType == IsiType.Utuh)
        {
            rect.sizeDelta = isiUtuhSize;
            rect.anchoredPosition = isiUtuhPosition;
        }
        else
        {
            rect.sizeDelta = isiPecahSize;
            rect.anchoredPosition = isiPecahPosition;
        }

        if (preserveOriginalScale)
            rect.localScale = originalIsiScale;
    }

    private Sprite GetCupSprite()
    {
        switch (cupType)
        {
            case CupType.Dayak:
                return cupDayak;

            case CupType.Melayu:
                return cupMelayu;

            default:
                return cupChinese;
        }
    }

    private Sprite GetIsiSprite()
    {
        switch (isiType)
        {
            case IsiType.Pecah:
                return isiPecah;

            default:
                return isiUtuh;
        }
    }

    public void SetCupType(CupType type)
    {
        cupType = type;
        ApplyCup();
    }

    public void SetIsiType(IsiType type)
    {
        isiType = type;
        ApplyIsi();
    }

    public void SetCupAndIsi(
        CupType newCupType,
        IsiType newIsiType)
    {
        cupType = newCupType;
        isiType = newIsiType;

        ApplyVisual();
    }

    public CupType GetCupType()
    {
        return cupType;
    }

    public IsiType GetIsiType()
    {
        return isiType;
    }

    public Image CupImage
    {
        get { return cupImage; }
    }

    public Image IsiImage
    {
        get { return isiImage; }
    }
}
