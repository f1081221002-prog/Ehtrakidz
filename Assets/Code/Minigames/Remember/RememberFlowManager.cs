using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Mengatur alur utama minigame Remember (Pou Memory).
///
/// PASANG SCRIPT DI GAMEOBJECT "Remember" (root panel scene ini).
///
/// Semua reference diisi MANUAL di Inspector. Script TIDAK mencari
/// object berdasarkan nama.
///
/// ALUR:
/// 1. Awal: Kotak_Container (RememberGameManager) terlihat, langsung
///    memulai ronde pertama (2x2). Soal_UI, AnswerChoice, Keterangan
///    Jawaban, Skor tersembunyi.
/// 2. User bermain 4 ronde (2x2, 3x3, 4x4, 5x5) yang diatur sepenuhnya
///    oleh RememberGameManager (preview, balik kartu, cocok/tidak).
/// 3. Begitu SEMUA pasangan satu ronde ditemukan (RememberGameManager
///    memicu OnRoundCompleted): kotak-kotak disembunyikan (lewat
///    RememberGameManager.SetPiecesVisible -- BUKAN SetActive pada
///    Kotak_Container, supaya RememberGameManager sendiri tidak ikut
///    dinonaktifkan), lalu Soal_UI + AnswerChoice muncul (1 dari 4 soal
///    pertama QuizTataSuryaUI). Setelah user menjawab: Soal_UI
///    disembunyikan, Keterangan Jawaban muncul (Text Right/Text Wrong +
///    energy gain value: +25 jika benar, 0 jika salah), skor sementara
///    bertambah 25 jika benar. Keterangan Jawaban bertahan sebentar
///    lalu fade out, baru kotak-kotak ditampilkan lagi dan ronde
///    berikutnya dimulai (atau panel Skor akhir muncul jika ini ronde
///    terakhir).
/// 4. Setelah ronde ke-4 (5x5): panel Skor muncul, anak "Menang" tampil
///    jika skor >= winScoreThreshold, "Kalah" jika kurang dari itu.
/// </summary>
public class RememberFlowManager : MonoBehaviour
{
    [Header("REFERENCE - ISI MANUAL")]
    [SerializeField] private RememberGameManager rememberGameManager;
    [SerializeField] private QuizTataSuryaUI quizController;

    [Header("BACKGROUND GRID (IKUT MUNCUL/SEMBUNYI BERSAMA KOTAK)")]
    [Tooltip("GameObject 'Rounded Rectangle 6' (panel di belakang grid Kotak_Container) -- disembunyikan/ditampilkan bersamaan dengan kotak-kotak, supaya tidak tertinggal sendirian saat Soal_UI tampil.")]
    [SerializeField] private GameObject gridBackgroundRoot;

    [Header("QUIZ (TERSEMBUNYI DI AWAL)")]
    [SerializeField] private GameObject soalUIRoot;

    [Tooltip("Jumlah soal pertama dari QuizTataSuryaUI yang dipakai (sesuai 4 ronde grid).")]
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
        if (rememberGameManager != null)
            rememberGameManager.OnRoundCompleted += HandleRoundCompleted;

        if (quizController != null)
            quizController.OnAnswerSelected += HandleAnswerSelected;
    }

    private void OnDisable()
    {
        if (rememberGameManager != null)
            rememberGameManager.OnRoundCompleted -= HandleRoundCompleted;

        if (quizController != null)
            quizController.OnAnswerSelected -= HandleAnswerSelected;
    }

    private void Start()
    {
        soalUIRoot.SetActive(false);
        quizController.SetChoicesActive(false);
        quizController.SetQuestionLimit(questionLimit);
        keteranganJawabanRoot.SetActive(false);
        skorRoot.SetActive(false);

        score = 0;
        UpdateTemporaryScoreText();
    }

    private void HandleRoundCompleted()
    {
        pendingIsFinalRound =
            rememberGameManager == null || rememberGameManager.IsFinalRound;

        ShowQuizForThisRound();
    }

    private void ShowQuizForThisRound()
    {
        if (rememberGameManager != null)
            rememberGameManager.SetPiecesVisible(false);

        if (gridBackgroundRoot != null)
            gridBackgroundRoot.SetActive(false);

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

        if (pendingIsFinalRound)
        {
            ShowFinalScore();
        }
        else
        {
            if (gridBackgroundRoot != null)
                gridBackgroundRoot.SetActive(true);

            if (rememberGameManager != null)
            {
                rememberGameManager.SetPiecesVisible(true);
                rememberGameManager.AdvanceRound();
            }
        }
    }

    private void ShowFinalScore()
    {
        // Grid kotak dan background-nya tidak perlu lagi begitu panel
        // Skor akhir tampil (kotak sudah disembunyikan di
        // ShowQuizForThisRound, tinggal background-nya).
        if (gridBackgroundRoot != null)
            gridBackgroundRoot.SetActive(false);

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
