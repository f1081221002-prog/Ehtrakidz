using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Efek visual Ufo pada minigame Draw Line (prefab "Ufo").
///
/// PASANG SCRIPT DI ROOT PREFAB "Ufo". Posisi Ufo (anchoredPosition)
/// SEPENUHNYA dikendalikan dari luar (DrawLineGameManager) -- script ini
/// hanya mengurus efek visual: mengecil+terspagetisasi saat tertarik
/// masuk lubang hitam (jawaban akan diperiksa), dan efek "pop" saat
/// dimuntahkan kembali (jawaban salah).
/// </summary>
public class UfoVisual : MonoBehaviour
{
    [Header("SPAGETISASI (TERTARIK MASUK LUBANG HITAM)")]
    [Tooltip("Durasi total efek menyusut & memudar sampai hilang.")]
    [Min(0.1f)]
    [SerializeField] private float spaghettifyDuration = 0.6f;

    [Tooltip("Seberapa lambat sumbu memanjang (searah lubang hitam) menyusut dibanding sumbu tegak lurusnya -- nilai lebih kecil = terasa lebih 'meregang tipis' sebelum lenyap. KEDUA sumbu selalu menyusut dari 1 ke 0, TIDAK PERNAH melebihi ukuran asli (tidak akan pernah terlihat membesar).")]
    [Range(0.1f, 1f)]
    [SerializeField] private float lengthShrinkExponent = 0.6f;

    [Tooltip("Seberapa cepat sumbu tegak lurus (tebal badan) menyusut dibanding sumbu memanjang.")]
    [Min(1f)]
    [SerializeField] private float thinShrinkExponent = 1.8f;

    [Tooltip("Kecepatan putar (derajat/detik) tambahan saat tersedot masuk.")]
    [SerializeField] private float spinIntoHoleSpeed = 540f;

    [Header("EJECT / DIMUNTAHKAN (JAWABAN SALAH)")]
    [Min(0.05f)]
    [SerializeField] private float ejectPopDuration = 0.35f;

    [SerializeField] private float ejectPopOvershoot = 1.25f;

    private RectTransform rect;
    private Image image;
    private Vector3 baseScale;
    private Vector2 baseSizeDelta;

    public RectTransform Rect => rect;

    private void Awake()
    {
        rect = (RectTransform)transform;
        image = GetComponent<Image>();
        baseScale = rect.localScale;
        baseSizeDelta = rect.sizeDelta;
    }

    /// <summary>Reset total (dipakai saat tombol "Ulang" ditekan) -- kembali ke ukuran/rotasi/alpha normal.</summary>
    public void ResetVisual()
    {
        StopAllCoroutines();
        rect.localScale = baseScale;
        rect.sizeDelta = baseSizeDelta;
        rect.localRotation = Quaternion.identity;

        if (image != null)
        {
            Color color = image.color;
            color.a = 1f;
            image.color = color;
        }
    }

    /// <summary>
    /// Ufo meregang ke arah lubang hitam lalu mengecil & menghilang
    /// (terspagetisasi). Posisi Ufo TETAP diam di titik saat ini -- efek
    /// murni visual (manager yang sudah menaruh Ufo di posisi lubang
    /// hitam sebelum memanggil ini).
    /// </summary>
    public IEnumerator PlaySpaghettify(Vector2 directionToHoleCenter)
    {
        // Sumbu X lokal diputar menghadap pusat lubang hitam -- localScale.x
        // sesudah ini berarti "sepanjang arah tarikan" (memanjang) dan
        // localScale.y berarti "tegak lurusnya" (tebal badan).
        float angle = Mathf.Atan2(directionToHoleCenter.y, directionToHoleCenter.x) * Mathf.Rad2Deg;
        rect.localRotation = Quaternion.Euler(0f, 0f, angle);

        float duration = Mathf.Max(0.05f, spaghettifyDuration);
        float elapsed = 0f;

        // KEDUA sumbu menyusut dari 1 ke 0 -- sumbu memanjang (X) menyusut
        // LEBIH LAMBAT daripada sumbu tebal (Y) memakai eksponen berbeda,
        // memberi kesan "meregang tipis" sesaat sebelum lenyap total. Tidak
        // pernah ada nilai > 1, jadi Ufo TIDAK PERNAH terlihat membesar --
        // cuma menyusut/menipis lalu hilang.
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float remaining = 1f - t;

            float lengthScale = Mathf.Pow(remaining, lengthShrinkExponent);
            float thinScale = Mathf.Pow(remaining, thinShrinkExponent);

            rect.localScale = new Vector3(baseScale.x * lengthScale, baseScale.y * thinScale, baseScale.z);
            rect.Rotate(0f, 0f, spinIntoHoleSpeed * Time.deltaTime);

            if (image != null)
            {
                Color color = image.color;
                color.a = remaining;
                image.color = color;
            }

            yield return null;
        }

        gameObject.SetActive(false);
    }

    /// <summary>Efek "pop" saat Ufo dimuntahkan kembali oleh lubang hitam (jawaban salah).</summary>
    public IEnumerator PlayEjectPop()
    {
        ResetVisual();
        gameObject.SetActive(true);

        float elapsed = 0f;

        while (elapsed < ejectPopDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / ejectPopDuration);
            float overshoot = EaseOutBack(t, ejectPopOvershoot);

            rect.localScale = baseScale * overshoot;

            yield return null;
        }

        rect.localScale = baseScale;
    }

    private static float EaseOutBack(float t, float overshoot)
    {
        float c1 = overshoot;
        float c3 = c1 + 1f;
        float x = t - 1f;

        return 1f + c3 * x * x * x + c1 * x * x;
    }
}
