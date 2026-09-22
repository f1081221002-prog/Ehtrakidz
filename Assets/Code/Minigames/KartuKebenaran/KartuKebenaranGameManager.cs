using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manager minigame Kartu Kebenaran (benar/salah).
///
/// PASANG SCRIPT DI GAMEOBJECT "Kartu Kebenaran" (root container). Semua
/// reference diisi MANUAL; script tidak mencari object lewat nama.
///
/// ALUR:
/// 1. 5 pernyataan dibaca dari JSON 'Kartu Kebenaran soal' (1 pernyataan =
///    1 ronde, tiap benar +20 poin). Desain kartu (Dayak/Tionghoa/Melayu)
///    diacak SEKALI tiap scene dimasuki -- Kartu Benar & Kartu Salah
///    memakai desain yang sama sepanjang sesi, seperti cup pada FindPou.
/// 2. Tiap ronde: 5 "Kartu Salah" (kipas di kiri) & 5 "Kartu Benar" (kipas
///    di kanan) DISEBAR dengan animasi dari tengah ke posisi kipasnya
///    (posisi & kemiringan dari 'Kartu Kebenaran - posisi
///    kartu_UNITY_POSITIONS.json'), Teks_Soal muncul.
/// 3. User menyeret kartu paling depan di salah satu kipas ke TENGAH layar
///    (zona jatuh). Di luar zona -> kartu kembali halus ke tempatnya. Di
///    dalam zona -> kartu langsung melesat ke atas sambil di-flip bolak-balik.
/// 4. Kartu & Teks_Soal DISEMBUNYIKAN, lalu Keterangan Jawaban muncul:
///    Text Right / Text Wrong + "Perolehan Energi +20" (benar) atau
///    "Perolehan Energi 0" (salah); skor sementara (Skor Pop Up) bertambah
///    kalau benar. Sesudah keterangan menghilang, ronde berikutnya
///    (kartu disebar lagi).
/// 5. Sesudah 5 pernyataan: kartu, Teks_Soal, Skor Pop Up disembunyikan,
///    kotak hitam 2400x1080 (#000000, alpha 59%) dibuat lewat kode tepat
///    di belakang panel Skor dan tepat di tengah CANVAS (0,0 canvas),
///    lalu Skor tampil (Menang >= passScore, Kalah bila di bawahnya) --
///    animasinya SkorAnimationController yang sama dengan PouTap.
/// </summary>
public class KartuKebenaranGameManager : MonoBehaviour
{
    [Serializable]
    private class QuestionData
    {
        public int pointPerCorrect;
        public int passScore;
        public StatementItem[] questions;
    }

    [Serializable]
    private class StatementItem
    {
        public string statement;
        public string answer;
    }

    [Serializable]
    private class PositionFile
    {
        public PositionItem[] items;
    }

    [Serializable]
    private class PositionItem
    {
        public string group;
        public float rotation;
        public float x;
        public float y;
    }

    private struct Slot
    {
        public Vector2 position;
        public float rotation;
    }

    private const int DefaultPointPerCorrect = 20;
    private const int DefaultPassScore = 70;

    [Header("DATA - ISI MANUAL")]
    [Tooltip("JSON 'Kartu Kebenaran soal' (5 pernyataan + kunci Benar/Salah).")]
    [SerializeField] private TextAsset questionJson;

    [Tooltip("JSON 'Kartu Kebenaran - posisi kartu_UNITY_POSITIONS' (posisi & kemiringan kipas kartu, koordinat PSD berpusat di tengah).")]
    [SerializeField] private TextAsset positionsJson;

    [Header("KARTU")]
    [Tooltip("Komponen KartuKebenaranCard pada PREFAB ASSET 'Kartu Salah'.")]
    [SerializeField] private KartuKebenaranCard kartuSalahPrefab;

    [Tooltip("Komponen KartuKebenaranCard pada PREFAB ASSET 'Kartu Benar'.")]
    [SerializeField] private KartuKebenaranCard kartuBenarPrefab;

    [Tooltip("Instance 'Kartu Salah' yang SUDAH ada di scene (parkir di luar layar, sisa desain) -- disembunyikan saat mulai; yang dipakai adalah salinan dari prefab.")]
    [SerializeField] private RectTransform sceneKartuSalah;

