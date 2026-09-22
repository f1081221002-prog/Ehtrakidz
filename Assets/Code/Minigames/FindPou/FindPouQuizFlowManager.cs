using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Mengatur alur utama minigame Find Pou + Quiz.
///
/// PASANG SCRIPT DI GAMEOBJECT manager (mis. "FindPou" atau "Code").
///
/// Semua reference diisi MANUAL di Inspector. Script TIDAK mencari
/// object berdasarkan nama.
///
/// ALUR:
/// 1. Awal: Cup (FindPouGameManager) terlihat. Soal_UI, AnswerChoice,
///    Keterangan Jawaban, Skor tersembunyi.
/// 2. User bermain 4 ronde cup (pola 2-3-4-5, ditentukan oleh
///    FindPouGameManager). Setiap ronde = 1 kesempatan.
/// 3. Setiap kali satu ronde selesai (Cup yang dipilih sudah reveal):
///    - Jika PUZZLE BENAR: Cup disembunyikan (lewat
///      FindPouGameManager.SetCupsVisible -- BUKAN SetActive pada
///      CupContainer, karena GameObject itu juga tempat script
///      FindPouGameManager terpasang; menonaktifkannya ikut memicu
///      OnDisable() dan membuat ronde berikutnya gagal muncul), lalu
///      Soal_UI + AnswerChoice muncul (1 dari 4 soal pertama
///      QuizTataSuryaUI). Setelah user menjawab: Soal_UI disembunyikan,
///      Keterangan Jawaban muncul (Text Right/Text Wrong + energy gain
///      value: +25 jika benar, 0 jika salah), skor bertambah 25 jika
///      benar (nilaiskor_temporary ikut ter-update). Keterangan Jawaban
///      bertahan sebentar lalu fade out, baru Cup ditampilkan lagi dan
///      ronde berikutnya dimulai (atau panel Skor akhir muncul jika ini
///      ronde terakhir).
///    - Jika PUZZLE SALAH: soal TIDAK muncul sama sekali. Langsung
///      lanjut ke ronde berikutnya (atau panel Skor akhir jika ini
///      ronde terakhir).
/// 4. Setelah ronde ke-4 (5 cup) selesai: Cup + Skor Pop Up
///    disembunyikan, panel Skor akhir muncul, anak "Menang" tampil jika
///    skor >= winScoreThreshold, "Kalah" jika kurang dari itu.
/// </summary>
public class FindPouQuizFlowManager : MonoBehaviour
{
    [Header("REFERENCE - ISI MANUAL")]
    [SerializeField] private FindPouGameManager findPouGameManager;
    [SerializeField] private QuizTataSuryaUI quizController;

    [Header("QUIZ (TERSEMBUNYI DI AWAL)")]
    [SerializeField] private GameObject soalUIRoot;

    [Tooltip(
        "Jumlah soal pertama dari QuizTataSuryaUI yang dipakai. " +
        "Sesuai jumlah kesempatan cup (pola 2-3-4-5 = 4 kesempatan)."
    )]
    [Min(1)]
    [SerializeField] private int questionLimit = 4;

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
    [SerializeField] private float feedbackHoldDuration = 3.5f;

    [Tooltip("Durasi fade out Keterangan Jawaban sebelum disembunyikan.")]
    [Min(0.01f)]
    [SerializeField] private float feedbackFadeOutDuration = 1f;

    [Header("SKOR")]
    [Tooltip("GameObject 'Skor Pop Up' (skor sementara yang tampil selama gameplay). Otomatis disembunyikan saat panel Skor akhir muncul.")]
    [SerializeField] private GameObject skorPopUpRoot;

    [Tooltip("TMP_Text 'nilaiskor_temporary' (child Skor Pop Up) -- skor sementara yang bertambah setiap jawaban benar.")]
    [SerializeField] private TMP_Text nilaiSkorTemporary;

