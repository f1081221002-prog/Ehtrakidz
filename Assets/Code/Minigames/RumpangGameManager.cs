using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manager minigame Rumpang (isi kata yang hilang dengan drag & drop).
///
/// PASANG SCRIPT DI GAMEOBJECT "Rumpang" (root canvas 2400x1080).
/// Semua reference diisi MANUAL di Inspector. Script TIDAK mencari object
/// berdasarkan nama.
///
/// ALUR:
/// 1. Soal dibaca dari JSON 'Rumpang soal'. Tiap soal = satu baris di area
///    "Isi soal". Bagian "______" pada teks diganti prefab "Fill rumpang";
///    sisa kalimat memakai prefab "Soal_Rumpang". Kalimat memanjang ke
///    kanan TANPA wrap.
///    Semua pivot middle-left. Baris dibagi rata mengisi tinggi area
///    "Isi soal" (baris pertama menempel di tepi atas -> y = 241.5 dalam
///    koordinat Soal, baris terakhir menempel di tepi bawah).
/// 2. Kotak jawaban (prefab "Kotak Jawaban_Rumpang") dibuat dari JSON posisi
///    'Rumpang lokasi kotak jawaban_UNITY_POSITIONS' (item bernama "N" =
///    pusat kotak, koordinat canvas 2400x1080 origin tengah). Isi kotak =
///    kunci jawaban tiap soal (diacak posisinya bila shuffleAnswers).
/// 3. User men-drag kotak ke rumpang. Begitu dilepas dekat rumpang, kotak
///    otomatis PAS di tengah rumpang. Kotak bisa dipindah/ditukar selama
///    belum semua rumpang terisi. Dilepas di tempat lain = kembali ke posisi
///    semula.
/// 4. Begitu SEMUA rumpang terisi: tiap kotak dicek terhadap kunci. Cocok ->
///    BG Benar, tidak -> BG Salah.
/// 5. Skor = jumlah benar x pointPerCorrect. Menang bila skor > passScore
///    (keduanya dari JSON). Panel Skor muncul; Soal, Jawaban, serta Petunjuk
///    1 & 2 disembunyikan (Layer 13 = BG, tetap tampil), dan kotak hitam
///    000000 (2400x1080, alpha 59%) dibuat lewat kode tepat di belakang Skor.
///    Animasi Skor = SkorAnimationController yang sama seperti FindPou.
/// </summary>
public class RumpangGameManager : MonoBehaviour
{
    [Serializable]
    private class QuestionData
    {
        public int pointPerCorrect;
        public int passScore;
        public QuestionItem[] questions;
    }

    [Serializable]
    private class QuestionItem
    {
        public string text;
        public string answer;
    }

    [Serializable]
    private class LayoutData
    {
        public LayoutItem[] items;
    }

    [Serializable]
    private class LayoutItem
    {
        public int column;
        public int row;
        public string name;
        public float x;
        public float y;
        public float width;
        public float height;
    }

    private sealed class BlankSlot
    {
        public RectTransform rect;
        public string answer;
        public RumpangAnswerTile occupant;
    }

    private const int DefaultPointPerCorrect = 20;

    private static readonly Regex BlankPattern = new Regex("_{2,}");

    [Header("DATA - ISI MANUAL")]
    [Tooltip("JSON 'Rumpang soal' (soal + kunci jawaban + poin).")]
    [SerializeField] private TextAsset questionJson;

    [Tooltip("JSON 'Rumpang lokasi kotak jawaban_UNITY_POSITIONS'. Item bernama 'N' = pusat tiap kotak jawaban.")]
    [SerializeField] private TextAsset layoutJson;

    [Header("PREFAB - ISI MANUAL")]
    [Tooltip("Prefab 'Soal_Rumpang' (TMP teks soal).")]
    [SerializeField] private TMP_Text soalTextPrefab;

    [Tooltip("Prefab 'Fill rumpang' (Image kotak rumpang).")]
    [SerializeField] private Image fillRumpangPrefab;

    [Tooltip("Prefab 'Kotak Jawaban_Rumpang' (harus punya RumpangAnswerTile di root).")]
    [SerializeField] private RumpangAnswerTile answerTilePrefab;

    [Header("AREA SOAL")]
    [Tooltip("GameObject 'Isi soal' -- area tempat semua baris soal & rumpang dibuat.")]
    [SerializeField] private RectTransform isiSoalArea;

