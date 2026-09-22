using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manager minigame Tabrak Meteor.
///
/// PASANG SCRIPT DI GAMEOBJECT "Tabrak meteor" (root semua isi canvas
/// minigame ini). Semua reference diisi MANUAL di Inspector. Script TIDAK
/// mencari object berdasarkan nama (kecuali di dalam
/// TabrakMeteorAnswerRock, yang memang harus mencocokkan nama gambar batu
/// dengan teks opsi di JSON -- lihat komentar di script itu).
///
/// ALUR:
/// 1. Soal dibaca dari JSON 'Tabrak Meteor soal' (5 soal, tiap soal punya
///    3 opsi tetap: Dayak/Melayu/Tionghoa, dan satu 'answer' sebagai kunci).
/// 2. Roket ("Roket_Tabrak Meteor", instance yang SUDAH ada di scene) diam
///    di X tetap; user menggeser Y-nya dengan menyeret jari/mouse di mana
///    saja pada area "Area Pesawat dan Meteor" (lihat
///    TabrakMeteorDragCatcher). Roket ikut MEMIRING naik/turun mengikuti
///    arah gerak Y-nya sendiri (lihat TabrakMeteorRocket) supaya terasa
///    benar-benar terbang.
/// 3. Soal tampil dulu, lalu ada jeda kosong (preSpawnDelay, 2 detik)
///    SEBELUM meteor jawaban muncul -- supaya user sempat membaca soal dan
///    tidak kaget karena meteor langsung ada begitu soal muncul. Sesudah
///    jeda itu, TEPAT 3 meteor jawaban muncul (1 per opsi, prefab
///    "Meteor Jawaban_Tabrak Meteor" -- 1 instance = 1 opsi, lihat
///    TabrakMeteorAnswerRock). Ketiga meteor dirapatkan jadi SATU
///    kelompok, menyisakan SATU zona kosong utuh di tempat lain yang
///    dijamin cukup besar untuk seluruh badan roket (lihat
///    ComputeSafePositions) -- posisi kelompok & zona amannya diacak tiap
///    soal. Ketiganya juga dipisah di X (lihat ComputeSpawnXOffsets,
///    supaya tidak tiba bersamaan/bertumpuk) dan bergerak lurus dari
///    kanan ke kiri dengan kecepatan sama.
///    Kalau satu gelombang (3 meteor) itu terlewat SEMUA tanpa ada yang
///    tertabrak, gelombang baru langsung dimunculkan lagi (loop) untuk
///    soal yang SAMA -- soal TIDAK PERNAH berpindah sebelum roket
///    benar-benar menabrak salah satu meteor.
/// 4. Roket menabrak SALAH SATU meteor (AABB overlap) -> ronde soal itu
///    berakhir seketika (meteor sisanya ikut dibersihkan):
///    - Menabrak yang BENAR -> +poin, meteor berkilau lalu lenyap,
///      BERSAMAAN roket memercikkan bintang (keduanya ditunggu selesai).
///    - Menabrak yang SALAH -> roket berkedip merah 2 detik, 1 nyawa
///      hilang. Nyawa habis (0) -> LANGSUNG tampilkan Skor (tidak menunggu
///      soal ke-5) -- TETAP dicek dari skor yang sudah terkumpul: skor
///      >= passScore ttap dihitung BERHASIL walau nyawa habis, bukan
///      otomatis Gagal.
///    Sesudah itu: soal & meteor disembunyikan (jeda istirahat), baru soal
///    berikutnya muncul.
/// 5. Soal ke-5 selesai ATAU nyawa habis lebih dulu -> Skor tampil (Menang
///    bila skor >= passScore, Kalah bila tidak -- SELALU dari skor yang
///    sudah terkumpul, kehabisan nyawa hanya mempercepat munculnya Skor,
///    tidak memaksa hasil jadi Kalah).
///    Saat Skor tampil: Group 2 (awan), "Area Pesawat dan Meteor", Soal,
///    dan Skor Pop Up disembunyikan, roket ikut disembunyikan, dan kotak
///    hitam 000000 (2400x1080, alpha 59%) dibuat lewat kode tepat di
///    belakang Skor -- animasinya SkorAnimationController yang sama dengan
///    FindPou.
///
/// KOORDINAT & SKALA LAYAR:
/// Canvas memakai CanvasScaler mode Constant Pixel Size -- artinya lebar
/// rect Canvas SAMA PERSIS dengan lebar layar device (1920 di rasio 16:9
/// s/d 2400 di device terlebar yang didukung). Posisi X roket & titik
/// muncul/hilang meteor "berdasarkan canvas 1920x1080" karena itu
/// DIKALIKAN skala (lebar Canvas saat ini / 1920, dijepit maksimal
/// 2400/1920) supaya tetap proporsional sampai device terlebar -- roket
/// selalu berada di fraksi jarak yang sama dari tengah layar, berapa pun
/// lebar layarnya. Y TIDAK ikut diskalakan (tinggi canvas selalu 1080).
///
/// Roket diam di X=-882 (dekat tepi kiri layar pada canvas 1920), meteor
/// muncul dari X=1435 (tepi kanan, di luar layar) lalu bergerak lurus ke
/// X=-2869 (jauh di luar tepi kiri) -- lintasannya otomatis melewati
/// posisi roket karena roket ada DI ANTARA kedua titik itu.
/// </summary>
public class TabrakMeteorGameManager : MonoBehaviour
{
    [Serializable]
    private class QuestionData
    {
        public int pointPerCorrect;
        public int passScore;
        public int totalLives;
        public QuestionItem[] questions;
    }

    [Serializable]
    private class QuestionItem
    {
        public string question;
        public string[] options;
        public string answer;
    }

    private sealed class ActiveMeteor
    {
        public TabrakMeteorAnswerRock rock;
        public bool isCorrect;
    }

    private const int DefaultPointPerCorrect = 20;
    private const int DefaultPassScore = 70;
    private const int DefaultTotalLives = 3;

