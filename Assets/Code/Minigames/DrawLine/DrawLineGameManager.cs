using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manager minigame Draw Line ("gambar tinta menuntun Ufo masuk lubang
/// hitam").
///
/// PASANG SCRIPT DI GAMEOBJECT "Draw line" (root semua isi canvas
/// minigame ini). Semua reference diisi MANUAL lewat Inspector/YAML.
///
/// ALUR:
/// 1. Posisi Ufo & Lubang Hitam diacak sekali di awal (RandomizePositions)
///    -- keduanya dijamin berada di area TERBUKA (alpha 0) pada gambar
///    "Batas Tanah", dengan Lubang Hitam selalu lebih rendah dari Ufo
///    (supaya gravitasi memang bisa membawa Ufo turun ke sana) dan jarak
///    yang tidak terlalu dekat (trivial) atau terlalu jauh.
/// 2. User menggambar garis tinta merah bebas (freehand) dengan menyeret
///    jari/mouse di atas area "Batas Tanah" (lihat DrawLineInkCatcher).
///    Tinta terbatas (Sisa Tinta, ditunjukkan lewat gauge melingkar yang
///    mengosong searah jarum jam) -- begitu habis, garis berhenti
///    bertambah panjang sampai user melepas.
/// 3. Saat user melepas jari/klik (EndDraw): Ufo mulai jatuh bebas
///    (gravitasi sederhana, BUKAN physics engine Unity -- disimulasikan
///    manual di RunPhysicsRoutine). Begitu Ufo menyentuh garis tinta yang
///    baru digambar, ia "menempel" dan meluncur mengikuti kemiringan
///    garis itu (percepatan sepanjang garis = komponen gravitasi yang
///    sejajar arah garis, seperti kelereng di atas kawat) sampai ujung
///    garis (lalu jatuh bebas lagi) atau berpindah ke garis lain yang
///    bersambung.
/// 4. Kalau Ufo menyentuh piksel "Batas Tanah" yang alpha-nya BUKAN 0
///    (tanah/tembok padat) SEBELUM sempat masuk radius tarik Lubang
///    Hitam -> GAGAL LANGSUNG, skor 0, Soal_UI tidak pernah muncul.
/// 5. Kalau Ufo masuk radius tarik Lubang Hitam -> Ufo mengecil &
///    terspagetisasi (UfoVisual.PlaySpaghettify), lalu Kotak_Icon,
///    Pensil_Icon, Ulang, Lubang Hitam, Ufo semua disembunyikan, dan
///    Soal_UI (1 soal, dari QuizTataSuryaUI yang sudah ada di scene)
///    ditampilkan.
///    - Jawaban BENAR -> Keterangan Jawaban benar, lalu langsung Skor
///      (Menang, nilai 100).
///    - Jawaban SALAH -> Keterangan Jawaban salah, lalu Kotak_Icon,
///      Pensil_Icon, Ulang, Lubang Hitam dimunculkan lagi, Lubang Hitam
///      "memuntahkan" Ufo (UfoVisual.PlayEjectPop) yang lalu jatuh bebas
///      ke Batas Tanah, baru semuanya disembunyikan dan Skor (Kalah,
///      nilai 0) muncul.
/// 6. Tombol "Ulang" mengulang SATU ronde saat ini dari awal (garis &
///    tinta direset, Ufo kembali ke posisi awal acakannya) TANPA
///    mengacak ulang posisi Ufo/Lubang Hitam (supaya tidak trivial untuk
///    terus mengacak ulang sampai dapat tata letak mudah).
/// </summary>
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Unity 7 siap: statis di sini aman/di-reset sendiri (lihat README)
public class DrawLineGameManager : MonoBehaviour
{
    private enum GameState
    {
        WaitingForDraw,
        Drawing,
        Simulating,
        Finished
    }

    [Header("AREA TANAH (BATAS TANAH)")]
    [Tooltip("RectTransform 'Kotak_Icon' -- wadah BG2 + Batas Tanah. Semua koordinat gameplay (titik garis, posisi Ufo/Lubang Hitam saat simulasi) dihitung RELATIF ke rect ini.")]
    [SerializeField] private RectTransform kotakIcon;

    [Tooltip("GameObject 'Kotak_Icon' (untuk disembunyikan/dimunculkan sebagai satu grup).")]
    [SerializeField] private GameObject kotakIconGroup;

    [Tooltip("GroundAlphaMask pada Image 'Batas Tanah'.")]
    [SerializeField] private GroundAlphaMask groundMask;

    [Header("TINTA / GAMBAR GARIS")]
    [SerializeField] private GameObject pensilIconGroup;

    [Tooltip("Image 'Sisa tinta' -- diubah jadi Filled/Radial360 searah jarum jam lewat kode saat Awake.")]
    [SerializeField] private Image sisaTintaImage;

    [SerializeField] private Color inkLineColor = new Color(0.85f, 0.08f, 0.08f, 1f);
    [Min(1f)] [SerializeField] private float inkLineThickness = 26f;
    [Min(1f)] [SerializeField] private float minPointDistance = 10f;
    [Min(50f)] [SerializeField] private float maxInkLength = 1600f;

    [Header("TOMBOL ULANG")]
    [SerializeField] private GameObject ulangGroup;

    [Header("UFO")]
    [Tooltip("RectTransform instance 'Ufo' yang SUDAH ada di scene (prefab instance) -- UfoVisual diambil lewat GetComponent di Awake, BUKAN diisi manual, karena reference MonoBehaviour hasil hand-authoring YAML pada PrefabInstance stripped object tidak bisa diandalkan (lihat catatan di GetComponent<UfoVisual> di bawah).")]
    [SerializeField] private RectTransform ufoRect;
    private UfoVisual ufoVisual;

    [Header("LUBANG HITAM")]
    [Tooltip("RectTransform instance 'Lubang Hitam' yang SUDAH ada di scene (prefab instance) -- BlackHoleVisual diambil lewat GetComponent di Awake (lihat catatan di ufoRect).")]
    [SerializeField] private RectTransform lubangHitamRect;
    private BlackHoleVisual lubangHitamVisual;

    [Tooltip("Jarak dari pusat Lubang Hitam yang dianggap SUDAH 'tertarik masuk' (memicu spagetisasi). Kecil & tegas -- jarak 'hampir masuk' diatur lewat pullInfluenceRadius/pullStrength di bawah, BUKAN dengan membesarkan radius ini.")]
    [Min(1f)] [SerializeField] private float attractionRadius = 110f;

    [Tooltip("Jarak lebih luas di sekitar Lubang Hitam tempat GAYA TARIKnya mulai membelokkan lintasan Ufo (seperti gravitasi sungguhan) -- di luar radius ini Ufo tidak terpengaruh sama sekali.")]
    [Min(1f)] [SerializeField] private float pullInfluenceRadius = 700f;

    [Tooltip("Kekuatan hisapan/tarikan Lubang Hitam (percepatan, piksel/detik^2) pada jarak PALING DEKAT (tepi attractionRadius) -- makin jauh (mendekati pullInfluenceRadius) makin lemah.")]
    [Min(0f)] [SerializeField] private float pullStrength = 5200f;

    [Header("FISIKA (SIMULASI MANUAL, BUKAN PHYSICS ENGINE)")]
    [Tooltip("Percepatan jatuh, piksel/detik^2.")]
    [Min(1f)] [SerializeField] private float gravity = 900f;

    [Tooltip("Kehalusan animasi kemiringan Ufo mengejar orientasi target (makin besar = makin cepat/kaku menyesuaikan, makin kecil = makin lembut/lamban) -- supaya tidak terlihat kasar/patah-patah saat garis berkelok-kelok tajam.")]
    [Min(0.1f)] [SerializeField] private float rotationSmoothing = 7f;

    [Tooltip("Lebar jendela (px, ke depan & ke belakang di sepanjang garis) untuk merata-ratakan ARAH garis sebagai dasar orientasi Ufo -- makin besar makin mulus (tidak ikut belokan kecil), tapi kurang responsif di belokan tajam.")]
    [Min(10f)] [SerializeField] private float orientationWindow = 110f;

    [Tooltip("Gesekan saat meluncur di garis (per detik) -- supaya Ufo tidak berayun bolak-balik selamanya di cekungan garis, melainkan akhirnya berhenti.")]
    [Min(0f)] [SerializeField] private float slideFriction = 0.25f;

    [Tooltip("Ufo yang diam (tidak ada percepatan berarti) di garis selama ini dianggap 'stuck' dan gagal lebih awal, tanpa harus menunggu physicsTimeoutDuration penuh.")]
    [Min(0.5f)] [SerializeField] private float stuckTimeout = 2.5f;

    [Header("KEHALUSAN GARIS TINTA")]
    [Tooltip("Seberapa kuat posisi pointer dihaluskan saat menggambar (0..1; makin kecil makin halus tapi garis tertinggal makin jauh di belakang jari/mouse).")]
    [Range(0.1f, 1f)] [SerializeField] private float inputSmoothing = 0.45f;

    [Tooltip("Jarak antar titik garis setelah dihaluskan & disebar rata begitu user melepas (px).")]
    [Min(4f)] [SerializeField] private float resampleSpacing = 14f;

    [Tooltip("Batas waktu maksimum (detik) Ufo boleh bergerak/jatuh sebelum otomatis dianggap gagal kalau belum juga tertarik masuk Lubang Hitam -- jaring pengaman supaya tidak macet menunggu lama di layar.")]
    [Min(1f)] [SerializeField] private float physicsTimeoutDuration = 10f;

    [Tooltip("Jeda (detik) antara Ufo menyentuh tanah dan layar Skor gagal muncul -- supaya user sempat sadar bahwa dirinya gagal, bukan langsung berganti layar.")]
    [Min(0f)] [SerializeField] private float groundFailDelay = 2f;

    [Tooltip("Lama animasi Ufo menyesuaikan diri (bergeser & memiring) ke pose pendaratan begitu menyentuh tanah -- supaya kemiringan di tanjakan tidak muncul mendadak.")]
    [Min(0.05f)] [SerializeField] private float landSettleDuration = 0.35f;

    [Header("VALIDASI POSISI ACAK UFO & LUBANG HITAM")]
    [Min(0f)] [SerializeField] private float groundEdgeMargin = 40f;
    [Min(0f)] [SerializeField] private float minSpawnDistance = 500f;
    [Min(0f)] [SerializeField] private float maxSpawnDistance = 1500f;
    [Tooltip("Lubang Hitam wajib lebih rendah dari Ufo minimal sebesar ini (px) -- supaya gravitasi memang bisa membawa Ufo turun ke sana.")]
    [Min(0f)] [SerializeField] private float minVerticalDrop = 150f;
    [Min(1)] [SerializeField] private int spawnMaxAttempts = 300;

    [Header("QUIZ (SOAL_UI SUDAH ADA DI SCENE)")]
    [SerializeField] private GameObject soalUIRoot;
    [SerializeField] private QuizTataSuryaUI quizController;

    [Header("KETERANGAN JAWABAN")]
    [SerializeField] private GameObject keteranganJawabanRoot;
    [Tooltip("GameObject 'Text Right' (punya UniversalUIAnimator).")]
    [SerializeField] private GameObject textRightRoot;
    [Tooltip("GameObject 'Text Wrong' (punya UniversalUIAnimator).")]
    [SerializeField] private GameObject textWrongRoot;
    [Tooltip("TMP_Text 'energygain_value' yang menampilkan keterangan perolehan skor.")]
    [SerializeField] private TMP_Text energyGainValueText;
    [SerializeField] private string correctScoreGainText = "Perolehan Skor +100";
    [SerializeField] private string wrongScoreGainText = "Perolehan Skor +0";
    [Min(0f)] [SerializeField] private float feedbackHoldDuration = 1.5f;
    [Min(0.01f)] [SerializeField] private float feedbackFadeOutDuration = 0.5f;

    [Header("SKOR AKHIR")]
    [SerializeField] private GameObject skorRoot;
    [SerializeField] private TMP_Text nilaiSkorFinal;
    [SerializeField] private GameObject menangRoot;
    [SerializeField] private GameObject kalahRoot;
    [SerializeField] private SkorAnimationController skorAnimationController;

    private GameState state = GameState.WaitingForDraw;

    private readonly List<Vector2> drawnPoints = new List<Vector2>();
    private readonly List<RectTransform> dotPool = new List<RectTransform>();
    private readonly List<RectTransform> segmentPool = new List<RectTransform>();
    private RectTransform inkLineContainer;
    private float inkUsed;

    private Vector2 ufoStartP;
    private Vector2 lubangHitamP;
    private float groundLowerBound;
    private float lineRestOffset;
    private float ufoHalfHeight;
    private float visualRotationAngle;
    private Vector2[] ufoProbes;

    // Keadaan jatuhnya garis -- field (bukan variabel lokal) supaya garis
    // TETAP bisa melanjutkan jatuh sampai mendarat walau simulasi Ufo
    // sudah berakhir lebih dulu (lihat LineFallRoutine).
    private List<Vector2> lineBase = new List<Vector2>();
    private float lineDrop;
    private float lineFallen;
    private float lineFallVel;
    private Vector2 smoothedPointer;
    private bool inkBlockedByGround;
    private CanvasGroup keteranganJawabanCanvasGroup;

    private static Sprite lineDotSpriteCache;

    private void Awake()
    {
        ufoVisual = ufoRect.GetComponent<UfoVisual>();
        lubangHitamVisual = lubangHitamRect.GetComponent<BlackHoleVisual>();

        keteranganJawabanCanvasGroup = keteranganJawabanRoot.GetComponent<CanvasGroup>();

        if (keteranganJawabanCanvasGroup == null)
            keteranganJawabanCanvasGroup = keteranganJawabanRoot.AddComponent<CanvasGroup>();

        groundLowerBound = kotakIcon.rect.yMin - 60f;

        // Supaya Ufo terlihat BERTUMPU DI ATAS garis (seolah jatuh dan
        // mendarat), bukan melayang dengan garis menembus tengah
        // badannya -- posisi visual saat meluncur di garis digeser tegak
        // lurus arah garis sejauh ini (lihat ComputeVisualPosition).
        lineRestOffset = ufoRect.sizeDelta.y * 0.5f + inkLineThickness * 0.5f;
        ufoHalfHeight = ufoRect.sizeDelta.y * 0.5f;

        // Titik uji tabrakan tanah di sepanjang bagian bawah badan Ufo
        // (relatif ke titik tengahnya, posisi tegak) -- lihat UfoTouchesGround.
        float ufoW = ufoRect.sizeDelta.x;
        ufoProbes = new[]
        {
            new Vector2(0f, -ufoHalfHeight),
            new Vector2(-0.30f * ufoW, -0.85f * ufoHalfHeight),
            new Vector2(0.30f * ufoW, -0.85f * ufoHalfHeight),
            new Vector2(-0.44f * ufoW, -0.10f * ufoHalfHeight),
            new Vector2(0.44f * ufoW, -0.10f * ufoHalfHeight)
        };

        sisaTintaImage.type = Image.Type.Filled;
        sisaTintaImage.fillMethod = Image.FillMethod.Radial360;
        sisaTintaImage.fillOrigin = (int)Image.Origin360.Top;
        sisaTintaImage.fillClockwise = true;
        sisaTintaImage.fillAmount = 1f;

        BuildInkLineContainer();
        BuildInkCatcher();
        SetupUlangButton();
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
        keteranganJawabanCanvasGroup.alpha = 0f;
        skorRoot.SetActive(false);

        RandomizePositions();
        ufoVisual.ResetVisual();
        lubangHitamVisual.ResetVisual();
    }

    // ================================================================
    // RUANG KOORDINAT
    // Semua logika gameplay (titik garis, posisi Ufo/Lubang Hitam saat
    // disimulasikan, sampling alpha tanah) memakai ruang lokal
    // "kotakIcon" (SAMA PERSIS dengan ruang lokal "Batas Tanah", karena
    // keduanya anchoredPosition/sizeDelta identik) -- disebut "ruang
    // puzzle" di sini. Ufo/Lubang Hitam sendiri child dari "Draw line"
    // (root), jadi anchoredPosition asli mereka perlu dikonversi.
    // ================================================================

    private Vector2 ToPuzzleSpace(Vector2 rootSpace) => rootSpace - kotakIcon.anchoredPosition;

    private Vector2 ToRootSpace(Vector2 puzzleSpace) => puzzleSpace + kotakIcon.anchoredPosition;

    // ================================================================
    // POSISI ACAK UFO & LUBANG HITAM
    // ================================================================

    private void RandomizePositions()
    {
        Rect area = kotakIcon.rect;
        float ufoRadius = Mathf.Max(ufoRect.sizeDelta.x, ufoRect.sizeDelta.y) * 0.5f;
        float holeRadius = Mathf.Max(lubangHitamRect.sizeDelta.x, lubangHitamRect.sizeDelta.y) * 0.5f;

        bool found = TryFindPair(area, ufoRadius, holeRadius, true, out Vector2 bestUfo, out Vector2 bestHole);

        if (!found)
            found = TryFindPair(area, ufoRadius, holeRadius, false, out bestUfo, out bestHole);

        if (!found)
        {
            bestUfo = new Vector2(area.center.x, area.yMax - ufoRadius - groundEdgeMargin);
            bestHole = new Vector2(area.center.x, area.yMin + holeRadius + groundEdgeMargin);
        }

        ufoStartP = bestUfo;
        lubangHitamP = bestHole;

        ufoRect.anchoredPosition = ToRootSpace(ufoStartP);
        lubangHitamRect.anchoredPosition = ToRootSpace(lubangHitamP);
    }

    private bool TryFindPair(Rect area, float ufoRadius, float holeRadius, bool enforceDistanceRange, out Vector2 ufoPoint, out Vector2 holePoint)
    {
        for (int attempt = 0; attempt < spawnMaxAttempts; attempt++)
        {
            Vector2 candidateUfo = RandomOpenPoint(area, ufoRadius);
            Vector2 candidateHole = RandomOpenPoint(area, holeRadius);

            if (float.IsInfinity(candidateUfo.x) || float.IsInfinity(candidateHole.x))
                continue;

            if (candidateHole.y > candidateUfo.y - minVerticalDrop)
                continue;

            if (enforceDistanceRange)
            {
                float dist = Vector2.Distance(candidateUfo, candidateHole);

                if (dist < minSpawnDistance || dist > maxSpawnDistance)
                    continue;
            }

            ufoPoint = candidateUfo;
            holePoint = candidateHole;
            return true;
        }

        ufoPoint = Vector2.zero;
        holePoint = Vector2.zero;
        return false;
    }

    private Vector2 RandomOpenPoint(Rect area, float ownRadius)
    {
        for (int i = 0; i < 40; i++)
        {
            float x = UnityEngine.Random.Range(area.xMin + ownRadius + groundEdgeMargin, area.xMax - ownRadius - groundEdgeMargin);
            float y = UnityEngine.Random.Range(area.yMin + ownRadius + groundEdgeMargin, area.yMax - ownRadius - groundEdgeMargin);
            Vector2 candidate = new Vector2(x, y);

            if (IsAreaOpen(candidate, ownRadius))
                return candidate;
        }

        return new Vector2(float.PositiveInfinity, float.PositiveInfinity);
    }

    private bool IsAreaOpen(Vector2 center, float radius)
    {
        if (groundMask.IsGround(center))
            return false;

        const int samples = 8;

        for (int i = 0; i < samples; i++)
        {
            float angle = (i / (float)samples) * Mathf.PI * 2f;
            Vector2 point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;

            if (groundMask.IsGround(point))
                return false;
        }

        return true;
    }

    // ================================================================
    // INPUT GAMBAR TINTA (dipanggil DrawLineInkCatcher)
    // ================================================================

    public void BeginDraw(Vector2 localPoint)
    {
        if (state != GameState.WaitingForDraw)
            return;

        // Tinta tidak bisa diletakkan DI ATAS tanah padat (alpha != 0).
        if (groundMask.IsGround(localPoint))
            return;

        state = GameState.Drawing;
        ClearLine();
        inkUsed = 0f;
        inkBlockedByGround = false;
        UpdateInkGauge();

        smoothedPointer = localPoint;
        drawnPoints.Add(localPoint);
        RectTransform dot = EnsureDot(0);
        dot.anchoredPosition = localPoint;
    }

    public void ContinueDraw(Vector2 rawPoint)
    {
        if (state != GameState.Drawing || inkBlockedByGround)
            return;

        if (inkUsed >= maxInkLength)
            return;

        // Filter halus posisi pointer (low-pass) supaya getaran kecil
        // tangan/mouse tidak berubah jadi garis bergerigi ("tremor").
        smoothedPointer = Vector2.Lerp(smoothedPointer, rawPoint, inputSmoothing);
        Vector2 localPoint = smoothedPointer;

        Vector2 last = drawnPoints[drawnPoints.Count - 1];
        float distance = Vector2.Distance(last, localPoint);

        if (distance < minPointDistance)
            return;

        Vector2 direction = (localPoint - last) / distance;

        // Telusuri segmen baru langkah demi langkah -- begitu menyentuh
        // tanah, garis berhenti tepat sebelum tanah itu dan tidak bisa
        // diperpanjang lagi sampai user melepas (tinta tidak bisa
        // menembus/menempel di tanah padat).
        const float probeStep = 4f;
        int probeCount = Mathf.CeilToInt(distance / probeStep);

        for (int i = 1; i <= probeCount; i++)
        {
            float d = Mathf.Min(i * probeStep, distance);

            if (groundMask.IsGround(last + direction * d))
            {
                distance = Mathf.Max(0f, d - probeStep);
                localPoint = last + direction * distance;
                inkBlockedByGround = true;
                break;
            }
        }

        if (distance < 1f)
            return;

        float remaining = maxInkLength - inkUsed;

        if (distance > remaining)
        {
            distance = remaining;
            localPoint = last + direction * distance;
        }

        int newIndex = drawnPoints.Count;
        drawnPoints.Add(localPoint);
        inkUsed += distance;
        UpdateInkGauge();

        RectTransform dot = EnsureDot(newIndex);
        dot.anchoredPosition = localPoint;

        RectTransform segment = EnsureSegment(newIndex - 1);
        PositionSegment(segment, last, localPoint);
    }

    public void EndDraw()
    {
        if (state != GameState.Drawing)
            return;

        state = GameState.Simulating;
        SmoothDrawnPath();

        // Garis jatuh di coroutine-nya SENDIRI (tidak bergantung pada
        // simulasi Ufo) supaya jatuhnya tidak pernah terhenti/tersendat
        // ketika Ufo sedang di tengah animasi mendarat atau sudah selesai.
        lineBase = new List<Vector2>(drawnPoints);
        lineDrop = ComputeLineDropDistance(lineBase);
        lineFallen = 0f;
        lineFallVel = 0f;

        StartCoroutine(LineFallRoutine());
        StartCoroutine(RunPhysicsRoutine());
    }

    private void UpdateInkGauge()
    {
        sisaTintaImage.fillAmount = Mathf.Clamp01(1f - inkUsed / maxInkLength);
    }

    /// <summary>
    /// Menghaluskan jalur garis yang baru selesai digambar (sudut-sudut
    /// digerus 2x lalu titik disebar rata jaraknya) -- garis freehand
    /// mentah punya banyak belokan kecil acak yang membuat Ufo yang
    /// meluncur di atasnya bergoyang kasar; jalur yang sudah halus
    /// membuat luncuran & kemiringan Ufo mulus.
    /// </summary>
    private void SmoothDrawnPath()
    {
        if (drawnPoints.Count < 3)
            return;

        List<Vector2> pts = new List<Vector2>(drawnPoints);

        for (int iteration = 0; iteration < 2; iteration++)
        {
            List<Vector2> next = new List<Vector2>(pts.Count * 2);
            next.Add(pts[0]);

            for (int i = 0; i < pts.Count - 1; i++)
            {
                next.Add(Vector2.Lerp(pts[i], pts[i + 1], 0.25f));
                next.Add(Vector2.Lerp(pts[i], pts[i + 1], 0.75f));
            }

            next.Add(pts[pts.Count - 1]);
            pts = next;
        }

        List<Vector2> resampled = new List<Vector2>();
        resampled.Add(pts[0]);

        float accumulated = 0f;
        Vector2 lastEmitted = pts[0];

        for (int i = 1; i < pts.Count; i++)
        {
            Vector2 current = pts[i];
            float d = Vector2.Distance(lastEmitted, current);

            while (accumulated + d >= resampleSpacing && d > 0.0001f)
            {
                float t = (resampleSpacing - accumulated) / d;
                lastEmitted = Vector2.Lerp(lastEmitted, current, t);
                resampled.Add(lastEmitted);
                d = Vector2.Distance(lastEmitted, current);
                accumulated = 0f;
            }

            accumulated += d;
            lastEmitted = current;
        }

        Vector2 finalPoint = pts[pts.Count - 1];

        if (Vector2.Distance(resampled[resampled.Count - 1], finalPoint) > 2f)
            resampled.Add(finalPoint);

        // Beberapa putaran perataan 3-titik (ujung awal & akhir dikunci)
        // untuk membuang sisa getaran frekuensi tinggi yang tidak hilang
        // hanya oleh penggerusan sudut.
        for (int pass = 0; pass < 4; pass++)
        {
            Vector2[] copy = resampled.ToArray();

            for (int i = 1; i < copy.Length - 1; i++)
                resampled[i] = 0.25f * copy[i - 1] + 0.5f * copy[i] + 0.25f * copy[i + 1];
        }

        resampled.RemoveAll(p => groundMask.IsGround(p));

        if (resampled.Count < 2)
            return;

        HideAllLineVisuals();
        drawnPoints.Clear();
        drawnPoints.AddRange(resampled);
        RefreshAllLineVisuals();
    }

    private void HideAllLineVisuals()
    {
        foreach (RectTransform dot in dotPool)
            dot.gameObject.SetActive(false);

        foreach (RectTransform segment in segmentPool)
            segment.gameObject.SetActive(false);
    }

    // ================================================================
    // GARIS TINTA JATUH (gravitasi) SAMPAI TERTAHAN TANAH -- berjalan
    // SERENTAK dengan Ufo di dalam RunPhysicsRoutine (bukan menunggu
    // garis selesai jatuh dulu baru Ufo mulai jatuh). Seluruh bentuk
    // garis turun bersama sebagai satu kesatuan kaku sampai titik MANA
    // PUN di sepanjang garis pertama kali menyentuh piksel "Batas Tanah"
    // beralpha bukan 0 -- persis batas yang sama dipakai Ufo.
    // ================================================================

    /// <summary>Jarak turun (px) yang bisa ditempuh garis sebelum bagian mana pun menyentuh tanah -- titik yang sudah di dalam tanah tidak dihitung supaya tidak "mengunci" seluruh garis di tempat.</summary>
    private float ComputeLineDropDistance(List<Vector2> points)
    {
        float drop = float.MaxValue;
        bool anyAirPoint = false;

        foreach (Vector2 point in points)
        {
            if (groundMask.IsGround(point))
                continue;

            anyAirPoint = true;
            float maxFall = Mathf.Max(0f, point.y - groundLowerBound);
            drop = Mathf.Min(drop, DistanceToGroundBelow(point, maxFall));
        }

        return anyAirPoint ? Mathf.Max(0f, drop) : 0f;
    }

    /// <summary>Jarak turun (px) dari 'point' sampai piksel udara TERAKHIR sebelum piksel Batas Tanah beralpha bukan 0 (titik jatuh berhenti tepat di atas tanah, bukan di dalamnya), dibatasi 'maxDistance'.</summary>
    private float DistanceToGroundBelow(Vector2 point, float maxDistance)
    {
        const float coarseStep = 4f;
        float lastAir = 0f;
        float travelled = coarseStep;

        while (travelled <= maxDistance + coarseStep)
        {
            float clamped = Mathf.Min(travelled, maxDistance);

            if (groundMask.IsGround(new Vector2(point.x, point.y - clamped)))
            {
                for (float t = lastAir + 1f; t <= clamped; t += 1f)
                {
                    if (groundMask.IsGround(new Vector2(point.x, point.y - t)))
                        return Mathf.Max(0f, t - 1f);
                }

                return lastAir;
            }

            lastAir = clamped;

            if (clamped >= maxDistance)
                break;

            travelled += coarseStep;
        }

        return maxDistance;
    }

    private void RefreshAllLineVisuals()
    {
        for (int i = 0; i < drawnPoints.Count; i++)
            EnsureDot(i).anchoredPosition = drawnPoints[i];

        for (int i = 0; i < drawnPoints.Count - 1; i++)
            PositionSegment(EnsureSegment(i), drawnPoints[i], drawnPoints[i + 1]);
    }

    private static float[] BuildCumulativeLengths(List<Vector2> points)
    {
        float[] cum = new float[points.Count];

        for (int i = 1; i < points.Count; i++)
            cum[i] = cum[i - 1] + Vector2.Distance(points[i - 1], points[i]);

        return cum;
    }

    /// <summary>Titik pada garis (posisi terkini, ikut bergeser saat garis jatuh) pada jarak busur 's' dari awal.</summary>
    private Vector2 PointAtArc(float s, float[] cum)
    {
        int last = cum.Length - 1;

        if (last <= 0)
            return drawnPoints[0];

        s = Mathf.Clamp(s, 0f, cum[last]);

        int i = 0;

        while (i < last - 1 && cum[i + 1] < s)
            i++;

        float segLen = cum[i + 1] - cum[i];
        float t = segLen > 0.0001f ? (s - cum[i]) / segLen : 0f;

        return Vector2.Lerp(drawnPoints[i], drawnPoints[i + 1], t);
    }

    /// <summary>Arah garis DIRATA-RATAKAN pada jendela +-orientationWindow px di sekitar posisi Ufo (bukan arah 1 segmen kecil) -- dasar orientasi Ufo yang mulus.</summary>
    private Vector2 SmoothedTangentAt(float arc, float[] cum, Vector2 fallbackDir)
    {
        float total = cum[cum.Length - 1];
        Vector2 p1 = PointAtArc(Mathf.Clamp(arc - orientationWindow, 0f, total), cum);
        Vector2 p2 = PointAtArc(Mathf.Clamp(arc + orientationWindow, 0f, total), cum);
        Vector2 t = p2 - p1;

        return t.sqrMagnitude > 1f ? t.normalized : fallbackDir;
    }

    private static float NormalToAngle(Vector2 normal)
    {
        return Mathf.Atan2(-normal.x, normal.y) * Mathf.Rad2Deg;
    }

    /// <summary>
    /// True kalau salah satu titik uji di sepanjang bagian bawah badan Ufo
    /// (pada posisi 'center' & sudut 'angleDeg') menyentuh tanah padat --
    /// dipakai supaya Ufo terhenti begitu BADANNYA menyentuh tanah (bukan
    /// baru saat titik tengahnya sudah terbenam setengah badan) dan supaya
    /// Ufo yang meluncur di garis di dekat tanah tidak dianggap "kena
    /// tanah" hanya karena titik kontak garisnya menempel tanah.
    /// </summary>
    private bool UfoTouchesGround(Vector2 center, float angleDeg)
    {
        Quaternion rotation = Quaternion.Euler(0f, 0f, angleDeg);

        for (int i = 0; i < ufoProbes.Length; i++)
        {
            Vector2 point = center + (Vector2)(rotation * ufoProbes[i]);

            if (groundMask.IsGround(point))
                return true;
        }

        return false;
    }

    // ================================================================
    // SIMULASI FISIKA UFO (manual, bukan physics engine Unity)
    // ================================================================

    private IEnumerator RunPhysicsRoutine()
    {
        Vector2 pos = ToPuzzleSpace(ufoRect.anchoredPosition);
        Vector2 previousPos = pos;
        Vector2 vel = Vector2.zero;
        bool onLine = false;
        int segmentIndex = -1;
        float slideSpeed = 0f;
        visualRotationAngle = 0f;

        // Jaring pengaman: kalau dalam durasi ini Ufo belum juga tertarik
        // masuk Lubang Hitam, paksa dianggap gagal supaya user tidak
        // menunggu lama tanpa kepastian.
        float physicsTimer = 0f;

        // Ufo yang benar-benar diam di garis (tidak ada percepatan
        // berarti, mis. garis mendatar) tidak akan pernah sampai ke
        // Lubang Hitam -- dianggap "stuck" dan gagal lebih awal.
        float stuckTimer = 0f;

        // Sisi "atas" Ufo saat ini (dipakai untuk offset & rotasi visual),
        // DIPERTAHANKAN ANTAR FRAME supaya tidak melompat 180 derajat.
        Vector2 currentNormal = Vector2.up;

        // Jeda bebas-tabrakan sesaat setelah lepas dari garis, supaya tidak
        // langsung "tertangkap" balik ke garis yang sama tiap frame.
        float leaveLineGraceTimer = 0f;
        const float LeaveLineGraceDuration = 0.12f;

        // Ambang komponen-Y sisi "atas" permukaan (0 = tegak lurus, 1 =
        // datar): di bawah DetachNormalY Ufo lepas dari garis (terlalu
        // curam/menggantung); baru bisa mendarat lagi di permukaan yang
        // minimal SnapNormalY.
        const float DetachNormalY = 0.10f;
        const float SnapNormalY = 0.30f;

        // Garis jatuh SERENTAK dengan Ufo lewat LineFallRoutine (coroutine
        // terpisah); di sini hanya diikuti pergeserannya.
        float lineFallenApplied = 0f;
        float[] cumLen = BuildCumulativeLengths(lineBase);

        while (true)
        {
            float dt = Time.deltaTime;
            previousPos = pos;
            physicsTimer += dt;

            if (physicsTimer >= physicsTimeoutDuration)
            {
                ApplyUfoTransform(pos, onLine, currentNormal);
                yield return StartCoroutine(HandleMissedRoutine());
                yield break;
            }

            // Ufo yang sedang menempel garis ikut turun bersama garisnya.
            if (lineFallen > lineFallenApplied)
            {
                if (onLine)
                    pos.y -= lineFallen - lineFallenApplied;

                lineFallenApplied = lineFallen;
            }

            // Garis adalah LANTAI (Ufo hanya bisa bertumpu di sisi atasnya),
            // bukan rel yang bisa diikuti ke mana pun: begitu permukaan di
            // bawah Ufo terlalu curam atau malah menggantung (sisi "atas"-nya
            // sudah menghadap ke samping/bawah, mis. bagian atas-dalam
            // lingkaran/pita), Ufo lepas dari garis dan jatuh bebas --
            // jadi bentuk seperti pita/loop MENAHAN Ufo (kembali meluncur
            // turun ke cekungan di bawahnya), bukan dilalui berputar.
            if (onLine && segmentIndex >= 0 && segmentIndex < drawnPoints.Count - 1)
            {
                Vector2 segDirNow = (drawnPoints[segmentIndex + 1] - drawnPoints[segmentIndex]).normalized;
                Vector2 rawNormal = ResolveContinuousNormal(segDirNow, currentNormal);

                if (rawNormal.y < DetachNormalY)
                {
                    pos += currentNormal * lineRestOffset;
                    vel = segDirNow * slideSpeed;
                    onLine = false;
                    leaveLineGraceTimer = LeaveLineGraceDuration;
                }
            }

            if (onLine && segmentIndex >= 0 && segmentIndex < drawnPoints.Count - 1)
            {
                Vector2 a = drawnPoints[segmentIndex];
                Vector2 b = drawnPoints[segmentIndex + 1];
                Vector2 dir = (b - a).normalized;
                float segLength = Vector2.Distance(a, b);

                float arc = cumLen[segmentIndex] + Mathf.Clamp(Vector2.Dot(pos - a, dir), 0f, segLength);
                currentNormal = ResolveContinuousNormal(SmoothedTangentAt(arc, cumLen, dir), currentNormal);

                float tangentialAccel = Vector2.Dot(new Vector2(0f, -gravity), dir);
                slideSpeed += tangentialAccel * dt;
                slideSpeed *= Mathf.Max(0f, 1f - slideFriction * dt);

                if (Mathf.Abs(slideSpeed) < 6f && Mathf.Abs(tangentialAccel) < 40f && lineFallen >= lineDrop)
                    stuckTimer += dt;
                else
                    stuckTimer = 0f;

                if (stuckTimer >= stuckTimeout)
                {
                    ApplyUfoTransform(pos, true, currentNormal);
                    yield return StartCoroutine(HandleMissedRoutine());
                    yield break;
                }

                float travelled = Vector2.Dot(pos - a, dir) + slideSpeed * dt;

                if (travelled >= segLength)
                {
                    float overshoot = travelled - segLength;
                    segmentIndex++;

                    if (segmentIndex >= drawnPoints.Count - 1)
                    {
                        // Lepas dari ujung garis: mulai jatuh bebas dari
                        // posisi TAMPILAN Ufo (di atas garis), bukan titik
                        // kontak di garis -- kalau tidak, Ufo terlihat
                        // "menyentak" turun sebesar lineRestOffset.
                        pos = b + currentNormal * lineRestOffset;
                        vel = dir * slideSpeed;
                        onLine = false;
                        leaveLineGraceTimer = LeaveLineGraceDuration;
                    }
                    else
                    {
                        Vector2 newA = drawnPoints[segmentIndex];
                        Vector2 newDir = (drawnPoints[segmentIndex + 1] - newA).normalized;
                        slideSpeed = Vector2.Dot(dir * slideSpeed, newDir);
                        pos = newA + newDir * Mathf.Max(0f, overshoot);
                    }
                }
                else if (travelled <= 0f)
                {
                    float overshoot = -travelled;
                    segmentIndex--;

                    if (segmentIndex < 0)
                    {
                        pos = a + currentNormal * lineRestOffset;
                        vel = dir * slideSpeed;
                        onLine = false;
                        leaveLineGraceTimer = LeaveLineGraceDuration;
                    }
                    else
                    {
                        Vector2 newA = drawnPoints[segmentIndex];
                        Vector2 newB = drawnPoints[segmentIndex + 1];
                        Vector2 newDir = (newB - newA).normalized;
                        slideSpeed = Vector2.Dot(dir * slideSpeed, newDir);
                        pos = newB - newDir * Mathf.Max(0f, overshoot);
                    }
                }
                else
                {
                    pos = a + dir * travelled;
                }
            }
            else
            {
                onLine = false;
                stuckTimer = 0f;
                vel.y -= gravity * dt;

                // Gaya tarik/hisap Lubang Hitam -- gravitasi TAMBAHAN yang
                // membelokkan lintasan Ufo saat berada di dalam
                // pullInfluenceRadius, makin kuat makin dekat.
                float distNow = Vector2.Distance(pos, lubangHitamP);

                if (distNow > 0.001f && distNow <= pullInfluenceRadius)
                {
                    float t = Mathf.Clamp01(1f - distNow / pullInfluenceRadius);
                    float pullAccel = pullStrength * t * t;
                    Vector2 towardHole = (lubangHitamP - pos) / distNow;
                    vel += towardHole * pullAccel * dt;
                }

                pos += vel * dt;

                if (leaveLineGraceTimer > 0f)
                {
                    leaveLineGraceTimer -= dt;
                }
                else
                {
                    // Ufo mendarat di garis HANYA dari sisi atasnya (garis
                    // berperan seperti lantai) dan begitu badannya
                    // (lineRestOffset dari garis) menyentuhnya -- supaya
                    // lompatan ke posisi tampilan di atas garis halus, dan
                    // Ufo yang kebetulan ada di BAWAH garis tidak tiba-tiba
                    // "teleport" menembus ke atasnya.
                    int bestSegment = -1;
                    float bestDistance = float.MaxValue;
                    Vector2 bestClosest = Vector2.zero;

                    for (int i = 0; i < drawnPoints.Count - 1; i++)
                    {
                        Vector2 a = drawnPoints[i];
                        Vector2 b = drawnPoints[i + 1];
                        float d = DistancePointToSegment(pos, a, b, out Vector2 closest);

                        if (d > lineRestOffset || d >= bestDistance)
                            continue;

                        Vector2 segDir = (b - a).normalized;
                        Vector2 upSide = ResolveContinuousNormal(segDir, Vector2.up);

                        // Hanya permukaan yang cukup "datar" yang bisa dipijak
                        // (lebih tinggi dari ambang lepas supaya tidak
                        // menempel-lepas bergantian di batas kemiringan).
                        if (upSide.y < SnapNormalY)
                            continue;

                        if (Vector2.Dot(pos - closest, upSide) < -2f)
                            continue;

                        bestSegment = i;
                        bestDistance = d;
                        bestClosest = closest;
                    }

                    if (bestSegment >= 0)
                    {
                        Vector2 a = drawnPoints[bestSegment];
                        Vector2 b = drawnPoints[bestSegment + 1];
                        Vector2 dir = (b - a).normalized;

                        pos = bestClosest;
                        slideSpeed = Vector2.Dot(vel, dir);
                        segmentIndex = bestSegment;
                        onLine = true;

                        // Kontak BARU -- mulai lagi dari referensi "atas dunia".
                        currentNormal = ResolveContinuousNormal(dir, Vector2.up);
                    }
                }
            }

            Vector2 poseCenter = pos;
            float poseAngle = 0f;

            if (onLine && currentNormal.sqrMagnitude > 0.0001f)
            {
                poseCenter = pos + currentNormal * lineRestOffset;
                poseAngle = NormalToAngle(currentNormal);
            }

            // Jarak ke Lubang Hitam & pengecekan tanah memakai posisi
            // TAMPILAN Ufo (yang terlihat mata), bukan titik kontak mentah
            // di garis.
            float distToHole = Vector2.Distance(poseCenter, lubangHitamP);

            if (distToHole <= attractionRadius)
            {
                ApplyUfoTransform(pos, onLine, currentNormal);
                yield return StartCoroutine(HandleCapturedRoutine(pos));
                yield break;
            }

            if (UfoTouchesGround(poseCenter, poseAngle) || poseCenter.y < groundLowerBound)
            {
                float settleTime = 0f;

                if (onLine)
                {
                    ApplyUfoTransform(pos, true, currentNormal);
                }
                else
                {
                    Vector2 landedPos = ResolveGroundLanding(previousPos, pos, out float landedAngle);
                    yield return StartCoroutine(SettleUfoPoseRoutine(landedPos, landedAngle));
                    settleTime = landSettleDuration;
                }

                yield return StartCoroutine(HandleMissedRoutine(Mathf.Max(0f, groundFailDelay - settleTime)));
                yield break;
            }

            ApplyUfoTransform(pos, onLine, currentNormal);
            yield return null;
        }
    }

    /// <summary>
    /// Sisi "atas" Ufo yang BARU untuk arah 'dir', dipilih supaya
    /// SEMIRIP MUNGKIN dengan 'previousNormal' (bukan selalu dibandingkan
    /// ke arah dunia tetap) -- mencegah lompatan orientasi 180 derajat.
    /// </summary>
    private static Vector2 ResolveContinuousNormal(Vector2 dir, Vector2 previousNormal)
    {
        Vector2 candidateA = new Vector2(-dir.y, dir.x);
        Vector2 candidateB = -candidateA;

        return Vector2.Dot(candidateA, previousNormal) >= Vector2.Dot(candidateB, previousNormal)
            ? candidateA
            : candidateB;
    }

    /// <summary>
    /// Pose pendaratan Ufo di tanah yang PRESISI dan TIDAK PERNAH
    /// menembus tanah: dari 'previousPos' (dijamin aman) ditelusuri
    /// lintasan gerak sampai pose TERAKHIR yang seluruh titik ujinya
    /// masih di udara. Di area tanjakan miring (mis. ramp diagonal),
    /// Ufo juga dimiringkan tegak lurus kemiringan tanah setempat dan
    /// digeser sampai benar-benar bebas dari tanah.
    /// </summary>
    private Vector2 ResolveGroundLanding(Vector2 previousPos, Vector2 currentPos, out float landedAngle)
    {
        float travelDistance = Vector2.Distance(previousPos, currentPos);
        int steps = Mathf.Clamp(Mathf.CeilToInt(travelDistance / 1.5f), 1, 600);

        Vector2 safe = previousPos;
        bool hit = false;

        for (int i = 1; i <= steps; i++)
        {
            Vector2 sample = Vector2.Lerp(previousPos, currentPos, i / (float)steps);

            if (UfoTouchesGround(sample, 0f))
            {
                hit = true;
                break;
            }

            safe = sample;
        }

        if (!hit)
            safe = currentPos;

        landedAngle = 0f;

        const float slopeSampleOffset = 45f;
        float footY = safe.y - ufoHalfHeight;
        float centerSurfaceY = FindGroundSurfaceY(safe.x, footY);
        float leftSurfaceY = FindGroundSurfaceY(safe.x - slopeSampleOffset, footY);
        float rightSurfaceY = FindGroundSurfaceY(safe.x + slopeSampleOffset, footY);

        float run = 2f * slopeSampleOffset;
        float rise = rightSurfaceY - leftSurfaceY;

        // Kemiringan wajar (~6 s/d ~65 derajat) -> tanjakan/turunan;
        // lebih curam = dinding/tepi notch, lebih landai = tanah datar:
        // keduanya cukup berdiri tegak di pose aman 'safe'.
        if (Mathf.Abs(rise) > run * 0.1f && Mathf.Abs(rise) < run * 2.1f)
        {
            Vector2 slopeDir = new Vector2(run, rise).normalized;
            Vector2 normal = new Vector2(-slopeDir.y, slopeDir.x);

            if (Vector2.Dot(normal, Vector2.up) < 0f)
                normal = -normal;

            float angle = NormalToAngle(normal);
            Vector2 candidate = new Vector2(safe.x, centerSurfaceY) + normal * ufoHalfHeight;

            for (int k = 0; k < 150 && UfoTouchesGround(candidate, angle); k++)
                candidate += normal;

            landedAngle = angle;
            return ClampInsideGround(candidate);
        }

        return ClampInsideGround(safe);
    }

    /// <summary>Permukaan Batas Tanah (Y) tepat di kolom 'x', dicari mulai dari sekitar 'nearY' (naik dulu ke area aman, lalu turun sampai piksel tanah pertama, lalu diperhalus).</summary>
    private float FindGroundSurfaceY(float x, float nearY)
    {
        Rect area = kotakIcon.rect;
        const float coarseStep = 4f;
        float y = Mathf.Min(nearY + 150f, area.yMax);

        while (y > area.yMin)
        {
            if (groundMask.IsGround(new Vector2(x, y)))
            {
                for (int i = 0; i < 20; i++)
                {
                    float refineY = y + i * 1f;

                    if (!groundMask.IsGround(new Vector2(x, refineY)))
                        return refineY;
                }

                return y;
            }

            y -= coarseStep;
        }

        return area.yMin;
    }

    /// <summary>
    /// Menempatkan Ufo secara VISUAL. Saat meluncur di garis (onLine),
    /// posisi digeser tegak lurus garis (ke sisi "atas", 'normal') sejauh
    /// lineRestOffset supaya badan Ufo terlihat BERTUMPU DI ATAS garis
    /// (seperti mendarat), bukan garis menembus tengah badannya --
    /// "pos" sendiri (titik kontak/lintasan untuk fisika & pengecekan
    /// tanah/lubang hitam) TIDAK berubah, cuma tampilannya yang digeser.
    /// Rotasi Ufo TIDAK langsung "snap" ke sudut target tiap frame --
    /// dihaluskan lewat visualRotationAngle (Mathf.LerpAngle) supaya
    /// tetap mulus walau garis berkelok-kelok tajam/patah-patah (freehand
    /// bisa punya perubahan arah antar segmen yang kasar).
    /// </summary>
    private void ApplyUfoTransform(Vector2 pos, bool onLineNow, Vector2 normal)
    {
        float targetAngle = visualRotationAngle;

        if (onLineNow && normal.sqrMagnitude > 0.0001f)
        {
            Vector2 visualPos = pos + normal * lineRestOffset;
            ufoRect.anchoredPosition = ToRootSpace(visualPos);

            // Kubah Ufo (sumbu "atas" lokalnya) harus menghadap MENJAUHI
            // garis -- searah 'normal' -- supaya terlihat bertumpu di
            // permukaan garis (seperti badan mobil di atas jalan
            // menanjak/menurun), bukan rebah/miring mengikuti arah gerak.
            targetAngle = Mathf.Atan2(-normal.x, normal.y) * Mathf.Rad2Deg;
        }
        else
        {
            ufoRect.anchoredPosition = ToRootSpace(pos);
            targetAngle = 0f;
        }

        float smoothT = 1f - Mathf.Exp(-rotationSmoothing * Mathf.Max(Time.deltaTime, 0.0001f));
        visualRotationAngle = Mathf.LerpAngle(visualRotationAngle, targetAngle, smoothT);
        ufoRect.localRotation = Quaternion.Euler(0f, 0f, visualRotationAngle);
    }

    private Vector2 ClampInsideGround(Vector2 pos)
    {
        Rect area = kotakIcon.rect;
        pos.x = Mathf.Clamp(pos.x, area.xMin, area.xMax);
        pos.y = Mathf.Max(pos.y, groundLowerBound);
        return pos;
    }

    private static float DistancePointToSegment(Vector2 p, Vector2 a, Vector2 b, out Vector2 closest)
    {
        Vector2 ab = b - a;
        float lengthSq = ab.sqrMagnitude;

        if (lengthSq < 0.0001f)
        {
            closest = a;
            return Vector2.Distance(p, a);
        }

        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lengthSq);
        closest = a + ab * t;
        return Vector2.Distance(p, closest);
    }

    // ================================================================
    // HASIL: TERTABRAK TANAH (GAGAL LANGSUNG, TANPA SOAL)
    // ================================================================

    /// <summary>
    /// Menggeser & memiringkan Ufo SECARA HALUS dari pose tampilannya
    /// sekarang ke pose pendaratan (posisi 'targetPos' dalam ruang puzzle,
    /// sudut 'targetAngle') -- tanpa ini Ufo yang mendarat di tanjakan
    /// tiba-tiba "patah" memiring dalam satu frame.
    /// </summary>
    private IEnumerator SettleUfoPoseRoutine(Vector2 targetPos, float targetAngle)
    {
        Vector2 startPos = ufoRect.anchoredPosition;
        Vector2 endPos = ToRootSpace(targetPos);
        float startAngle = ufoRect.localEulerAngles.z;
        float duration = Mathf.Max(0.01f, landSettleDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);

            ufoRect.anchoredPosition = Vector2.Lerp(startPos, endPos, eased);
            ufoRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(startAngle, targetAngle, eased));

            yield return null;
        }

        ufoRect.anchoredPosition = endPos;
        ufoRect.localRotation = Quaternion.Euler(0f, 0f, targetAngle);
        visualRotationAngle = targetAngle;
    }

    /// <summary>Jatuhnya garis (gravitasi) sampai mendarat, dijalankan sendiri sejak user melepas -- tidak pernah berhenti di tengah walau Ufo sudah mendarat/selesai lebih dulu.</summary>
    private IEnumerator LineFallRoutine()
    {
        while (lineFallen < lineDrop)
        {
            lineFallVel += gravity * Time.deltaTime;
            lineFallen = Mathf.Min(lineDrop, lineFallen + lineFallVel * Time.deltaTime);

            for (int i = 0; i < drawnPoints.Count && i < lineBase.Count; i++)
                drawnPoints[i] = new Vector2(lineBase[i].x, lineBase[i].y - lineFallen);

            RefreshAllLineVisuals();
            yield return null;
        }
    }

    private IEnumerator HandleMissedRoutine(float delay = 0f)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);
        else
            yield return null;

        SetGameplayGroupActive(false, true, true);
        ShowFinalScore(false, 0);
    }

    // ================================================================
    // HASIL: TERTARIK MASUK LUBANG HITAM -> SOAL
    // ================================================================

    private IEnumerator HandleCapturedRoutine(Vector2 ufoPosAtCapture)
    {
        Vector2 direction = lubangHitamP - ufoPosAtCapture;

        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector2.up;

        bool ufoDone = false;
        bool holeDone = false;

        StartCoroutine(RunAndFlag(ufoVisual.PlaySpaghettify(direction), () => ufoDone = true));
        StartCoroutine(RunAndFlag(lubangHitamVisual.PlayAbsorbPulse(), () => holeDone = true));

        yield return new WaitUntil(() => ufoDone && holeDone);

        SetGameplayGroupActive(false, true, true);

        quizController.SetQuestionLimit(1);
        quizController.ShowNextQuestion();
    }

    private void HandleAnswerSelected(bool correct)
    {
        StartCoroutine(ShowAnswerFeedbackThenResolve(correct));
    }

    private IEnumerator ShowAnswerFeedbackThenResolve(bool correct)
    {
        soalUIRoot.SetActive(false);
        quizController.SetChoicesActive(false);

        textRightRoot.SetActive(correct);
        textWrongRoot.SetActive(!correct);

        if (energyGainValueText != null)
            energyGainValueText.text = correct ? correctScoreGainText : wrongScoreGainText;

        keteranganJawabanCanvasGroup.alpha = 1f;
        keteranganJawabanRoot.SetActive(true);

        yield return new WaitForSeconds(feedbackHoldDuration);

        float elapsed = 0f;

        while (elapsed < feedbackFadeOutDuration)
        {
            elapsed += Time.deltaTime;
            keteranganJawabanCanvasGroup.alpha = 1f - Mathf.Clamp01(elapsed / feedbackFadeOutDuration);
            yield return null;
        }

        keteranganJawabanCanvasGroup.alpha = 0f;
        keteranganJawabanRoot.SetActive(false);

        if (correct)
        {
            ShowFinalScore(true, 100);
        }
        else
        {
            yield return StartCoroutine(EjectAndLandRoutine());
            ShowFinalScore(false, 0);
        }
    }

    /// <summary>Jawaban salah: Lubang Hitam memuntahkan Ufo kembali, Ufo jatuh bebas ke Batas Tanah.</summary>
    private IEnumerator EjectAndLandRoutine()
    {
        kotakIconGroup.SetActive(true);
        pensilIconGroup.SetActive(true);
        ulangGroup.SetActive(true);
        lubangHitamRect.gameObject.SetActive(true);

        ufoRect.anchoredPosition = ToRootSpace(lubangHitamP);
        ufoRect.gameObject.SetActive(true);

        bool ufoDone = false;
        bool holeDone = false;

        StartCoroutine(RunAndFlag(ufoVisual.PlayEjectPop(), () => ufoDone = true));
        StartCoroutine(RunAndFlag(lubangHitamVisual.PlaySpitOutPulse(), () => holeDone = true));

        yield return new WaitUntil(() => ufoDone && holeDone);

        Vector2 pos = lubangHitamP;
        Vector2 previousPos = pos;
        Vector2 vel = Vector2.zero;

        while (true)
        {
            float dt = Time.deltaTime;
            previousPos = pos;
            vel.y -= gravity * dt;
            pos += vel * dt;

            if (UfoTouchesGround(pos, 0f) || pos.y < groundLowerBound)
            {
                pos = ResolveGroundLanding(previousPos, pos, out float landedAngle);
                yield return StartCoroutine(SettleUfoPoseRoutine(pos, landedAngle));
                break;
            }

            ufoRect.anchoredPosition = ToRootSpace(pos);
            yield return null;
        }

        yield return new WaitForSeconds(0.15f);

        SetGameplayGroupActive(false, true, true);
    }

    private IEnumerator RunAndFlag(IEnumerator routine, Action onDone)
    {
        yield return StartCoroutine(routine);
        onDone();
    }

    private void SetGameplayGroupActive(bool active, bool includeUfo, bool includeLubangHitam)
    {
        kotakIconGroup.SetActive(active);
        pensilIconGroup.SetActive(active);
        ulangGroup.SetActive(active);

        if (includeUfo)
            ufoRect.gameObject.SetActive(active);

        if (includeLubangHitam)
            lubangHitamRect.gameObject.SetActive(active);
    }

    // ================================================================
    // SKOR AKHIR
    // ================================================================

    private void ShowFinalScore(bool win, int score)
    {
        state = GameState.Finished;

        skorRoot.SetActive(true);

        if (nilaiSkorFinal != null)
            nilaiSkorFinal.text = score.ToString();

        menangRoot.SetActive(win);
        kalahRoot.SetActive(!win);

        if (skorAnimationController != null)
        {
            if (win)
                skorAnimationController.PlayWin();
            else
                skorAnimationController.PlayLose();
        }
    }

    // ================================================================
    // TOMBOL ULANG -- reset ronde DAN mengacak ulang posisi Ufo & Lubang
    // Hitam (lokasi baru setiap kali ditekan).
    // ================================================================

    private void SetupUlangButton()
    {
        Button button = ulangGroup.GetComponent<Button>();

        if (button == null)
            button = ulangGroup.AddComponent<Button>();

        button.onClick.RemoveListener(ResetRound);
        button.onClick.AddListener(ResetRound);
    }

    public void ResetRound()
    {
        StopAllCoroutines();

        state = GameState.WaitingForDraw;
        ClearLine();
        inkUsed = 0f;
        inkBlockedByGround = false;
        UpdateInkGauge();

        ufoVisual.ResetVisual();
        lubangHitamVisual.ResetVisual();

        ufoRect.gameObject.SetActive(true);
        lubangHitamRect.gameObject.SetActive(true);

        // Lokasi Ufo & Lubang Hitam diacak ULANG setiap "Ulang" ditekan
        // (bukan cuma kembali ke posisi lama).
        RandomizePositions();

        kotakIconGroup.SetActive(true);
        pensilIconGroup.SetActive(true);
        ulangGroup.SetActive(true);

        soalUIRoot.SetActive(false);
        quizController.SetChoicesActive(false);
        keteranganJawabanRoot.SetActive(false);
        keteranganJawabanCanvasGroup.alpha = 0f;
        skorRoot.SetActive(false);
    }

    // ================================================================
    // GARIS TINTA -- dibangun dari Image kecil yang dipool (sama seperti
    // teknik "Garis Hubung" pada FindWordsGameManager, hanya di sini
    // tumbuh bebas mengikuti jejak jari/mouse, bukan snap ke grid).
    // ================================================================

    private void BuildInkLineContainer()
    {
        GameObject containerObject = new GameObject("Garis Tinta", typeof(RectTransform));
        inkLineContainer = (RectTransform)containerObject.transform;
        inkLineContainer.SetParent(kotakIcon, false);
        inkLineContainer.anchorMin = inkLineContainer.anchorMax = new Vector2(0.5f, 0.5f);
        inkLineContainer.pivot = new Vector2(0.5f, 0.5f);
        inkLineContainer.anchoredPosition = Vector2.zero;
        inkLineContainer.SetAsLastSibling();
    }

    private void BuildInkCatcher()
    {
        GameObject catcherObject = new GameObject("Ink Input Catcher", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        catcherObject.layer = gameObject.layer;

        RectTransform rect = (RectTransform)catcherObject.transform;
        rect.SetParent(kotakIcon, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = kotakIcon.sizeDelta;
        rect.anchoredPosition = Vector2.zero;
        rect.SetAsLastSibling();

        Image image = catcherObject.GetComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0f);
        image.raycastTarget = true;

        DrawLineInkCatcher catcher = catcherObject.AddComponent<DrawLineInkCatcher>();
        catcher.Initialize(this);
    }

    private RectTransform EnsureDot(int index)
    {
        while (dotPool.Count <= index)
            dotPool.Add(CreateLinePart("Ink Dot", EnsureLineDotSprite()));

        RectTransform dot = dotPool[index];
        dot.sizeDelta = Vector2.one * inkLineThickness;
        dot.gameObject.SetActive(true);
        return dot;
    }

    private RectTransform EnsureSegment(int index)
    {
        while (segmentPool.Count <= index)
            segmentPool.Add(CreateLinePart("Ink Segment", null));

        RectTransform segment = segmentPool[index];
        segment.gameObject.SetActive(true);
        return segment;
    }

    private void PositionSegment(RectTransform segment, Vector2 a, Vector2 b)
    {
        Vector2 direction = b - a;
        float length = direction.magnitude;

        segment.anchoredPosition = (a + b) * 0.5f;
        segment.sizeDelta = new Vector2(length, inkLineThickness);
        segment.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
    }

    private void ClearLine()
    {
        drawnPoints.Clear();

        foreach (RectTransform dot in dotPool)
            dot.gameObject.SetActive(false);

        foreach (RectTransform segment in segmentPool)
            segment.gameObject.SetActive(false);
    }

    private RectTransform CreateLinePart(string objectName, Sprite sprite)
    {
        GameObject part = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        part.layer = gameObject.layer;

        RectTransform rect = (RectTransform)part.transform;
        rect.SetParent(inkLineContainer, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        Image image = part.GetComponent<Image>();
        image.sprite = sprite;
        image.color = inkLineColor;
        image.raycastTarget = false;

        return rect;
    }

    private static Sprite EnsureLineDotSprite()
    {
        if (lineDotSpriteCache != null)
            return lineDotSpriteCache;

        const int size = 64;

        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.hideFlags = HideFlags.DontSave;

        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float radius = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                float alpha = Mathf.Clamp01(radius - distance);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();

        lineDotSpriteCache = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        lineDotSpriteCache.hideFlags = HideFlags.DontSave;

        return lineDotSpriteCache;
    }
}