    [Tooltip("Poin yang ditambahkan untuk setiap jawaban benar.")]
    [Min(0)]
    [SerializeField] private int scorePerCorrectAnswer = 25;

    [Header("SKOR AKHIR (TERSEMBUNYI DI AWAL)")]
    [SerializeField] private GameObject skorRoot;
    [SerializeField] private TMP_Text nilaiSkorFinal;
    [SerializeField] private GameObject menangRoot;
    [SerializeField] private GameObject kalahRoot;

    [Tooltip("Skor minimum untuk dianggap Menang (mis. 3 dari 4 soal benar = 75).")]
    [Min(0)]
    [SerializeField] private int winScoreThreshold = 75;

    [Tooltip(
        "SkorAnimationController pada parent 'Skor'. Diisi manual supaya " +
        "sequence pop-in Menang/Kalah HANYA dipicu dari sini (PlayWin/" +
        "PlayLose), bukan berjalan sendiri lewat tombol Inspector-nya."
    )]
    [SerializeField] private SkorAnimationController skorAnimationController;

    private int score;
    private bool pendingIsFinalRound;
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
        if (findPouGameManager != null)
            findPouGameManager.OnRoundResolved += HandleRoundResolved;

        if (quizController != null)
            quizController.OnAnswerSelected += HandleAnswerSelected;
    }

    private void OnDisable()
    {
        if (findPouGameManager != null)
            findPouGameManager.OnRoundResolved -= HandleRoundResolved;

        if (quizController != null)
            quizController.OnAnswerSelected -= HandleAnswerSelected;
    }

    private void Start()
    {
        soalUIRoot.SetActive(false);
        quizController.SetChoicesActive(false);
        keteranganJawabanRoot.SetActive(false);
        skorRoot.SetActive(false);

        quizController.SetQuestionLimit(questionLimit);

        // FindPouGameManager JANGAN otomatis lanjut/selesai sendiri --
        // flow manager ini yang memutuskan kapan (langsung jika puzzle
        // salah, atau setelah soal quiz dijawab jika puzzle benar).
        if (findPouGameManager != null)
            findPouGameManager.SetWaitForExternalAdvance(true);

        score = 0;
        UpdateTemporaryScoreText();
    }

    private void HandleRoundResolved(bool puzzleCorrect, bool isFinalRound)
    {
        pendingIsFinalRound = isFinalRound;

        if (puzzleCorrect)
            ShowQuizForThisRound();
        else
            ProceedAfterRound();
    }

    private void ShowQuizForThisRound()
    {
        if (findPouGameManager != null)
            findPouGameManager.SetCupsVisible(false);

        // QuizTataSuryaUI yang mengaktifkan Soal_UI sendiri (lihat
        // PlayQuestionEntranceAnimation), sekaligus menjalankan animasi
        // entrance untuk Soal_UI dan AnswerChoice_A..D yang baru dibuat.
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

        if (findPouGameManager != null)
            findPouGameManager.SetCupsVisible(true);

        ProceedAfterRound();
    }

    private void ProceedAfterRound()
    {
        if (findPouGameManager != null)
            findPouGameManager.AdvanceRound();

        if (pendingIsFinalRound)
            ShowFinalScore();
    }

    private void ShowFinalScore()
    {
        // Cup ronde terakhir tidak perlu lagi tampil begitu panel Skor
        // akhir muncul. Pakai SetCupsVisible (bukan SetActive pada
        // CupContainer) supaya FindPouGameManager sendiri tidak ikut
        // dinonaktifkan.
        if (findPouGameManager != null)
            findPouGameManager.SetCupsVisible(false);

        // Skor Pop Up (skor sementara selama gameplay) tidak perlu lagi
        // begitu panel Skor akhir tampil.
        if (skorPopUpRoot != null)
            skorPopUpRoot.SetActive(false);

        // Aktifkan Skor dulu -- ini juga yang memicu OnEnable()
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

        // SkorAnimationController TIDAK dipicu sendiri -- hanya dijalankan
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