    [Tooltip("Instance prefab yang tersisa di scene (mis. Soal_Rumpang, Fill rumpang, Kotak Jawaban_Rumpang di luar layar) -- disembunyikan saat game mulai supaya tidak tercampur dengan hasil kode.")]
    [SerializeField] private RectTransform[] sceneTemplatesToHide;

    [Header("JARAK TEKS <-> RUMPANG (acuan dari soal 1)")]
    [Tooltip("Jarak antara tepi kiri area dan objek pertama di baris. Acuan: Fill rumpang x = 4.")]
    [SerializeField] private float leftMargin = 4f;

    [Tooltip("Jarak dari tepi kanan Fill rumpang ke awal teks sesudahnya. Acuan: teks x 308.1519 - (rumpang x 4 + lebar 276) = 28.1519.")]
    [SerializeField] private float gapBlankToText = 28.1519f;

    [Tooltip("Jarak dari akhir teks ke tepi kiri Fill rumpang (teks sebelum rumpang, saat rumpang di tengah/akhir kalimat).")]
    [SerializeField] private float gapTextToBlank = 28.1519f;

    [Tooltip("Jarak rumpang ke tanda baca yang langsung menempel (mis. titik pada 'Bumi mengelilingi ______.').")]
    [SerializeField] private float gapPunctuation = 6f;

    [Tooltip("Selisih Y teks terhadap Fill rumpang. Acuan: teks y 240.4863 - rumpang y 241.5 = -1.0137.")]
    [SerializeField] private float textYOffset = -1.0137f;

    [Header("DRAG & SNAP")]
    [Tooltip("Kotak dianggap 'dekat rumpang' bila pusatnya berada dalam area rumpang yang diperlebar sebanyak ini (px) di semua sisi.")]
    [Min(0f)]
    [SerializeField] private float snapMargin = 70f;

    [Tooltip("Durasi kotak meluncur pas ke rumpang / kembali ke posisi awal.")]
    [Min(0f)]
    [SerializeField] private float snapDuration = 0.14f;

    [Tooltip("Acak posisi kotak jawaban. Bila false, urutan kotak = urutan soal.")]
    [SerializeField] private bool shuffleAnswers = true;

    [Header("HASIL & SKOR")]
    [Tooltip("Jeda antar kotak saat BG Benar/Salah ditampilkan berurutan.")]
    [Min(0f)]
    [SerializeField] private float resultRevealStagger = 0.15f;

    [Tooltip("Jeda setelah semua kotak menampilkan Benar/Salah sebelum panel Skor muncul.")]
    [Min(0f)]
    [SerializeField] private float skorDelay = 1.5f;

    [SerializeField] private GameObject skorRoot;
    [SerializeField] private TMP_Text nilaiSkorFinal;
    [SerializeField] private GameObject menangRoot;
    [SerializeField] private GameObject kalahRoot;

    [Tooltip("SkorAnimationController pada parent 'Skor' (animasi sama dengan FindPou).")]
    [SerializeField] private SkorAnimationController skorAnimationController;

    [Tooltip("Object yang disembunyikan begitu Skor tampil: Soal, Petunjuk 1, Petunjuk 2. (Kotak jawaban ikut disembunyikan otomatis.) JANGAN masukkan Layer 13 -- itu BG dan harus tetap tampil di balik kotak gelap.")]
    [SerializeField] private GameObject[] hideOnSkor;

    [Header("KOTAK GELAP DI BELAKANG SKOR (DIBUAT LEWAT KODE)")]
    [SerializeField] private Color dimColor = new Color(0f, 0f, 0f, 0.59f);
    [SerializeField] private Vector2 dimSize = new Vector2(2400f, 1080f);

    [Header("DEBUG")]
    [SerializeField] private bool debugLog = true;

    private readonly List<BlankSlot> slots = new List<BlankSlot>();
    private readonly List<RumpangAnswerTile> tiles = new List<RumpangAnswerTile>();
    private readonly List<GameObject> spawnedRowObjects = new List<GameObject>();

    private RectTransform rootRect;
    private RectTransform tileContainer;
    private GameObject dimObject;

    private RumpangAnswerTile draggingTile;
    private BlankSlot dragOriginSlot;

    private int pointPerCorrect = DefaultPointPerCorrect;
    private int passScore;
    private bool finished;

    /// <summary>Skor terakhir (setelah semua rumpang terisi).</summary>
    public int LastScore { get; private set; }

