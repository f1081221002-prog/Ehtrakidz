using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manager minigame Remember (Pou Memory).
///
/// PASANG SCRIPT DI GAMEOBJECT "Kotak_Container".
///
/// SISTEM:
/// - 4 ronde: 2x2, 3x3, 4x4, 5x5.
/// - Grid GANJIL (3x3, 5x5) tidak punya jumlah kotak genap, jadi kotak
///   TEPAT DI TENGAH grid tidak diisi sama sekali (3x3 -> efektif 8
///   kotak/4 pasang, 5x5 -> efektif 24 kotak/12 pasang).
/// - Posisi 2x2/3x3/4x4 DITURUNKAN dari JSON mentah 5x5 (kolom/baris
///   dibuat merata dengan jarak antar-kolom/baris yang SAMA seperti di
///   JSON, dipusatkan di titik tengah grid yang sama) -- bukan file
///   posisi terpisah per ukuran grid.
/// - Sebelum ronde dimulai: semua kotak dibuka (tampil isi) selama
///   previewDuration untuk dihafal, lalu semua ditutup bersamaan.
/// - User boleh membuka 1 kotak bebas (klik lagi kotak yang sama =
///   tertutup lagi, tanpa dianggap percobaan). Begitu kotak KEDUA
///   dibuka: cocok -> keduanya tetap terbuka (matched, terkunci).
///   Tidak cocok -> setelah jeda singkat, keduanya otomatis tertutup
///   lagi.
/// - Begitu semua pasangan di ronde ini ketemu: OnRoundCompleted
///   dipicu. Flow manager luar (lihat RememberFlowManager) yang
///   menampilkan soal quiz lalu memanggil AdvanceRound().
/// </summary>
public class RememberGameManager : MonoBehaviour
{
    private static readonly int[] GridSizes = { 2, 3, 4, 5 };
    private const int MaxDistinctValues = 14;

    [Header("PREFAB & CONTAINER")]
    [Tooltip("Prefab 'Kotak Remember'.")]
    [SerializeField] private KotakRememberPiece piecePrefab;

    [Tooltip("RectTransform tempat semua kotak runtime dibuat (GameObject ini sendiri).")]
    [SerializeField] private RectTransform kotakContainer;

    [Header("LAYOUT JSON (mentah 5x5 -- posisi grid lain diturunkan dari sini)")]
    [SerializeField] private TextAsset positionLayout;

    [Header("TIMING")]
    [Tooltip("Berapa lama semua kotak tampil terbuka di awal ronde supaya bisa dihafal.")]
    [Min(0f)]
    [SerializeField] private float previewDuration = 2f;

    [Tooltip("Durasi SETENGAH animasi balik kartu (total 1 balik = 2x nilai ini).")]
    [Min(0.01f)]
    [SerializeField] private float flipHalfDuration = 0.18f;

    [Tooltip("Berapa lama 2 kotak yang TIDAK cocok tetap terbuka sebelum otomatis tertutup lagi.")]
    [Min(0f)]
    [SerializeField] private float mismatchHoldDuration = 0.35f;

    [Tooltip("Jeda sebelum kotak-kotak mulai tampil di awal ronde.")]
    [Min(0f)]
    [SerializeField] private float roundStartDelay = 0.3f;

    [Tooltip("Jeda setelah pasangan terakhir ronde ditemukan, sebelum OnRoundCompleted dipicu.")]
    [Min(0f)]
    [SerializeField] private float roundCompleteDelay = 0.4f;

    [Header("GAME")]
    [SerializeField] private bool playOnStart = true;
    [SerializeField] private bool useRandomSeed = true;
    [SerializeField] private int randomSeed = 0;

    [Header("DEBUG")]
    [SerializeField] private bool debugLog = true;

    /// <summary>Dipicu tepat setelah semua pasangan ronde berjalan ditemukan.</summary>
    public event Action OnRoundCompleted;