    // Diukur di canvas referensi 1920x1080 -- dikalikan skala layar saat
    // dipakai (lihat ComputeCanvasScale).
    private const float RocketFixedX1920 = -882f;
    private const float MeteorSpawnX1920 = 1435f;
    private const float MeteorDespawnX1920 = -2869f;

    [Header("DATA - ISI MANUAL")]
    [Tooltip("JSON 'Tabrak Meteor soal' (5 soal + kunci + poin + nyawa).")]
    [SerializeField] private TextAsset questionJson;

    [Header("PREFAB & OBJEK GAMEPLAY - ISI MANUAL")]
    [Tooltip(
        "RectTransform root instance 'Roket_Tabrak Meteor' yang SUDAH ada di scene (bukan " +
        "prefab asset) -- roket satu-satunya, tidak di-spawn ulang. Diisi RectTransform " +
        "(bukan langsung komponen TabrakMeteorRocket) supaya tetap bisa di-drag ke Inspector " +
        "dari root prefab instance secara langsung; komponennya diambil sendiri lewat " +
        "GetComponent() di Awake()."
    )]
    [SerializeField] private RectTransform rocketRoot;

    private TabrakMeteorRocket rocket;

    [Tooltip("Prefab asset 'Meteor Jawaban_Tabrak Meteor' (harus punya TabrakMeteorAnswerRock di root).")]
    [SerializeField] private TabrakMeteorAnswerRock meteorPrefab;

    [Tooltip("Parent tempat roket & meteor diletakkan (koordinat X di komentar kelas ini relatif terhadap RectTransform ini). Biasanya root 'Tabrak meteor' ini sendiri.")]
    [SerializeField] private RectTransform gameplayRoot;

    [Tooltip("GameObject 'Area Pesawat dan Meteor' -- batas Y roket & meteor diambil dari RectTransform ini (anchoredPosition.y +- sizeDelta.y/2).")]
    [SerializeField] private RectTransform areaPesawatDanMeteor;

    [Tooltip("Ukuran gambar meteor CADANGAN, dipakai hanya kalau nama opsi tidak ditemukan di daftar ukuran asli (lihat BuildOptionVisualHeights) -- seharusnya tidak pernah kepakai selama child prefab masih Dayak/Melayu/Tionghoa.")]
    [SerializeField] private Vector2 maxMeteorVisualSize = new Vector2(190f, 171f);

    [Tooltip(
        "Jarak titik mulai (X, skala 1920) antar 3 meteor jawaban -- supaya " +
        "ketiganya TIDAK tiba bersamaan/bertumpuk di depan roket, benar-benar " +
        "terpisah baik di X (kapan tiba) maupun Y (di mana). Meteor mana yang " +
        "dapat jarak lebih jauh diacak tiap soal."
    )]
    [Min(0f)]
    [SerializeField] private float meteorSpawnXStagger = 960f;

    [Tooltip("Jarak antar SESAMA meteor (bukan terhadap roket) supaya gambar mereka sendiri tidak saling tumpang tindih saat dirapatkan.")]
    [Min(0f)]
    [SerializeField] private float interMeteorPadding = 16f;

    [Header("SOAL")]
    [SerializeField] private GameObject soalRoot;
    [SerializeField] private TMP_Text soalText;

    [Tooltip("Font maksimum Soal Teks (sesuai desain). Mengecil otomatis (TMP auto size) supaya kalimat panjang tetap muat tanpa perlu scroll.")]
    [Min(1f)]
    [SerializeField] private float soalFontSizeMax = 80f;

    [Min(1f)]
    [SerializeField] private float soalFontSizeMin = 26f;

    [Header("SKOR SEMENTARA (SELAMA GAMEPLAY)")]
    [SerializeField] private GameObject skorPopUpRoot;
    [SerializeField] private TMP_Text nilaiSkorTemporary;

    [Header("DEKORASI PARALAX (DIGERAKKAN LEWAT KODE)")]
    [Tooltip(
        "GameObject 'Group 2' (awan1-8) -- SATU KESATUAN UTUH, digeser pelan " +
        "kanan->kiri lalu loncat balik (loop). Anak-anaknya (awan1-8) TIDAK " +
        "pernah digerakkan satu-satu, hanya parent-nya sendiri yang berpindah " +
        "supaya susunan/urutan awan tidak pernah berubah."
    )]
    [SerializeField] private RectTransform group2Awan;

    [Tooltip("Posisi X ABSOLUT (relatif parent 'Tabrak meteor') tempat Group 2 MULAI tiap siklus.")]
    [SerializeField] private float awanStartX = 2742f;

    [Tooltip("Posisi X ABSOLUT tempat Group 2 berhenti sebelum loncat balik ke awanStartX.")]
    [SerializeField] private float awanEndX = -3101f;

    [Min(1f)]
    [SerializeField] private float awanTravelDuration = 70f;

    [Tooltip(
        "Instance 'Dekorasi_tabrak meteor' yang SUDAH ADA di scene -- HANYA " +
        "dipakai sebagai SUMBER GAMBAR (5 gambar asteroid/komet di dalamnya), " +
        "instance aslinya lalu disembunyikan (SetActive false). Sebagai " +
        "gantinya, banyak SALINAN independen gambar-gambar itu disebar ke " +
        "seluruh 'Tabrak meteor' (lihat scatteredDecorationCount & " +
        "SetupDekorasiScatter) -- BEDA dengan Group 2: di sini tiap keping " +
        "bergerak diagonal SENDIRI-SENDIRI (fase & durasi acak masing-masing), " +
        "bukan satu kesatuan, supaya terasa seperti ladang debu antariksa."
    )]
    [SerializeField] private RectTransform dekorasiTabrakMeteor;

    [Tooltip("Berapa banyak salinan asteroid/komet disebar ke seluruh area.")]
    [Min(1)]
    [SerializeField] private int scatteredDecorationCount = 28;

