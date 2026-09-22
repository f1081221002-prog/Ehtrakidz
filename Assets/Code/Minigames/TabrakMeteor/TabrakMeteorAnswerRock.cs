using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Satu meteor jawaban pada minigame Tabrak Meteor (prefab
/// "Meteor Jawaban_Tabrak Meteor").
///
/// PASANG SCRIPT DI ROOT PREFAB.
///
/// Prefab ini berisi TIGA gambar batu sekaligus sebagai child: "Dayak",
/// "Melayu", "Tionghoa" (satu prefab, tiga kemungkinan tampilan -- sama
/// polanya dengan Normal/Benar/Salah di "Kotak Jawaban_Rumpang"). Setiap
/// instance HANYA menampilkan SATU child sesuai opsi yang diminta
/// (Activate), child lain disembunyikan.
///
/// Nama child dicocokkan APA ADANYA dengan teks "options"/"answer" di JSON
/// soal -- ini satu-satunya tempat di project yang mencocokkan child lewat
/// nama, karena gambar batu memang dibuat khusus untuk 3 budaya itu (bukan
/// teks TMP yang bisa diganti bebas).
///
/// PENTING soal ukuran/posisi: ketiga gambar (Dayak/Melayu/Tionghoa) ada
/// pada OFFSET BERBEDA-BEDA dari titik tengah root prefab (root aslinya
/// 579x395, menampung ke-3 nya sekaligus pada posisi berjauhan). Kalau
/// manager cuma memindah ROOT ke posisi spawn, gambar yang benar-benar
/// tampil akan ikut bergeser dari offset itu -- meleset dari posisi yang
/// dimaksud manager, dan area yang terlihat "bisa ditabrak" jadi terasa
/// tidak jelas/kebesaran. Activate() karena itu MENCIUTKAN & MENGGESER
/// root supaya PERSIS menutupi gambar yang aktif, lalu meratakan gambar
/// itu ke (0,0) di dalam root barunya -- sesudah ini root SENDIRI (Rect)
/// sudah persis sama dengan area gambar yang terlihat, dipakai apa adanya
/// baik untuk posisi (manager) maupun tabrakan (VisualRect == Rect).
/// </summary>
public class TabrakMeteorAnswerRock : MonoBehaviour
{
    [Header("ANIMASI HASIL")]
    [Tooltip("Durasi kilau (scale + terang) sebelum meteor jawaban benar hilang.")]
    [Min(0.05f)]
    [SerializeField] private float sparkleDuration = 0.4f;

    [Tooltip("Scale puncak saat berkilau.")]
    [Min(1f)]
    [SerializeField] private float sparklePeakScale = 1.35f;

    private Image[] optionVisuals;
    private Coroutine sparkleRoutine;
    private Image activeImage;

    /// <summary>Nama opsi yang sedang aktif ditampilkan (mis. "Dayak").</summary>
    public string ActiveOption { get; private set; }

    /// <summary>Sama dengan Rect (root sudah diciutkan pas dengan gambar aktif) -- dipertahankan sebagai nama terpisah supaya jelas dipakainya untuk deteksi tabrakan.</summary>
    public RectTransform VisualRect { get; private set; }

    public RectTransform Rect => (RectTransform)transform;

    private void Awake()
    {
        optionVisuals = GetComponentsInChildren<Image>(true);
    }

    /// <summary>Tampilkan hanya child bernama 'optionLabel', sembunyikan sisanya. False bila tidak ketemu.</summary>
    public bool Activate(string optionLabel)
    {
        if (optionVisuals == null)
            optionVisuals = GetComponentsInChildren<Image>(true);

        Image match = null;

        foreach (Image image in optionVisuals)
        {
            bool isMatch = image.gameObject.name == optionLabel;
            image.gameObject.SetActive(isMatch);

            if (isMatch)
                match = image;
        }

        if (match == null)
        {
            Debug.LogError(
                $"TabrakMeteorAnswerRock: opsi '{optionLabel}' tidak ditemukan sebagai child prefab " +
                "(child yang tersedia harus persis 'Dayak'/'Melayu'/'Tionghoa')."
            );

            ActiveOption = null;
            VisualRect = null;
            return false;
        }

        ActiveOption = optionLabel;

        RectTransform childRect = (RectTransform)match.transform;

        // Root diciutkan supaya ukurannya PERSIS sama dengan gambar yang
        // aktif (bukan lagi 579x395 yang menampung ketiga kemungkinan
        // gambar sekaligus) -- resize di sekitar pivot (0.5,0.5) TIDAK
        // menggeser titik tengah root, jadi aman dipanggil kapan saja.
        Rect.sizeDelta = childRect.sizeDelta;
        Rect.localScale = Vector3.one;

        // Gambar diratakan ke tengah root yang sudah diciutkan itu --
        // sesudah ini, memindah ROOT (manager selalu memakai Rect) sama
        // dengan memindah GAMBAR yang benar-benar terlihat, pas di
        // tengahnya, tidak lagi meleset oleh offset asli si child.
        childRect.anchoredPosition = Vector2.zero;

        VisualRect = Rect;
        activeImage = match;

        return true;
    }

    /// <summary>Efek berkilau (dipakai saat jawaban ini benar & ditabrak) lalu memanggil onComplete (biasanya menghancurkan object ini).</summary>
    public Coroutine PlaySparkle(System.Action onComplete)
    {
        if (sparkleRoutine != null)
            StopCoroutine(sparkleRoutine);

        sparkleRoutine = StartCoroutine(SparkleRoutine(onComplete));
        return sparkleRoutine;
    }

    private IEnumerator SparkleRoutine(System.Action onComplete)
    {
        Image visual = activeImage;
        Color baseColor = visual != null ? visual.color : Color.white;

        float duration = Mathf.Max(0.05f, sparkleDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            // Naik ke puncak lalu memudar (sin 0..PI) -- kilau singkat sebelum lenyap.
            float pop = Mathf.Sin(t * Mathf.PI);

            Rect.localScale = Vector3.one * Mathf.Lerp(1f, sparklePeakScale, pop);

            if (visual != null)
            {
                // Diterangi ke arah putih di puncak kilau ("berkilau").
                visual.color = Color.Lerp(baseColor, Color.white, pop);
            }

            yield return null;
        }

        sparkleRoutine = null;
        onComplete?.Invoke();
    }
}
