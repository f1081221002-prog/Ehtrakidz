using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Quiz Tata Surya reusable.
///
/// PASANG SCRIPT LANGSUNG PADA Soal_UI.
///
/// Semua reference diisi MANUAL.
/// Script TIDAK mencari object berdasarkan nama.
///
/// AnswerChoice_A..D digenerate sebagai CHILD Soal_UI (lihat BuildAnswers),
/// supaya Soal_UI + AnswerChoice dianggap satu kesatuan parent: satu
/// animasi scale/fade pada Soal_UI otomatis ikut menggerakkan seluruh
/// AnswerChoice lewat transform + CanvasGroup inheritance bawaan Unity.
///
/// Posisi A/B/C/D tetap didefinisikan dalam koordinat Canvas 1920x1080
/// (bukan koordinat lokal Soal_UI) supaya mudah dituning; BuildAnswers()
/// yang mengonversinya ke ruang lokal Soal_UI saat instantiate.
/// A = (-358, -90)
/// B = ( 324, -90)
/// C = (-358,-305)
/// D = ( 324,-305)
/// </summary>
public class QuizTataSuryaUI : MonoBehaviour
{
    [Header("REFERENCE - ISI MANUAL")]
    [Tooltip("Canvas master yang menjadi patokan seluruh koordinat quiz.")]
    [SerializeField] private RectTransform canvasReference;

    [Tooltip("Soal_UI tempat script ini dipasang.")]
    [SerializeField] private RectTransform soalUI;

    [Tooltip("TMP_Text untuk teks soal.")]
    [SerializeField] private TMP_Text questionValue;

    [Tooltip("TMP_Text progress. Contoh: Soal 1/10.")]
    [SerializeField] private TMP_Text soalProgressValue;

    [Tooltip("Container pilihan jawaban. Posisi parent boleh di mana saja.")]
    [SerializeField] private RectTransform jawabanChoices;

    [Tooltip("Prefab SATU pilihan jawaban lengkap: kotak + answer_value.")]
    [SerializeField] private GameObject answerChoicePrefab;

    [Tooltip("Area visual soal. Isi dengan RectTransform soal_kotak.")]
    [SerializeField] private RectTransform questionArea;

    [Header("FONT SOAL")]
    [SerializeField] private float questionMaxFont = 45f;
    [SerializeField] private float questionMinFont = 35f;

    [Header("FONT JAWABAN")]
    [SerializeField] private float answerMaxFont = 45f;
    [SerializeField] private float answerMinFont = 35f;

    [Header("ANIMASI SOAL UI")]
    [Tooltip("Aktifkan animasi saat Soal_UI ditampilkan / soal berganti.")]
    [SerializeField] private bool enableQuestionEntranceAnimation = true;

    [Tooltip("Scale awal. 1.5 = 150% ukuran asli.")]
    [Min(0.01f)]
    [SerializeField] private float entranceStartScale = 1.5f;

    [Tooltip("Scale akhir. 1.0 = ukuran asli.")]
    [Min(0.01f)]
    [SerializeField] private float entranceEndScale = 1.0f;

    [Tooltip("Durasi zoom + fade.")]
    [Min(0.01f)]
    [SerializeField] private float entranceDuration = 0.55f;

    [Tooltip("Fade alpha dari 0 ke 1.")]
    [SerializeField] private bool entranceFade = true;

    private CanvasGroup soalCanvasGroup;
    private Coroutine questionEntranceCoroutine;

    [Header("SCROLL SOAL")]
    [Tooltip("Jika font sudah 35 tetapi soal tetap terlalu panjang, aktifkan scroll.")]
    [SerializeField] private bool allowQuestionScroll = true;

    [Tooltip("Tambahan tinggi content saat soal perlu scroll.")]
    [SerializeField] private float questionScrollPadding = 20f;

    [Header("POSISI BERDASARKAN CANVAS 1920x1080")]
    [SerializeField] private Vector2 positionA = new Vector2(-358f, -90f);
    [SerializeField] private Vector2 positionB = new Vector2(324f, -90f);
    [SerializeField] private Vector2 positionC = new Vector2(-358f, -305f);
    [SerializeField] private Vector2 positionD = new Vector2(324f, -305f);

    private readonly List<GameObject> generatedAnswers =
        new List<GameObject>();

