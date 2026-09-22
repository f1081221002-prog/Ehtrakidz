using UnityEngine;

/// <summary>
/// Membuat "Api Roket" (gambar statis) terlihat seperti api yang benar-benar
/// menyala: bergoyang/berkedip halus (scale + alpha), TANPA pernah lepas
/// dari badan roket.
///
/// PASANG SCRIPT DI CHILD "Api Roket" (root prefab "Roket_Tabrak Meteor").
///
/// KENAPA PIVOT DIUBAH:
/// Api digambar di SEBELAH KIRI badan roket (lihat prefab: "Api Roket"
/// anchoredPosition.x negatif, "Badan Roket" positif) -- ujung KANAN Api
/// Roket itulah yang menempel ke badan roket. Kalau discale dari pivot
/// tengah (default), KEDUA ujungnya ikut bergerak sehingga ujung yang
/// menempel ke badan ikut lepas-lepas. Script ini memindah pivot ke
/// KANAN-TENGAH (sisi yang menempel ke badan) sambil MENJAGA posisi visual
/// tetap sama persis, supaya animasi scale hanya menggerakkan ujung EKOR
/// api (kiri) -- ujung yang menempel ke badan selalu diam.
/// </summary>
public class RocketFlameEffect : MonoBehaviour
{
    [Header("KEDIP + GOYANG API")]
    [Tooltip("Kecepatan flicker (semakin besar = semakin cepat berkedip/bergoyang).")]
    [Min(0.01f)]
    [SerializeField] private float flickerSpeed = 9f;

    [Tooltip("Rentang scale panjang api (sumbu X, arah ekor) di sekitar 1.0.")]
    [Range(0f, 0.6f)]
    [SerializeField] private float lengthFlickerAmount = 0.22f;

    [Tooltip("Rentang scale lebar api (sumbu Y) di sekitar 1.0 -- lebih kecil dari panjang supaya terasa 'menjilat', bukan sekadar membesar-mengecil rata.")]
    [Range(0f, 0.4f)]
    [SerializeField] private float widthFlickerAmount = 0.1f;

    [Tooltip("Rentang alpha berkedip di sekitar 1.0 (efek 'bersinar').")]
    [Range(0f, 0.5f)]
    [SerializeField] private float alphaFlickerAmount = 0.18f;

    private RectTransform rect;
    private UnityEngine.UI.Image image;
    private float baseAlpha;
    private float seedLength;
    private float seedWidth;
    private float seedAlpha;

    private void Awake()
    {
        rect = (RectTransform)transform;
        image = GetComponent<UnityEngine.UI.Image>();
        baseAlpha = image != null ? image.color.a : 1f;

        // Pindah pivot ke kanan-tengah (sisi yang menempel ke badan roket)
        // TANPA menggeser tampilan visualnya sama sekali.
        SetPivotPreservingVisualPosition(rect, new Vector2(1f, 0.5f));

        // Seed acak per instance supaya beberapa roket (kalau ada lebih
        // dari satu) tidak berkedip serempak seperti robot.
        seedLength = Random.Range(0f, 100f);
        seedWidth = Random.Range(0f, 100f);
        seedAlpha = Random.Range(0f, 100f);
    }

    private void Update()
    {
        float t = Time.time * flickerSpeed;

        float length = 1f + (Mathf.PerlinNoise(seedLength, t) - 0.5f) * 2f * lengthFlickerAmount;
        float width = 1f + (Mathf.PerlinNoise(seedWidth, t * 1.37f) - 0.5f) * 2f * widthFlickerAmount;

        rect.localScale = new Vector3(length, width, 1f);

        if (image != null)
        {
            float alpha = baseAlpha + (Mathf.PerlinNoise(seedAlpha, t * 1.71f) - 0.5f) * 2f * alphaFlickerAmount;

            Color color = image.color;
            color.a = Mathf.Clamp01(alpha);
            image.color = color;
        }
    }

    /// <summary>Ganti pivot RectTransform tanpa mengubah posisi/tampilan visualnya sama sekali.</summary>
    private static void SetPivotPreservingVisualPosition(RectTransform target, Vector2 newPivot)
    {
        Vector2 size = target.rect.size;
        Vector2 deltaPivot = newPivot - target.pivot;

        Vector3 localOffset = new Vector3(
            deltaPivot.x * size.x * target.localScale.x,
            deltaPivot.y * size.y * target.localScale.y,
            0f
        );

        target.pivot = newPivot;
        target.localPosition += localOffset;
    }
}