    [Tooltip(
        "Lebar & tinggi kanvas rujukan (device terlebar) -- dipakai untuk " +
        "menghitung titik mulai (kanan-atas) & akhir (kiri-bawah) tiap " +
        "keping supaya keduanya PASTI di LUAR layar. Ini alasan kenapa " +
        "sebelumnya keping bisa 'muncul/hilang tiba-tiba': jarak tempuhnya " +
        "dulu terlalu pendek & posisi awal diacak BEBAS di seluruh area, " +
        "jadi titik loncat-baliknya sering kepotong pas di tengah layar."
    )]
    [SerializeField] private Vector2 decorationReferenceCanvasSize = new Vector2(2400f, 1080f);

    [Tooltip("Seberapa jauh titik mulai/akhir tiap keping di LUAR tepi kanvas (px) -- makin besar makin aman dari kelihatan loncat, tapi makin lama sebelum keping itu kelihatan lagi.")]
    [Min(50f)]
    [SerializeField] private float decorationOffscreenMargin = 300f;

    [Tooltip("Variasi titik mulai/akhir antar keping (px) di sepanjang sudut kanan-atas/kiri-bawah, supaya tidak semua lewat di satu garis diagonal yang sama persis.")]
    [Min(0f)]
    [SerializeField] private float decorationLaneSpread = 900f;

    [Tooltip("Lama tempuh DASAR tiap keping (detik) -- tiap keping mendapat variasi acak di sekitar nilai ini (lihat decorationDurationJitter) supaya tidak semua bergerak serempak.")]
    [Min(1f)]
    [SerializeField] private float dekorasiTravelDuration = 65f;

    [Tooltip("Variasi acak lama tempuh di sekitar nilai dasar (0.3 = bisa 30% lebih cepat atau lebih lambat dari dekorasiTravelDuration).")]
    [Range(0f, 0.9f)]
    [SerializeField] private float decorationDurationJitter = 0.35f;

    [Header("SKOR AKHIR")]
    [SerializeField] private GameObject skorRoot;
    [SerializeField] private TMP_Text nilaiSkorFinal;
    [SerializeField] private GameObject menangRoot;
    [SerializeField] private GameObject kalahRoot;
    [SerializeField] private SkorAnimationController skorAnimationController;

    [Tooltip("Disembunyikan begitu Skor tampil: Group 2, Area Pesawat dan Meteor, Soal, Skor Pop Up. (Roket ikut disembunyikan otomatis.)")]
    [SerializeField] private GameObject[] hideOnSkor;

    [Header("KOTAK GELAP DI BELAKANG SKOR (DIBUAT LEWAT KODE)")]
    [SerializeField] private Color dimColor = new Color(0f, 0f, 0f, 0.59f);
    [SerializeField] private Vector2 dimSize = new Vector2(2400f, 1080f);

    [Header("PERGERAKAN & WAKTU")]
    [Tooltip("Referensi lebar canvas tempat X=-882/1435/-2869 di atas diukur.")]
    [Min(1f)]
    [SerializeField] private float referenceCanvasWidth = 1920f;

    [Tooltip("Lebar canvas maksimum yang didukung (device terlebar).")]
    [Min(1f)]
    [SerializeField] private float maxCanvasWidth = 2400f;

    [Tooltip("Lama satu meteor menempuh seluruh jarak spawn->despawn.")]
    [Min(0.5f)]
    [SerializeField] private float meteorTravelDuration = 9f;

    [Tooltip("Jeda soal & meteor menghilang sebelum soal berikutnya muncul.")]
    [Min(0f)]
    [SerializeField] private float restDuration = 2.5f;

    [Tooltip(
        "Jeda kosong setelah teks soal tampil, SEBELUM meteor jawaban muncul -- " +
        "supaya user sempat membaca soal dulu dan meteor tidak terasa muncul " +
        "mendadak begitu soal baru tampil. Berlaku di soal pertama juga."
    )]
    [Min(0f)]
    [SerializeField] private float preSpawnDelay = 2f;

    [Tooltip("Pengali ukuran deteksi tabrakan (>1 = sedikit lebih toleran) supaya tabrakan tetap kerasa adil/tidak meleset tipis.")]
    [Min(0.5f)]
    [SerializeField] private float collisionSizeMultiplier = 1.08f;

    [Tooltip("Jarak ekstra (px) di atas jumlah setengah-tinggi roket+meteor saat menghitung celah aman antar meteor.")]
    [Min(0f)]
    [SerializeField] private float safeGapMargin = 22f;

    [Header("DEBUG")]
    [SerializeField] private bool debugLog = true;

    private QuestionData data;
    private Canvas parentCanvas;

    private readonly List<ActiveMeteor> activeMeteors = new List<ActiveMeteor>();

    private int currentQuestionIndex;
    private int score;
    private int livesRemaining;
    private bool roundActive;
    private bool gameEnded;

    private float currentScale = 1f;
    private float currentSpawnX;
    private float currentDespawnX;
    private float currentSpeed;
    private QuestionItem currentQuestion;

    private readonly Dictionary<string, float> optionVisualHeights = new Dictionary<string, float>();

    private void Awake()
    {
        parentCanvas = GetComponentInParent<Canvas>();

        if (rocketRoot != null)
            rocket = rocketRoot.GetComponent<TabrakMeteorRocket>();

        SetupParallax();
        SetupSoalAutoSize();
        BuildOptionVisualHeights();
    }

    /// <summary>
    /// Baca tinggi ASLI tiap gambar batu (Dayak/Melayu/Tionghoa) langsung
    /// dari prefab asset -- dipakai supaya perhitungan celah aman
    /// (ComputeSafePositions) memakai ukuran SEBENARNYA tiap opsi, bukan
    /// perkiraan/maksimum yang bisa jauh meleset dari kenyataan.
    /// </summary>
    private void BuildOptionVisualHeights()
    {
        optionVisualHeights.Clear();

        if (meteorPrefab == null)
            return;

        foreach (Image image in meteorPrefab.GetComponentsInChildren<Image>(true))
            optionVisualHeights[image.gameObject.name] = image.rectTransform.sizeDelta.y;
    }

