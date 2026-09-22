using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mengatur alur utama minigame TTS.
///
/// PASANG SCRIPT DI GAMEOBJECT YANG SELALU AKTIF (mis. "Code").
///
/// Semua reference diisi MANUAL di Inspector. Script TIDAK mencari
/// object berdasarkan nama.
///
/// ALUR:
/// 1. Awal: kotak_tts terlihat (TtsGameManager membuat kotak). Petunjuk
///    TTS dan Skor tersembunyi.
/// 2. Tombol Button_Petunjuk: Petunjuk TTS muncul dengan animasi (scale
///    120% -> 100% sambil fade in, 0.5 detik) di atas kotak hitam
///    semi-transparan (Petunjuk_BG, langsung 59% tanpa fade),
///    kotak_tts disembunyikan.
///    Klik area di luar Petunjuk TTS: Petunjuk TTS tersembunyi lagi,
///    kotak_tts tampil lagi.
/// 3. Begitu semua soal terjawab benar: kotak_tts disembunyikan, panel
///    Skor muncul dengan skor 100 dan hasil Menang (TTS harus terjawab
///    semua, jadi tidak ada hasil Kalah).
/// </summary>
public class TtsFlowManager : MonoBehaviour
{
    [Header("REFERENCE - ISI MANUAL")]
    [SerializeField] private TtsGameManager gameManager;
    [SerializeField] private TtsPetunjukPanel petunjukPanel;

    [Header("KOTAK TTS")]
    [Tooltip("GameObject 'kotak_tts' (parent semua kotak jawaban).")]
    [SerializeField] private GameObject kotakTtsRoot;

    [Header("PETUNJUK TTS (TERSEMBUNYI DI AWAL)")]
    [Tooltip("Tombol 'Button_Petunjuk' yang membuka Petunjuk TTS.")]
    [SerializeField] private Button buttonPetunjuk;

    [Tooltip("GameObject 'Petunjuk TTS' (panel petunjuk).")]
    [SerializeField] private GameObject petunjukRoot;

    [Tooltip(
        "Tombol transparan layar penuh yang berada DI BELAKANG Petunjuk TTS " +
        "(dan di belakang Petunjuk_BG). Kliknya = klik di luar area petunjuk."
    )]
    [SerializeField] private Button petunjukOutsideClickCatcher;

    [Tooltip(
        "Kotak hitam (000000, fill 59%, 2400x1080) tepat di belakang Petunjuk TTS " +
        "sebagai BG sementara. Langsung tampil 59% (tanpa fade) dan tidak menangkap klik."
    )]
    [SerializeField] private Image petunjukDimBackground;

    [Header("ANIMASI MUNCUL PETUNJUK TTS")]
    [Tooltip("Scale awal Petunjuk TTS sebelum mengecil ke 100%. 1.2 = 120%.")]
    [Min(1f)]
    [SerializeField] private float petunjukEntranceStartScale = 1.2f;

    [Tooltip("Durasi scale 120% -> 100% + fade in.")]
    [Min(0.01f)]
    [SerializeField] private float petunjukEntranceDuration = 0.5f;

    [Header("SKOR AKHIR (TERSEMBUNYI DI AWAL)")]
    [SerializeField] private GameObject skorRoot;
    [SerializeField] private TMP_Text nilaiSkorFinal;
    [SerializeField] private GameObject menangRoot;
    [SerializeField] private GameObject kalahRoot;

    [Tooltip("Skor akhir. TTS harus terjawab semua, jadi selalu 100.")]
    [Min(0)]
    [SerializeField] private int finalScore = 100;

    [Tooltip(
        "SkorAnimationController pada parent 'Skor'. Diisi manual supaya " +
        "sequence pop-in Menang HANYA dipicu dari sini (PlayWin)."
    )]
    [SerializeField] private SkorAnimationController skorAnimationController;

    private bool finished;
    private RectTransform petunjukRect;
    private CanvasGroup petunjukCanvasGroup;
    private Coroutine petunjukEntranceRoutine;

    private void Awake()
    {
        petunjukRect = (RectTransform)petunjukRoot.transform;

        petunjukCanvasGroup = petunjukRoot.GetComponent<CanvasGroup>();

        if (petunjukCanvasGroup == null)
            petunjukCanvasGroup = petunjukRoot.AddComponent<CanvasGroup>();
    }

    private void OnEnable()
    {
        if (buttonPetunjuk != null)
            buttonPetunjuk.onClick.AddListener(ShowPetunjuk);

        if (petunjukOutsideClickCatcher != null)
            petunjukOutsideClickCatcher.onClick.AddListener(HidePetunjuk);

        if (gameManager != null)
            gameManager.OnAllWordsSolved += HandleAllWordsSolved;
    }