    private void Awake()
    {
        rootRect = (RectTransform)transform;

        if (sceneTemplatesToHide == null)
            return;

        foreach (RectTransform template in sceneTemplatesToHide)
        {
            if (template != null)
                template.gameObject.SetActive(false);
        }
    }

    private void Start()
    {
        Build();

        if (skorRoot != null)
            skorRoot.SetActive(false);
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }

    // ================================================================
    // BUILD
    // ================================================================

    public void Build()
    {
        StopAllCoroutines();
        ClearBoard();

        if (!ValidateReferences())
            return;

        QuestionData data = ParseJson<QuestionData>(questionJson, "soal");
        LayoutData layout = ParseJson<LayoutData>(layoutJson, "posisi kotak jawaban");

        if (data == null || layout == null)
            return;

        if (data.questions == null || data.questions.Length == 0)
        {
            Debug.LogError("Rumpang: JSON soal tidak berisi 'questions'.");
            return;
        }

        pointPerCorrect = data.pointPerCorrect > 0 ? data.pointPerCorrect : DefaultPointPerCorrect;
        passScore = data.passScore;

        BuildQuestionRows(data.questions);
        BuildAnswerTiles(data.questions, layout);
        BuildDimBackground();

        finished = false;
        draggingTile = null;
        dragOriginSlot = null;

        Log(
            $"Rumpang dibuat: {slots.Count} soal, {tiles.Count} kotak jawaban. " +
            $"Poin/soal {pointPerCorrect}, lulus bila skor > {passScore}."
        );
    }

    private bool ValidateReferences()
    {
        if (questionJson == null || layoutJson == null)
        {
            Debug.LogError("Rumpang: Question Json / Layout Json belum diisi.");
            return false;
        }

        if (soalTextPrefab == null || fillRumpangPrefab == null || answerTilePrefab == null)
        {
            Debug.LogError("Rumpang: Soal Text Prefab / Fill Rumpang Prefab / Answer Tile Prefab belum diisi.");
            return false;
        }

        if (isiSoalArea == null)
        {
            Debug.LogError("Rumpang: Isi Soal Area belum diisi.");
            return false;
        }

        if (skorRoot == null || menangRoot == null || kalahRoot == null)
        {
            Debug.LogError("Rumpang: Skor Root / Menang Root / Kalah Root belum diisi.");
            return false;
        }

        return true;
    }

    private static T ParseJson<T>(TextAsset asset, string label) where T : class
    {
        try
        {
            T result = JsonUtility.FromJson<T>(asset.text);

            if (result == null)
                Debug.LogError($"Rumpang: JSON {label} kosong / tidak valid.");

            return result;
        }
        catch (Exception e)
        {
            Debug.LogError($"Rumpang: gagal membaca JSON {label}.\n{e.Message}");
            return null;
        }
    }

    private void BuildQuestionRows(QuestionItem[] questions)
    {
        RectTransform fillRect = fillRumpangPrefab.rectTransform;
        float rowHeight = fillRect.sizeDelta.y;
        float areaHeight = isiSoalArea.rect.height;

        int count = questions.Length;

        // Baris pertama menempel di tepi atas area, baris terakhir di tepi
        // bawah; sisanya dibagi rata.
        float firstY = areaHeight * 0.5f - rowHeight * 0.5f;
        float pitch = count > 1 ? (areaHeight - rowHeight) / (count - 1) : 0f;

        for (int i = 0; i < count; i++)
        {
            float y = firstY - i * pitch;
            BuildRow(i, questions[i], y);
        }
    }

    private void BuildRow(int index, QuestionItem question, float y)
    {
        string text = question.text ?? string.Empty;
        Match blank = BlankPattern.Match(text);

        if (!blank.Success)
        {
            Debug.LogWarning($"Rumpang: soal {index + 1} tidak punya rumpang ('______'): \"{text}\".");
            return;
        }

        string before = text.Substring(0, blank.Index);
        string after = text.Substring(blank.Index + blank.Length);

        string beforeTrimmed = before.Trim();
        string afterTrimmed = after.Trim();

        float x = leftMargin;

        if (beforeTrimmed.Length > 0)
        {
            float width = SpawnText(beforeTrimmed, $"Soal {index + 1} - teks 1", x, y);
            bool spaced = before.Length > 0 && char.IsWhiteSpace(before[before.Length - 1]);

            x += width + (spaced ? gapTextToBlank : gapPunctuation);
        }

        Image fill = Instantiate(fillRumpangPrefab, isiSoalArea);
        fill.name = $"Rumpang {index + 1}";
        fill.raycastTarget = false;
        spawnedRowObjects.Add(fill.gameObject);

        RectTransform fillRect = fill.rectTransform;
        SetLeftMiddle(fillRect, x, y);

        slots.Add(new BlankSlot
        {
            rect = fillRect,
            answer = (question.answer ?? string.Empty).Trim()
        });

        x += fillRect.sizeDelta.x;

        if (afterTrimmed.Length > 0)
        {
            bool spaced = after.Length > 0 && char.IsWhiteSpace(after[0]);

            x += spaced ? gapBlankToText : gapPunctuation;

            SpawnText(afterTrimmed, $"Soal {index + 1} - teks 2", x, y);
        }
    }

