using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manager minigame Pilgan ("tangkap puzzle yang jatuh" ala food drop Pou).
///
/// PASANG SCRIPT DI GAMEOBJECT "Pilgan" (root semua isi canvas minigame).
/// Semua reference diisi MANUAL; script tidak mencari object lewat nama
/// (kecuali anak prefab PuzzlePiece, lihat PreparePiece).
///
/// ALUR:
/// 1. Puzzle (prefab "PuzzlePiece - Pou Tap", ukurannya mengikuti 'Pilgan -
///    puzzle_UNITY_POSITIONS.json' = 203x203) jatuh dari atas ke bawah di
///    dalam "Area puzzle jatuh". Hanya 2 jenis: "Pelangi Pixel" (BAIK,
///    ditangkap) dan "Pecah Pixel" (TIDAK SEHAT/SALAH, dihindari).
/// 2. User menyeret di area main untuk menggeser "Penangkap" (Pou)
///    horizontal (lihat PilganDragCatcher) dalam batas X yang ditentukan.
/// 3. Puzzle baik tertangkap -> WaveEnergy naik 20% (persis seperti
///    PouTap). Begitu energi penuh (100%): puzzle & bar disembunyikan dan
///    SATU soal dibuka (QuizTataSuryaUI yang sama dengan PouTap -- 10 soal).
///    Puzzle "Pecah Pixel" tertangkap -> 1 nyawa hilang (total 5 nyawa).
/// 4. Sesudah menjawab: Keterangan Jawaban (Text Right/Wrong + energi
///    +10/0), skor sementara bertambah 10 per jawaban benar, lalu main lagi
///    (energi mulai dari 0 lagi) -- persis alur PouTap.
/// 5. Skor akhir (SkorAnimationController yang sama dengan PouTap) muncul
///    kalau 10 soal sudah dijawab ATAU nyawa habis (5x menangkap Pecah
///    Pixel, langsung tampil). Menang bila skor >= 70, Kalah bila di bawahnya.
/// </summary>
public class PilganGameManager : MonoBehaviour
{
    [Serializable]
    private class PositionFile
    {
        public PositionItem[] items;
    }

    [Serializable]
    private class PositionItem
    {
        public float width;
        public float height;
    }

    private sealed class FallingItem
    {
        public RectTransform rect;
        public bool isGood;
        public float speed;
        public float spin;
        public bool caught;
        public float caughtTimer;
        public CanvasGroup group;
        public bool missed;
        public float missTimer;
    }

    private enum State
    {
        Playing,
        Quiz,
        Feedback,
        Finished
    }

    [Header("AREA JATUH & PENANGKAP")]
    [Tooltip("RectTransform 'Area puzzle jatuh' -- puzzle dibuat sebagai anak objek ini dan jatuh dari sisi atasnya ke sisi bawahnya.")]
    [SerializeField] private RectTransform areaPuzzleJatuh;

    [Tooltip("RectTransform 'Penangkap' (Pou).")]
    [SerializeField] private RectTransform penangkap;

    [Tooltip("Image pada Penangkap (untuk kedip merah saat menangkap Pecah Pixel).")]
    [SerializeField] private Image penangkapImage;

    [Tooltip("Batas gerak X Penangkap (titik tengahnya), dari kiri ke kanan.")]
    [SerializeField] private float catcherMinX = -783.5f;

    [SerializeField] private float catcherMaxX = 812f;

    [Tooltip("Aktif = batas X di atas dalam koordinat CANVAS (0 = tengah layar) -- container 'Pilgan' sendiri tidak berpusat di tengah canvas (geser ~178.75), jadi angka dikonversi ke koordinat container otomatis. Nonaktif = dipakai apa adanya sebagai anchoredPosition.x Penangkap.")]
    [SerializeField] private bool catcherRangeInCanvasSpace = true;