    [Tooltip("Instance 'Kartu Benar' yang SUDAH ada di scene -- disembunyikan saat mulai.")]
    [SerializeField] private RectTransform sceneKartuBenar;

    [Tooltip("RectTransform 'BG' -- titik TENGAH desain (tengah canvas). Semua posisi kartu dari JSON (koordinat berpusat di tengah) digeser sebesar posisi BG ini, karena container 'Kartu Kebenaran' sendiri tidak berpusat di tengah canvas.")]
    [SerializeField] private RectTransform centerReference;

    [Min(1)] [SerializeField] private int cardsPerSide = 5;

    [Header("DESAIN KARTU (SEPERTI CUP FINDPOU)")]
    [Tooltip("Aktif: tiap kali scene dimasuki, SATU desain (Dayak/Tionghoa/Melayu) diacak lalu dipakai oleh Kartu Benar DAN Kartu Salah sampai scene selesai; masuk scene lagi = diacak ulang. Nonaktif: selalu memakai 'fixedDesign'.")]
    [SerializeField] private bool randomizeDesignPerSession = true;

    [Tooltip("Desain yang dipakai kalau randomizeDesignPerSession nonaktif: 0 = Dayak, 1 = Tionghoa, 2 = Melayu.")]
    [Range(0, 2)] [SerializeField] private int fixedDesign = 0;

    [Header("TEKS SOAL")]
    [SerializeField] private TMP_Text teksSoal;
    [Tooltip("Ukuran font MAKSIMUM otomatis = ukuran font Teks_Soal yang tertulis di Editor. Kalau teks soal melebihi kotak, font dikecilkan sampai muat -- tidak lebih kecil dari nilai ini.")]
    [Min(4f)] [SerializeField] private float soalFontSizeMin = 12f;

    [Header("ZONA JATUH (TENGAH LAYAR)")]
    [Tooltip("Ukuran zona (px) berpusat di tengah canvas -- kartu dianggap 'dipindah ke tengah' kalau titik tengah kartu masuk zona ini saat dilepas.")]
    [SerializeField] private Vector2 dropZoneSize = new Vector2(800f, 700f);

    [Header("ANIMASI KARTU")]
    [Tooltip("Titik asal kartu muncul (kecil & transparan) relatif ke tengah canvas -- nilai X untuk sisi KANAN (Kartu Benar); Kartu Salah otomatis memakai cerminannya di KIRI (X dibalik) supaya tiap sisi punya sumber sendiri di dekat posisinya.")]
    [SerializeField] private Vector2 dealOriginOffset = new Vector2(650f, 330f);
    [Tooltip("Sudut awal kartu (derajat) saat muncul di titik asal, sebelum berputar halus ke tumpukan. Untuk Kartu Salah tandanya dibalik (cermin).")]
    [SerializeField] private float dealStartTilt = 35f;
    [Tooltip("Lama satu kartu terbang dari titik asal ke tumpukan.")]
    [Min(0.05f)] [SerializeField] private float arriveDuration = 0.35f;
    [Tooltip("Jeda antar kartu dalam satu sisi saat menumpuk (kartu datang satu per satu).")]
    [Min(0f)] [SerializeField] private float arriveStagger = 0.06f;
    [Tooltip("Jeda tambahan sebelum sisi kedua (Kartu Benar) mulai menumpuk, sesudah sisi pertama (Kartu Salah).")]
    [Min(0f)] [SerializeField] private float sideGap = 0.05f;
    [Tooltip("Lama tumpukan mengembang jadi kipas.")]
    [Min(0.05f)] [SerializeField] private float fanDuration = 0.45f;
    [Min(0.05f)] [SerializeField] private float returnDuration = 0.25f;