    private void OnDisable()
    {
        if (buttonPetunjuk != null)
            buttonPetunjuk.onClick.RemoveListener(ShowPetunjuk);

        if (petunjukOutsideClickCatcher != null)
            petunjukOutsideClickCatcher.onClick.RemoveListener(HidePetunjuk);

        if (gameManager != null)
            gameManager.OnAllWordsSolved -= HandleAllWordsSolved;
    }

    private void Start()
    {
        finished = false;

        kotakTtsRoot.SetActive(true);
        skorRoot.SetActive(false);

        // Susun ukuran teks petunjuk selagi masih aktif (butuh TMP aktif untuk
        // mengukur teks), baru disembunyikan.
        petunjukRoot.SetActive(true);
        petunjukPanel.Prepare();

        SetPetunjukVisible(false);
    }

    public void ShowPetunjuk()
    {
        if (finished)
            return;

        kotakTtsRoot.SetActive(false);

        SetPetunjukVisible(true);

        // Panel harus sudah aktif supaya TMP bisa mengukur teks.
        petunjukPanel.Prepare();

        PlayPetunjukEntrance();
    }

    public void HidePetunjuk()
    {
        if (finished)
            return;

        SetPetunjukVisible(false);

        kotakTtsRoot.SetActive(true);
    }

    private void SetPetunjukVisible(bool visible)
    {
        if (!visible)
            StopPetunjukEntrance();

        petunjukRoot.SetActive(visible);

        if (petunjukOutsideClickCatcher != null)
            petunjukOutsideClickCatcher.gameObject.SetActive(visible);

        if (petunjukDimBackground != null)
            petunjukDimBackground.gameObject.SetActive(visible);
    }

    private void PlayPetunjukEntrance()
    {
        StopPetunjukEntrance();

        // Nilai awal dipasang SEKARANG (sebelum frame pertama dirender) supaya
        // panel tidak sempat terlihat utuh sekejap sebelum animasi mulai.
        ApplyEntrance(0f);

        petunjukEntranceRoutine = StartCoroutine(PetunjukEntranceRoutine());
    }

    private IEnumerator PetunjukEntranceRoutine()
    {
        float duration = Mathf.Max(0.01f, petunjukEntranceDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            ApplyEntrance(EaseOutCubic(Mathf.Clamp01(elapsed / duration)));

            yield return null;
        }

        ApplyEntrance(1f);
        petunjukEntranceRoutine = null;
    }

    /// <summary>Hentikan animasi & kembalikan tampilan ke kondisi normal (100%, alpha penuh).</summary>
    private void StopPetunjukEntrance()
    {
        if (petunjukEntranceRoutine != null)
        {
            StopCoroutine(petunjukEntranceRoutine);
            petunjukEntranceRoutine = null;
        }

        ApplyEntrance(1f);
    }

    /// <summary>progress 0 = awal (scale 120%, transparan), 1 = akhir (100%, penuh).</summary>
    private void ApplyEntrance(float progress)
    {
        petunjukRect.localScale = Vector3.one * Mathf.Lerp(petunjukEntranceStartScale, 1f, progress);
        petunjukCanvasGroup.alpha = progress;
    }

    private static float EaseOutCubic(float t)
    {
        float inverse = 1f - t;
        return 1f - inverse * inverse * inverse;
    }

    private void HandleAllWordsSolved()
    {
        finished = true;

        SetPetunjukVisible(false);
        kotakTtsRoot.SetActive(false);

        if (buttonPetunjuk != null)
            buttonPetunjuk.gameObject.SetActive(false);

        ShowFinalScore();
    }

    private void ShowFinalScore()
    {
        // Aktifkan Skor dulu -- ini juga yang memicu OnEnable()
        // SkorAnimationController (PrepareHidden) supaya semua target
        // animasinya mulai dari kondisi tersembunyi yang bersih.
        skorRoot.SetActive(true);

        if (nilaiSkorFinal != null)
            nilaiSkorFinal.text = finalScore.ToString();

        // Parent Menang harus aktif dulu supaya child yang dianimasikan
        // SkorAnimationController benar-benar bisa terlihat.
        if (menangRoot != null)
            menangRoot.SetActive(true);

        if (kalahRoot != null)
            kalahRoot.SetActive(false);

        if (skorAnimationController != null)
            skorAnimationController.PlayWin();
    }
}