    private float GetOptionHeight(string option)
    {
        return optionVisualHeights.TryGetValue(option, out float height) ? height : maxMeteorVisualSize.y;
    }

    private void Start()
    {
        if (skorRoot != null)
            skorRoot.SetActive(false);

        if (!ValidateReferences())
            return;

        data = ParseJson(questionJson);

        if (data == null || data.questions == null || data.questions.Length == 0)
        {
            Debug.LogError("TabrakMeteor: JSON soal kosong/tidak valid.");
            return;
        }

        score = 0;
        livesRemaining = data.totalLives > 0 ? data.totalLives : DefaultTotalLives;
        currentQuestionIndex = 0;
        gameEnded = false;

        if (nilaiSkorTemporary != null)
            nilaiSkorTemporary.text = score.ToString();

        SetupDragCatcher();

        BeginQuestion(currentQuestionIndex);
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }

    private bool ValidateReferences()
    {
        if (questionJson == null || rocketRoot == null || meteorPrefab == null ||
            gameplayRoot == null || areaPesawatDanMeteor == null)
        {
            Debug.LogError(
                "TabrakMeteor: Question Json / Rocket Root / Meteor Prefab / Gameplay Root / " +
                "Area Pesawat dan Meteor belum diisi."
            );
            return false;
        }

        if (rocket == null)
        {
            Debug.LogError(
                "TabrakMeteor: Rocket Root tidak punya komponen TabrakMeteorRocket " +
                "(pastikan yang di-drag adalah root instance 'Roket_Tabrak Meteor')."
            );
            return false;
        }

        if (soalRoot == null || soalText == null || skorRoot == null ||
            menangRoot == null || kalahRoot == null)
        {
            Debug.LogError("TabrakMeteor: Soal / Skor belum lengkap diisi.");
            return false;
        }

        return true;
    }

    private static QuestionData ParseJson(TextAsset asset)
    {
        try
        {
            return JsonUtility.FromJson<QuestionData>(asset.text);
        }
        catch (Exception e)
        {
            Debug.LogError($"TabrakMeteor: gagal membaca JSON soal.\n{e.Message}");
            return null;
        }
    }

    // ================================================================
    // SETUP AWAL
    // ================================================================

    private void SetupSoalAutoSize()
    {
        if (soalText == null)
            return;

        // Font maksimum sesuai desain (80), mengecil otomatis kalau
        // kalimat kepanjangan supaya tetap muat di kotak Soal Teks tanpa
        // perlu scroll (tidak mungkin dipakai saat user sibuk
        // memposisikan roket dengan jari).
        soalText.enableAutoSizing = true;
        soalText.fontSizeMax = soalFontSizeMax;
        soalText.fontSizeMin = soalFontSizeMin;
        soalText.textWrappingMode = TextWrappingModes.Normal;
        soalText.overflowMode = TextOverflowModes.Truncate;
    }

    private void SetupParallax()
    {
        SetupGroup2Parallax();
        SetupDekorasiScatter();
    }

    /// <summary>
    /// Group 2 (awan1-8) bergerak SEBAGAI SATU PARENT UTUH -- anak-anaknya
    /// tidak pernah disentuh satu-satu, jadi susunan/urutannya tidak pernah
    /// berubah. awanStartX/awanEndX itu posisi X ABSOLUT (bukan offset dari
    /// posisi sekarang) -- offset untuk LoopDriftMover dihitung relatif
    /// terhadap posisi Group 2 saat ini supaya hasilnya PERSIS mulai di
    /// awanStartX dan berakhir di awanEndX.
    /// </summary>
    private void SetupGroup2Parallax()
    {
        if (group2Awan == null)
            return;

        float baseX = group2Awan.anchoredPosition.x;

        LoopDriftMover mover = group2Awan.gameObject.AddComponent<LoopDriftMover>();
        mover.Configure(
            new Vector2(awanStartX - baseX, 0f),
            new Vector2(awanEndX - baseX, 0f),
            awanTravelDuration
        );
    }