    [Header("KARTU DISERET & DILEPAS DI TENGAH")]
    [Tooltip("Jarak (px) dari tengah canvas di dalamnya kartu sudah benar-benar tegak 0 derajat; di luarnya kemiringan berubah halus mengikuti jarak.")]
    [Min(1f)] [SerializeField] private float uprightRadius = 120f;
    [Min(0.1f)] [SerializeField] private float flipAwayDuration = 0.85f;
    [SerializeField] private float flipAwayHeight = 1300f;
    [Tooltip("Berapa kali kartu dibalik (flip) bolak-balik selama melesat ke atas: 1 = depan->belakang, 2 = depan->belakang->depan, dst.")]
    [Min(1)] [SerializeField] private int flipCount = 3;

    [Header("KETERANGAN JAWABAN")]
    [SerializeField] private GameObject keteranganJawabanRoot;
    [SerializeField] private GameObject textRightRoot;
    [SerializeField] private GameObject textWrongRoot;
    [Tooltip("TMP 'energygain_value' -- diisi teks LENGKAP (bukan cuma angkanya).")]
    [SerializeField] private TMP_Text energyGainValue;
    [SerializeField] private string correctEnergyText = "Perolehan Energi +20";
    [SerializeField] private string wrongEnergyText = "Perolehan Energi 0";
    [Min(0f)] [SerializeField] private float feedbackHoldDuration = 1.5f;
    [Min(0.01f)] [SerializeField] private float feedbackFadeOutDuration = 0.5f;

    [Header("SKOR")]
    [SerializeField] private GameObject skorPopUpRoot;
    [SerializeField] private TMP_Text nilaiSkorTemporary;

    [SerializeField] private GameObject skorRoot;
    [SerializeField] private TMP_Text nilaiSkorFinal;
    [SerializeField] private GameObject menangRoot;
    [SerializeField] private GameObject kalahRoot;
    [SerializeField] private SkorAnimationController skorAnimationController;

    [Header("KOTAK HITAM DI BELAKANG SKOR")]
    [SerializeField] private Color dimColor = new Color(0f, 0f, 0f, 0.59f);
    [SerializeField] private Vector2 dimSize = new Vector2(2400f, 1080f);

    private RectTransform gameplayRoot;
    private QuestionData data;
    private int pointPerCorrect;
    private int passScore;
    private int questionIndex;
    private int score;
    private bool inputLocked = true;

    private readonly List<KartuKebenaranCard> allCards = new List<KartuKebenaranCard>();
    private readonly List<KartuKebenaranCard> frontCards = new List<KartuKebenaranCard>();

    private CanvasGroup keteranganCanvasGroup;
    private CanvasGroup soalCanvasGroup;
    private float soalFontSizeMax;
    private int sessionDesign;

    private void Awake()
    {
        gameplayRoot = (RectTransform)transform;

        data = ParseQuestions();
        pointPerCorrect = data != null && data.pointPerCorrect > 0 ? data.pointPerCorrect : DefaultPointPerCorrect;
        passScore = data != null && data.passScore > 0 ? data.passScore : DefaultPassScore;

        keteranganCanvasGroup = keteranganJawabanRoot.GetComponent<CanvasGroup>();

        if (keteranganCanvasGroup == null)
            keteranganCanvasGroup = keteranganJawabanRoot.AddComponent<CanvasGroup>();

        soalCanvasGroup = teksSoal.GetComponent<CanvasGroup>();

        if (soalCanvasGroup == null)
            soalCanvasGroup = teksSoal.gameObject.AddComponent<CanvasGroup>();

        soalFontSizeMax = teksSoal.fontSize;
        teksSoal.enableAutoSizing = true;
        teksSoal.fontSizeMax = soalFontSizeMax;
        teksSoal.fontSizeMin = soalFontSizeMin;

        if (sceneKartuSalah != null)
            sceneKartuSalah.gameObject.SetActive(false);

        if (sceneKartuBenar != null)
            sceneKartuBenar.gameObject.SetActive(false);

        // Sama seperti cup FindPou: desain diacak SEKALI per sesi (per masuk
        // scene) dan dipakai terus sampai sesi selesai.
        sessionDesign = randomizeDesignPerSession ? UnityEngine.Random.Range(0, 3) : fixedDesign;

        BuildCards();
    }