    /// <summary>Buat satu teks (tanpa wrap, pivot middle-left). Mengembalikan lebar teks.</summary>
    private float SpawnText(string content, string objectName, float x, float y)
    {
        TMP_Text text = Instantiate(soalTextPrefab, isiSoalArea);
        text.name = objectName;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        // Vertikal = Middle (metrik baris, sama dengan prefab), BUKAN Midline:
        // Midline menengahkan berdasarkan bentuk glyph, sehingga teks pendek
        // seperti "." naik ke tengah dan tidak sebaris dengan teks lain.
        text.horizontalAlignment = HorizontalAlignmentOptions.Left;
        text.verticalAlignment = VerticalAlignmentOptions.Middle;
        text.text = content;
        text.ForceMeshUpdate();
        spawnedRowObjects.Add(text.gameObject);

        float width = text.preferredWidth;

        RectTransform rect = text.rectTransform;
        SetLeftMiddle(rect, x, y + textYOffset);
        rect.sizeDelta = new Vector2(width, fillRumpangPrefab.rectTransform.sizeDelta.y);

        return width;
    }

    /// <summary>Anchor kiri-tengah area, pivot middle-left, posisi (x dari tepi kiri, y dari tengah).</summary>
    private static void SetLeftMiddle(RectTransform rect, float x, float y)
    {
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
    }

    private void BuildAnswerTiles(QuestionItem[] questions, LayoutData layout)
    {
        List<LayoutItem> positions = new List<LayoutItem>();

        if (layout.items != null)
        {
            foreach (LayoutItem item in layout.items)
            {
                if (item != null && string.Equals(item.name, "N", StringComparison.Ordinal))
                    positions.Add(item);
            }
        }

        // Kiri -> kanan.
        positions.Sort((a, b) => a.x.CompareTo(b.x));

        if (positions.Count < questions.Length)
        {
            Debug.LogWarning(
                $"Rumpang: posisi kotak jawaban ('N') hanya {positions.Count}, soal {questions.Length}. " +
                "Kotak yang kelebihan tidak dibuat."
            );
        }

        List<string> answers = new List<string>();

        foreach (QuestionItem question in questions)
            answers.Add((question.answer ?? string.Empty).Trim());

        if (shuffleAnswers)
            ShuffleAnswers(answers);

        tileContainer = CreateContainer("Jawaban Rumpang");

        int tileCount = Mathf.Min(answers.Count, positions.Count);

        for (int i = 0; i < tileCount; i++)
        {
            RumpangAnswerTile tile = Instantiate(answerTilePrefab, tileContainer);
            tile.name = $"Kotak Jawaban {i + 1} ({answers[i]})";

            tile.Initialize(answers[i], Vector2.zero);

            Vector3 worldCenter = tileContainer.TransformPoint(
                new Vector3(positions[i].x, positions[i].y, 0f)
            );

            Vector2 home = AnchoredForVisualCenterAt(tile, worldCenter);

            tile.SetHomePosition(home);
            tile.Rect.anchoredPosition = home;

            tile.CanBeginDrag = HandleCanBeginDrag;
            tile.DragBegan += HandleDragBegan;
            tile.DragEnded += HandleDragEnded;

            tiles.Add(tile);
        }
    }

