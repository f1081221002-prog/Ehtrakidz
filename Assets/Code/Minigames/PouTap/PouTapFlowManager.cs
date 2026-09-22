using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Mengatur alur utama minigame Tap Pou.
///
/// PASANG SCRIPT DI GAMEOBJECT "PouTap" (atau "Code").
///
/// Semua reference diisi MANUAL di Inspector. Script TIDAK mencari
/// object berdasarkan nama.
///
/// ALUR:
/// 1. Awal: BG Tap Pou, Kembali, Puzzle, Bar Energi terlihat.
///    Soal_UI, AnswerChoice, Keterangan Jawaban, Skor tersembunyi.
/// 2. Saat Bar Energi (WaveEnergy) mencapai 100%: Soal_UI + AnswerChoice
///    muncul, Bar Energi + Puzzle disembunyikan (energy otomatis balik
///    ke 0% karena WaveEnergy.OnEnable() me-reset currentPercent saat
///    diaktifkan lagi nanti).
/// 3. Saat user menjawab satu soal: Soal_UI + AnswerChoice disembunyikan,
///    Keterangan Jawaban muncul, animasi jawaban (Text Right/Text Wrong +
///    UniversalAnswerAnimation) dijalankan sesuai benar/salah, energy gain
///    value diisi, skor sementara (nilaiskor_temporary) bertambah jika
///    benar. Keterangan Jawaban bertahan selama feedbackHoldDuration lalu
///    fade out selama feedbackFadeOutDuration.
/// 4. Jika masih ada soal berikutnya: Bar Energi + Puzzle muncul lagi
///    (kembali ke langkah 2). Jika 10 soal sudah dijawab semua: panel
///    Skor muncul, nilaiskor_final = nilaiskor_temporary, dan anak
///    "Menang"/"Kalah" ditampilkan sesuai ambang skor.
/// </summary>
public class PouTapFlowManager : MonoBehaviour
{
    [Header("TERLIHAT SEJAK AWAL")]
    [SerializeField] private GameObject bgTapPou;
    [SerializeField] private GameObject kembali;
    [SerializeField] private GameObject puzzleRoot;
    [SerializeField] private GameObject barEnergiRoot;

    [Header("QUIZ (TERSEMBUNYI DI AWAL)")]
    [SerializeField] private GameObject soalUIRoot;
    [SerializeField] private QuizTataSuryaUI quizController;

    [Header("ENERGY")]
    [Tooltip("WaveEnergy pada fillenergy_colour (child dari Bar Energi).")]
    [SerializeField] private WaveEnergy waveEnergy;

    [Tooltip("Ambang currentPercent yang dianggap 'penuh'.")]
    [Range(90f, 100f)]
    [SerializeField] private float energyFullThreshold = 99.9f;

    [Header("KETERANGAN JAWABAN (TERSEMBUNYI DI AWAL)")]
    [SerializeField] private GameObject keteranganJawabanRoot;

    [Tooltip("GameObject 'Text Right' (punya UniversalUIAnimator).")]
    [SerializeField] private GameObject textRightRoot;

    [Tooltip("GameObject 'Text Wrong' (punya UniversalUIAnimator).")]
    [SerializeField] private GameObject textWrongRoot;

    [SerializeField] private TMP_Text energyGainValue;
    [SerializeField] private string correctEnergyGainText = "+10";
    [SerializeField] private string wrongEnergyGainText = "0";

    [Header("TIMING KETERANGAN JAWABAN (BISA DIEDIT)")]
    [Tooltip("Berapa lama Keterangan Jawaban bertahan sebelum mulai fade out.")]
    [Min(0f)]
    [SerializeField] private float feedbackHoldDuration = 3.5f;

    [Tooltip("Durasi fade out Keterangan Jawaban sebelum disembunyikan.")]
    [Min(0.01f)]
    [SerializeField] private float feedbackFadeOutDuration = 1f;

    [Header("SKOR")]
    [Tooltip("GameObject 'Skor Pop Up' (skor sementara yang tampil selama gameplay). Otomatis disembunyikan saat panel Skor akhir muncul.")]
    [SerializeField] private GameObject skorPopUpRoot;

    [Tooltip("Skor sementara yang bertambah setiap jawaban benar (Skor Pop Up).")]
    [SerializeField] private TMP_Text nilaiSkorTemporary;

    [Tooltip("Poin yang ditambahkan untuk setiap jawaban benar.")]
    [Min(0)]
    [SerializeField] private int scorePerCorrectAnswer = 10;

    [Header("SKOR AKHIR (TERSEMBUNYI DI AWAL)")]
    [SerializeField] private GameObject skorRoot;
    [SerializeField] private TMP_Text nilaiSkorFinal;
    [SerializeField] private GameObject menangRoot;
    [SerializeField] private GameObject kalahRoot;

    [Tooltip("Skor minimum (dari total skorPerCorrectAnswer * jumlah soal) untuk dianggap Menang.")]
    [Min(0)]
    [SerializeField] private int winScoreThreshold = 70;

    [Tooltip(
        "SkorAnimationController pada parent 'Skor'. Diisi manual supaya " +
        "sequence pop-in Menang/Kalah HANYA dipicu dari sini (PlayWin/" +
        "PlayLose), bukan berjalan sendiri lewat tombol Inspector-nya."
    )]
    [SerializeField] private SkorAnimationController skorAnimationController;

    private int score;
    private CanvasGroup keteranganJawabanCanvasGroup;