    private void Start()
    {
        keteranganJawabanRoot.SetActive(false);
        keteranganCanvasGroup.alpha = 0f;
        skorRoot.SetActive(false);

        score = 0;
        UpdateTemporaryScore();

        if (data == null || data.questions == null || data.questions.Length == 0)
        {
            Debug.LogError("KartuKebenaranGameManager: soal kosong/JSON tidak terbaca.");
            return;
        }

        SetCardsActive(false);
        teksSoal.gameObject.SetActive(false);

        StartCoroutine(ShowQuestionRoutine(0));
    }

    // ================================================================
    // DATA
    // ================================================================

    private QuestionData ParseQuestions()
    {
        if (questionJson == null)
        {
            Debug.LogError("KartuKebenaranGameManager: Question Json belum diisi.");
            return null;
        }

        try
        {
            return JsonUtility.FromJson<QuestionData>(questionJson.text);
        }
        catch (Exception e)
        {
            Debug.LogError("KartuKebenaranGameManager: JSON soal tidak valid: " + e.Message);
            return null;
        }
    }

    // ================================================================
    // KARTU (5 salinan tiap sisi, posisi kipas dari JSON)
    // ================================================================

    private List<Slot> BuildSideSlots(string side, out float bakedTilt)
    {
        List<Slot> slots = new List<Slot>();

        if (positionsJson != null)
        {
            PositionFile file = null;

            try { file = JsonUtility.FromJson<PositionFile>(positionsJson.text); }
            catch (Exception e) { Debug.LogError("KartuKebenaranGameManager: JSON posisi tidak valid: " + e.Message); }

            if (file != null && file.items != null)
            {
                // Item satu kartu ada 3 lapis (Dayak/Chinese/Melayu) di posisi yang
                // hampir sama -- dikelompokkan per sudut, posisinya dirata-rata.
                Dictionary<int, List<PositionItem>> byRotation = new Dictionary<int, List<PositionItem>>();

                foreach (PositionItem item in file.items)
                {
                    if (item.group == null || item.group.IndexOf(side, StringComparison.OrdinalIgnoreCase) < 0)
                        continue;

                    int key = Mathf.RoundToInt(item.rotation * 100f);

                    if (!byRotation.TryGetValue(key, out List<PositionItem> list))
                    {
                        list = new List<PositionItem>();
                        byRotation[key] = list;
                    }

                    list.Add(item);
                }

                foreach (KeyValuePair<int, List<PositionItem>> pair in byRotation)
                {
                    Vector2 sum = Vector2.zero;

                    foreach (PositionItem item in pair.Value)
                        sum += new Vector2(item.x, item.y);

                    slots.Add(new Slot { position = sum / pair.Value.Count, rotation = pair.Key / 100f });
                }
            }
        }

        // Paling miring = paling belakang, paling tegak = paling depan (urutan gambar belakang -> depan).
        slots.Sort((a, b) => Mathf.Abs(b.rotation).CompareTo(Mathf.Abs(a.rotation)));

        if (slots.Count == 0)
        {
            Debug.LogWarning("KartuKebenaranGameManager: posisi kartu " + side + " tidak ditemukan di JSON -- memakai posisi bawaan.");
            float sign = side == "Salah" ? 1f : -1f;
            float xSign = side == "Salah" ? -1f : 1f;

            for (int i = 0; i < cardsPerSide; i++)
                slots.Add(new Slot { position = new Vector2(xSign * (596f + i * 8f), -81f), rotation = sign * (22.7f - i * 1.7f) });
        }

        // Gambar kartu (PNG hasil export PSD) SUDAH membawa kemiringan kartu
        // paling depan di dalam gambarnya (~15.9 derajat), dan nilai
        // "rotation" di JSON adalah kemiringan TOTAL yang terlihat -- jadi
        // rotasi yang diberikan ke RectTransform hanya SELISIHNYA dari
        // kemiringan kartu paling depan (kartu depan = 0, kartu belakang
        // makin miring ke arah yang sama).
        bakedTilt = 0f;

        if (slots.Count > 0)
        {
            bakedTilt = slots[slots.Count - 1].rotation;
            float baseTilt = Mathf.Abs(bakedTilt);

            for (int i = 0; i < slots.Count; i++)
            {
                Slot slot = slots[i];
                slot.rotation -= Mathf.Sign(slot.rotation) * baseTilt;
                slots[i] = slot;
            }
        }

        return slots;
    }