    [Header("AREA TANGKAP (KOORDINAT LOKAL PENANGKAP)")]
    [Tooltip("Setengah lebar mulut nampan Penangkap (px).")]
    [SerializeField] private float catchHalfWidth = 100f;

    [Tooltip("Titik tengah mulut nampan pada sumbu X lokal Penangkap.")]
    [SerializeField] private float catchCenterX = 1.5f;

    [Tooltip("Puzzle dianggap masuk nampan begitu titik tengahnya turun melewati Y lokal ini.")]
    [SerializeField] private float catchTriggerY = -20f;

    [Tooltip("Puzzle yang tidak tertangkap mulai memudar setelah turun sejauh ini (px) di bawah Y tangkap.")]
    [SerializeField] private float missFadeDistance = 30f;

    [Min(0.05f)] [SerializeField] private float missFadeDuration = 0.25f;

    [Header("PUZZLE")]
    [Tooltip("PREFAB ASSET 'PuzzlePiece - Pou Tap'.")]
    [SerializeField] private GameObject puzzlePiecePrefab;

    [Tooltip("JSON 'Pilgan - puzzle_UNITY_POSITIONS' -- lebar/tinggi puzzle diambil dari sini (203x203).")]
    [SerializeField] private TextAsset pieceSizeJson;

    [Tooltip("Instance 'PuzzlePiece - Pou Tap' yang SUDAH ada di scene (parkir di luar layar, sisa desain) -- disembunyikan saat mulai; yang dipakai adalah salinan dari prefab.")]
    [SerializeField] private RectTransform sceneTemplatePuzzle;

    [Tooltip("Sprite 'Pelangi Pixel' (BAIK).")]
    [SerializeField] private Sprite goodSprite;

    [Tooltip("Sprite 'Pecah Pixel' (TIDAK SEHAT/SALAH).")]
    [SerializeField] private Sprite badSprite;

    [Tooltip("Tinggi gambar puzzle dibanding ukuran kotak puzzle (di prefab asli: 90 dari 135 = 0.667). Lebarnya mengikuti rasio sprite.")]
    [Range(0.3f, 1f)] [SerializeField] private float puzzleHeightFraction = 0.667f;

    [Min(0.1f)] [SerializeField] private float spawnIntervalMin = 0.8f;
    [Min(0.1f)] [SerializeField] private float spawnIntervalMax = 1.4f;

    [Tooltip("Peluang sebuah puzzle yang jatuh adalah Pecah Pixel (0..1).")]
    [Range(0f, 1f)] [SerializeField] private float badChance = 0.3f;

    [Tooltip("Kecepatan jatuh (px/detik), diacak per puzzle.")]
    [SerializeField] private float fallSpeedMin = 380f;
    [SerializeField] private float fallSpeedMax = 560f;

    [Tooltip("Kecepatan putar maksimum (derajat/detik, acak +/-).")]
    [SerializeField] private float spinMax = 25f;

    [Header("ENERGI (WAVE)")]
    [Tooltip("WaveEnergy pada fillenergy_colour.")]
    [SerializeField] private WaveEnergy waveEnergy;

    [Tooltip("Persen energi per puzzle Pelangi Pixel yang tertangkap.")]
    [SerializeField] private float energyPerCatch = 20f;

    [Range(90f, 100f)] [SerializeField] private float energyFullThreshold = 99.9f;

    [SerializeField] private GameObject barEnergiRoot;

    [Header("NYAWA")]
    [Min(1)] [SerializeField] private int totalLives = 5;

    [Header("QUIZ (SAMA DENGAN POUTAP)")]
    [SerializeField] private GameObject soalUIRoot;
    [SerializeField] private QuizTataSuryaUI quizController;

    [Header("KETERANGAN JAWABAN")]
    [SerializeField] private GameObject keteranganJawabanRoot;
    [SerializeField] private GameObject textRightRoot;
    [SerializeField] private GameObject textWrongRoot;
    [SerializeField] private TMP_Text energyGainValue;
    [SerializeField] private string correctEnergyGainText = "Perolehan Energi +10";
    [SerializeField] private string wrongEnergyGainText = "Perolehan Energi 0";
    [Min(0f)] [SerializeField] private float feedbackHoldDuration = 1.5f;
    [Min(0.01f)] [SerializeField] private float feedbackFadeOutDuration = 0.5f;