    private ScrollRect questionScroll;
    private bool isReady;
    private bool quizCompleted;
    private int currentQuestionIndex;
    private int nextQuestionIndex;

    /// <summary>
    /// Dipicu tepat setelah user menjawab satu soal.
    /// Parameter = true jika jawaban benar.
    /// Dipakai oleh flow manager (mis. PouTapFlowManager) untuk
    /// menampilkan Keterangan Jawaban dan melanjutkan alur permainan.
    /// </summary>
    public event Action<bool> OnAnswerSelected;

    /// <summary>
    /// True setelah soal ke-10 dijawab. Flow manager memakai ini untuk
    /// memutuskan apakah harus lanjut ke soal berikutnya atau
    /// menampilkan panel Skor akhir.
    /// </summary>
    public bool QuizCompleted => quizCompleted;

    public int QuestionCount => EffectiveQuestionCount;

    /// <summary>
    /// 0 (default) = pakai semua soal (questions.Length).
    /// &gt; 0 = hanya N soal PERTAMA dari array questions yang dipakai.
    /// Dipakai flow manager lain (mis. flow FindPou) yang hanya butuh
    /// sebagian soal, tanpa mengubah perilaku flow manager lama yang
    /// tidak pernah memanggil SetQuestionLimit (tetap 10 soal).
    /// </summary>
    private int questionLimit;

    private int EffectiveQuestionCount =>
        questionLimit > 0
            ? Mathf.Min(questionLimit, questions.Length)
            : questions.Length;

    /// <summary>
    /// Membatasi quiz agar hanya memakai N soal pertama.
    /// Panggil SEBELUM ShowNextQuestion() pertama kali dipanggil.
    /// </summary>
    public void SetQuestionLimit(int limit)
    {
        questionLimit = limit;
    }

    private readonly QuizQuestion[] questions =
    {
        new QuizQuestion(
            "Mengapa Matahari terlihat lebih besar daripada bintang lain?",
            new[]
            {
                "Matahari paling panas",
                "Matahari paling terang",
                "Matahari lebih dekat ke Bumi",
                "Matahari paling tua"
            },
            2
        ),

        new QuizQuestion(
            "Planet yang kita tinggali adalah...",
            new[]
            {
                "Mars",
                "Bumi",
                "Venus",
                "Jupiter"
            },
            1
        ),

        new QuizQuestion(
            "Planet yang dikenal sebagai Planet Merah adalah...",
            new[]
            {
                "Mars",
                "Saturnus",
                "Uranus",
                "Merkurius"
            },
            0
        ),

        new QuizQuestion(
            "Satelit alami Bumi adalah...",
            new[]
            {
                "Matahari",
                "Mars",
                "Bulan",
                "Venus"
            },
            2
        ),

        new QuizQuestion(
            "Planet terbesar di Tata Surya adalah...",
            new[]
            {
                "Bumi",
                "Saturnus",
                "Jupiter",
                "Neptunus"
            },
            2
        ),

        new QuizQuestion(
            "Cincin yang paling terkenal dimiliki oleh planet...",
            new[]
            {
                "Mars",
                "Saturnus",
                "Venus",
                "Merkurius"
            },
            1
        ),

        new QuizQuestion(
            "Bintang memancarkan...",
            new[]
            {
                "cahaya sendiri",
                "air sendiri",
                "angin sendiri",
                "tanah sendiri"
            },
            0
        ),

        new QuizQuestion(
            "Gerak Bumi mengelilingi Matahari disebut...",
            new[]
            {
                "Rotasi",
                "Revolusi",
                "Gravitasi",
                "Orbitasi"
            },
            1
        ),

        new QuizQuestion(
            "Planet yang paling dekat dengan Matahari adalah...",
            new[]
            {
                "Venus",
                "Bumi",
                "Mars",
                "Merkurius"
            },
            3
        ),

        new QuizQuestion(
            "Alat yang digunakan untuk mengamati benda langit adalah...",
            new[]
            {
                "Mikroskop",
                "Termometer",
                "Teleskop",
                "Barometer"
            },
            2
        )
    };

    private void Awake()
    {
        isReady = ValidateReferences();

        if (!isReady)
            return;

        PrepareUI();
        PrepareQuestionEntrance();
    }