    private void Awake()
    {
        keteranganJawabanCanvasGroup =
            keteranganJawabanRoot.GetComponent<CanvasGroup>();

        if (keteranganJawabanCanvasGroup == null)
        {
            keteranganJawabanCanvasGroup =
                keteranganJawabanRoot.AddComponent<CanvasGroup>();
        }
    }

    private void OnEnable()
    {
        if (quizController != null)
            quizController.OnAnswerSelected += HandleAnswerSelected;
    }

    private void OnDisable()
    {
        if (quizController != null)
            quizController.OnAnswerSelected -= HandleAnswerSelected;
    }

    private void Start()
    {
        bgTapPou.SetActive(true);
        kembali.SetActive(true);
        puzzleRoot.SetActive(true);
        barEnergiRoot.SetActive(true);

        soalUIRoot.SetActive(false);
        quizController.SetChoicesActive(false);
        keteranganJawabanRoot.SetActive(false);
        skorRoot.SetActive(false);

        score = 0;
        UpdateTemporaryScoreText();
    }

    private void Update()
    {
        // Hanya cek energy selama fase gameplay (Bar Energi terlihat).
        // Begitu Bar Energi disembunyikan, WaveEnergy ikut tidak aktif
        // di hierarchy sehingga pengecekan ini otomatis berhenti sampai
        // Bar Energi ditampilkan lagi.
        if (waveEnergy == null ||
            !waveEnergy.gameObject.activeInHierarchy)
            return;

        if (waveEnergy.currentPercent >= energyFullThreshold)
            TriggerQuestion();
    }

    private void TriggerQuestion()
    {
        barEnergiRoot.SetActive(false);
        puzzleRoot.SetActive(false);

        ShowQuizUI();
    }

    private void ShowQuizUI()
    {
        // QuizTataSuryaUI yang mengaktifkan Soal_UI sendiri (di dalam
        // ShowNextQuestion -> ShowQuestion -> PlayQuestionEntranceAnimation),
        // sekaligus menjalankan animasi entrance fade+scale untuk Soal_UI
        // DAN AnswerChoice_A..D yang baru dibuat. Flow manager tidak perlu
        // (dan sebaiknya tidak) SetActive(true) lagi di sini supaya tidak
        // ada dua tempat yang berebut mengatur kapan Soal_UI muncul.
        quizController.ShowNextQuestion();
    }

    private void HideQuizUI()
    {
        soalUIRoot.SetActive(false);
        quizController.SetChoicesActive(false);
    }

    private void HandleAnswerSelected(bool correct)
    {
        StartCoroutine(ShowAnswerFeedback(correct));
    }

    private IEnumerator ShowAnswerFeedback(bool correct)
    {
        HideQuizUI();

        if (energyGainValue != null)
        {
            energyGainValue.text =
                correct ? correctEnergyGainText : wrongEnergyGainText;
        }

        if (correct)
        {
            score += scorePerCorrectAnswer;
            UpdateTemporaryScoreText();
        }

        // Hanya salah satu yang aktif, supaya cuma satu animasi jawaban
        // (Text Right ATAU Text Wrong) yang jalan saat Keterangan Jawaban
        // diaktifkan di bawah.
        if (textRightRoot != null)
            textRightRoot.SetActive(correct);

        if (textWrongRoot != null)
            textWrongRoot.SetActive(!correct);

        keteranganJawabanCanvasGroup.alpha = 1f;
        keteranganJawabanRoot.SetActive(true);

        yield return new WaitForSeconds(feedbackHoldDuration);

        float elapsed = 0f;

        while (elapsed < feedbackFadeOutDuration)
        {
            elapsed += Time.deltaTime;

            keteranganJawabanCanvasGroup.alpha =
                1f - Mathf.Clamp01(elapsed / feedbackFadeOutDuration);

            yield return null;
        }

        keteranganJawabanCanvasGroup.alpha = 0f;
        keteranganJawabanRoot.SetActive(false);

        if (quizController.QuizCompleted)
            ShowFinalScore();
        else
            ShowGameplayUI();
    }

    private void ShowGameplayUI()
    {
        barEnergiRoot.SetActive(true);
        puzzleRoot.SetActive(true);
    }

    private void ShowFinalScore()
    {
        // Skor Pop Up (skor sementara selama gameplay) tidak perlu lagi
        // begitu panel Skor akhir tampil.
        if (skorPopUpRoot != null)
            skorPopUpRoot.SetActive(false);

        // Aktifkan Skor dulu — ini juga yang memicu OnEnable()
        // SkorAnimationController (PrepareHidden) supaya semua target
        // animasinya mulai dari kondisi tersembunyi yang bersih.
        skorRoot.SetActive(true);

        if (nilaiSkorFinal != null)
            nilaiSkorFinal.text = score.ToString();

        bool win = score >= winScoreThreshold;

        // Parent Menang/Kalah harus aktif dulu supaya child yang
        // dianimasikan SkorAnimationController benar-benar bisa terlihat.
        if (menangRoot != null)
            menangRoot.SetActive(win);

        if (kalahRoot != null)
            kalahRoot.SetActive(!win);

        // SkorAnimationController TIDAK dipicu sendiri — hanya dijalankan
        // dari sini, tepat setelah hasil Menang/Kalah ditentukan.
        if (skorAnimationController != null)
        {
            if (win)
                skorAnimationController.PlayWin();
            else
                skorAnimationController.PlayLose();
        }
    }

    private void UpdateTemporaryScoreText()
    {
        if (nilaiSkorTemporary != null)
            nilaiSkorTemporary.text = score.ToString();
    }
}