    /// <summary>
    /// Instance 'Dekorasi_tabrak meteor' asli HANYA dipakai sebagai sumber
    /// gambar (5 gambar asteroid/komet di dalamnya) lalu disembunyikan.
    /// Sebagai gantinya, 'scatteredDecorationCount' salinan independen
    /// dibuat, tiap keping bergerak diagonal SENDIRI-SENDIRI dari titik
    /// mulai di kanan-atas ke titik akhir di kiri-bawah (fase & durasi
    /// acak masing-masing) -- BEDA dengan Group 2 yang bergerak sebagai
    /// satu parent utuh.
    ///
    /// PENTING (ini yang memperbaiki "muncul/hilang tiba-tiba"): titik
    /// mulai & akhir tiap keping SENGAJA dihitung supaya SELALU berada
    /// jauh di LUAR tepi kanvas (decorationOffscreenMargin), bukan
    /// disebar bebas di seluruh area seperti sebelumnya -- versi lama
    /// menaruh posisi AWAL secara acak di mana saja (termasuk di TENGAH
    /// layar), sehingga titik loncat-balik (akhir siklus) sering jatuh
    /// tepat di area yang kelihatan, membuatnya seperti tiba-tiba
    /// muncul/hilang. Sekarang keping selalu benar-benar masuk dari luar
    /// tepi atas/kanan dan keluar lagi di luar tepi bawah/kiri, loncat-
    /// baliknya terjadi di luar layar sehingga tidak pernah terlihat.
    /// 'decorationLaneSpread' menyebar titik mulai/akhir itu ke beberapa
    /// jalur berbeda supaya tidak semua keping lewat di satu garis
    /// diagonal yang sama persis.
    /// </summary>
    private void SetupDekorasiScatter()
    {
        if (dekorasiTabrakMeteor == null || gameplayRoot == null)
            return;

        List<Sprite> sprites = new List<Sprite>();
        List<Vector2> sizes = new List<Vector2>();

        foreach (Image image in dekorasiTabrakMeteor.GetComponentsInChildren<Image>(true))
        {
            if (image.sprite == null)
                continue;

            sprites.Add(image.sprite);
            sizes.Add(image.rectTransform.sizeDelta);
        }

        // Instance ASLI cukup jadi sumber gambar sekali di sini -- setelah
        // ini disembunyikan, salinan-salinan barulah yang tampil & bergerak.
        dekorasiTabrakMeteor.gameObject.SetActive(false);

        if (sprites.Count == 0)
            return;

        float halfCanvasW = decorationReferenceCanvasSize.x * 0.5f;
        float halfCanvasH = decorationReferenceCanvasSize.y * 0.5f;

        // Jarak tempuh (dx,dy) dibuat cukup besar supaya APA PUN nilai
        // lane acaknya, titik AKHIR tetap dijamin jauh di luar tepi
        // kiri-bawah (bukan cuma "di luar tepi kanan-atas dikurangi
        // sedikit").
        float dx = 2f * halfCanvasW + 2f * decorationOffscreenMargin + decorationLaneSpread;
        float dy = 2f * halfCanvasH + 2f * decorationOffscreenMargin + decorationLaneSpread;

        for (int i = 0; i < scatteredDecorationCount; i++)
        {
            int spriteIndex = UnityEngine.Random.Range(0, sprites.Count);

            GameObject piece = new GameObject(
                "Dekorasi Tersebar",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image)
            );

            piece.layer = gameplayRoot.gameObject.layer;

            RectTransform rect = (RectTransform)piece.transform;
            rect.SetParent(gameplayRoot, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = sizes[spriteIndex];

            // Titik mulai: selalu di kanan-atas, jauh di luar kanvas,
            // dengan variasi jalur (lane) supaya tidak selalu di sudut yang
            // persis sama.
            float laneX = UnityEngine.Random.Range(0f, decorationLaneSpread);
            float laneY = UnityEngine.Random.Range(0f, decorationLaneSpread);

            Vector2 start = new Vector2(
                halfCanvasW + decorationOffscreenMargin + laneX,
                halfCanvasH + decorationOffscreenMargin + laneY
            );

            rect.anchoredPosition = start;

            // Ditaruh tepat setelah BG (indeks 1) -- jadi dekorasi kecil ini
            // selalu di belakang Group 2/gameplay, di depan BG saja.
            rect.SetSiblingIndex(1);

            Image image = piece.GetComponent<Image>();
            image.sprite = sprites[spriteIndex];
            image.raycastTarget = false;

            float duration = dekorasiTravelDuration * UnityEngine.Random.Range(1f - decorationDurationJitter, 1f + decorationDurationJitter);

            LoopDriftMover mover = piece.AddComponent<LoopDriftMover>();
            mover.Configure(Vector2.zero, new Vector2(-dx, -dy), Mathf.Max(1f, duration));
        }
    }

    /// <summary>Area transparan selebar 'Area Pesawat dan Meteor' yang menangkap drag Y roket.</summary>
    private void SetupDragCatcher()
    {
        GameObject catcherObject = new GameObject(
            "Rocket Drag Catcher",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(TabrakMeteorDragCatcher)
        );

        catcherObject.layer = gameObject.layer;

        RectTransform catcherRect = (RectTransform)catcherObject.transform;
        catcherRect.SetParent(gameplayRoot, false);
        catcherRect.anchorMin = new Vector2(0.5f, 0.5f);
        catcherRect.anchorMax = new Vector2(0.5f, 0.5f);
        catcherRect.pivot = new Vector2(0.5f, 0.5f);
        catcherRect.anchoredPosition = areaPesawatDanMeteor.anchoredPosition;
        catcherRect.sizeDelta = areaPesawatDanMeteor.sizeDelta;
        catcherRect.SetAsLastSibling();

        Image catcherImage = catcherObject.GetComponent<Image>();
        catcherImage.color = new Color(0f, 0f, 0f, 0f);
        catcherImage.raycastTarget = true;

        (float minY, float maxY) = GetRocketYBounds();

        catcherObject.GetComponent<TabrakMeteorDragCatcher>().Configure(rocket.Rect, minY, maxY);

        dragCatcherObject = catcherObject;
    }

    private GameObject dragCatcherObject;

    // ================================================================
    // SKALA CANVAS (1920 -> sampai 2400)
    // ================================================================

    private float ComputeCanvasScale()
    {
        if (parentCanvas == null)
            return 1f;

        RectTransform canvasRect = (RectTransform)parentCanvas.transform;
        float width = canvasRect.rect.width;

        if (width <= 0f)
            return 1f;

        float maxScale = maxCanvasWidth / referenceCanvasWidth;

        return Mathf.Clamp(width / referenceCanvasWidth, 1f, maxScale);
    }

    // ================================================================
    // BATAS Y (dari Area Pesawat dan Meteor)
    // ================================================================

    private (float min, float max) GetAreaYRange()
    {
        float centerY = areaPesawatDanMeteor.anchoredPosition.y;
        float halfHeight = areaPesawatDanMeteor.sizeDelta.y * 0.5f;

        return (centerY - halfHeight, centerY + halfHeight);
    }

    private (float min, float max) GetRocketYBounds()
    {
        (float areaMin, float areaMax) = GetAreaYRange();
        float rocketHalfHeight = rocket.Rect.sizeDelta.y * 0.5f;

        float min = areaMin + rocketHalfHeight;
        float max = areaMax - rocketHalfHeight;

        if (min > max)
        {
            float mid = (areaMin + areaMax) * 0.5f;
            return (mid, mid);
        }

        return (min, max);
    }