    private void BuildCards()
    {
        List<Slot> salahSlots = BuildSideSlots("Salah", out float salahTilt);
        List<Slot> benarSlots = BuildSideSlots("Benar", out float benarTilt);
        Vector2 origin = centerReference != null ? centerReference.anchoredPosition : Vector2.zero;

        int count = Mathf.Min(cardsPerSide, Mathf.Min(salahSlots.Count, benarSlots.Count));
        int siblingBase = teksSoal.transform.GetSiblingIndex() + 1;
        int order = 0;

        for (int i = 0; i < count; i++)
        {
            KartuKebenaranCard salah = CreateCard(kartuSalahPrefab, salahSlots[i], salahSlots[count - 1], salahTilt, i, origin, siblingBase + order++);
            KartuKebenaranCard benar = CreateCard(kartuBenarPrefab, benarSlots[i], benarSlots[count - 1], benarTilt, i, origin, siblingBase + order++);

            bool isFront = i == count - 1;

            if (isFront)
            {
                frontCards.Add(salah);
                frontCards.Add(benar);
            }
        }
    }

    private KartuKebenaranCard CreateCard(KartuKebenaranCard prefab, Slot slot, Slot frontSlot, float bakedTilt, int tierIndex, Vector2 origin, int siblingIndex)
    {
        KartuKebenaranCard card = Instantiate(prefab, gameplayRoot);
        card.gameObject.name = prefab.name + " (" + allCards.Count + ")";
        card.HomePosition = slot.position + origin;
        card.HomeRotation = slot.rotation;
        card.HomeSiblingIndex = siblingIndex;
        card.BakedTilt = bakedTilt;
        card.CenterPoint = origin;
        card.UprightRadius = uprightRadius;

        // Tumpukan = semua kartu menumpuk di posisi kartu paling depan,
        // dengan sedikit selisih posisi/sudut supaya terlihat seperti
        // tumpukan kartu sungguhan (bukan satu kartu tebal yang kaku).
        float jitterX = ((tierIndex % 3) - 1) * 4f;
        float jitterY = ((tierIndex % 2) * 2 - 1) * 3f;
        card.PilePosition = frontSlot.position + origin + new Vector2(jitterX, jitterY);
        card.PileRotation = frontSlot.rotation + ((tierIndex % 3) - 1) * 2f;

        card.SetVariant(sessionDesign);
        card.Rect.SetSiblingIndex(siblingIndex);
        card.Rect.anchoredPosition = card.HomePosition;
        card.Rect.localRotation = Quaternion.Euler(0f, 0f, card.HomeRotation);
        card.DragBegan += HandleCardDragBegan;
        card.DragEnded += HandleCardDragEnded;
        allCards.Add(card);
        return card;
    }

    private void SetCardsActive(bool active)
    {
        foreach (KartuKebenaranCard card in allCards)
            card.gameObject.SetActive(active);
    }

    // ================================================================
    // RONDE
    // ================================================================

