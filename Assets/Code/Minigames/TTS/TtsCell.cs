using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Satu kotak jawaban TTS (prefab "kotak_input_tts").
///
/// PASANG SCRIPT DI ROOT PREFAB "kotak_input_tts" (bersama TMP_InputField
/// yang memakai isi_tts sebagai text component). Semua reference diisi
/// MANUAL di prefab.
///
/// - Unactive = tampilan kotak sebelum satu barisan soalnya terjawab.
/// - Active   = tampilan setelah barisan soalnya terjawab benar; muncul
///   dengan animasi "timbul" menimpa Unactive (ShowActive).
/// - Kotak boleh diisi 1 huruf (otomatis kapital) sampai terkunci
///   (prefilled dari awal, atau setelah satu barisan soalnya benar).
/// </summary>
public class TtsCell : MonoBehaviour
{
    [Header("REFERENCE - ISI MANUAL (di prefab)")]
    [Tooltip("Image 'Active' -- disembunyikan sampai satu barisan soalnya terjawab benar.")]
    [SerializeField] private Image activeImage;
    [SerializeField] private TMP_InputField inputField;

    [Header("ANIMASI ACTIVE (timbul menimpa Unactive)")]
    [Min(0.05f)]
    [SerializeField] private float activePopDuration = 0.4f;

    [Tooltip("Scale awal Active sebelum membesar ke ukuran normal.")]
    [Range(0f, 1f)]
    [SerializeField] private float activePopStartScale = 0.6f;

    /// <summary>Isi kotak berubah (diketik/dihapus user).</summary>
    public event Action<TtsCell> ValueChanged;

    /// <summary>Kotak ini dipilih (fokus) oleh user.</summary>
    public event Action<TtsCell> Selected;

    public char CorrectLetter { get; private set; }

    /// <summary>True = isi tidak bisa diubah user lagi.</summary>
    public bool IsLocked { get; private set; }

    /// <summary>True = tampilan Active sudah diminta muncul.</summary>
    public bool IsActiveShown { get; private set; }

    public char CurrentLetter
    {
        get
        {
            string current = inputField != null ? inputField.text : null;
            return string.IsNullOrEmpty(current)
                ? '\0'
                : char.ToUpperInvariant(current[0]);
        }
    }

    private Coroutine popRoutine;
    private bool inputConfigured;

    public void Initialize(char correctLetter)
    {
        ConfigureInput();

        CorrectLetter = char.ToUpperInvariant(correctLetter);
        IsLocked = false;
        IsActiveShown = false;

        StopPop();
        HideActiveImmediate();

        inputField.SetTextWithoutNotify(string.Empty);
        inputField.interactable = true;
    }

    /// <summary>Isi huruf yang sudah tersedia dari awal (tidak bisa diubah user).</summary>
    public void SetPrefilled(char letter)
    {
        inputField.SetTextWithoutNotify(char.ToUpperInvariant(letter).ToString());
        Lock();
    }

    /// <summary>Mengisi huruf lewat kode (sama efeknya dengan user mengetik).</summary>
    public void SetLetter(char letter)
    {
        if (IsLocked)
            return;

        inputField.text = char.ToUpperInvariant(letter).ToString();
    }

    public void Lock()
    {
        IsLocked = true;
        inputField.interactable = false;
    }

    public void Focus()
    {
        if (IsLocked || !isActiveAndEnabled)
            return;

        inputField.Select();
        inputField.ActivateInputField();
    }

    /// <summary>Menampilkan Active dengan animasi timbul menimpa Unactive.</summary>
    public void ShowActive(float delay)
    {
        IsActiveShown = true;

        if (!isActiveAndEnabled)
        {
            ApplyActiveFinalState();
            return;
        }

        StopPop();
        popRoutine = StartCoroutine(PopRoutine(delay));
    }

    private void OnEnable()
    {
        // Coroutine ikut berhenti kalau kotak_tts sempat disembunyikan saat
        // animasi berjalan (mis. buka Petunjuk TTS) -- pastikan hasil akhirnya
        // tetap benar begitu terlihat lagi.
        if (IsActiveShown && popRoutine == null)
            ApplyActiveFinalState();
    }

    private void OnDisable()
    {
        popRoutine = null;
    }

    private void ConfigureInput()
    {
        if (inputConfigured || inputField == null)
            return;

        inputConfigured = true;

        inputField.characterLimit = 1;
        inputField.lineType = TMP_InputField.LineType.SingleLine;
        inputField.richText = false;
        inputField.keyboardType = TouchScreenKeyboardType.ASCIICapable;
        inputField.shouldHideMobileInput = true;
        inputField.onValidateInput = ValidateLetter;
        inputField.onValueChanged.AddListener(HandleValueChanged);
        inputField.onSelect.AddListener(HandleSelected);
    }

    private static char ValidateLetter(string text, int charIndex, char added)
    {
        return char.IsLetter(added)
            ? char.ToUpperInvariant(added)
            : '\0';
    }

    private void HandleValueChanged(string value)
    {
        ValueChanged?.Invoke(this);
    }

    private void HandleSelected(string value)
    {
        Selected?.Invoke(this);
    }

    private void HideActiveImmediate()
    {
        if (activeImage == null)
            return;

        SetActiveAlpha(0f);
        activeImage.rectTransform.localScale = Vector3.one;
        activeImage.gameObject.SetActive(false);
    }

    private void ApplyActiveFinalState()
    {
        if (activeImage == null)
            return;

        activeImage.gameObject.SetActive(true);
        activeImage.rectTransform.localScale = Vector3.one;
        SetActiveAlpha(1f);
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

        activeImage.gameObject.SetActive(true);

        RectTransform rect = activeImage.rectTransform;
        float duration = Mathf.Max(0.05f, activePopDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            float scale = Mathf.LerpUnclamped(activePopStartScale, 1f, EaseOutBack(t));

            rect.localScale = Vector3.one * scale;
            SetActiveAlpha(Mathf.Clamp01(t * 3f));

            yield return null;
        }

        ApplyActiveFinalState();
        popRoutine = null;
    }

    private void SetActiveAlpha(float alpha)
    {
        Color color = activeImage.color;
        color.a = alpha;
        activeImage.color = color;
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;

        float shifted = t - 1f;

        return 1f + c3 * shifted * shifted * shifted + c1 * shifted * shifted;
    }
}