    // ================================================================
    // SOAL
    // ================================================================

    private void BeginQuestion(int index)
    {
        StartCoroutine(BeginQuestionRoutine(index));
    }

    private IEnumerator BeginQuestionRoutine(int index)
    {
        if (gameEnded)
            yield break;

        QuestionItem question = data.questions[index];
        currentQuestion = question;

        currentScale = ComputeCanvasScale();
        currentSpawnX = MeteorSpawnX1920 * currentScale;
        currentDespawnX = MeteorDespawnX1920 * currentScale;
        currentSpeed = Mathf.Abs(currentSpawnX - currentDespawnX) / Mathf.Max(0.5f, meteorTravelDuration);

        // Roket: X selalu dikunci ulang (mengikuti skala layar saat ini),
        // Y hanya diklem ulang ke batas terbaru (posisi user tetap dijaga).
        (float minY, float maxY) = GetRocketYBounds();

        Vector2 rocketPos = rocket.Rect.anchoredPosition;
        rocketPos.x = RocketFixedX1920 * currentScale;
        rocketPos.y = Mathf.Clamp(rocketPos.y, minY, maxY);
        rocket.Rect.anchoredPosition = rocketPos;

        if (dragCatcherObject != null)
            dragCatcherObject.GetComponent<TabrakMeteorDragCatcher>().Configure(rocket.Rect, minY, maxY);

        if (soalRoot != null)
            soalRoot.SetActive(true);

        if (soalText != null)
            soalText.text = question.question;

        // Jeda kosong dulu (soal sudah tampil, belum ada meteor) supaya
        // user sempat membaca soal & tidak kaget meteor langsung muncul.
        if (preSpawnDelay > 0f)
            yield return new WaitForSeconds(preSpawnDelay);

        if (gameEnded)
            yield break;

        SpawnMeteorsForQuestion(question);

        roundActive = true;

        Log($"Soal {index + 1}/{data.questions.Length}: \"{question.question}\" (kunci: {question.answer}).");
    }

    private void SpawnMeteorsForQuestion(QuestionItem question)
    {
        ClearActiveMeteors();

        if (question.options == null || question.options.Length == 0)
        {
            Debug.LogError("TabrakMeteor: soal tidak punya 'options'.");
            return;
        }

        List<Vector2> positions = ComputeSafePositions(question.options);
        List<float> spawnXOffsets = ComputeSpawnXOffsets(question.options.Length);

        for (int i = 0; i < question.options.Length; i++)
        {
            string option = question.options[i];

            TabrakMeteorAnswerRock rock = Instantiate(meteorPrefab, gameplayRoot);
            rock.name = $"Meteor Jawaban ({option})";

            if (!rock.Activate(option))
            {
                Destroy(rock.gameObject);
                continue;
            }

            rock.Rect.anchoredPosition = new Vector2(currentSpawnX + spawnXOffsets[i], positions[i].y);

            activeMeteors.Add(new ActiveMeteor
            {
                rock = rock,
                isCorrect = string.Equals(option, question.answer, StringComparison.OrdinalIgnoreCase)
            });
        }
    }

    /// <summary>
    /// Menaruh ke-3 meteor RAPAT jadi satu kelompok (cuma disisipi
    /// interMeteorPadding kecil antar sesama meteor supaya gambar mereka
    /// sendiri tidak tumpang tindih), lalu menyisakan SATU zona kosong utuh
    /// di tempat lain sepanjang Area Pesawat dan Meteor yang dijamin cukup
    /// tinggi untuk seluruh badan roket singgah tanpa menyentuh meteor
    /// mana pun. Posisi zona kosong itu (di atas atau di bawah kelompok)
    /// dan seberapa jauh kelompok itu sendiri digeser diacak tiap soal.
    ///
    /// INI BUKAN "bagi rata jadi N band": membagi rata tinggi area sama
    /// besar ke tiap meteor (band) TERNYATA salah -- celah antar DUA
    /// meteor bertetangga sebenarnya cuma sebesar
    /// (tinggiBand - setengahTinggiMeteor1 - setengahTinggiMeteor2), yang
    /// jauh lebih kecil dari tinggi roket begitu roket cukup besar
    /// dibanding area (persis kasus di game ini: roket 205px, area cuma
    /// ~793px dibagi 3 band -> tiap celah antar-band cuma puluhan px,
    /// mustahil dilewati roket 205px). Mengelompokkan meteor jadi SATU
    /// blok dan menyisakan SATU zona kosong utuh menghindari masalah itu
    /// sama sekali.
    /// </summary>
    private List<Vector2> ComputeSafePositions(string[] options)
    {
        int count = options.Length;
        (float areaMin, float areaMax) = GetAreaYRange();
        float areaHeight = areaMax - areaMin;

        float[] heights = new float[count];
        float clusterHeight = 0f;

        for (int i = 0; i < count; i++)
        {
            heights[i] = GetOptionHeight(options[i]);
            clusterHeight += heights[i];
        }

        clusterHeight += Mathf.Max(0f, count - 1) * interMeteorPadding;

        float requiredSafeZone = rocket.CollisionRect.sizeDelta.y * collisionSizeMultiplier + safeGapMargin;
        float freeSpace = areaHeight - clusterHeight;

        if (freeSpace < requiredSafeZone)
        {
            Debug.LogWarning(
                $"TabrakMeteor: 'Area Pesawat dan Meteor' terlalu pendek untuk menjamin celah aman " +
                $"penuh (butuh area >= {requiredSafeZone + clusterHeight:0}px, yang ada cuma " +
                $"{areaHeight:0}px) -- meteor dirapatkan semaksimal mungkin, tapi celah amannya " +
                "tidak sebesar seharusnya lagi. Perbesar 'Area Pesawat dan Meteor' atau kecilkan roket."
            );

            requiredSafeZone = Mathf.Max(0f, freeSpace);
        }

        // Sisa ruang (di luar kelompok meteor + zona aman) diacak jadi
        // jarak ekstra sebelum/di antara/sesudah kedua blok itu, supaya
        // posisi kelompok & zona aman berbeda-beda tiap soal.
        float extraSlack = Mathf.Max(0f, freeSpace - requiredSafeZone);

        float cut1 = UnityEngine.Random.Range(0f, extraSlack);
        float cut2 = UnityEngine.Random.Range(0f, extraSlack);
        float padBefore = Mathf.Min(cut1, cut2);
        float padBetween = Mathf.Abs(cut1 - cut2);
        float padAfter = extraSlack - padBefore - padBetween;

        List<int> stackOrder = new List<int>(count);

        for (int i = 0; i < count; i++)
            stackOrder.Add(i);

        Shuffle(stackOrder);

        Vector2[] positions = new Vector2[count];
        float cursorY = areaMax - padBefore;

        bool safeZoneFirst = UnityEngine.Random.value < 0.5f;

        if (safeZoneFirst)
        {
            cursorY -= requiredSafeZone;
            cursorY -= padBetween;
            PlaceCluster(cursorY, stackOrder, heights, positions);
        }
        else
        {
            cursorY = PlaceCluster(cursorY, stackOrder, heights, positions);
            cursorY -= padBetween;
            cursorY -= requiredSafeZone;
            // (zona aman sekarang menempati [cursorY, cursorY+requiredSafeZone],
            // sisanya otomatis jadi padAfter turun ke areaMin -- tidak perlu
            // dipakai eksplisit karena posisi meteor sudah final di atas.)
        }

        return new List<Vector2>(positions);
    }