    private IEnumerator ShowQuestionRoutine(int index)
    {
        questionIndex = index;
        inputLocked = true;

        StatementItem item = data.questions[index];

        teksSoal.text = item.statement;
        teksSoal.gameObject.SetActive(true);
        soalCanvasGroup.alpha = 0f;

        Vector2 origin = centerReference != null ? centerReference.anchoredPosition : Vector2.zero;
        int perSide = allCards.Count / 2;
        float sideOffsetBenar = perSide * arriveStagger + sideGap;
        float dealEnd = 0f;

        for (int i = 0; i < allCards.Count; i++)
        {
            KartuKebenaranCard card = allCards[i];
            card.gameObject.SetActive(true);
            card.ResetVisual();
            card.Interactable = false;
            card.Rect.SetSiblingIndex(card.HomeSiblingIndex);

            // Kartu Salah menumpuk dulu satu per satu, lalu Kartu Benar;
            // begitu sisi itu selesai menumpuk, tumpukannya mengembang jadi kipas.
            int tier = i / 2;
            float sideOffset = card.IsBenar ? sideOffsetBenar : 0f;
            float arriveDelay = sideOffset + tier * arriveStagger;
            float fanStart = sideOffset + (perSide - 1) * arriveStagger + arriveDuration;

            // Tiap sisi punya sumber sendiri di dekat posisinya: Kartu Benar dari
            // kanan-atas, Kartu Salah dari kiri-atas (cerminannya).
            float sideSign = card.IsBenar ? 1f : -1f;
            Vector2 dealOrigin = origin + new Vector2(sideSign * dealOriginOffset.x, dealOriginOffset.y);

            dealEnd = Mathf.Max(dealEnd, fanStart + fanDuration);
            card.DealFrom(dealOrigin, sideSign * dealStartTilt, arriveDelay, arriveDuration, fanStart, fanDuration);
        }

        // Teks_Soal muncul (fade + membesar halus) selagi kartu disebar.
        yield return StartCoroutine(FadeInSoalRoutine(0.4f));

        float remaining = dealEnd - 0.4f;

        if (remaining > 0f)
            yield return new WaitForSeconds(remaining);

        foreach (KartuKebenaranCard card in allCards)
            card.Interactable = frontCards.Contains(card);

        inputLocked = false;
    }

    private IEnumerator FadeInSoalRoutine(float duration)
    {
        RectTransform soalRect = (RectTransform)teksSoal.transform;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            soalCanvasGroup.alpha = t;
            soalRect.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, 1f - (1f - t) * (1f - t));
            yield return null;
        }

        soalCanvasGroup.alpha = 1f;
        soalRect.localScale = Vector3.one;
    }

    private void HandleCardDragBegan(KartuKebenaranCard card)
    {
        if (inputLocked)
            return;

        card.Rect.SetAsLastSibling();
    }

    private void HandleCardDragEnded(KartuKebenaranCard card)
    {
        if (inputLocked)
            return;

        Vector2 zoneCenter = centerReference != null ? centerReference.anchoredPosition : Vector2.zero;
        Rect zone = new Rect(zoneCenter - dropZoneSize * 0.5f, dropZoneSize);

        if (zone.Contains(card.Rect.anchoredPosition))
        {
            StartCoroutine(ResolveAnswerRoutine(card));
        }
        else
        {
            card.Rect.SetSiblingIndex(card.HomeSiblingIndex);
            card.ReturnHome(returnDuration);
        }
    }

    private IEnumerator ResolveAnswerRoutine(KartuKebenaranCard card)
    {
        inputLocked = true;

        foreach (KartuKebenaranCard other in allCards)
            other.Interactable = false;

        yield return card.FlipAway(flipAwayHeight, flipCount, flipAwayDuration);

        // Keterangan Jawaban muncul -> kartu & teks soal disembunyikan dulu.
        SetCardsActive(false);
        teksSoal.gameObject.SetActive(false);

        bool statementIsTrue = string.Equals(data.questions[questionIndex].answer, "Benar", StringComparison.OrdinalIgnoreCase);
        bool correct = card.IsBenar == statementIsTrue;

        if (correct)
        {
            score += pointPerCorrect;
            UpdateTemporaryScore();
        }

        yield return StartCoroutine(ShowFeedbackRoutine(correct));

        int next = questionIndex + 1;

        if (next < data.questions.Length)
            yield return StartCoroutine(ShowQuestionRoutine(next));
        else
            ShowFinalScore();
    }

    private IEnumerator ShowFeedbackRoutine(bool correct)
    {
        if (energyGainValue != null)
            energyGainValue.text = correct ? correctEnergyText : wrongEnergyText;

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
        SetCardsActive(false);
        teksSoal.gameObject.SetActive(false);

        if (skorPopUpRoot != null)
            skorPopUpRoot.SetActive(false);

        ShowDimBackground();

        skorRoot.SetActive(true);

        if (nilaiSkorFinal != null)
            nilaiSkorFinal.text = score.ToString();

        bool win = score >= passScore;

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

        // (0,0) di sini berarti nol terhadap container "Kartu Kebenaran",
        // BUKAN terhadap Canvas (container sendiri digeser dari tengah
        // canvas) -- dikompensasi supaya kotak persis di tengah CANVAS.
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
}
