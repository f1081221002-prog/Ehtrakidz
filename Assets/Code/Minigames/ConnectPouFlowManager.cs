using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Mengatur alur utama minigame Connect Pou.
///
/// PASANG SCRIPT DI GAMEOBJECT "ConnectPou" (atau "Code").
///
/// SENGAJA dibuat sebagai script BARU dan TERPISAH dari PouTapFlowManager
/// (dipakai PouTap.unity), walaupun alurnya sama persis (energy penuh ->
/// tampilkan soal -> jawab -> lanjut/selesai), supaya scene Connect Pou
/// (hasil copy PouTap.unity) tidak pernah menimpa/memengaruhi PouTap.unity
/// yang asli lewat perubahan pada script yang sama. Perbedaan dari
/// PouTapFlowManager:
/// - Quiz HANYA memakai 4 soal pertama (questionLimit) dari 10 soal
///   QuizTataSuryaUI.
/// - 1 jawaban benar = 25 skor (scorePerCorrectAnswer).
/// - User dianggap berhasil jika skor akhir >= 70 (winScoreThreshold).
///
/// Semua reference diisi MANUAL di Inspector. Script TIDAK mencari
/// object berdasarkan nama.
///
/// ALUR:
/// 1. Awal: BG, Kembali, Puzzle (ConnectPouPuzzleManager), Bar Energi
///    terlihat. Soal_UI, AnswerChoice, Keterangan Jawaban, Skor
///    tersembunyi.
/// 2. Saat Bar Energi (WaveEnergy) mencapai 100%: Soal_UI + AnswerChoice
///    muncul, Bar Energi + Puzzle disembunyikan.
/// 3. Saat user menjawab satu soal: Soal_UI + AnswerChoice disembunyikan,
///    Keterangan Jawaban muncul (Text Right/Text Wrong + energy gain
///    value), skor sementara bertambah 25 jika benar. Keterangan Jawaban
///    bertahan sebentar lalu fade out.
/// 4. Jika masih ada soal berikutnya (dari 4 soal): Bar Energi + Puzzle
///    muncul lagi. Jika 4 soal sudah dijawab semua: panel Skor muncul,
///    anak "Menang"/"Kalah" ditampilkan sesuai ambang skor (70).
/// </summary>
public class ConnectPouFlowManager : MonoBehaviour
{
    [Header("TERLIHAT SEJAK AWAL")]
    [SerializeField] private GameObject bgTapPou;
    [SerializeField] private GameObject kembali;
    [SerializeField] private GameObject puzzleRoot;
    [SerializeField] private GameObject barEnergiRoot;

    [Header("QUIZ (TERSEMBUNYI DI AWAL)")]
    [SerializeField] private GameObject soalUIRoot;
    [SerializeField] private QuizTataSuryaUI quizController;

    [Tooltip("Jumlah soal pertama dari QuizTataSuryaUI yang dipakai.")]
    [Min(1)]
    [SerializeField] private int questionLimit = 4;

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
    [SerializeField] private string correctEnergyGainText = "+25";
    [SerializeField] private string wrongEnergyGainText = "0";

    [Header("TIMING KETERANGAN JAWABAN (BISA DIEDIT)")]
    [Tooltip("Berapa lama Keterangan Jawaban bertahan sebelum mulai fade out.")]
    [Min(0f)]
    [SerializeField] private float feedbackHoldDuration = 1.5f;

    [Tooltip("Durasi fade out Keterangan Jawaban sebelum disembunyikan.")]
    [Min(0.01f)]
    [SerializeField] private float feedbackFadeOutDuration = 0.5f;

    [Header("SKOR")]
    [Tooltip("GameObject 'Skor Pop Up' (skor sementara yang tampil selama gameplay). Otomatis disembunyikan saat panel Skor akhir muncul.")]
    [SerializeField] private GameObject skorPopUpRoot;

    [Tooltip("Skor sementara yang bertambah setiap jawaban benar (Skor Pop Up).")]
    [SerializeField] private TMP_Text nilaiSkorTemporary;

    [Tooltip("Poin yang ditambahkan untuk setiap jawaban benar.")]
    [Min(0)]
    [SerializeField] private int scorePerCorrectAnswer = 25;

    [Header("SKOR AKHIR (TERSEMBUNYI DI AWAL)")]
    [SerializeField] private GameObject skorRoot;
    [SerializeField] private TMP_Text nilaiSkorFinal;
    [SerializeField] private GameObject menangRoot;
    [SerializeField] private GameObject kalahRoot;

    [Tooltip("Skor minimum untuk dianggap Menang.")]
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
        quizController.SetQuestionLimit(questionLimit);
        keteranganJawabanRoot.SetActive(false);
        skorRoot.SetActive(false);

        score = 0;
        UpdateTemporaryScoreText();
    }

    private void Update()
    {
        // Hanya cek energy selama fase gameplay (Bar Energi terlihat).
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
        if (skorPopUpRoot != null)
            skorPopUpRoot.SetActive(false);

        skorRoot.SetActive(true);

        if (nilaiSkorFinal != null)
            nilaiSkorFinal.text = score.ToString();

        bool win = score >= winScoreThreshold;

        if (menangRoot != null)
            menangRoot.SetActive(win);

        if (kalahRoot != null)
            kalahRoot.SetActive(!win);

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