    /// <summary>
    /// Menampilkan soal berikutnya (atau soal pertama jika quiz belum
    /// pernah dimulai). TIDAK dipanggil otomatis lagi saat Start() —
    /// flow manager yang memanggil ini tepat sebelum Soal_UI dimunculkan,
    /// supaya soal baru hanya di-generate saat memang mau ditampilkan.
    /// </summary>
    public void ShowNextQuestion()
    {
        if (!isReady || quizCompleted)
            return;

        ShowQuestion(nextQuestionIndex);
    }

    /// <summary>
    /// Menyembunyikan/menampilkan pilihan jawaban yang sudah digenerate
    /// tanpa menghapusnya. Dipanggil bersamaan dengan Soal_UI oleh flow
    /// manager, karena AnswerChoice_A..D adalah child Canvas terpisah
    /// (bukan child Soal_UI), jadi tidak ikut ter-hide oleh
    /// soalUI.SetActive(false) saja.
    /// </summary>
    public void SetChoicesActive(bool active)
    {
        foreach (GameObject choice in generatedAnswers)
        {
            if (choice != null)
                choice.SetActive(active);
        }
    }

    private bool ValidateReferences()
    {
        bool valid = true;

        if (canvasReference == null)
        {
            Debug.LogError(
                "QuizTataSuryaUI: Canvas Reference belum diisi."
            );
            valid = false;
        }

        if (soalUI == null)
        {
            Debug.LogError(
                "QuizTataSuryaUI: Soal UI belum diisi."
            );
            valid = false;
        }

        if (questionValue == null)
        {
            Debug.LogError(
                "QuizTataSuryaUI: Question Value belum diisi."
            );
            valid = false;
        }

        if (soalProgressValue == null)
        {
            Debug.LogError(
                "QuizTataSuryaUI: Soal Progress Value belum diisi."
            );
            valid = false;
        }

        if (jawabanChoices == null)
        {
            Debug.LogError(
                "QuizTataSuryaUI: Jawaban Choices belum diisi."
            );
            valid = false;
        }

        if (answerChoicePrefab == null)
        {
            Debug.LogError(
                "QuizTataSuryaUI: Answer Choice Prefab belum diisi."
            );
            valid = false;
        }

        if (questionArea == null)
        {
            Debug.LogWarning(
                "QuizTataSuryaUI: Question Area belum diisi. " +
                "Isi dengan RectTransform soal_kotak agar batas teks soal akurat."
            );
        }

        return valid;
    }

    private void PrepareUI()
    {
        questionValue.enableAutoSizing = false;
        questionValue.overflowMode =
            TextOverflowModes.Overflow;
        questionValue.raycastTarget = false;

        soalProgressValue.enableAutoSizing = false;

        // Pastikan template prefab memang punya RectTransform.
        if (answerChoicePrefab.GetComponent<RectTransform>() == null)
        {
            Debug.LogError(
                "QuizTataSuryaUI: Answer Choice Prefab harus memiliki RectTransform."
            );
            isReady = false;
        }
    }


    private void PrepareQuestionEntrance()
    {
        if (soalUI == null)
            return;

        soalCanvasGroup = soalUI.GetComponent<CanvasGroup>();

        if (soalCanvasGroup == null)
            soalCanvasGroup = soalUI.gameObject.AddComponent<CanvasGroup>();

        if (Application.isPlaying)
        {
            soalUI.localScale = Vector3.one;
            soalCanvasGroup.alpha = 1f;
        }
    }

    private void PlayQuestionEntranceAnimation()
    {
        if (!Application.isPlaying ||
            soalUI == null)
            return;

        if (questionEntranceCoroutine != null)
        {
            StopCoroutine(questionEntranceCoroutine);
            questionEntranceCoroutine = null;
        }

        // ShowQuestion() dipanggil ketika Soal_UI masih inactive.
        // Coroutine tidak bisa dimulai dari GameObject yang inactive.
        // Karena data soal sudah selesai disiapkan, aktifkan Soal_UI
        // tepat sebelum animasi entrance dimulai.
        if (!soalUI.gameObject.activeSelf)
            soalUI.gameObject.SetActive(true);

        if (!enableQuestionEntranceAnimation)
        {
            soalUI.localScale = Vector3.one;

            if (soalCanvasGroup != null)
                soalCanvasGroup.alpha = 1f;

            return;
        }

        // Pastikan component pendukung sudah tersedia.
        if (soalCanvasGroup == null)
            PrepareQuestionEntrance();

        questionEntranceCoroutine =
            StartCoroutine(
                QuestionEntranceRoutine()
            );
    }