    [Header("SKOR")]
    [SerializeField] private GameObject skorPopUpRoot;
    [SerializeField] private TMP_Text nilaiSkorTemporary;
    [Min(0)] [SerializeField] private int scorePerCorrectAnswer = 10;

    [SerializeField] private GameObject skorRoot;
    [SerializeField] private TMP_Text nilaiSkorFinal;
    [SerializeField] private GameObject menangRoot;
    [SerializeField] private GameObject kalahRoot;
    [Min(0)] [SerializeField] private int winScoreThreshold = 70;
    [SerializeField] private SkorAnimationController skorAnimationController;

    private RectTransform gameplayRoot;
    private State state = State.Playing;
    private int score;
    private int livesLeft;
    private float spawnTimer;
    private Vector2 pieceSize = new Vector2(203f, 203f);
    private float minLocalX;
    private float maxLocalX;

    private readonly List<FallingItem> items = new List<FallingItem>();
    private CanvasGroup keteranganCanvasGroup;
    private GameObject catcherObject;
    private RectTransform puzzleLayer;
    private PilganCollectFx collectFx;
    private Coroutine catcherFlash;
    private Color catcherBaseColor = Color.white;

    private void Awake()
    {
        gameplayRoot = (RectTransform)transform;

        keteranganCanvasGroup = keteranganJawabanRoot.GetComponent<CanvasGroup>();

        if (keteranganCanvasGroup == null)
            keteranganCanvasGroup = keteranganJawabanRoot.AddComponent<CanvasGroup>();

        if (penangkapImage != null)
            catcherBaseColor = penangkapImage.color;

        if (sceneTemplatePuzzle != null)
            sceneTemplatePuzzle.gameObject.SetActive(false);

        ParsePieceSize();
        ComputeCatcherLimits();
        BuildDragCatcher();
        BuildPuzzleLayer();
        BuildCollectFx();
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
        soalUIRoot.SetActive(false);
        quizController.SetChoicesActive(false);
        keteranganJawabanRoot.SetActive(false);
        keteranganCanvasGroup.alpha = 0f;
        skorRoot.SetActive(false);

        score = 0;
        UpdateTemporaryScore();

        livesLeft = totalLives;

        barEnergiRoot.SetActive(true);
        SetPlaying();
    }

    // ================================================================
    // SETUP
    // ================================================================