    /// <summary>Acak urutan; hindari hasil yang sama persis dengan urutan soal.</summary>
    private static void ShuffleAnswers(List<string> answers)
    {
        List<string> original = new List<string>(answers);

        for (int attempt = 0; attempt < 10; attempt++)
        {
            for (int i = answers.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (answers[i], answers[j]) = (answers[j], answers[i]);
            }

            bool sameAsQuestionOrder = true;

            for (int i = 0; i < answers.Count; i++)
            {
                if (!string.Equals(answers[i], original[i], StringComparison.OrdinalIgnoreCase))
                {
                    sameAsQuestionOrder = false;
                    break;
                }
            }

            if (!sameAsQuestionOrder)
                return;
        }
    }

    /// <summary>
    /// Container kotak jawaban: dibuat tepat SEBELUM Skor di hierarki supaya
    /// tampil di atas Soal/Petunjuk tetapi di bawah Skor. Koordinat lokalnya
    /// sama dengan koordinat JSON (tengah 2400x1080).
    /// </summary>
    private RectTransform CreateContainer(string objectName)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.layer = skorRoot.layer;

        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(rootRect, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = rootRect.rect.size;
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = Vector3.one;

        PlaceBeforeSkor(rect);

        return rect;
    }

    private void BuildDimBackground()
    {
        dimObject = new GameObject("Skor Dim Background", typeof(RectTransform), typeof(Image));
        dimObject.layer = skorRoot.layer;

        RectTransform rect = (RectTransform)dimObject.transform;
        rect.SetParent(rootRect, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = dimSize;
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = Vector3.one;

        Image image = dimObject.GetComponent<Image>();
        image.color = dimColor;
        image.raycastTarget = true;

        PlaceBeforeSkor(rect);

        dimObject.SetActive(false);
    }

    private void PlaceBeforeSkor(RectTransform rect)
    {
        if (skorRoot == null || skorRoot.transform.parent != rootRect)
            return;

        int skorIndex = skorRoot.transform.GetSiblingIndex();

        // Objek yang sudah berada sebelum Skor bergeser satu indeks saat
        // dipindah, jadi targetnya skorIndex - 1 agar tetap tepat di belakang Skor.
        int target = rect.GetSiblingIndex() < skorIndex ? skorIndex - 1 : skorIndex;

        rect.SetSiblingIndex(target);
    }

    private void ClearBoard()
    {
        foreach (GameObject spawned in spawnedRowObjects)
        {
            if (spawned != null)
                DestroyTarget(spawned);
        }

        spawnedRowObjects.Clear();
        slots.Clear();

        tiles.Clear();

        if (tileContainer != null)
            DestroyTarget(tileContainer.gameObject);

        if (dimObject != null)
            DestroyTarget(dimObject);

        tileContainer = null;
        dimObject = null;
    }

    private static void DestroyTarget(GameObject target)
    {
        if (Application.isPlaying)
            Destroy(target);
        else
            DestroyImmediate(target);
    }

    // ================================================================
    // DRAG & SNAP
    // ================================================================

    private bool HandleCanBeginDrag(RumpangAnswerTile tile)
    {
        return !finished && draggingTile == null;
    }

    private void HandleDragBegan(RumpangAnswerTile tile)
    {
        draggingTile = tile;
        dragOriginSlot = FindSlotOf(tile);

        // Kotak yang diangkat melepaskan rumpangnya.
        if (dragOriginSlot != null)
            dragOriginSlot.occupant = null;
    }

    private void HandleDragEnded(RumpangAnswerTile tile)
    {
        if (draggingTile != tile)
            return;

        BlankSlot origin = dragOriginSlot;

        draggingTile = null;
        dragOriginSlot = null;

        BlankSlot target = FindDropSlot(tile);

        if (target == null)
        {
            SendHome(tile);
            return;
        }

        RumpangAnswerTile occupant = target.occupant;

        if (occupant != null && occupant != tile)
        {
            // Tukar bila kotak ini berasal dari rumpang lain; kalau tidak,
            // kotak lama kembali ke posisi awalnya.
            if (origin != null)
                PlaceInSlot(occupant, origin);
            else
                SendHome(occupant);
        }

        PlaceInSlot(tile, target);
        CheckCompleted();
    }

    private BlankSlot FindDropSlot(RumpangAnswerTile tile)
    {
        Vector3 tileCenter = tile.VisualCenterWorld;

        BlankSlot best = null;
        float bestDistance = float.MaxValue;

        foreach (BlankSlot slot in slots)
        {
            Rect area = slot.rect.rect;
            Vector2 slotCenter = area.center;
            Vector2 local = slot.rect.InverseTransformPoint(tileCenter);

            area.xMin -= snapMargin;
            area.xMax += snapMargin;
            area.yMin -= snapMargin;
            area.yMax += snapMargin;

            if (!area.Contains(local))
                continue;

            float distance = (local - slotCenter).sqrMagnitude;

            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = slot;
            }
        }

        return best;
    }