    private IEnumerator QuestionEntranceRoutine()
    {
        if (soalUI == null)
            yield break;

        // Safety: coroutine hanya berjalan saat object aktif.
        if (!soalUI.gameObject.activeSelf)
            soalUI.gameObject.SetActive(true);

        if (soalCanvasGroup == null)
            PrepareQuestionEntrance();

        Vector3 originalScale = Vector3.one;

        // Mulai zoom out pada 1.5 lalu zoom in ke 1.0.
        // AnswerChoice_A..D sekarang child Soal_UI (lihat BuildAnswers),
        // jadi otomatis ikut ter-scale dan ter-fade bersamaan lewat
        // transform + CanvasGroup inheritance bawaan Unity — tidak perlu
        // animasi manual terpisah lagi per-choice.
        soalUI.localScale =
            originalScale * entranceStartScale;

        if (soalCanvasGroup != null)
            soalCanvasGroup.alpha = entranceFade ? 0f : 1f;

        float duration = Mathf.Max(0.01f, entranceDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            float eased = EaseOutCubic(t);

            soalUI.localScale =
                originalScale *
                Mathf.Lerp(
                    entranceStartScale,
                    entranceEndScale,
                    eased
                );

            if (soalCanvasGroup != null && entranceFade)
                soalCanvasGroup.alpha = EaseInOutCubic(t);

            yield return null;
        }

        // Final: tepat scale asli 1.0, tanpa bounce.
        soalUI.localScale =
            originalScale * entranceEndScale;

        if (soalCanvasGroup != null)
            soalCanvasGroup.alpha = 1f;

        questionEntranceCoroutine = null;
    }

    private static float EaseOutCubic(float t)
    {
        t = Mathf.Clamp01(t);
        float oneMinus = 1f - t;
        return 1f - oneMinus * oneMinus * oneMinus;
    }

    private static float EaseInOutCubic(float t)
    {
        t = Mathf.Clamp01(t);

        if (t < 0.5f)
            return 4f * t * t * t;

        float f = -2f * t + 2f;
        return 1f - (f * f * f) / 2f;
    }

    private void ShowQuestion(int index)
    {
        if (!isReady ||
            index < 0 ||
            index >= EffectiveQuestionCount)
            return;

        currentQuestionIndex = index;

        QuizQuestion question =
            questions[index];

        questionValue.text =
            question.question;

        questionValue.fontSize =
            questionMaxFont;

        soalProgressValue.text =
            $"Soal {index + 1}/{EffectiveQuestionCount}";

        FitQuestionFont();
        BuildAnswers(question);

        PlayQuestionEntranceAnimation();
    }

    private void FitQuestionFont()
    {
        if (questionValue == null ||
            questionArea == null)
            return;

        questionValue.fontSize =
            questionMaxFont;

        questionValue.ForceMeshUpdate();

        float width =
            Mathf.Max(
                1f,
                questionValue.rectTransform.rect.width
            );

        float availableHeight =
            Mathf.Max(
                1f,
                questionArea.rect.height
            );

        float font =
            questionMaxFont;

        while (font > questionMinFont)
        {
            questionValue.fontSize = font;
            questionValue.ForceMeshUpdate();

            float preferredHeight =
                questionValue.GetPreferredValues(
                    questionValue.text,
                    width,
                    Mathf.Infinity
                ).y;

            if (preferredHeight <= availableHeight)
                break;

            font -= 1f;
        }

        questionValue.fontSize =
            Mathf.Max(questionMinFont, font);

        questionValue.ForceMeshUpdate();

        float finalHeight =
            questionValue.GetPreferredValues(
                questionValue.text,
                width,
                Mathf.Infinity
            ).y;

        if (allowQuestionScroll &&
            finalHeight > availableHeight)
        {
            EnsureQuestionScroll();
        }
        else
        {
            DisableQuestionScroll();
        }
    }

