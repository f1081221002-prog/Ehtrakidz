using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Satu kotak huruf pada minigame Find Words (prefab "Huruf Kotak_Find Words").
///
/// PASANG SCRIPT DI ROOT PREFAB "Huruf Kotak_Find Words". Semua reference
/// diisi MANUAL di prefab (tidak mencari lewat nama).
///
/// - Kotak huruf_normal = tampilan dasar, SELALU terlihat.
/// - Kotak huruf_success = tampilan setelah hurufnya bagian dari kata yang
///   benar; muncul dengan animasi "timbul" menimpa normal (sama seperti
///   Active pada TtsCell).
/// - daftar_huruf = teks huruf. Berubah ke warna terang saat success karena
///   kotak success gelap.
/// </summary>
public class FindWordsCell : MonoBehaviour
{
    [Header("REFERENCE - ISI MANUAL (di prefab)")]
    [Tooltip("Image 'Kotak huruf_success' -- disembunyikan sampai hurufnya bagian dari kata benar.")]
    [SerializeField] private Image successImage;

    [Tooltip("TMP_Text 'daftar_huruf'.")]
    [SerializeField] private TMP_Text letterText;

    [Header("ANIMASI SUCCESS (timbul menimpa normal, sama seperti TTS)")]
    [Min(0.05f)]
    [SerializeField] private float successPopDuration = 0.4f;

    [Tooltip("Scale awal success sebelum membesar ke ukuran normal.")]
    [Range(0f, 1f)]
    [SerializeField] private float successPopStartScale = 0.6f;

    [Tooltip("Warna huruf setelah success (kotak success berwarna gelap).")]
    [SerializeField] private Color successLetterColor = Color.white;

    public char Letter { get; private set; }
    public int Row { get; private set; }
    public int Column { get; private set; }

    /// <summary>True = tampilan success sudah diminta muncul.</summary>
    public bool IsFound { get; private set; }

    private Coroutine popRoutine;
    private Color normalLetterColor;
    private bool initialized;

    public void Initialize(char letter, int row, int column)
    {
        if (!initialized)
        {
            initialized = true;
            normalLetterColor = letterText != null ? letterText.color : Color.black;
        }

        Letter = char.ToUpperInvariant(letter);
        Row = row;
        Column = column;
        IsFound = false;

        StopPop();

        if (letterText != null)
        {
            letterText.text = Letter.ToString();
            letterText.color = normalLetterColor;
        }

        HideSuccessImmediate();
    }

    /// <summary>Menampilkan success dengan animasi timbul menimpa normal.</summary>
    public void ShowSuccess(float delay)
    {
        IsFound = true;

        if (!isActiveAndEnabled)
        {
            ApplySuccessFinalState();
            return;
        }

        StopPop();
        popRoutine = StartCoroutine(PopRoutine(delay));
    }

    private void OnEnable()
    {
        // Coroutine ikut berhenti kalau kotak sempat disembunyikan saat
        // animasi berjalan -- pastikan hasil akhirnya tetap benar begitu
        // terlihat lagi.
        if (IsFound && popRoutine == null)
            ApplySuccessFinalState();
    }

    private void OnDisable()
    {
        popRoutine = null;
    }

    private void HideSuccessImmediate()
    {
        if (successImage == null)
            return;

        SetSuccessAlpha(0f);
        successImage.rectTransform.localScale = Vector3.one;
        successImage.gameObject.SetActive(false);
    }

    private void ApplySuccessFinalState()
    {
        if (successImage != null)
        {
            successImage.gameObject.SetActive(true);
            successImage.rectTransform.localScale = Vector3.one;
            SetSuccessAlpha(1f);
        }

        if (letterText != null)
            letterText.color = successLetterColor;
    }

    private void StopPop()
    {
        if (popRoutine != null)
        {
            StopCoroutine(popRoutine);
            popRoutine = null;
        }
    }

    private IEnumerator PopRoutine(float delay)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        successImage.gameObject.SetActive(true);

        RectTransform rect = successImage.rectTransform;
        float duration = Mathf.Max(0.05f, successPopDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            float scale = Mathf.LerpUnclamped(successPopStartScale, 1f, EaseOutBack(t));
            float alpha = Mathf.Clamp01(t * 3f);

            rect.localScale = Vector3.one * scale;
            SetSuccessAlpha(alpha);

            if (letterText != null)
                letterText.color = Color.Lerp(normalLetterColor, successLetterColor, alpha);

            yield return null;
        }

        ApplySuccessFinalState();
        popRoutine = null;
    }

    private void SetSuccessAlpha(float alpha)
    {
        Color color = successImage.color;
        color.a = alpha;
        successImage.color = color;
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;

        float shifted = t - 1f;

        return 1f + c3 * shifted * shifted * shifted + c1 * shifted * shifted;
    }
}