    private void ParsePieceSize()
    {
        if (pieceSizeJson == null)
            return;

        try
        {
            PositionFile file = JsonUtility.FromJson<PositionFile>(pieceSizeJson.text);

            if (file != null && file.items != null && file.items.Length > 0 &&
                file.items[0].width > 1f && file.items[0].height > 1f)
            {
                pieceSize = new Vector2(file.items[0].width, file.items[0].height);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("PilganGameManager: JSON ukuran puzzle tidak terbaca (" + e.Message + ") -- memakai 203x203.");
        }
    }

    private void ComputeCatcherLimits()
    {
        // Penangkap & Area ada di container "Pilgan" yang digeser dari tengah
        // canvas -- angka batas (koordinat canvas) dikonversi ke koordinat
        // container.
        float offset = catcherRangeInCanvasSpace ? gameplayRoot.anchoredPosition.x : 0f;

        minLocalX = Mathf.Min(catcherMinX, catcherMaxX) - offset;
        maxLocalX = Mathf.Max(catcherMinX, catcherMaxX) - offset;

        Vector2 anchored = penangkap.anchoredPosition;
        anchored.x = Mathf.Clamp(anchored.x, minLocalX, maxLocalX);
        penangkap.anchoredPosition = anchored;
    }

    private void BuildDragCatcher()
    {
        catcherObject = new GameObject("Penangkap Drag Catcher", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(PilganDragCatcher));
        catcherObject.layer = gameObject.layer;

        RectTransform rect = (RectTransform)catcherObject.transform;
        rect.SetParent(gameplayRoot, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = gameplayRoot.sizeDelta;
        rect.anchoredPosition = Vector2.zero;
        rect.SetSiblingIndex(penangkap.GetSiblingIndex() + 1);

        Image image = catcherObject.GetComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0f);
        image.raycastTarget = true;

        catcherObject.GetComponent<PilganDragCatcher>().Configure(penangkap, minLocalX, maxLocalX);
    }

    /// <summary>
    /// Lapisan tempat puzzle jatuh, tepat DI DEPAN Penangkap. Persegi panjang
    /// dan pivotnya sama dengan "Area puzzle jatuh", jadi koordinat jatuh
    /// tidak berubah. Puzzle sengaja jatuh di depan Penangkap sejak awal
    /// (bukan di Area yang ada di belakangnya) supaya saat tertangkap tidak
    /// ada loncatan lapisan yang terlihat seperti menembus.
    /// </summary>
    private void BuildPuzzleLayer()
    {
        GameObject layer = new GameObject("Puzzle Jatuh Layer", typeof(RectTransform));
        layer.layer = gameObject.layer;

        puzzleLayer = (RectTransform)layer.transform;
        puzzleLayer.SetParent(gameplayRoot, false);
        puzzleLayer.anchorMin = new Vector2(0.5f, 0.5f);
        puzzleLayer.anchorMax = new Vector2(0.5f, 0.5f);
        puzzleLayer.pivot = areaPuzzleJatuh.pivot;
        puzzleLayer.sizeDelta = areaPuzzleJatuh.rect.size;
        puzzleLayer.localScale = Vector3.one;
        puzzleLayer.position = areaPuzzleJatuh.position;
        puzzleLayer.SetSiblingIndex(penangkap.GetSiblingIndex() + 1);
    }

    /// <summary>
    /// Layer efek koleksi (komet + debu bintang menuju Collected), tepat di
    /// atas Bar Energi dan di bawah Soal_UI. Bebas Mask, seukuran container,
    /// jadi koordinatnya sama dengan koordinat container.
    /// </summary>
    private void BuildCollectFx()
    {
        GameObject layer = new GameObject("Collect FX Layer", typeof(RectTransform));
        layer.layer = gameObject.layer;

        RectTransform rect = (RectTransform)layer.transform;
        rect.SetParent(gameplayRoot, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = gameplayRoot.sizeDelta;
        rect.anchoredPosition = Vector2.zero;
        rect.SetSiblingIndex(barEnergiRoot.transform.GetSiblingIndex() + 1);

        collectFx = gameObject.AddComponent<PilganCollectFx>();
        collectFx.Configure(rect);
    }

    // ================================================================
    // STATE
    // ================================================================

    private void SetPlaying()
    {
        state = State.Playing;
        spawnTimer = UnityEngine.Random.Range(0.4f, 0.8f);
        catcherObject.SetActive(true);
        penangkap.gameObject.SetActive(true);
        areaPuzzleJatuh.gameObject.SetActive(true);
        barEnergiRoot.SetActive(true);
    }

    private void ClearItems()
    {
        foreach (FallingItem item in items)
        {
            if (item.rect != null)
                Destroy(item.rect.gameObject);
        }

        items.Clear();
    }

    private void Update()
    {
        if (state != State.Playing)
            return;

        float dt = Time.deltaTime;

        spawnTimer -= dt;

        if (spawnTimer <= 0f)
        {
            SpawnPiece();
            spawnTimer = UnityEngine.Random.Range(spawnIntervalMin, spawnIntervalMax);
        }

        UpdateItems(dt);

        // Seperti PouTap: pertanyaan dibuka begitu energi (nilai yang
        // sedang beranimasi) benar-benar penuh.
        if (state == State.Playing &&
            waveEnergy != null &&
            waveEnergy.gameObject.activeInHierarchy &&
            waveEnergy.currentPercent >= energyFullThreshold)
        {
            TriggerQuestion();
        }
    }

    // ================================================================
    // PUZZLE JATUH
    // ================================================================

    private void SpawnPiece()
    {
        bool good = UnityEngine.Random.value >= badChance;
        Sprite sprite = good ? goodSprite : badSprite;

        if (sprite == null)
            return;

        GameObject instance = Instantiate(puzzlePiecePrefab, puzzleLayer);
        RectTransform rect = (RectTransform)instance.transform;
        PreparePiece(rect, sprite);

        CanvasGroup group = instance.GetComponent<CanvasGroup>();

        if (group == null)
            group = instance.AddComponent<CanvasGroup>();

        group.alpha = 1f;

        Rect area = areaPuzzleJatuh.rect;
        float halfW = pieceSize.x * 0.5f;
        float x = UnityEngine.Random.Range(area.xMin + halfW, area.xMax - halfW);
        float y = area.yMax + pieceSize.y * 0.5f;

        rect.anchoredPosition = new Vector2(x, y);
        rect.SetAsLastSibling();

        items.Add(new FallingItem
        {
            rect = rect,
            group = group,
            isGood = good,
            speed = UnityEngine.Random.Range(fallSpeedMin, fallSpeedMax),
            spin = UnityEngine.Random.Range(-spinMax, spinMax)
        });
    }

    /// <summary>
    /// Menyiapkan prefab PuzzlePiece: ukuran kotak mengikuti JSON (203x203),
    /// gambar puzzle (anak ke-0) diganti sprite Pelangi/Pecah Pixel dengan
    /// rasio aslinya, gelembung (anak ke-1) ikut seukuran kotak, dan semua
    /// Image dimatikan raycast-nya supaya puzzle tidak menghalangi drag.
    /// PuzzlePiece_PouTap.Awake() sudah menimpa sprite dengan warna
    /// bawaannya sebelum baris ini -- makanya sprite diganti SETELAH itu.
    /// </summary>
    private void PreparePiece(RectTransform root, Sprite sprite)
    {
        root.anchorMin = new Vector2(0.5f, 0.5f);
        root.anchorMax = new Vector2(0.5f, 0.5f);
        root.pivot = new Vector2(0.5f, 0.5f);
        root.sizeDelta = pieceSize;
        root.localScale = Vector3.one;

        if (root.childCount > 0)
        {
            RectTransform puzzleRect = (RectTransform)root.GetChild(0);
            Image puzzleImage = puzzleRect.GetComponent<Image>();

            if (puzzleImage != null)
            {
                puzzleImage.sprite = sprite;
                puzzleImage.preserveAspect = true;
            }

            float aspect = sprite.rect.width / sprite.rect.height;
            float height = pieceSize.y * puzzleHeightFraction;
            puzzleRect.sizeDelta = new Vector2(height * aspect, height);
            puzzleRect.anchoredPosition = Vector2.zero;
        }

        if (root.childCount > 1)
        {
            RectTransform bubbleRect = (RectTransform)root.GetChild(1);
            bubbleRect.sizeDelta = pieceSize;
            bubbleRect.anchoredPosition = Vector2.zero;
        }

        foreach (Image image in root.GetComponentsInChildren<Image>(true))
            image.raycastTarget = false;
    }

    private void UpdateItems(float dt)
    {
        Rect area = areaPuzzleJatuh.rect;
        float bottom = area.yMin - pieceSize.y;

        for (int i = items.Count - 1; i >= 0; i--)
        {
            FallingItem item = items[i];

            if (item.rect == null)
            {
                items.RemoveAt(i);
                continue;
            }

            if (item.caught)
            {
                if (UpdateCaughtAnimation(item, dt))
                {
                    Destroy(item.rect.gameObject);
                    items.RemoveAt(i);
                }

                continue;
            }

            Vector2 pos = item.rect.anchoredPosition;
            pos.y -= item.speed * dt;
            item.rect.anchoredPosition = pos;
            item.rect.Rotate(0f, 0f, item.spin * dt);

            if (item.missed)
            {
                // Lewat mulut nampan tanpa tertangkap: memudar & mengecil
                // sambil terus jatuh (tidak lagi bisa ditangkap).
                item.missTimer += dt;
                float t = Mathf.Clamp01(item.missTimer / missFadeDuration);

                if (item.group != null)
                    item.group.alpha = 1f - t;

                item.rect.localScale = Vector3.one * Mathf.Lerp(1f, 0.7f, t);

                if (t >= 1f)
                {
                    Destroy(item.rect.gameObject);
                    items.RemoveAt(i);
                }

                continue;
            }

            if (IsInsideTray(item))
            {
                item.caught = true;
                item.caughtTimer = 0f;

                // Pindah jadi anak Penangkap (posisi dunia tetap): tampil DI
                // DEPAN Penangkap -- bukan tertutup di belakangnya seperti
                // puzzle yang masih jatuh di Area -- dan ikut bergeser kalau
                // Penangkap digeser saat animasi tertangkap.
                item.rect.SetParent(penangkap, true);
                item.rect.SetAsLastSibling();

                if (item.isGood)
                {
                    // Efek koleksi (glow + debu bintang + komet ke Collected)
                    // memegang puzzle ini sampai selesai; energi baru
                    // bertambah saat komet tiba.
                    if (TryStartCollectFx(item))
                    {
                        items.RemoveAt(i);
                        continue;
                    }

                    OnGoodArrived();
                }
                else
                {
                    OnBadCaught();
                }

                if (state != State.Playing)
                    return;

                continue;
            }

            if (penangkap.InverseTransformPoint(item.rect.position).y < catchTriggerY - missFadeDistance)
            {
                item.missed = true;
                item.missTimer = 0f;
                continue;
            }

            if (pos.y < bottom)
            {
                Destroy(item.rect.gameObject);
                items.RemoveAt(i);
            }
        }
    }

    private bool IsInsideTray(FallingItem item)
    {
        Vector3 local = penangkap.InverseTransformPoint(item.rect.position);

        return local.y <= catchTriggerY &&
               local.y >= catchTriggerY - 90f &&
               Mathf.Abs(local.x - catchCenterX) <= catchHalfWidth;
    }

    /// <summary>Puzzle yang tertangkap mengecil & memudar sebentar di nampan sebelum hilang. True bila selesai.</summary>
    private bool UpdateCaughtAnimation(FallingItem item, float dt)
    {
        const float duration = 0.18f;
        item.caughtTimer += dt;
        float t = Mathf.Clamp01(item.caughtTimer / duration);

        item.rect.localScale = Vector3.one * Mathf.Lerp(1f, 0.3f, t);

        return t >= 1f;
    }

    // ================================================================
    // TANGKAP
    // ================================================================

    private bool TryStartCollectFx(FallingItem item)
    {
        if (collectFx == null || waveEnergy == null)
            return false;

        RectTransform target = waveEnergy.GetCollectTargetRect();

        if (target == null)
            return false;

        collectFx.PlayCollect(item.rect, target, OnGoodArrived);
        return true;
    }

    /// <summary>Dipanggil tepat saat komet tiba di Collected: Wave naik + glow, seperti Tap Pou.</summary>
    private void OnGoodArrived()
    {
        if (waveEnergy == null || state != State.Playing)
            return;

        waveEnergy.AddPercentAndFill(energyPerCatch, waveEnergy.GetCollectGlowDuration());
        waveEnergy.PlayCollectGlow();
    }

    private void OnBadCaught()
    {
        livesLeft = Mathf.Max(0, livesLeft - 1);
        FlashCatcher();

        if (livesLeft <= 0)
            ShowFinalScore();
    }

    private void FlashCatcher()
    {
        if (penangkapImage == null)
            return;

        if (catcherFlash != null)
            StopCoroutine(catcherFlash);

        catcherFlash = StartCoroutine(FlashCatcherRoutine());
    }

    private IEnumerator FlashCatcherRoutine()
    {
        Color red = new Color(1f, 0.25f, 0.25f, catcherBaseColor.a);
        const float half = 0.12f;

        for (int i = 0; i < 2; i++)
        {
            yield return LerpCatcherColor(catcherBaseColor, red, half);
            yield return LerpCatcherColor(red, catcherBaseColor, half);
        }

        penangkapImage.color = catcherBaseColor;
        catcherFlash = null;
    }

    private IEnumerator LerpCatcherColor(Color from, Color to, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            penangkapImage.color = Color.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        penangkapImage.color = to;
    }

    // ================================================================
    // PERTANYAAN (SAMA DENGAN POUTAP)
    // ================================================================

    private void TriggerQuestion()
    {
        state = State.Quiz;

        // Komet yang masih terbang (puzzle ke-6 dst.) dibatalkan; kilatan
        // tiba milik puzzle terakhir dibiarkan selesai.
        if (collectFx != null)
            collectFx.CancelInFlight();

        ClearItems();
        barEnergiRoot.SetActive(false);
        areaPuzzleJatuh.gameObject.SetActive(false);
        penangkap.gameObject.SetActive(false);
        catcherObject.SetActive(false);

        // QuizTataSuryaUI mengaktifkan Soal_UI sendiri lewat ShowNextQuestion.
        quizController.ShowNextQuestion();
    }

    private void HandleAnswerSelected(bool correct)
    {
        if (state != State.Quiz)
            return;

        StartCoroutine(ShowAnswerFeedback(correct));
    }

    private IEnumerator ShowAnswerFeedback(bool correct)
    {
        state = State.Feedback;

        soalUIRoot.SetActive(false);
        quizController.SetChoicesActive(false);

        if (energyGainValue != null)
            energyGainValue.text = correct ? correctEnergyGainText : wrongEnergyGainText;

        if (correct)
        {
            score += scorePerCorrectAnswer;
            UpdateTemporaryScore();
        }

        textRightRoot.SetActive(correct);
        textWrongRoot.SetActive(!correct);

        keteranganCanvasGroup.alpha = 1f;
        keteranganJawabanRoot.SetActive(true);

        yield return new WaitForSeconds(feedbackHoldDuration);

        float elapsed = 0f;

        while (elapsed < feedbackFadeOutDuration)
        {
            elapsed += Time.deltaTime;
            keteranganCanvasGroup.alpha = 1f - Mathf.Clamp01(elapsed / feedbackFadeOutDuration);
            yield return null;
        }

        keteranganCanvasGroup.alpha = 0f;
        keteranganJawabanRoot.SetActive(false);

        if (quizController.QuizCompleted)
            ShowFinalScore();
        else
            SetPlaying();
    }

    private void UpdateTemporaryScore()
    {
        if (nilaiSkorTemporary != null)
            nilaiSkorTemporary.text = score.ToString();
    }

    // ================================================================
    // SKOR AKHIR
    // ================================================================

    private void ShowFinalScore()
    {
        if (state == State.Finished)
            return;

        state = State.Finished;

        if (collectFx != null)
            collectFx.ClearAll();

        ClearItems();

        if (catcherFlash != null)
        {
            StopCoroutine(catcherFlash);
            catcherFlash = null;
        }

        penangkapImage.color = catcherBaseColor;

        barEnergiRoot.SetActive(false);
        areaPuzzleJatuh.gameObject.SetActive(false);
        penangkap.gameObject.SetActive(false);
        catcherObject.SetActive(false);
        soalUIRoot.SetActive(false);
        quizController.SetChoicesActive(false);
        keteranganJawabanRoot.SetActive(false);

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
}