    private void EnsureQuestionScroll()
    {
        questionScroll =
            soalUI.GetComponent<ScrollRect>();

        if (questionScroll == null)
        {
            questionScroll =
                soalUI.gameObject.AddComponent<ScrollRect>();
        }

        RectMask2D mask =
            soalUI.GetComponent<RectMask2D>();

        if (mask == null)
            soalUI.gameObject.AddComponent<RectMask2D>();

        questionScroll.horizontal = false;
        questionScroll.vertical = true;
        questionScroll.movementType =
            ScrollRect.MovementType.Clamped;
        questionScroll.inertia = true;
        questionScroll.scrollSensitivity = 35f;

        questionScroll.viewport =
            soalUI;

        RectTransform textRect =
            questionValue.rectTransform;

        questionScroll.content =
            textRect;

        float contentHeight =
            Mathf.Max(
                questionArea.rect.height,
                questionValue.GetPreferredValues(
                    questionValue.text,
                    Mathf.Max(1f, textRect.rect.width),
                    Mathf.Infinity
                ).y + questionScrollPadding
            );

        textRect.sizeDelta =
            new Vector2(
                textRect.sizeDelta.x,
                contentHeight
            );

        questionScroll.verticalNormalizedPosition = 1f;
        questionScroll.enabled = true;
    }

    private void DisableQuestionScroll()
    {
        if (questionScroll != null)
        {
            questionScroll.horizontal = false;
            questionScroll.vertical = false;
            questionScroll.enabled = false;
        }
    }

    private Vector2 GetSoalCanvasPosition()
    {
        // Ruang Canvas = root Canvas sungguhan. Field canvasReference sendiri
        // di beberapa scene menunjuk container gameplay (bukan Canvas), jadi
        // hanya dipakai sebagai cadangan.
        RectTransform canvasSpace = null;
        Canvas parentCanvas = soalUI.GetComponentInParent<Canvas>();

        if (parentCanvas != null)
            canvasSpace = parentCanvas.rootCanvas.transform as RectTransform;

        if (canvasSpace == null)
            canvasSpace = canvasReference;

        if (canvasSpace == null)
            return soalUI.anchoredPosition;

        return canvasSpace.InverseTransformPoint(soalUI.position);
    }

    private void BuildAnswers(QuizQuestion question)
    {
        ClearGeneratedAnswers();

        string[] labels =
        {
            "A",
            "B",
            "C",
            "D"
        };

        Vector2[] canvasPositions =
        {
            positionA,
            positionB,
            positionC,
            positionD
        };

        // Posisi Soal_UI di ruang Canvas. Soal_UI.anchoredPosition BUKAN
        // koordinat Canvas kalau Soal_UI berada di dalam container yang
        // posisinya bergeser (mis. objek "Pilgan"), sehingga diukur lewat
        // posisi dunia -> lokal Canvas.
        Vector2 soalCanvasPosition = GetSoalCanvasPosition();

        for (int i = 0; i < 4; i++)
        {
            // AnswerChoice sekarang menjadi CHILD Soal_UI (bukan child
            // Canvas lagi), supaya Soal_UI dan AnswerChoice dianggap SATU
            // kesatuan parent: satu animasi scale+fade pada Soal_UI
            // otomatis ikut menggerakkan seluruh AnswerChoice sekaligus
            // (bawaan Unity, tidak perlu animasi manual per-choice lagi).
            //
            // positionA..D tetap koordinat Canvas 1920x1080 seperti
            // sebelumnya (dokumentasi class di atas) — supaya posisi akhir
            // di layar tidak berubah walau parent-nya pindah, anchoredPosition
            // dikonversi dulu ke ruang lokal Soal_UI dengan mengurangi
            // posisi Soal_UI sendiri di dalam Canvas.
            GameObject choice =
                Instantiate(
                    answerChoicePrefab,
                    soalUI,
                    false
                );

            choice.name =
                $"AnswerChoice_{labels[i]}";

            choice.SetActive(true);

            RectTransform choiceRect =
                choice.GetComponent<RectTransform>();

            if (choiceRect == null)
            {
                Destroy(choice);
                continue;
            }

            // Origin = titik tengah Soal_UI (sama seperti sebelumnya
            // titik tengah Canvas — anchor/pivot Soal_UI juga 0.5/0.5).
            choiceRect.anchorMin =
                new Vector2(0.5f, 0.5f);

            choiceRect.anchorMax =
                new Vector2(0.5f, 0.5f);

            choiceRect.pivot =
                new Vector2(0.5f, 0.5f);

            // Koordinat Canvas dikonversi ke koordinat lokal Soal_UI.
            choiceRect.anchoredPosition =
                canvasPositions[i] -
                soalCanvasPosition;

            choiceRect.localScale =
                Vector3.one;

            choiceRect.localRotation =
                Quaternion.identity;

            TMP_Text answerText =
                choice.GetComponentInChildren<TMP_Text>(
                    true
                );

            if (answerText == null)
            {
                Debug.LogError(
                    "QuizTataSuryaUI: Answer Choice Prefab " +
                    "tidak memiliki TMP_Text."
                );

                Destroy(choice);
                continue;
            }

            // A/B/C/D sengaja TIDAK ditampilkan.
            answerText.text =
                question.answers[i];

            answerText.fontSize =
                answerMaxFont;

            answerText.enableAutoSizing =
                false;

            answerText.overflowMode =
                TextOverflowModes.Truncate;

            answerText.raycastTarget =
                true;

            FitAnswerFont(answerText);

            Button button =
                choice.GetComponent<Button>();

            if (button == null)
            {
                button =
                    choice.AddComponent<Button>();
            }

            button.interactable = true;
            button.transition =
                Selectable.Transition.None;

            button.onClick.RemoveAllListeners();

            int capturedIndex = i;

            button.onClick.AddListener(
                delegate
                {
                    SelectAnswer(capturedIndex);
                }
            );

            generatedAnswers.Add(choice);
        }
    }

