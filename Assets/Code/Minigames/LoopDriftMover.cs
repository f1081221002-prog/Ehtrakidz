using UnityEngine;

/// <summary>
/// Menggeser RectTransform ini sendiri dari (posisi awal + startOffset) ke
/// (posisi awal + endOffset) secara perlahan, lalu LONCAT (instan) kembali
/// ke titik awal dan mengulang -- efek "kamera diam, latar yang bergerak"
/// untuk elemen dekorasi seperti awan atau meteor kecil di BG, supaya
/// terasa seolah pesawat/roket yang bergerak padahal BG-nya statis.
///
/// Dipasang lewat kode (Component.AddComponent) oleh
/// TabrakMeteorGameManager, BUKAN lewat Inspector -- konfigurasi (offset +
/// durasi) diisi lewat Configure() segera setelah AddComponent.
///
/// startOffset/endOffset (0,0) = horizontal (mis. awan Group 2, kanan ke
/// kiri). Isi keduanya dengan X dan Y (mis. dari kanan-atas ke kiri-bawah)
/// untuk gerakan diagonal (mis. Dekorasi_tabrak meteor).
/// </summary>
public class LoopDriftMover : MonoBehaviour
{
    [SerializeField] private Vector2 startOffset = new Vector2(900f, 0f);
    [SerializeField] private Vector2 endOffset = new Vector2(-900f, 0f);

    [Tooltip("Waktu tempuh dari startOffset ke endOffset (detik). Besar = lambat.")]
    [Min(0.1f)]
    [SerializeField] private float travelDuration = 60f;

    [Tooltip("Jeda acak di awal (0..travelDuration) supaya beberapa elemen tidak loncat bersamaan.")]
    [SerializeField] private bool randomizeStartPhase = true;

    private RectTransform rect;
    private Vector2 basePosition;
    private float elapsed;

    public void Configure(Vector2 start, Vector2 end, float duration, bool randomPhase = true)
    {
        startOffset = start;
        endOffset = end;
        travelDuration = Mathf.Max(0.1f, duration);
        randomizeStartPhase = randomPhase;

        if (rect != null)
            elapsed = randomizeStartPhase ? Random.Range(0f, travelDuration) : 0f;
    }

    private void Awake()
    {
        rect = (RectTransform)transform;
        basePosition = rect.anchoredPosition;
        elapsed = randomizeStartPhase ? Random.Range(0f, travelDuration) : 0f;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;

        float duration = Mathf.Max(0.01f, travelDuration);
        float t = (elapsed % duration) / duration;

        rect.anchoredPosition = basePosition + Vector2.LerpUnclamped(startOffset, endOffset, t);
    }
}