    private readonly List<KotakRememberPiece> activePieces = new();
    private readonly List<KotakRememberPiece> revealed = new();

    private int currentRoundIndex;
    private int matchedPairs;
    private int totalPairs;
    private bool inputLocked;
    private bool sessionActive;

    private PositionLayout rawLayout;
    private float columnSpacing;
    private float rowSpacing;
    private float gridCenterX;
    private float gridCenterY;
    private float cellWidth;
    private float cellHeight;

    [Serializable]
    private class PositionLayout
    {
        public int columns;
        public int rowsExpected;
        public PositionItem[] items;
    }

    [Serializable]
    private class PositionItem
    {
        public int column;
        public int row;
        public float x;
        public float y;
        public float width;
        public float height;
    }

    public int CurrentRound => currentRoundIndex + 1;
    public int CurrentGridSize => GridSizes[Mathf.Clamp(currentRoundIndex, 0, GridSizes.Length - 1)];
    public bool IsFinalRound => currentRoundIndex >= GridSizes.Length - 1;

    private void Start()
    {
        if (playOnStart)
            StartNewSession();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        ClearPieces();
        sessionActive = false;
        inputLocked = false;
    }

    public void StartNewSession()
    {
        if (!LoadLayout())
            return;

        UnityEngine.Random.InitState(
            useRandomSeed ? Environment.TickCount : randomSeed
        );

        currentRoundIndex = 0;
        sessionActive = true;

        BuildRound();
    }

    /// <summary>
    /// Dipanggil dari luar (mis. RememberFlowManager) setelah soal quiz
    /// ronde ini selesai dijawab, untuk lanjut ke ronde berikutnya.
    /// Jangan dipanggil kalau IsFinalRound sudah true.
    /// </summary>
    public void AdvanceRound()
    {
        if (!sessionActive || IsFinalRound)
            return;

        currentRoundIndex++;
        BuildRound();
    }

    private bool LoadLayout()
    {
        if (rawLayout != null)
            return true;

        if (positionLayout == null)
        {
            Debug.LogError("Remember: Position Layout JSON belum diisi.");
            return false;
        }

        try
        {
            rawLayout = JsonUtility.FromJson<PositionLayout>(positionLayout.text);
        }
        catch (Exception e)
        {
            Debug.LogError($"Remember: gagal membaca JSON.\n{e.Message}");
            return false;
        }

        if (rawLayout == null || rawLayout.items == null || rawLayout.items.Length == 0)
        {
            Debug.LogError("Remember: JSON tidak valid atau kosong.");
            return false;
        }

        ComputeGridMetrics();
        return true;
    }

    /// <summary>
    /// Menghitung jarak antar-kolom/baris, titik tengah grid, dan ukuran
    /// sel dari data mentah 5x5 -- dipakai untuk MEMBUAT posisi grid
    /// 2x2/3x3/4x4 yang senada (pusat & jarak sama) tanpa perlu file
    /// posisi terpisah per ukuran.
    /// </summary>
    private void ComputeGridMetrics()
    {
        List<float> xs = new();
        List<float> ys = new();

        foreach (PositionItem item in rawLayout.items)
        {
            if (!xs.Contains(item.x))
                xs.Add(item.x);

            if (!ys.Contains(item.y))
                ys.Add(item.y);
        }

        xs.Sort();
        ys.Sort();

        columnSpacing = xs.Count > 1 ? xs[1] - xs[0] : 200f;
        rowSpacing = ys.Count > 1 ? ys[1] - ys[0] : 170f;

        gridCenterX = (xs[0] + xs[xs.Count - 1]) * 0.5f;
        gridCenterY = (ys[0] + ys[ys.Count - 1]) * 0.5f;

        cellWidth = rawLayout.items[0].width;
        cellHeight = rawLayout.items[0].height;
    }

