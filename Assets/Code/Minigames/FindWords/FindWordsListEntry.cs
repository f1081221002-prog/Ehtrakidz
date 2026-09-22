using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Satu baris pada daftar kata yang sudah ditemukan (prefab
/// "Daftar kata ditemukan_Find Words").
///
/// PASANG SCRIPT DI ROOT PREFAB. Reference diisi MANUAL di prefab.
/// Baris muncul dengan pop + fade (scale kecil -> 100%).
/// </summary>
public class FindWordsListEntry : MonoBehaviour
{
    [Header("REFERENCE - ISI MANUAL (di prefab)")]
    [Tooltip("TMP_Text 'kata yang sudah ditemukan'.")]
    [SerializeField] private TMP_Text wordLabel;

    [Header("ANIMASI MUNCUL")]
    [Min(0.05f)]
    [SerializeField] private float popDuration = 0.4f;

    [Range(0f, 1f)]
    [SerializeField] private float popStartScale = 0.6f;

    public RectTransform Rect => (RectTransform)transform;

    private CanvasGroup canvasGroup;
    private Coroutine popRoutine;
    private bool shown;

    /// <summary>Isi kata lalu munculkan (setelah delay detik).</summary>
    public void Show(string word, float delay)
    {
        if (wordLabel != null)
        {
            wordLabel.textWrappingMode = TextWrappingModes.NoWrap;
            wordLabel.text = word;
        }

        shown = true;

        EnsureCanvasGroup();
        canvasGroup.alpha = 0f;
        Rect.localScale = Vector3.one * popStartScale;

        if (popRoutine != null)
            StopCoroutine(popRoutine);

        popRoutine = StartCoroutine(PopRoutine(delay));
    }

    private void OnEnable()
    {
        // Kalau sempat disembunyikan saat animasi, tampilkan hasil akhirnya.
        if (shown && popRoutine == null)
            ApplyFinalState();
    }

    private void OnDisable()
    {
        popRoutine = null;
    }

    private void EnsureCanvasGroup()
    {
        if (canvasGroup != null)
            return;

        canvasGroup = GetComponent<CanvasGroup>();

        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    private void ApplyFinalState()
    {
        EnsureCanvasGroup();

        Rect.localScale = Vector3.one;
        canvasGroup.alpha = 1f;
    }

    private IEnumerator PopRoutine(float delay)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        float duration = Mathf.Max(0.05f, popDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            float scale = Mathf.LerpUnclamped(popStartScale, 1f, EaseOutBack(t));

            Rect.localScale = Vector3.one * scale;
            canvasGroup.alpha = Mathf.Clamp01(t * 3f);

            yield return null;
        }

        ApplyFinalState();
        popRoutine = null;
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;

        float shifted = t - 1f;

        return 1f + c3 * shifted * shifted * shifted + c1 * shifted * shifted;
    }
}