    private BlankSlot FindSlotOf(RumpangAnswerTile tile)
    {
        foreach (BlankSlot slot in slots)
        {
            if (slot.occupant == tile)
                return slot;
        }

        return null;
    }

    /// <summary>Pusat kotak dipasang tepat di pusat rumpang.</summary>
    private void PlaceInSlot(RumpangAnswerTile tile, BlankSlot slot)
    {
        slot.occupant = tile;

        Vector3 slotCenter = slot.rect.TransformPoint(slot.rect.rect.center);

        tile.MoveTo(AnchoredForVisualCenterAt(tile, slotCenter), snapDuration);
    }

    private void SendHome(RumpangAnswerTile tile)
    {
        BlankSlot slot = FindSlotOf(tile);

        if (slot != null)
            slot.occupant = null;

        tile.MoveTo(tile.HomePosition, snapDuration);
    }

    /// <summary>
    /// anchoredPosition root kotak (di container) agar pusat visual kotak
    /// ('Normal') jatuh di titik world yang diminta.
    /// </summary>
    private Vector2 AnchoredForVisualCenterAt(RumpangAnswerTile tile, Vector3 worldCenter)
    {
        Vector3 rootTarget = worldCenter - (tile.VisualCenterWorld - tile.transform.position);

        Vector3 local = tileContainer.InverseTransformPoint(rootTarget);

        return new Vector2(local.x, local.y);
    }

    // ================================================================
    // HASIL & SKOR
    // ================================================================

    private void CheckCompleted()
    {
        if (finished || slots.Count == 0)
            return;

        foreach (BlankSlot slot in slots)
        {
            if (slot.occupant == null)
                return;
        }

        finished = true;
        StartCoroutine(FinishRoutine());
    }

    private IEnumerator FinishRoutine()
    {
        foreach (RumpangAnswerTile tile in tiles)
            tile.SetInteractable(false);

        // Tunggu kotak terakhir selesai meluncur pas ke rumpang.
        yield return new WaitForSecondsRealtime(snapDuration + 0.1f);

        int correctCount = 0;

        for (int i = 0; i < slots.Count; i++)
        {
            BlankSlot slot = slots[i];

            bool correct = string.Equals(
                slot.occupant.Answer,
                slot.answer,
                StringComparison.OrdinalIgnoreCase
            );

            if (correct)
                correctCount++;

            slot.occupant.ShowResult(correct, i * resultRevealStagger);

            Log($"Soal {i + 1}: '{slot.occupant.Answer}' (kunci '{slot.answer}') -> {(correct ? "BENAR" : "SALAH")}");
        }

        LastScore = correctCount * pointPerCorrect;

        Log($"Benar {correctCount}/{slots.Count}, skor {LastScore} (lulus bila > {passScore}).");

        yield return new WaitForSecondsRealtime(
            slots.Count * resultRevealStagger + skorDelay
        );

        ShowSkor(LastScore);
    }

    private void ShowSkor(int score)
    {
        bool win = score > passScore;

        // Soal, jawaban, Petunjuk 1 & 2 disembunyikan (Layer 13 = BG, tetap tampil).
        if (hideOnSkor != null)
        {
            foreach (GameObject target in hideOnSkor)
            {
                if (target != null)
                    target.SetActive(false);
            }
        }

        if (tileContainer != null)
            tileContainer.gameObject.SetActive(false);

        // Kotak hitam 59% tepat di belakang Skor.
        if (dimObject != null)
        {
            PlaceBeforeSkor((RectTransform)dimObject.transform);
            dimObject.SetActive(true);
        }

        // Aktifkan Skor dulu -- ini juga yang memicu OnEnable()
        // SkorAnimationController (PrepareHidden) supaya semua target
        // animasinya mulai dari kondisi tersembunyi yang bersih.
        skorRoot.SetActive(true);

        if (nilaiSkorFinal != null)
            nilaiSkorFinal.text = score.ToString();

        // Parent Menang/Kalah harus aktif dulu supaya child yang
        // dianimasikan SkorAnimationController benar-benar bisa terlihat.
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

    private void Log(string message)
    {
        if (debugLog)
            Debug.Log($"RumpangGameManager: {message}");
    }
}