    /// <summary>Menumpuk meteor dari atas (topY) ke bawah sesuai stackOrder, balik posisi Y akhir (tepi bawah tumpukan).</summary>
    private float PlaceCluster(float topY, List<int> stackOrder, float[] heights, Vector2[] positions)
    {
        float cursor = topY;

        for (int i = 0; i < stackOrder.Count; i++)
        {
            int optionIndex = stackOrder[i];
            float half = heights[optionIndex] * 0.5f;

            cursor -= half;
            positions[optionIndex] = new Vector2(0f, cursor);
            cursor -= half;

            if (i < stackOrder.Count - 1)
                cursor -= interMeteorPadding;
        }

        return cursor;
    }

    /// <summary>
    /// Selisih titik mulai (X) tiap meteor -- 0, stagger, 2*stagger, dst,
    /// diacak urutannya. Karena ketiganya bergerak dengan kecepatan sama,
    /// selisih X ini membuat ketiganya tiba di depan roket pada WAKTU yang
    /// berbeda-beda (tidak pernah bersamaan/bertumpuk), selain sudah
    /// terpisah di Y lewat ComputeBandPositions.
    /// </summary>
    private List<float> ComputeSpawnXOffsets(int count)
    {
        List<float> offsets = new List<float>(count);

        for (int i = 0; i < count; i++)
            offsets.Add(i * meteorSpawnXStagger * currentScale);

        Shuffle(offsets);

        return offsets;
    }

    private static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    // ================================================================
    // UPDATE (gerak meteor + deteksi tabrakan)
    // ================================================================

    private void Update()
    {
        if (!roundActive || activeMeteors.Count == 0)
            return;

        float step = currentSpeed * Time.deltaTime;
        bool allPassed = true;
        ActiveMeteor hit = null;

        foreach (ActiveMeteor meteor in activeMeteors)
        {
            if (meteor.rock == null)
                continue;

            Vector2 pos = meteor.rock.Rect.anchoredPosition;
            pos.x -= step;
            meteor.rock.Rect.anchoredPosition = pos;

            if (pos.x > currentDespawnX)
                allPassed = false;

            if (hit == null && RocksOverlap(rocket.CollisionRect, meteor.rock.VisualRect))
                hit = meteor;
        }

        if (hit != null)
        {
            roundActive = false;
            StartCoroutine(ResolveRound(hit));
        }
        else if (allPassed)
        {
            // Soal TIDAK BOLEH berpindah sebelum roket benar-benar
            // menabrak salah satu meteor -- kalau satu gelombang meteor
            // terlewat semua tanpa tertabrak, langsung munculkan
            // gelombang baru (loop) untuk soal yang SAMA, bukan lanjut ke
            // soal berikutnya.
            SpawnMeteorsForQuestion(currentQuestion);
        }
    }

    private bool RocksOverlap(RectTransform a, RectTransform b)
    {
        if (a == null || b == null)
            return false;

        Rect ra = ExpandedWorldRect(a, collisionSizeMultiplier);
        Rect rb = ExpandedWorldRect(b, collisionSizeMultiplier);

        return ra.Overlaps(rb);
    }

    /// <summary>
    /// Bounding box axis-aligned dari RectTransform, dihitung dari SEMUA 4
    /// sudutnya (bukan cuma 2 sudut berlawanan) -- roket sekarang bisa
    /// berotasi (miring naik/turun), jadi cuma memakai sudut kiri-bawah &
    /// kanan-atas akan salah begitu rect-nya tidak lagi sejajar sumbu.
    /// </summary>
    private static Rect ExpandedWorldRect(RectTransform rect, float multiplier)
    {
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);

        float xMin = corners[0].x, xMax = corners[0].x;
        float yMin = corners[0].y, yMax = corners[0].y;

        for (int i = 1; i < 4; i++)
        {
            xMin = Mathf.Min(xMin, corners[i].x);
            xMax = Mathf.Max(xMax, corners[i].x);
            yMin = Mathf.Min(yMin, corners[i].y);
            yMax = Mathf.Max(yMax, corners[i].y);
        }

        Rect world = Rect.MinMaxRect(xMin, yMin, xMax, yMax);

        float extraW = world.width * (multiplier - 1f) * 0.5f;
        float extraH = world.height * (multiplier - 1f) * 0.5f;