    private void FitAnswerFont(TMP_Text text)
    {
        RectTransform rect =
            text.rectTransform;

        float width =
            Mathf.Max(
                1f,
                rect.rect.width
            );

        float height =
            Mathf.Max(
                1f,
                rect.rect.height
            );

        float font =
            answerMaxFont;

        while (font > answerMinFont)
        {
            text.fontSize =
                font;

            text.ForceMeshUpdate();

            float preferredWidth =
                text.GetPreferredValues(
                    text.text,
                    Mathf.Infinity,
                    height
                ).x;

            float preferredHeight =
                text.GetPreferredValues(
                    text.text,
                    width,
                    Mathf.Infinity
                ).y;

            if (preferredWidth <= width &&
                preferredHeight <= height)
                break;

            font -= 1f;
        }

        text.fontSize =
            Mathf.Max(
                answerMinFont,
                font
            );
    }

    private void SelectAnswer(int answerIndex)
    {
        if (!isReady ||
            quizCompleted ||
            answerIndex < 0 ||
            answerIndex >= 4)
            return;

        QuizQuestion question =
            questions[currentQuestionIndex];

        bool correct =
            answerIndex ==
            question.correctAnswerIndex;

        Debug.Log(
            $"Quiz Tata Surya | " +
            $"Soal {currentQuestionIndex + 1} | " +
            $"Jawaban {(char)('A' + answerIndex)} | " +
            $"{(correct ? "BENAR" : "SALAH")}"
        );

        int next =
            currentQuestionIndex + 1;

        if (next < EffectiveQuestionCount)
        {
            nextQuestionIndex = next;
        }
        else
        {
            quizCompleted = true;

            Debug.Log(
                "Quiz Tata Surya selesai."
            );
        }

        // Soal berikutnya BELUM di-generate di sini — flow manager yang
        // memanggil ShowNextQuestion() tepat sebelum Soal_UI dimunculkan
        // lagi. Event ini hanya melapor hasil jawaban.
        OnAnswerSelected?.Invoke(correct);
    }

    private void OnDisable()
    {
        if (questionEntranceCoroutine != null)
        {
            StopCoroutine(questionEntranceCoroutine);
            questionEntranceCoroutine = null;
        }
    }

    private void ClearGeneratedAnswers()
    {
        for (int i = generatedAnswers.Count - 1;
             i >= 0;
             i--)
        {
            if (generatedAnswers[i] != null)
                Destroy(generatedAnswers[i]);
        }

        generatedAnswers.Clear();
    }

    [Serializable]
    private sealed class QuizQuestion
    {
        public string question;
        public string[] answers;
        public int correctAnswerIndex;

        public QuizQuestion(
            string question,
            string[] answers,
            int correctAnswerIndex)
        {
            this.question = question;
            this.answers = answers;
            this.correctAnswerIndex = correctAnswerIndex;
        }
    }
}
