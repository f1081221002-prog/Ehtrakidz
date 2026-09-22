using System.Collections;
using UnityEngine;

/// <summary>
/// Efek visual Lubang Hitam pada minigame Draw Line (prefab "Lubang
/// Hitam"). Gambarnya sendiri sudah berupa pusaran ungu bercahaya --
/// script ini membuatnya terasa "hidup" (bukan PNG statis) dengan rotasi
/// terus-menerus pada porosnya + sedikit "napas" (pulsa skala), dan
/// memberi efek singkat saat menyedot/memuntahkan Ufo.
///
/// PASANG SCRIPT DI ROOT PREFAB "Lubang Hitam".
/// </summary>
public class BlackHoleVisual : MonoBehaviour
{
    [Header("PUTARAN & NAPAS TERUS-MENERUS")]
    [Tooltip("Kecepatan putar poros (derajat/detik). Nilai negatif = berlawanan arah jarum jam.")]
    [SerializeField] private float spinSpeed = 45f;

    [Tooltip("Seberapa besar skala membesar-mengecil (0 = tidak ada napas).")]
    [Range(0f, 0.2f)]
    [SerializeField] private float breathAmplitude = 0.05f;

    [Tooltip("Kecepatan siklus napas (per detik).")]
    [Min(0.05f)]
    [SerializeField] private float breathSpeed = 0.6f;

    [Header("EFEK MENYEDOT / MEMUNTAHKAN")]
    [Min(0.05f)]
    [SerializeField] private float pulseDuration = 0.4f;

    [SerializeField] private float pulseScaleMultiplier = 1.35f;

    private RectTransform rect;
    private Vector3 baseScale;
    private float breathTimer;
    private Coroutine pulseRoutine;

    public RectTransform Rect => rect;

    private void Awake()
    {
        rect = (RectTransform)transform;
        baseScale = rect.localScale;
        breathTimer = Random.Range(0f, 100f);
    }

    private void Update()
    {
        rect.Rotate(0f, 0f, spinSpeed * Time.deltaTime);

        if (pulseRoutine == null)
        {
            breathTimer += Time.deltaTime * breathSpeed;
            float breath = 1f + Mathf.Sin(breathTimer * Mathf.PI * 2f) * breathAmplitude;
            rect.localScale = baseScale * breath;
        }
    }

    public void ResetVisual()
    {
        if (pulseRoutine != null)
        {
            StopCoroutine(pulseRoutine);
            pulseRoutine = null;
        }

        rect.localScale = baseScale;
    }

    /// <summary>Kedutan membesar sesaat lalu kembali normal -- dipakai saat Ufo mulai tersedot masuk.</summary>
    public IEnumerator PlayAbsorbPulse()
    {
        yield return RunPulse();
    }

    /// <summary>Kedutan yang sama, dipakai saat lubang hitam memuntahkan Ufo kembali (jawaban salah).</summary>
    public IEnumerator PlaySpitOutPulse()
    {
        yield return RunPulse();
    }

    private IEnumerator RunPulse()
    {
        if (pulseRoutine != null)
            StopCoroutine(pulseRoutine);

        pulseRoutine = StartCoroutine(PulseRoutine());
        yield return pulseRoutine;
        pulseRoutine = null;
    }

    private IEnumerator PulseRoutine()
    {
        float elapsed = 0f;
        float half = pulseDuration * 0.5f;

        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / half);
            rect.localScale = Vector3.Lerp(baseScale, baseScale * pulseScaleMultiplier, t);
            yield return null;
        }

        elapsed = 0f;

        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / half);
            rect.localScale = Vector3.Lerp(baseScale * pulseScaleMultiplier, baseScale, t);
            yield return null;
        }

        rect.localScale = baseScale;
    }
}