        world.xMin -= extraW;
        world.xMax += extraW;
        world.yMin -= extraH;
        world.yMax += extraH;

        return world;
    }

    // ================================================================
    // HASIL RONDE
    // ================================================================

    /// <summary>
    /// Dipanggil HANYA saat roket benar-benar menabrak sebuah meteor
    /// (lihat Update()) -- gelombang yang lolos tanpa tertabrak tidak
    /// pernah sampai ke sini, langsung di-loop lagi lewat
    /// SpawnMeteorsForQuestion, jadi 'hit' selalu terisi di sini.
    /// </summary>
    private IEnumerator ResolveRound(ActiveMeteor hit)
    {
        if (hit.isCorrect)
        {
            score += data.pointPerCorrect > 0 ? data.pointPerCorrect : DefaultPointPerCorrect;

            if (nilaiSkorTemporary != null)
                nilaiSkorTemporary.text = score.ToString();

            Log($"Menabrak jawaban BENAR ({hit.rock.ActiveOption}). Skor sekarang {score}.");

            // Meteor berkilau lalu hancur, BERSAMAAN dengan roket
            // memercikkan bintang -- keduanya dijalankan paralel dan
            // ditunggu sampai KEDUANYA selesai (bukan cuma salah satu)
            // supaya animasi roket tidak pernah kepotong.
            bool meteorDone = false;
            bool rocketDone = false;

            hit.rock.PlaySparkle(() =>
            {
                Destroy(hit.rock.gameObject);
                meteorDone = true;
            });

            StartCoroutine(RunAndFlag(rocket.PlayCorrectBurst(), () => rocketDone = true));

            yield return new WaitUntil(() => meteorDone && rocketDone);
        }
        else
        {
            livesRemaining--;

            Log($"Menabrak jawaban SALAH ({hit.rock.ActiveOption}). Nyawa tersisa {livesRemaining}.");

            Destroy(hit.rock.gameObject);

            yield return rocket.FlashWrong();
        }

        DestroyOtherMeteors(hit);

        if (livesRemaining <= 0)
        {
            // Nyawa habis hanya mempercepat munculnya Skor (tidak menunggu
            // soal ke-5) -- menang/kalah TETAP dari skor yang sudah
            // terkumpul (lihat EndGame), bukan otomatis dipaksa Kalah.
            EndGame(livesRanOut: true);
            yield break;
        }

        if (soalRoot != null)
            soalRoot.SetActive(false);

        yield return new WaitForSeconds(restDuration);

        currentQuestionIndex++;

        if (currentQuestionIndex >= data.questions.Length)
            EndGame(livesRanOut: false);
        else
            BeginQuestion(currentQuestionIndex);
    }

    /// <summary>Menunggu sebuah coroutine lalu memanggil onDone -- dipakai supaya 'yield return' bisa menunggu PlaySparkle yang APInya berbasis callback.</summary>
    private static IEnumerator RunAndFlag(Coroutine routine, Action onDone)
    {
        yield return routine;
        onDone?.Invoke();
    }

    private void DestroyOtherMeteors(ActiveMeteor except)
    {
        foreach (ActiveMeteor meteor in activeMeteors)
        {
            if (meteor == except || meteor.rock == null)
                continue;

            Destroy(meteor.rock.gameObject);
        }

        activeMeteors.Clear();
    }

    private void ClearActiveMeteors()
    {
        foreach (ActiveMeteor meteor in activeMeteors)
        {
            if (meteor.rock != null)
                Destroy(meteor.rock.gameObject);
        }

        activeMeteors.Clear();
    }

    // ================================================================
    // SKOR AKHIR
    // ================================================================

    private void EndGame(bool livesRanOut)
    {
        gameEnded = true;
        roundActive = false;

        ClearActiveMeteors();

        int passScore = data.passScore > 0 ? data.passScore : DefaultPassScore;

        // Kehabisan nyawa hanya mempercepat munculnya Skor -- menang/kalah
        // SELALU murni dari skor yang sudah terkumpul (minimal passScore =
        // berhasil), sekalipun nyawa sudah habis duluan.
        bool win = score >= passScore;

        Log(
            $"=== TABRAK METEOR SELESAI === Skor {score} " +
            $"({(livesRanOut ? "nyawa habis, " : "")}{(win ? "MENANG" : "KALAH")})."
        );

        if (dragCatcherObject != null)
            dragCatcherObject.SetActive(false);

        if (rocket != null)
            rocket.gameObject.SetActive(false);

        if (hideOnSkor != null)
        {
            foreach (GameObject target in hideOnSkor)
            {
                if (target != null)
                    target.SetActive(false);
            }
        }

        ShowDimBackground();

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

    private void ShowDimBackground()
    {
        GameObject dimObject = new GameObject("Skor Dim Background", typeof(RectTransform), typeof(Image));
        dimObject.layer = skorRoot.layer;

        RectTransform rect = (RectTransform)dimObject.transform;
        rect.SetParent(gameplayRoot, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = dimSize;
        // gameplayRoot ("Tabrak meteor") sendiri punya anchoredPosition
        // yang tidak nol relatif ke Canvas -- (0,0) di sini berarti nol
        // terhadap gameplayRoot, BUKAN terhadap Canvas. Dikompensasi
        // supaya titik (0,0) latar dim ini benar-benar pusat Canvas.
        rect.anchoredPosition = -gameplayRoot.anchoredPosition;
        rect.localScale = Vector3.one;

        Image image = dimObject.GetComponent<Image>();
        image.color = dimColor;
        image.raycastTarget = true;

        if (skorRoot.transform.parent == gameplayRoot)
        {
            int skorIndex = skorRoot.transform.GetSiblingIndex();
            rect.SetSiblingIndex(rect.GetSiblingIndex() < skorIndex ? skorIndex - 1 : skorIndex);
        }
    }

    private void Log(string message)
    {
        if (debugLog)
            Debug.Log($"TabrakMeteorGameManager: {message}");
    }
}