    /// <summary>
    /// Posisi kolom (x) dan baris (y) untuk grid size x size, dipusatkan
    /// di titik tengah yang sama dengan grid 5x5 mentah, memakai jarak
    /// antar-sel yang sama pula.
    /// </summary>
    private void ComputeAxisPositions(int size, out float[] xs, out float[] ys)
    {
        xs = new float[size];
        ys = new float[size];

        float half = (size - 1) * 0.5f;

        for (int c = 0; c < size; c++)
            xs[c] = gridCenterX + (c - half) * columnSpacing;

        // Baris 1 = paling atas (Y terbesar), sesuai data JSON asli.
        for (int r = 0; r < size; r++)
            ys[r] = gridCenterY + (half - r) * rowSpacing;
    }

    /// <summary>
    /// Sel (column,row 1-based) yang benar-benar dipakai untuk grid ini.
    /// Untuk ukuran ganjil, sel PALING TENGAH dilewati (lihat komentar
    /// class di atas).
    /// </summary>
    private List<Vector2Int> GetActiveCells(int size)
    {
        List<Vector2Int> cells = new(size * size);
        bool oddGrid = size % 2 == 1;
        int center = (size + 1) / 2;

        for (int row = 1; row <= size; row++)
        {
            for (int column = 1; column <= size; column++)
            {
                if (oddGrid && row == center && column == center)
                    continue;

                cells.Add(new Vector2Int(column, row));
            }
        }

        return cells;
    }

    private List<int> BuildShuffledValues(int pairCount)
    {
        List<int> valuePool = new(MaxDistinctValues);

        for (int v = 1; v <= MaxDistinctValues; v++)
            valuePool.Add(v);

        Shuffle(valuePool);

        List<int> chosen = valuePool.GetRange(0, Mathf.Min(pairCount, valuePool.Count));

        List<int> values = new(chosen.Count * 2);

        foreach (int v in chosen)
        {
            values.Add(v);
            values.Add(v);
        }

        Shuffle(values);

        return values;
    }

    private static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    private void BuildRound()
    {
        ClearPieces();
        inputLocked = true;

        int size = CurrentGridSize;
        List<Vector2Int> cells = GetActiveCells(size);

        totalPairs = cells.Count / 2;
        matchedPairs = 0;

        List<int> values = BuildShuffledValues(totalPairs);

        ComputeAxisPositions(size, out float[] xs, out float[] ys);

        for (int i = 0; i < cells.Count; i++)
        {
            Vector2Int cell = cells[i];

            KotakRememberPiece piece = Instantiate(piecePrefab, kotakContainer);
            RectTransform rect = piece.transform as RectTransform;

            rect.sizeDelta = new Vector2(cellWidth, cellHeight);
            rect.anchoredPosition = new Vector2(xs[cell.x - 1], ys[cell.y - 1]);

            piece.Initialize(this, cell.x, cell.y, values[i]);
            piece.gameObject.name = $"Kotak - C{cell.x} R{cell.y} - {values[i]}";

            activePieces.Add(piece);
        }

        Log($"Ronde {CurrentRound}: grid {size}x{size}, {totalPairs} pasang.");

        StartCoroutine(PlayRoundIntro());
    }

    private IEnumerator PlayRoundIntro()
    {
        if (roundStartDelay > 0f)
            yield return new WaitForSeconds(roundStartDelay);

        // Reveal juga memakai animasi balik kartu (bukan langsung ganti
        // wajah) supaya konsisten dengan animasi balik yang dipakai di
        // tempat lain (klik user, tutup ulang saat preview selesai, dsb).
        List<Coroutine> revealFlips = new(activePieces.Count);

        foreach (KotakRememberPiece piece in activePieces)
        {
            if (piece != null)
                revealFlips.Add(piece.FlipTo(piece.Value, flipHalfDuration));
        }

        foreach (Coroutine flip in revealFlips)
        {
            if (flip != null)
                yield return flip;
        }

        if (previewDuration > 0f)
            yield return new WaitForSeconds(previewDuration);

        List<Coroutine> hideFlips = new(activePieces.Count);

        foreach (KotakRememberPiece piece in activePieces)
        {
            if (piece != null)
                hideFlips.Add(piece.FlipTo(0, flipHalfDuration));
        }

        foreach (Coroutine flip in hideFlips)
        {
            if (flip != null)
                yield return flip;
        }

        inputLocked = false;
    }

