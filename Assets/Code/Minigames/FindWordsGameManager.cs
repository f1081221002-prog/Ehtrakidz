using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Manager minigame Find Words (cari kata astronomi di grid huruf).
///
/// PASANG SCRIPT DI GAMEOBJECT "Find Words" (root canvas 2400x1080).
/// Semua reference diisi MANUAL di Inspector. Script TIDAK mencari object
/// berdasarkan nama.
///
/// SISTEM:
/// - Kotak huruf dibuat dari JSON posisi 'find words - kotak posisi'
///   (koordinat canvas 2400x1080, origin tengah; jumlah, posisi & ukuran
///   mengikuti file itu) sebagai anak "Huruf Kotak".
/// - Kata kunci + kata pengecoh dibaca dari JSON 'Find Words kunci jawaban'.
///   Setiap game baru (Build) posisi kata DIACAK, sisa kotak diisi huruf acak.
/// - User menekan huruf awal lalu menyeret garis BIRU lurus (horizontal,
///   vertikal, atau diagonal) ke huruf akhir. Garis menempel ke kotak
///   terdekat pada arah tarikan. Boleh dari ujung mana pun.
/// - Dilepas dan hurufnya membentuk kata kunci: kotak-kotaknya berubah ke
///   'Kotak huruf_success' dengan animasi timbul (sama seperti TTS) dan kata
///   masuk ke daftar di panel Daftar kata (kata pertama di x 666.5, y 180,
///   berikutnya rapi ke bawah).
/// - Semua kata kunci ketemu: BG Daftar kata, BG Huruf, Huruf Kotak, dan
///   Judul disembunyikan, kotak hitam (2400x1080, 59%) dibuat lewat kode tepat di
///   belakang Skor, lalu Skor muncul (selalu 100 -- seperti TTS) dengan
///   animasi SkorAnimationController yang sama seperti FindPou.
/// </summary>
public class FindWordsGameManager : MonoBehaviour,
    IPointerDownHandler,
    IDragHandler,
    IPointerUpHandler
{
    [Serializable]
    private class WordData
    {
        public string[] keyWords;
        public string[] distractorWords;
        public int distractorCount;
        public bool allowDiagonal;
        public bool allowReverse;
        public string fillerLetters;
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

    private sealed class KeyWord
    {
        public string text;
        public bool found;
        public readonly List<Vector2Int> cells = new List<Vector2Int>();
    }

    private const string DefaultFiller = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

    [Header("DATA - ISI MANUAL")]
    [Tooltip("JSON 'Find Words kunci jawaban' (kata kunci + pengecoh + pengaturan acak).")]
    [SerializeField] private TextAsset wordsJson;

    [Tooltip("JSON 'find words - kotak posisi_UNITY_POSITIONS' (posisi kotak huruf).")]
    [SerializeField] private TextAsset layoutJson;

    [Header("PREFAB - ISI MANUAL")]
    [Tooltip("Prefab 'Huruf Kotak_Find Words' (harus punya FindWordsCell di root).")]
    [SerializeField] private FindWordsCell cellPrefab;

    [Tooltip("Prefab 'Daftar kata ditemukan_Find Words' (harus punya FindWordsListEntry di root).")]
    [SerializeField] private FindWordsListEntry listEntryPrefab;

    [Header("AREA")]
    [Tooltip("GameObject 'Huruf Kotak' -- parent semua kotak huruf & garis. Koordinat JSON dianggap koordinat canvas (2400x1080, tengah); posisi Huruf Kotak sendiri otomatis dikompensasi.")]
    [SerializeField] private RectTransform gridContainer;

    [Tooltip("Instance prefab yang tersisa di scene (mis. Huruf Kotak_Find Words & Daftar kata ditemukan_Find Words) -- disembunyikan saat game mulai supaya tidak tercampur dengan hasil kode.")]
    [SerializeField] private RectTransform[] sceneTemplatesToHide;

    [Tooltip("Item JSON dengan lebar DAN tinggi >= nilai ini dianggap kotak huruf (item kecil = placeholder teks huruf, diabaikan).")]
    [Min(1f)]
    [SerializeField] private float minCellSize = 40f;

    [Tooltip("Toleransi selisih sumbu (px) agar dua kotak dianggap satu baris/kolom (di JSON ada selisih 0.5-2px).")]
    [Min(0f)]
    [SerializeField] private float axisTolerance = 20f;

    [Header("DAFTAR KATA DITEMUKAN")]
    [Tooltip("Posisi (koordinat canvas, tengah) kata pertama. Sesuai permintaan: x 666.5, y 180.")]
    [SerializeField] private Vector2 listFirstPosition = new Vector2(666.5f, 180f);

    [Tooltip("Jarak vertikal antar kata (kata kedua dst rapi di bawahnya).")]
    [Min(0f)]
    [SerializeField] private float listSpacing = 64f;

    [Header("GARIS HUBUNG (BIRU)")]
    [SerializeField] private Color lineColor = new Color(0.16f, 0.47f, 1f, 0.6f);

    [Min(1f)]
    [SerializeField] private float lineThickness = 46f;

    [Tooltip("Jarak maksimum (px) dari pusat kotak agar tekanan dianggap mengenai kotak itu.")]
    [Min(1f)]
    [SerializeField] private float pickRadius = 50f;

    [Header("ANIMASI")]
    [Tooltip("Jeda antar kotak saat animasi success satu kata dimulai (efek berurutan, sama seperti TTS).")]
    [Min(0f)]
    [SerializeField] private float successStagger = 0.08f;

    [Tooltip("Jeda setelah kata terakhir ketemu sebelum Skor muncul (supaya animasi success selesai dulu).")]
    [Min(0f)]
    [SerializeField] private float allFoundDelay = 1.2f;

    [Header("GENERATE")]
    [Min(1)]
    [SerializeField] private int maxGenerateAttempts = 100;

    [Header("SKOR AKHIR")]
    [SerializeField] private GameObject skorRoot;
    [SerializeField] private TMP_Text nilaiSkorFinal;
    [SerializeField] private GameObject menangRoot;
    [SerializeField] private GameObject kalahRoot;

    [Tooltip("Skor akhir. Semua kata harus ketemu (seperti TTS), jadi selalu 100.")]
    [Min(0)]
    [SerializeField] private int finalScore = 100;

    [Tooltip("SkorAnimationController pada parent 'Skor' (animasi sama dengan FindPou).")]
    [SerializeField] private SkorAnimationController skorAnimationController;

    [Tooltip("Object yang disembunyikan begitu Skor tampil: BG Daftar kata, BG Huruf, Huruf Kotak, Judul. (Daftar kata yang ditemukan ikut disembunyikan otomatis.)")]
    [SerializeField] private GameObject[] hideOnSkor;

    [Header("KOTAK GELAP DI BELAKANG SKOR (DIBUAT LEWAT KODE)")]
    [SerializeField] private Color dimColor = new Color(0f, 0f, 0f, 0.59f);
    [SerializeField] private Vector2 dimSize = new Vector2(2400f, 1080f);

    [Header("GAME")]
    [SerializeField] private bool buildOnStart = true;
    [SerializeField] private bool debugLog = true;

    private static readonly Vector2Int[] AllDirections =
    {
        new Vector2Int(0, 1),
        new Vector2Int(1, 0),
        new Vector2Int(0, -1),
        new Vector2Int(-1, 0),
        new Vector2Int(1, 1),
        new Vector2Int(1, -1),
        new Vector2Int(-1, 1),
        new Vector2Int(-1, -1)
    };

    private readonly List<KeyWord> keyWords = new List<KeyWord>();
    private readonly List<GameObject> spawnedObjects = new List<GameObject>();

    private RectTransform rootRect;
    private RectTransform listContainer;
    private RectTransform lineContainer;
    private RectTransform lineSegment;
    private RectTransform lineStartDot;
    private RectTransform lineEndDot;
    private GameObject dimObject;
    private Sprite lineDotSprite;

    private FindWordsCell[,] cells;
    private Vector2[,] cellPositions;
    private int rowCount;
    private int columnCount;

    private bool selecting;
    private int activePointerId;
    private Vector2Int selectionStart;
    private Vector2Int selectionEnd;

    private int foundCount;
    private bool finished;

    public int TotalWordCount => keyWords.Count;
    public int FoundWordCount => foundCount;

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
        if (buildOnStart)
            Build();

        if (skorRoot != null)
            skorRoot.SetActive(false);
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        selecting = false;
    }

    private void OnDestroy()
    {
        // Sprite + texture ujung garis dibuat lewat kode (DontSave), jadi tidak
        // ikut dibersihkan otomatis saat scene ditutup.
        if (lineDotSprite == null)
            return;

        if (lineDotSprite.texture != null)
            Destroy(lineDotSprite.texture);

        Destroy(lineDotSprite);
        lineDotSprite = null;
    }

    // ================================================================
    // BUILD (game baru = posisi kata diacak ulang)
    // ================================================================

    public void Build()
    {
        StopAllCoroutines();
        ClearBoard();

        if (!ValidateReferences())
            return;

        WordData data = ParseJson<WordData>(wordsJson, "kata");
        LayoutData layout = ParseJson<LayoutData>(layoutJson, "posisi kotak");

        if (data == null || layout == null)
            return;

        List<string> keys = NormalizeWords(data.keyWords);

        if (keys.Count == 0)
        {
            Debug.LogError("Find Words: JSON kata tidak berisi 'keyWords'.");
            return;
        }

        if (!BuildGridGeometry(layout, out List<LayoutItem> boxes, out List<Vector2Int> boxIndices))
            return;

        List<string> decoys = PickDecoys(data, keys);
        List<Vector2Int> directions = BuildDirections(data);

        char[,] letters = Generate(keys, decoys, directions, data.fillerLetters);

        if (letters == null)
        {
            Debug.LogError(
                "Find Words: gagal menaruh semua kata kunci di grid " +
                $"({rowCount}x{columnCount}). Kurangi jumlah/panjang kata."
            );
            return;
        }

        SpawnCells(boxes, boxIndices, letters);
        BuildLine();

        listContainer = CreateRootLevelContainer("Daftar Kata Ditemukan");
        BuildDimBackground();

        finished = false;
        selecting = false;
        foundCount = 0;

        Log($"Find Words dibuat: grid {rowCount}x{columnCount}, kata {DescribeKeyWords()}.\n{DescribeGrid(letters)}");
    }

    private bool ValidateReferences()
    {
        if (wordsJson == null || layoutJson == null)
        {
            Debug.LogError("Find Words: Words Json / Layout Json belum diisi.");
            return false;
        }

        if (cellPrefab == null || listEntryPrefab == null || gridContainer == null)
        {
            Debug.LogError("Find Words: Cell Prefab / List Entry Prefab / Grid Container belum diisi.");
            return false;
        }

        if (skorRoot == null || menangRoot == null || kalahRoot == null)
        {
            Debug.LogError("Find Words: Skor Root / Menang Root / Kalah Root belum diisi.");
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
                Debug.LogError($"Find Words: JSON {label} kosong / tidak valid.");

            return result;
        }
        catch (Exception e)
        {
            Debug.LogError($"Find Words: gagal membaca JSON {label}.\n{e.Message}");
            return null;
        }
    }

    /// <summary>Kapital, hanya huruf, minimal 2 huruf, tanpa duplikat.</summary>
    private static List<string> NormalizeWords(string[] source)
    {
        List<string> result = new List<string>();

        if (source == null)
            return result;

        foreach (string raw in source)
        {
            if (string.IsNullOrEmpty(raw))
                continue;

            StringBuilder builder = new StringBuilder();

            foreach (char c in raw)
            {
                if (char.IsLetter(c))
                    builder.Append(char.ToUpperInvariant(c));
            }

            string word = builder.ToString();

            if (word.Length >= 2 && !result.Contains(word))
                result.Add(word);
        }

        return result;
    }

    private List<string> PickDecoys(WordData data, List<string> keys)
    {
        List<string> pool = new List<string>();

        foreach (string decoy in NormalizeWords(data.distractorWords))
        {
            bool overlapsKey = false;

            foreach (string key in keys)
            {
                if (key.Contains(decoy) || decoy.Contains(key))
                {
                    overlapsKey = true;
                    break;
                }
            }

            if (!overlapsKey)
                pool.Add(decoy);
        }

        Shuffle(pool);

        int count = Mathf.Clamp(data.distractorCount, 0, pool.Count);

        return pool.GetRange(0, count);
    }

    private static List<Vector2Int> BuildDirections(WordData data)
    {
        // Vector2Int(dRow, dColumn). Arah maju = ke kanan / ke bawah.
        List<Vector2Int> directions = new List<Vector2Int>
        {
            new Vector2Int(0, 1),
            new Vector2Int(1, 0)
        };

        if (data.allowDiagonal)
        {
            directions.Add(new Vector2Int(1, 1));
            directions.Add(new Vector2Int(-1, 1));
        }

        if (data.allowReverse)
        {
            int forwardCount = directions.Count;

            for (int i = 0; i < forwardCount; i++)
                directions.Add(-directions[i]);
        }

        return directions;
    }

    // ================================================================
    // GEOMETRI GRID DARI JSON
    // ================================================================

    private bool BuildGridGeometry(
        LayoutData layout,
        out List<LayoutItem> boxes,
        out List<Vector2Int> boxIndices)
    {
        boxes = new List<LayoutItem>();
        boxIndices = new List<Vector2Int>();

        if (layout.items != null)
        {
            foreach (LayoutItem item in layout.items)
            {
                if (item != null && item.width >= minCellSize && item.height >= minCellSize)
                    boxes.Add(item);
            }
        }

        if (boxes.Count == 0)
        {
            Debug.LogError("Find Words: JSON posisi tidak berisi kotak huruf.");
            return false;
        }

        List<float> xs = Cluster(boxes, item => item.x, false);
        List<float> ys = Cluster(boxes, item => item.y, true);

        columnCount = xs.Count;
        rowCount = ys.Count;

        HashSet<Vector2Int> used = new HashSet<Vector2Int>();

        foreach (LayoutItem item in boxes)
        {
            Vector2Int index = new Vector2Int(NearestIndex(ys, item.y), NearestIndex(xs, item.x));

            if (!used.Add(index))
                Debug.LogWarning($"Find Words: dua kotak menempati baris {index.x + 1} kolom {index.y + 1}.");

            boxIndices.Add(index);
        }

        if (boxes.Count != rowCount * columnCount)
        {
            Debug.LogWarning(
                $"Find Words: jumlah kotak {boxes.Count} tidak sama dengan {rowCount}x{columnCount}. " +
                "Ada kotak yang kosong/dobel."
            );
        }

        return true;
    }

    /// <summary>Kumpulkan nilai sumbu yang unik (selisih kecil dianggap sama), terurut.</summary>
    private List<float> Cluster(List<LayoutItem> items, Func<LayoutItem, float> selector, bool descending)
    {
        List<float> values = new List<float>();

        foreach (LayoutItem item in items)
            values.Add(selector(item));

        values.Sort();

        if (descending)
            values.Reverse();

        List<float> clusters = new List<float>();
        float sum = 0f;
        int count = 0;
        float last = 0f;

        foreach (float value in values)
        {
            if (count > 0 && Mathf.Abs(value - last) > axisTolerance)
            {
                clusters.Add(sum / count);
                sum = 0f;
                count = 0;
            }

            sum += value;
            count++;
            last = value;
        }

        if (count > 0)
            clusters.Add(sum / count);

        return clusters;
    }

    private static int NearestIndex(List<float> clusters, float value)
    {
        int best = 0;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < clusters.Count; i++)
        {
            float distance = Mathf.Abs(clusters[i] - value);

            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = i;
            }
        }

        return best;
    }

    // ================================================================
    // GENERATOR HURUF ACAK
    // ================================================================

    private char[,] Generate(
        List<string> keys,
        List<string> decoys,
        List<Vector2Int> directions,
        string fillerLetters)
    {
        string filler = string.IsNullOrEmpty(fillerLetters)
            ? DefaultFiller
            : NormalizeFiller(fillerLetters);

        for (int attempt = 0; attempt < maxGenerateAttempts; attempt++)
        {
            char[,] grid = new char[rowCount, columnCount];
            List<KeyWord> placed = new List<KeyWord>();
            bool ok = true;

            foreach (string key in keys)
            {
                KeyWord word = new KeyWord { text = key };

                if (!PlaceWord(grid, key, directions, word.cells))
                {
                    ok = false;
                    break;
                }

                placed.Add(word);
            }

            if (!ok)
                continue;

            foreach (string decoy in decoys)
                PlaceWord(grid, decoy, directions, null);

            // Isi sisa kotak; ulangi bila ada kata kunci yang muncul lebih
            // dari satu kali secara kebetulan.
            for (int fillTry = 0; fillTry < 20; fillTry++)
            {
                char[,] filled = (char[,])grid.Clone();
                FillEmpty(filled, filler);

                if (AllKeysUnique(filled, keys))
                {
                    keyWords.Clear();
                    keyWords.AddRange(placed);
                    return filled;
                }
            }
        }

        return null;
    }

    private static string NormalizeFiller(string source)
    {
        StringBuilder builder = new StringBuilder();

        foreach (char c in source)
        {
            if (char.IsLetter(c))
                builder.Append(char.ToUpperInvariant(c));
        }

        return builder.Length > 0 ? builder.ToString() : DefaultFiller;
    }

    private bool PlaceWord(char[,] grid, string word, List<Vector2Int> directions, List<Vector2Int> outCells)
    {
        int length = word.Length;

        for (int attempt = 0; attempt < 300; attempt++)
        {
            Vector2Int direction = directions[UnityEngine.Random.Range(0, directions.Count)];

            if (!TryRandomStartRange(rowCount, length, direction.x, out int rowMin, out int rowMax) ||
                !TryRandomStartRange(columnCount, length, direction.y, out int colMin, out int colMax))
            {
                continue;
            }

            int row = UnityEngine.Random.Range(rowMin, rowMax + 1);
            int col = UnityEngine.Random.Range(colMin, colMax + 1);

            bool fits = true;

            for (int i = 0; i < length; i++)
            {
                char existing = grid[row + direction.x * i, col + direction.y * i];

                if (existing != '\0' && existing != word[i])
                {
                    fits = false;
                    break;
                }
            }

            if (!fits)
                continue;

            for (int i = 0; i < length; i++)
            {
                int r = row + direction.x * i;
                int c = col + direction.y * i;

                grid[r, c] = word[i];
                outCells?.Add(new Vector2Int(r, c));
            }

            return true;
        }

        return false;
    }

    private static bool TryRandomStartRange(int size, int length, int step, out int min, out int max)
    {
        if (step > 0)
        {
            min = 0;
            max = size - length;
        }
        else if (step < 0)
        {
            min = length - 1;
            max = size - 1;
        }
        else
        {
            min = 0;
            max = size - 1;
        }

        return max >= min;
    }

    private void FillEmpty(char[,] grid, string filler)
    {
        for (int r = 0; r < rowCount; r++)
        {
            for (int c = 0; c < columnCount; c++)
            {
                if (grid[r, c] == '\0')
                    grid[r, c] = filler[UnityEngine.Random.Range(0, filler.Length)];
            }
        }
    }

    private bool AllKeysUnique(char[,] grid, List<string> keys)
    {
        foreach (string key in keys)
        {
            if (CountOccurrences(grid, key) != 1)
                return false;
        }

        return true;
    }

    /// <summary>Berapa kali kata muncul di grid (semua 8 arah).</summary>
    private int CountOccurrences(char[,] grid, string word)
    {
        int count = 0;

        for (int r = 0; r < rowCount; r++)
        {
            for (int c = 0; c < columnCount; c++)
            {
                foreach (Vector2Int direction in AllDirections)
                {
                    if (MatchesAt(grid, word, r, c, direction))
                        count++;
                }
            }
        }

        return count;
    }

    private bool MatchesAt(char[,] grid, string word, int row, int col, Vector2Int direction)
    {
        for (int i = 0; i < word.Length; i++)
        {
            int r = row + direction.x * i;
            int c = col + direction.y * i;

            if (r < 0 || r >= rowCount || c < 0 || c >= columnCount || grid[r, c] != word[i])
                return false;
        }

        return true;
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
    // SPAWN
    // ================================================================

    private void SpawnCells(List<LayoutItem> boxes, List<Vector2Int> boxIndices, char[,] letters)
    {
        cells = new FindWordsCell[rowCount, columnCount];
        cellPositions = new Vector2[rowCount, columnCount];

        // Urut dari atas ke bawah, kiri ke kanan supaya tumpukan visual
        // konsisten (JSON: baris antar kotak lebih rapat dari tinggi kotak).
        List<int> order = new List<int>();

        for (int i = 0; i < boxes.Count; i++)
            order.Add(i);

        order.Sort((a, b) =>
        {
            int byRow = boxIndices[a].x.CompareTo(boxIndices[b].x);
            return byRow != 0 ? byRow : boxIndices[a].y.CompareTo(boxIndices[b].y);
        });

        foreach (int i in order)
        {
            LayoutItem item = boxes[i];
            Vector2Int index = boxIndices[i];

            if (cells[index.x, index.y] != null)
                continue;

            // JSON = koordinat canvas (tengah) -> ubah ke ruang lokal Huruf Kotak.
            Vector3 world = rootRect.TransformPoint(new Vector3(item.x, item.y, 0f));
            Vector3 local = gridContainer.InverseTransformPoint(world);
            Vector2 position = new Vector2(local.x, local.y);

            FindWordsCell cell = Instantiate(cellPrefab, gridContainer);
            cell.name = $"Huruf {letters[index.x, index.y]} (R{index.x + 1} C{index.y + 1})";

            RectTransform rect = (RectTransform)cell.transform;
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(item.width, item.height);

            cell.Initialize(letters[index.x, index.y], index.x, index.y);

            cells[index.x, index.y] = cell;
            cellPositions[index.x, index.y] = position;
            spawnedObjects.Add(cell.gameObject);
        }
    }

    /// <summary>
    /// Container selevel root game (sama ukuran/koordinat dengan canvas
    /// JSON), diletakkan tepat SEBELUM Skor supaya tampil di atas BG tetapi
    /// di bawah Skor.
    /// </summary>
    private RectTransform CreateRootLevelContainer(string objectName)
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
        spawnedObjects.Add(go);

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
        spawnedObjects.Add(dimObject);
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
        foreach (GameObject spawned in spawnedObjects)
        {
            if (spawned != null)
                DestroyTarget(spawned);
        }

        spawnedObjects.Clear();
        keyWords.Clear();

        cells = null;
        cellPositions = null;
        listContainer = null;
        lineContainer = null;
        lineSegment = null;
        lineStartDot = null;
        lineEndDot = null;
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
    // INPUT (tekan huruf awal -> seret -> lepas di huruf akhir)
    // ================================================================

    public void OnPointerDown(PointerEventData eventData)
    {
        if (finished || selecting || cells == null)
            return;

        if (!TryGetLocal(eventData, out Vector2 local))
            return;

        if (!TryFindCellAt(local, out Vector2Int start))
            return;

        selecting = true;
        activePointerId = eventData.pointerId;
        selectionStart = start;
        selectionEnd = start;

        RefreshLine();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!selecting || eventData.pointerId != activePointerId)
            return;

        if (!TryGetLocal(eventData, out Vector2 local))
            return;

        selectionEnd = ResolveEnd(selectionStart, local);
        RefreshLine();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!selecting || eventData.pointerId != activePointerId)
            return;

        selecting = false;

        if (TryGetLocal(eventData, out Vector2 local))
            selectionEnd = ResolveEnd(selectionStart, local);

        HideLine();
        EvaluateSelection();
    }

    private bool TryGetLocal(PointerEventData eventData, out Vector2 local)
    {
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(
            gridContainer,
            eventData.position,
            eventData.pressEventCamera,
            out local
        );
    }

    private bool TryFindCellAt(Vector2 local, out Vector2Int index)
    {
        index = default;

        float bestDistance = pickRadius;
        bool found = false;

        for (int r = 0; r < rowCount; r++)
        {
            for (int c = 0; c < columnCount; c++)
            {
                if (cells[r, c] == null)
                    continue;

                float distance = Vector2.Distance(local, cellPositions[r, c]);

                if (distance <= bestDistance)
                {
                    bestDistance = distance;
                    index = new Vector2Int(r, c);
                    found = true;
                }
            }
        }

        return found;
    }

    /// <summary>
    /// Ujung garis = kotak yang sejajar dengan kotak awal (horizontal,
    /// vertikal, atau diagonal 45 derajat) dan paling dekat dengan pointer.
    /// </summary>
    private Vector2Int ResolveEnd(Vector2Int start, Vector2 pointer)
    {
        Vector2Int best = start;
        float bestDistance = Vector2.Distance(pointer, cellPositions[start.x, start.y]);

        foreach (Vector2Int direction in AllDirections)
        {
            for (int k = 1; ; k++)
            {
                int r = start.x + direction.x * k;
                int c = start.y + direction.y * k;

                if (r < 0 || r >= rowCount || c < 0 || c >= columnCount || cells[r, c] == null)
                    break;

                float distance = Vector2.Distance(pointer, cellPositions[r, c]);

                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = new Vector2Int(r, c);
                }
            }
        }

        return best;
    }

    // ================================================================
    // GARIS BIRU (satu segmen lurus + ujung bulat, seperti Connect Pou)
    // ================================================================

    private void BuildLine()
    {
        GameObject containerObject = new GameObject("Garis Hubung", typeof(RectTransform));
        containerObject.layer = gridContainer.gameObject.layer;

        lineContainer = (RectTransform)containerObject.transform;
        lineContainer.SetParent(gridContainer, false);
        lineContainer.anchorMin = new Vector2(0.5f, 0.5f);
        lineContainer.anchorMax = new Vector2(0.5f, 0.5f);
        lineContainer.pivot = new Vector2(0.5f, 0.5f);
        lineContainer.anchoredPosition = Vector2.zero;
        lineContainer.SetAsLastSibling();

        spawnedObjects.Add(containerObject);

        lineSegment = CreateLinePart("Line Segment", null);
        lineStartDot = CreateLinePart("Line Start", EnsureLineDotSprite());
        lineEndDot = CreateLinePart("Line End", EnsureLineDotSprite());

        HideLine();
    }

    private RectTransform CreateLinePart(string objectName, Sprite sprite)
    {
        GameObject part = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );

        part.layer = gridContainer.gameObject.layer;

        RectTransform rect = (RectTransform)part.transform;
        rect.SetParent(lineContainer, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        Image image = part.GetComponent<Image>();
        image.sprite = sprite;
        image.color = lineColor;
        image.raycastTarget = false;

        return rect;
    }

    /// <summary>
    /// Sprite bulat solid (dibuat lewat kode, tidak perlu asset gambar)
    /// untuk ujung garis supaya kedua ujungnya ROUND.
    /// </summary>
    private Sprite EnsureLineDotSprite()
    {
        if (lineDotSprite != null)
            return lineDotSprite;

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

        lineDotSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            size
        );

        lineDotSprite.hideFlags = HideFlags.DontSave;

        return lineDotSprite;
    }

    private void RefreshLine()
    {
        if (lineContainer == null)
            return;

        // Kotak-kotak dibuat sebelum garis, tetapi pastikan garis selalu
        // paling depan di Huruf Kotak.
        lineContainer.SetAsLastSibling();

        Vector2 a = cellPositions[selectionStart.x, selectionStart.y];
        Vector2 b = cellPositions[selectionEnd.x, selectionEnd.y];
        Vector2 direction = b - a;
        float length = direction.magnitude;

        lineStartDot.gameObject.SetActive(true);
        lineStartDot.anchoredPosition = a;
        lineStartDot.sizeDelta = Vector2.one * lineThickness;

        lineEndDot.gameObject.SetActive(true);
        lineEndDot.anchoredPosition = b;
        lineEndDot.sizeDelta = Vector2.one * lineThickness;

        bool hasSegment = length > 0.5f;

        lineSegment.gameObject.SetActive(hasSegment);

        if (!hasSegment)
            return;

        lineSegment.anchoredPosition = (a + b) * 0.5f;
        lineSegment.sizeDelta = new Vector2(length, lineThickness);
        lineSegment.localRotation = Quaternion.Euler(
            0f,
            0f,
            Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg
        );
    }

    private void HideLine()
    {
        if (lineSegment != null)
            lineSegment.gameObject.SetActive(false);

        if (lineStartDot != null)
            lineStartDot.gameObject.SetActive(false);

        if (lineEndDot != null)
            lineEndDot.gameObject.SetActive(false);
    }

    // ================================================================
    // CEK KATA
    // ================================================================

    private void EvaluateSelection()
    {
        List<Vector2Int> path = BuildPath(selectionStart, selectionEnd);

        if (path.Count < 2)
            return;

        StringBuilder builder = new StringBuilder();

        foreach (Vector2Int index in path)
            builder.Append(cells[index.x, index.y].Letter);

        string forward = builder.ToString();
        string backward = Reverse(forward);

        foreach (KeyWord word in keyWords)
        {
            if (word.found)
                continue;

            if (word.text == forward || word.text == backward)
            {
                MarkFound(word, path);
                return;
            }
        }

        Log($"'{forward}' bukan kata kunci.");
    }

    private static List<Vector2Int> BuildPath(Vector2Int start, Vector2Int end)
    {
        List<Vector2Int> path = new List<Vector2Int>();

        int stepRow = Math.Sign(end.x - start.x);
        int stepCol = Math.Sign(end.y - start.y);
        int length = Mathf.Max(Mathf.Abs(end.x - start.x), Mathf.Abs(end.y - start.y));

        for (int i = 0; i <= length; i++)
            path.Add(new Vector2Int(start.x + stepRow * i, start.y + stepCol * i));

        return path;
    }

    private static string Reverse(string text)
    {
        char[] chars = text.ToCharArray();
        Array.Reverse(chars);

        return new string(chars);
    }

    private void MarkFound(KeyWord word, List<Vector2Int> path)
    {
        word.found = true;
        foundCount++;

        for (int i = 0; i < path.Count; i++)
        {
            FindWordsCell cell = cells[path[i].x, path[i].y];

            if (!cell.IsFound)
                cell.ShowSuccess(i * successStagger);
        }

        AddListEntry(word.text, foundCount - 1, path.Count * successStagger);

        Log($"Ketemu '{word.text}'. {foundCount}/{keyWords.Count}.");

        if (foundCount >= keyWords.Count)
        {
            finished = true;
            StartCoroutine(AllFoundRoutine());
        }
    }

    private void AddListEntry(string word, int slot, float delay)
    {
        FindWordsListEntry entry = Instantiate(listEntryPrefab, listContainer);
        entry.name = $"Kata {slot + 1} ({word})";

        RectTransform rect = entry.Rect;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = listFirstPosition + new Vector2(0f, -slot * listSpacing);

        entry.Show(word, delay);
    }

    // ================================================================
    // SKOR
    // ================================================================

    private IEnumerator AllFoundRoutine()
    {
        if (allFoundDelay > 0f)
            yield return new WaitForSeconds(allFoundDelay);

        ShowSkor();
    }

    private void ShowSkor()
    {
        // BG Daftar kata, BG Huruf, Huruf Kotak, Judul disembunyikan.
        if (hideOnSkor != null)
        {
            foreach (GameObject target in hideOnSkor)
            {
                if (target != null)
                    target.SetActive(false);
            }
        }

        // Daftar kata yang ditemukan ikut hilang bersama BG-nya.
        if (listContainer != null)
            listContainer.gameObject.SetActive(false);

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
            nilaiSkorFinal.text = finalScore.ToString();

        // Parent Menang harus aktif dulu supaya child yang dianimasikan
        // SkorAnimationController benar-benar bisa terlihat.
        menangRoot.SetActive(true);
        kalahRoot.SetActive(false);

        if (skorAnimationController != null)
            skorAnimationController.PlayWin();
    }

    // ================================================================
    // DEBUG
    // ================================================================

    private string DescribeKeyWords()
    {
        List<string> parts = new List<string>();

        foreach (KeyWord word in keyWords)
        {
            Vector2Int first = word.cells[0];
            Vector2Int last = word.cells[word.cells.Count - 1];

            parts.Add($"{word.text}(R{first.x + 1}C{first.y + 1}->R{last.x + 1}C{last.y + 1})");
        }

        return string.Join(", ", parts);
    }

    private string DescribeGrid(char[,] letters)
    {
        StringBuilder builder = new StringBuilder();

        for (int r = 0; r < rowCount; r++)
        {
            for (int c = 0; c < columnCount; c++)
                builder.Append(letters[r, c]).Append(' ');

            builder.AppendLine();
        }

        return builder.ToString();
    }

    private void Log(string message)
    {
        if (debugLog)
            Debug.Log($"FindWordsGameManager: {message}");
    }
}