    public void OnPieceClicked(KotakRememberPiece piece)
    {
        if (inputLocked || piece == null || piece.IsMatched)
            return;

        // Bebas buka/tutup 1 kotak: klik ulang satu-satunya kotak yang
        // sedang terbuka menutupnya lagi, tanpa dianggap sebagai
        // percobaan mencocokkan.
        if (revealed.Count == 1 && revealed[0] == piece)
        {
            revealed.Clear();
            piece.FlipTo(0, flipHalfDuration);
            return;
        }

        if (revealed.Count >= 2 || revealed.Contains(piece) || piece.IsFaceUp)
            return;

        piece.FlipTo(piece.Value, flipHalfDuration);
        revealed.Add(piece);

        if (revealed.Count == 2)
        {
            inputLocked = true;
            StartCoroutine(ResolveRevealedPair());
        }
    }

    private IEnumerator ResolveRevealedPair()
    {
        KotakRememberPiece first = revealed[0];
        KotakRememberPiece second = revealed[1];

        // Tunggu animasi balik (ke wajah) kedua kotak selesai dulu.
        yield return new WaitForSeconds(flipHalfDuration * 2f);

        if (first != null && second != null && first.Value == second.Value)
        {
            first.SetMatched(true);
            second.SetMatched(true);
            matchedPairs++;

            revealed.Clear();
            inputLocked = false;

            Log($"Ronde {CurrentRound}: pasangan cocok ({matchedPairs}/{totalPairs}).");

            if (matchedPairs >= totalPairs)
            {
                if (roundCompleteDelay > 0f)
                    yield return new WaitForSeconds(roundCompleteDelay);

                Log($"Ronde {CurrentRound}: SELESAI.");
                OnRoundCompleted?.Invoke();
            }

            yield break;
        }

        if (mismatchHoldDuration > 0f)
            yield return new WaitForSeconds(mismatchHoldDuration);

        Coroutine flipFirst = first != null ? first.FlipTo(0, flipHalfDuration) : null;
        Coroutine flipSecond = second != null ? second.FlipTo(0, flipHalfDuration) : null;

        if (flipFirst != null)
            yield return flipFirst;

        if (flipSecond != null)
            yield return flipSecond;

        revealed.Clear();
        inputLocked = false;
    }

    /// <summary>
    /// Menampilkan/menyembunyikan kotak-kotak ronde berjalan saja (mis.
    /// dipakai flow manager luar untuk menyembunyikan grid sementara
    /// Soal_UI tampil). SENGAJA tidak memakai SetActive pada GameObject
    /// RememberGameManager sendiri (Kotak_Container) -- itu akan ikut
    /// menonaktifkan skrip ini dan memicu OnDisable() (yang menghapus
    /// semua kotak & mereset sessionActive), sama seperti kasus serupa
    /// di FindPouGameManager.
    /// </summary>
    public void SetPiecesVisible(bool visible)
    {
        foreach (KotakRememberPiece piece in activePieces)
        {
            if (piece != null)
                piece.gameObject.SetActive(visible);
        }
    }

    private void ClearPieces()
    {
        foreach (KotakRememberPiece piece in activePieces)
        {
            if (piece != null)
                Destroy(piece.gameObject);
        }

        activePieces.Clear();
        revealed.Clear();
    }

    private void Log(string message)
    {
        if (debugLog)
            Debug.Log($"RememberGameManager:\n{message}");
    }
}
