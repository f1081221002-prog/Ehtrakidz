using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TapPouPuzzleManager : MonoBehaviour
{
    [Header("PREFAB")]
    [SerializeField] private PouTapPuzzlePiece puzzlePrefab;

    [Header("PARENT PUZZLE")]
    [SerializeField] private RectTransform puzzleParent;


    [Header("ENERGY")]
    [Tooltip("Wave energy yang terisi setiap Match-3 berhasil.")]
    [SerializeField] private WaveEnergy waveEnergy;

    [Tooltip("Persentase energy yang diperoleh untuk setiap match berhasil.")]
    [Range(0f, 100f)]
    [SerializeField] private float energyPerMatch = 20f;


    [Header("PUZZLE VISIBILITY CROP")]
    [Tooltip("Batas atas visual puzzle. Bagian di atas Y ini tetap ada secara logika tetapi ter-crop.")]
    [SerializeField] private float visibleTopY = 293f;
    [Tooltip("Batas bawah area visual puzzle. Untuk Canvas 1920x1080 dengan origin center gunakan -540.")]
    [SerializeField] private float visibleBottomY = -540f;

    private RectTransform puzzleSpawnParent;
    private Vector2 puzzleViewportOffset;

    [Header("LAYOUT JSON")]
    [SerializeField] private TextAsset puzzleLayout;

    [Header("GENERATE")]
    [SerializeField] private bool generateOnStart = true;
    [SerializeField] private int randomSeed = 0;
    [SerializeField] private bool useRandomSeed = true;
    [SerializeField] private int maxShuffleAttempts = 1000;

    [Header("SMART REFILL")]
    [Tooltip("Jumlah kandidat refill yang dicoba sebelum memilih kandidat terbaik.")]
    [SerializeField] private int maxRefillAttempts = 1000;

    [Tooltip("Jumlah kelompok Match-3 yang diutamakan setelah refill. Ini bukan batas jumlah puzzle dalam satu match.")]
    [SerializeField] private int preferredPlayableGroups = 3;

    [Tooltip("Usahakan Match-3 baru tidak terus berada di area yang sama.")]
    [SerializeField] private bool spreadNewMatches = true;

    [Tooltip("Jarak Manhattan yang diutamakan dari area match terakhir.")]
    [SerializeField] private int preferredMatchDistance = 3;

    [Header("ANIMATION")]
    [Tooltip("Durasi efek pop sebelum puzzle yang match benar-benar dihapus.")]
    [SerializeField] private float removeDuration = 0.28f;

    [Tooltip("Skala terbesar puzzle pada puncak efek pop.")]
    [SerializeField] private float removePopScale = 1.18f;

    [Tooltip("Jarak puzzle bergerak ke atas saat efek pop, dalam satuan UI.")]
    [SerializeField] private float removeRiseDistance = 24f;

    [Header("DROP & BOUNCE")]
    [Tooltip("Durasi semua puzzle masuk ke board pada awal permainan.")]
    [Min(0.1f)]
    [SerializeField] private float initialDropDuration = 3.5f;

    [Tooltip("Durasi puzzle lama bergerak saat gravity.")]
    [Min(0.01f)]
    [SerializeField] private float gravityDuration = 0.55f;

    [Tooltip("Durasi puzzle baru bergerak saat refill.")]
    [Min(0.01f)]
    [SerializeField] private float refillDuration = 0.55f;

    [Tooltip("Durasi bounce setelah masing-masing puzzle mendarat. Terpisah dari gravity/refill.")]
    [Min(0.01f)]
    [SerializeField] private float bounceDuration = 0.18f;

    [Tooltip("Tinggi awal puzzle sebelum semuanya jatuh bersamaan.")]
    [Min(0f)]
    [SerializeField] private float initialDropOffset = 420f;

    [Tooltip("Kekuatan pantulan kecil saat puzzle mendarat.")]
    [Range(0f, 0.25f)]
    [SerializeField] private float bubbleBounceAmount = 0.11f;

    [Header("EFEK PUZZLE HILANG & KOMET (PilganCollectFx)")]
    [Tooltip(
        "Efek glow orb + debu bintang + komet ke Wave memakai PilganCollectFx " +
        "(sama dengan Pilgan & Connect Pou; pengaturannya ada di PilganCollectFx.cs). " +
        "Nilai ini hanya mengatur berapa lama Tap Pou menunggu efek glow sebelum " +
        "puzzle di atasnya turun mengisi kekosongan."
    )]
    [SerializeField] private float glitterDuration = 0.52f;

    private PilganCollectFx collectFx;
    private PouTapPuzzlePiece currentSourcePiece;
    private PouTapPuzzlePiece[,] board;
    private PuzzleLayout currentLayout;
    private bool isProcessing;


    private readonly Queue<Vector2> recentMatchCenters = new();
    private const int RememberedMatchAreas = 5;

    private static readonly string[] MatchColors =
    {
        "Abu-abu",
        "Biru",
        "Hijau",
        "Merah",
        "Jingga"
    };

    [Serializable]
    private class PuzzleLayout
    {
        public int canvasWidth;
        public int canvasHeight;
        public string origin;
        public string coordinateSystem;
        public int itemCount;
        public int columns;
        public int rowsExpected;
        public PuzzleItem[] items;
    }

    [Serializable]
    private class PuzzleItem
    {
        public int column;
        public int row;
        public string color;
        public float x;
        public float y;
        public float width;
        public float height;
    }

    private void Start()
    {
        ResolveWaveEnergy();
        EnsureCollectFx();

        if (generateOnStart)
            GeneratePuzzle();
    }

    /// <summary>
    /// Hubungkan Tap Pou ke WaveEnergy di scene secara otomatis.
    /// Tidak perlu drag reference manual selama hanya ada satu WaveEnergy
    /// aktif pada mini-game ini.
    /// </summary>
    private void ResolveWaveEnergy()
    {
        if (waveEnergy != null)
            return;

        waveEnergy = FindAnyObjectByType<WaveEnergy>();

        if (waveEnergy != null)
        {
            Debug.Log(
                $"Tap Pou: WaveEnergy terhubung otomatis → {waveEnergy.gameObject.name}."
            );
        }
        else
        {
            Debug.LogWarning(
                "Tap Pou: WaveEnergy belum ditemukan di scene. Energy dan efek transfer tidak akan berjalan."
            );
        }
    }

    [ContextMenu("Generate Puzzle")]
    public void GeneratePuzzle()
    {
        ResolveWaveEnergy();

        if (!ValidateSetup(out PuzzleLayout layout))
            return;

        EnsurePuzzleViewport();
        ClearExistingPuzzle();

        currentLayout = layout;
        isProcessing = false;
        recentMatchCenters.Clear();
        ResetEnergy();

        UnityEngine.Random.InitState(
            useRandomSeed ? Environment.TickCount : randomSeed
        );

        string[] colors = BuildRandomPlayableColors(
            layout.columns,
            layout.rowsExpected
        );

        if (colors == null)
        {
            Debug.LogError(
                $"Tap Pou: gagal membuat board awal yang memiliki Match-3 setelah {maxShuffleAttempts} percobaan."
            );
            return;
        }

        board = new PouTapPuzzlePiece[
            layout.rowsExpected,
            layout.columns
        ];

        // JSON sudah diurutkan: row atas -> bawah, lalu column kiri -> kanan.
        for (int i = 0; i < layout.items.Length; i++)
        {
            PuzzleItem item = layout.items[i];

            if (!IsValidGridPosition(
                    item.column,
                    item.row,
                    layout.columns,
                    layout.rowsExpected))
            {
                Debug.LogWarning(
                    $"Tap Pou: posisi grid tidak valid C{item.column} R{item.row}."
                );
                continue;
            }

            PouTapPuzzlePiece piece =
                Instantiate(puzzlePrefab, puzzleSpawnParent);

            int colorIndex = GetLinearIndex(
                item.column,
                item.row,
                layout.columns
            );

            PlacePiece(
                piece,
                item.column,
                item.row,
                item.x,
                item.y,
                colors[colorIndex]
            );

            board[
                item.row - 1,
                item.column - 1
            ] = piece;
        }

        if (Application.isPlaying)
        {
            // Input dikunci sampai semua puzzle selesai masuk ke board.
            isProcessing = true;
            StartCoroutine(AnimateInitialDrop());
        }

        Debug.Log(
            $"Tap Pou: {CountBoardPieces()} puzzle dibuat. " +
            "Animasi + smart refill aktif."
        );
    }

    public void OnPuzzleTapped(
        PouTapPuzzlePiece selectedPiece)
    {
        if (isProcessing ||
            selectedPiece == null ||
            board == null ||
            currentLayout == null)
            return;

        if (!IsInsideBoard(
                selectedPiece.Column,
                selectedPiece.Row))
            return;

        StartCoroutine(
            ProcessTap(selectedPiece)
        );
    }

    private IEnumerator ProcessTap(
        PouTapPuzzlePiece selectedPiece)
    {
        isProcessing = true;

        List<PouTapPuzzlePiece> group =
            FindConnectedGroup(selectedPiece);

        Debug.Log(
            $"Tap Pou: {selectedPiece.ColorName} " +
            $"C{selectedPiece.Column} R{selectedPiece.Row} " +
            $"→ kelompok {group.Count}."
        );

        // Minimum Match-3.
        if (group.Count < 3)
        {
            isProcessing = false;
            yield break;
        }

        // Energy JANGAN langsung bertambah saat puzzle ditap.
        // Penambahan energy dilakukan tepat saat glitter transfer tiba di Wave,
        // agar gerakan Wave dan glow terjadi bersamaan.
        //
        // Comet HARUS muncul dari piece yang benar-benar di-tap user
        // (selectedPiece), BUKAN dari titik tengah rata-rata seluruh
        // grup yang ke-match — supaya sumbernya persis di posisi
        // jari/mouse user, bukan geser ke suatu titik tengah abstrak.
        currentSourcePiece = selectedPiece;

        StartCoroutine(AnimateEnergyTransfer(group, selectedPiece));

        int removedCount =
            RemoveGroupFromBoard(group);

        // Puzzle lain langsung bergerak saat efek match masih dimainkan.
        yield return StartCoroutine(
            AnimateRemovalAndBoardMotion(group)
        );

        // Bersihkan puzzle yang sudah tak terlihat setelah semua gerak selesai.
        foreach (PouTapPuzzlePiece piece in group)
        {
            if (piece != null)
                Destroy(piece.gameObject);
        }

        Debug.Log(
            $"Tap Pou: {removedCount} puzzle dihapus → " +
            "gravity + smart refill berjalan bersamaan."
        );

        isProcessing = false;
    }

    private void ResetEnergy()
    {
        ResolveWaveEnergy();

        if (waveEnergy != null)
            waveEnergy.SetPercent(0f);
    }

    private void AddEnergyForSuccessfulMatch()
    {
        ResolveWaveEnergy();

        if (waveEnergy == null)
            return;

        waveEnergy.AddPercent(energyPerMatch);

        Debug.Log(
            $"Tap Pou: Match berhasil → Energy +{energyPerMatch:0.#}% (target Wave = {waveEnergy.gameObject.name})."
        );
    }

    private int RemoveGroupFromBoard(
        List<PouTapPuzzlePiece> group)
    {
        int removed = 0;

        foreach (PouTapPuzzlePiece piece in group)
        {
            if (piece == null)
                continue;

            int row = piece.Row - 1;
            int column = piece.Column - 1;

            if (row >= 0 &&
                row < board.GetLength(0) &&
                column >= 0 &&
                column < board.GetLength(1) &&
                board[row, column] == piece)
            {
                board[row, column] = null;
                removed++;
            }
        }

        return removed;
    }

    private IEnumerator AnimateRemoval(
        List<PouTapPuzzlePiece> group)
    {
        if (removeDuration <= 0f)
            yield break;

        EnsureCollectFx();

        List<RemovalTarget> targets = new();

        for (int i = 0; i < group.Count; i++)
        {
            PouTapPuzzlePiece piece = group[i];

            if (piece != null)
            {
                RectTransform rect =
                    piece.GetComponent<RectTransform>();

                if (rect == null)
                    continue;

                CanvasGroup canvasGroup =
                    piece.GetComponent<CanvasGroup>();

                if (canvasGroup == null)
                    canvasGroup = piece.gameObject.AddComponent<CanvasGroup>();

                canvasGroup.blocksRaycasts = false;

                targets.Add(
                    new RemovalTarget
                    {
                        rect = rect,
                        canvasGroup = canvasGroup,
                        startPosition = rect.anchoredPosition
                    }
                );

                // Glow orb + bintang + gelembung (PilganCollectFx) di puzzle
                // yang hilang. Puzzle yang di-tap = orb penuh; sisanya orb
                // lebih kecil & redup supaya grup match tidak jadi satu
                // gumpalan cahaya.
                if (collectFx != null)
                {
                    float sizeScale = Mathf.Clamp(
                        rect.rect.width * rect.lossyScale.x / 203f,
                        0.5f,
                        1.2f
                    );

                    bool isSource = piece == currentSourcePiece;

                    collectFx.PlayOrb(
                        rect.TransformPoint(rect.rect.center),
                        isSource ? sizeScale : sizeScale * 0.55f,
                        isSource ? 1f : 0.65f
                    );
                }
            }
        }

        RememberMatchArea(group);

        if (targets.Count == 0)
            yield break;

        float elapsed = 0f;

        // Ritme yang sama seperti sebelumnya: tunggu sampai efek glow selesai.
        float totalDuration = Mathf.Max(
            removeDuration,
            glitterDuration + 0.14f
        );

        while (elapsed < totalDuration)
        {
            elapsed += Time.deltaTime;

            foreach (RemovalTarget target in targets)
            {
                float t = Mathf.Clamp01(
                    elapsed /
                    removeDuration
                );

                if (t <= 0f)
                    continue;

                // 0-35%: pop membesar. Sisa waktu: mengecil sambil memudar.
                float scale = t < 0.35f
                    ? Mathf.Lerp(1f, removePopScale, EaseOutCubic(t / 0.35f))
                    : Mathf.Lerp(removePopScale, 0f, EaseInOut((t - 0.35f) / 0.65f));

                target.rect.localScale = Vector3.one * scale;
                target.rect.anchoredPosition =
                    target.startPosition +
                    Vector2.up * removeRiseDistance * EaseOutCubic(t);
                target.canvasGroup.alpha = 1f - EaseInOut(t);
            }

            yield return null;
        }

        foreach (RemovalTarget target in targets)
        {
            if (target.rect != null)
                target.rect.localScale = Vector3.zero;
        }
    }

    private IEnumerator AnimateEnergyTransfer(
        List<PouTapPuzzlePiece> group,
        PouTapPuzzlePiece sourcePiece = null)
    {
        ResolveWaveEnergy();

        if (waveEnergy == null ||
            puzzleParent == null ||
            group == null ||
            group.Count == 0)
            yield break;

        RectTransform targetRect = waveEnergy.GetCollectTargetRect();

        if (targetRect == null)
            yield break;

        // Sumber comet = posisi piece yang BENERAN di-tap user, dibaca
        // SEBELUM yield pertama (piece-nya belum dihapus dari board).
        // Fallback ke titik tengah grup kalau tidak ada.
        RectTransform sourcePieceRect =
            sourcePiece != null
                ? sourcePiece.GetComponent<RectTransform>()
                : null;

        Vector3 sourceWorld =
            sourcePieceRect != null
                ? sourcePieceRect.TransformPoint(sourcePieceRect.rect.center)
                : GetMatchWorldCenter(group);

        EnsureCollectFx();

        // Komet + jejak debu bintang (PilganCollectFx). Energi baru
        // bertambah tepat saat komet tiba di Wave.
        if (collectFx != null)
            collectFx.PlayComet(sourceWorld, targetRect, OnEnergyTransferArrived);
        else
            OnEnergyTransferArrived();
    }

    private void OnEnergyTransferArrived()
    {
        if (waveEnergy == null ||
            !waveEnergy.gameObject.activeInHierarchy)
            return;

        waveEnergy.AddPercentAndFill(
            energyPerMatch,
            waveEnergy.GetCollectGlowDuration()
        );

        waveEnergy.PlayCollectGlow();

        Debug.Log(
            $"Tap Pou: Energy +{energyPerMatch:0.#}% " +
            "dimulai tepat saat comet masuk ke Wave."
        );
    }

    /// <summary>
    /// Efek koleksi bersama (PilganCollectFx): glow orb saat puzzle hilang
    /// dan komet berekor debu bintang menuju Wave.
    /// </summary>
    private void EnsureCollectFx()
    {
        if (collectFx != null || puzzleParent == null)
            return;

        collectFx = PilganCollectFx.Attach(gameObject, puzzleParent);
    }

    private Vector3 GetMatchWorldCenter(
        List<PouTapPuzzlePiece> group)
    {
        Vector3 center = Vector3.zero;
        int count = 0;

        foreach (PouTapPuzzlePiece piece in group)
        {
            if (piece == null)
                continue;

            RectTransform rect = piece.GetComponent<RectTransform>();
            if (rect == null)
                continue;

            center += rect.TransformPoint(rect.rect.center);
            count++;
        }

        return count > 0
            ? center / count
            : Vector3.zero;
    }

    private sealed class CoroutineState
    {
        public bool isComplete;
    }

    private IEnumerator AnimateRemovalAndBoardMotion(
        List<PouTapPuzzlePiece> group)
    {
        CoroutineState removal = new CoroutineState();
        CoroutineState boardMotion = new CoroutineState();

        StartCoroutine(
            RunRoutineAndMarkComplete(
                AnimateRemoval(group),
                removal
            )
        );
        StartCoroutine(
            RunRoutineAndMarkComplete(
                ApplyGravityAndRefillChained(),
                boardMotion
            )
        );

        while (!removal.isComplete || !boardMotion.isComplete)
            yield return null;
    }

    private IEnumerator RunRoutineAndMarkComplete(
        IEnumerator routine,
        CoroutineState state)
    {
        yield return StartCoroutine(routine);
        state.isComplete = true;
    }

    private IEnumerator ApplyGravityAndRefillChained()
    {
        int rows = currentLayout.rowsExpected;
        int columns = currentLayout.columns;

        // List untuk menampung SEMUA puzzle yang bergerak (puzzle runtuh + refill).
        List<RefillMove> allMoves = new();

        float[] columnFallDistance = new float[columns];
        bool[] columnHasExistingMove = new bool[columns];

        // 1. GRAVITY: Puzzle lama yang tersisa turun mengisi slot kosong di bawahnya.
        for (int column = 0; column < columns; column++)
        {
            int targetRow = rows - 1;
            PouTapPuzzlePiece topMovedPiece = null;
            Vector2 topStartPos = Vector2.zero;
            Vector2 topEndPos = Vector2.zero;

            for (int sourceRow = rows - 1; sourceRow >= 0; sourceRow--)
            {
                PouTapPuzzlePiece piece = board[sourceRow, column];

                if (piece == null)
                    continue;

                if (sourceRow != targetRow)
                {
                    RectTransform pieceRect =
                        piece.GetComponent<RectTransform>();
                    Vector2 startPosition = pieceRect.anchoredPosition;

                    board[targetRow, column] = piece;
                    board[sourceRow, column] = null;

                    PuzzleItem destination =
                        GetLayoutItem(column + 1, targetRow + 1);

                    if (destination != null)
                    {
                        piece.SetGridPosition(column + 1, targetRow + 1);

                        Vector2 endPosition =
                            ToViewportPosition(
                                new Vector2(
                                    destination.x,
                                    destination.y
                                )
                            );

                        allMoves.Add(
                            new RefillMove
                            {
                                piece = piece,
                                rect = pieceRect,
                                start = startPosition,
                                end = endPosition,
                                moveDuration = gravityDuration
                            }
                        );

                        piece.gameObject.name =
                            $"Puzzle - C{column + 1} R{targetRow + 1} - {piece.ColorName}";

                        topMovedPiece = piece;
                        topStartPos = startPosition;
                        topEndPos = endPosition;
                    }
                }

                targetRow--;
            }

            if (topMovedPiece != null)
            {
                columnHasExistingMove[column] = true;
                columnFallDistance[column] = topStartPos.y - topEndPos.y;
            }
        }

        // 2. REFILL: Dapatkan slot-slot kosong di bagian atas board.
        List<Vector2Int> emptySlots = GetEmptySlots();

        if (emptySlots.Count > 0)
        {
            string[] bestCandidate = SelectBestRefillCandidate(emptySlots);
            float rowHeight = GetAverageRowHeight();

            Dictionary<int, int> emptyCountByColumn = new();

            foreach (Vector2Int cell in emptySlots)
            {
                if (!emptyCountByColumn.ContainsKey(cell.x))
                    emptyCountByColumn[cell.x] = 0;

                emptyCountByColumn[cell.x]++;
            }

            for (int i = 0; i < emptySlots.Count; i++)
            {
                Vector2Int cell = emptySlots[i];

                PuzzleItem slot = GetLayoutItem(cell.x + 1, cell.y + 1);
                if (slot == null)
                    continue;

                PouTapPuzzlePiece piece =
                    Instantiate(puzzlePrefab, puzzleSpawnParent);

                RectTransform rect = piece.GetComponent<RectTransform>();
                if (rect == null)
                {
                    Destroy(piece.gameObject);
                    continue;
                }

                Vector2 endPosition =
                    ToViewportPosition(
                        new Vector2(
                            slot.x,
                            slot.y
                        )
                    );

                // Hitung jarak jatuh rantai (chain fall distance)
                float fallDist;
                if (columnHasExistingMove[cell.x] && columnFallDistance[cell.x] > 0f)
                {
                    fallDist = columnFallDistance[cell.x];
                }
                else
                {
                    fallDist = emptyCountByColumn[cell.x] * rowHeight;
                }

                // Posisi awal refill bertumpuk tepat di atas kepingan di bawahnya
                // dengan jarak jatuh yang sama persis (berantai).
                Vector2 startPosition = endPosition + Vector2.up * fallDist;

                rect.anchoredPosition = startPosition;
                rect.sizeDelta = new Vector2(135f, 135f);

                piece.Initialize(
                    cell.x + 1,
                    cell.y + 1,
                    bestCandidate[i]
                );

                AttachTapInput(piece);

                piece.gameObject.name =
                    $"Puzzle - C{cell.x + 1} R{cell.y + 1} - {bestCandidate[i]}";

                board[cell.y, cell.x] = piece;

                allMoves.Add(
                    new RefillMove
                    {
                        piece = piece,
                        rect = rect,
                        start = startPosition,
                        end = endPosition,
                        moveDuration = refillDuration
                    }
                );
            }
        }

        if (allMoves.Count == 0)
            yield break;

        if (gravityDuration <= 0f && refillDuration <= 0f)
        {
            foreach (RefillMove move in allMoves)
            {
                if (move.piece == null)
                    continue;

                RectTransform rect = move.rect;
                if (rect != null)
                {
                    rect.anchoredPosition = move.end;
                    rect.localScale = Vector3.one;
                }
            }

            yield break;
        }

        // 3. ANIMASI BERSAMA: Seluruh puzzle lama dan refill bergerak serentak seperti rantai.
        yield return StartCoroutine(
            AnimateBubbleDrops(allMoves)
        );
    }

    private string[] SelectBestRefillCandidate(List<Vector2Int> emptySlots)
    {
        string[] bestCandidate = null;
        int bestPlayableGroupCount = -1;
        int bestTotalMatchCells = -1;
        float bestSpreadScore = float.MinValue;

        for (int attempt = 0;
             attempt < maxRefillAttempts;
             attempt++)
        {
            string[] candidateColors =
                new string[emptySlots.Count];

            for (int i = 0;
                 i < candidateColors.Length;
                 i++)
            {
                candidateColors[i] =
                    GetRandomColor();
            }

            VirtualBoardData virtualBoard =
                BuildVirtualBoard(
                    emptySlots,
                    candidateColors
                );

            List<MatchGroupData> groups =
                FindAllVirtualMatchGroups(
                    virtualBoard
                );

            if (groups.Count == 0)
                continue;

            int totalMatchCells = 0;

            foreach (MatchGroupData group in groups)
                totalMatchCells += group.cells.Count;

            float spreadScore =
                CalculateMatchSpreadScore(groups);

            int playableGroupCount = Mathf.Min(
                groups.Count,
                Mathf.Max(1, preferredPlayableGroups)
            );

            bool candidateBetter =
                playableGroupCount > bestPlayableGroupCount
                ||
                (playableGroupCount == bestPlayableGroupCount &&
                 spreadScore > bestSpreadScore)
                ||
                (playableGroupCount == bestPlayableGroupCount &&
                 Mathf.Approximately(spreadScore, bestSpreadScore) &&
                 totalMatchCells > bestTotalMatchCells);

            if (candidateBetter)
            {
                bestCandidate = candidateColors;
                bestPlayableGroupCount = playableGroupCount;
                bestTotalMatchCells = totalMatchCells;
                bestSpreadScore = spreadScore;
            }

            float excellentSpread =
                preferredMatchDistance *
                Mathf.Max(1, playableGroupCount) * 2f;

            if (playableGroupCount >= preferredPlayableGroups &&
                (!spreadNewMatches ||
                 spreadScore >= excellentSpread))
            {
                bestCandidate = candidateColors;
                break;
            }
        }

        if (bestCandidate == null)
        {
            Debug.LogWarning(
                "Tap Pou: smart refill gagal menemukan kombinasi terbaik. " +
                "Board akan memakai random fallback."
            );

            bestCandidate =
                new string[emptySlots.Count];

            for (int i = 0;
                 i < bestCandidate.Length;
                 i++)
            {
                bestCandidate[i] =
                    GetRandomColor();
            }
        }

        return bestCandidate;
    }

    private float GetAverageRowHeight()
    {
        if (currentLayout != null && currentLayout.rowsExpected > 1)
        {
            PuzzleItem top = GetLayoutItem(1, 1);
            PuzzleItem next = GetLayoutItem(1, 2);

            if (top != null && next != null)
            {
                float diff = Mathf.Abs(top.y - next.y);
                if (diff > 1f)
                    return diff;
            }
        }

        return 156f;
    }

    private IEnumerator AnimateInitialDrop()
    {
        if (board == null || initialDropDuration <= 0f)
        {
            isProcessing = false;
            yield break;
        }

        List<RefillMove> drops = new();

        for (int row = 0; row < board.GetLength(0); row++)
        {
            for (int column = 0;
                 column < board.GetLength(1);
                 column++)
            {
                PouTapPuzzlePiece piece = board[row, column];

                if (piece == null)
                    continue;

                RectTransform rect =
                    piece.GetComponent<RectTransform>();

                if (rect == null)
                    continue;

                Vector2 endPosition = rect.anchoredPosition;
                Vector2 startPosition = endPosition +
                    Vector2.up * initialDropOffset;

                rect.anchoredPosition = startPosition;

                drops.Add(
                    new RefillMove
                    {
                        piece = piece,
                        rect = rect,
                        start = startPosition,
                        end = endPosition,
                        moveDuration = initialDropDuration
                    }
                );
            }
        }

        yield return StartCoroutine(
            AnimateBubbleDrops(drops)
        );

        isProcessing = false;
    }

    private IEnumerator AnimateBubbleDrops(
        List<RefillMove> moves)
    {
        if (moves == null || moves.Count == 0)
            yield break;

        float totalDuration = 0f;

        foreach (RefillMove move in moves)
        {
            float movementDuration =
                Mathf.Max(0.01f, move.moveDuration);

            totalDuration = Mathf.Max(
                totalDuration,
                movementDuration +
                Mathf.Max(
                    0.01f,
                    bounceDuration
                )
            );

            if (move.piece == null)
                continue;

            RectTransform rect = move.rect;

            if (rect == null)
                continue;

            rect.anchoredPosition = move.start;
            rect.localScale = Vector3.one;
        }

        float elapsed = 0f;

        while (elapsed < totalDuration)
        {
            elapsed += Time.deltaTime;

            foreach (RefillMove move in moves)
            {
                if (move.piece == null)
                    continue;

                RectTransform rect = move.rect;

                if (rect == null)
                    continue;

                float movementDuration =
                    Mathf.Max(0.01f, move.moveDuration);

                if (elapsed < movementDuration)
                {
                    float moveT =
                        Mathf.Clamp01(
                            elapsed / movementDuration
                        );

                    moveT = EaseOutCubic(moveT);

                    rect.anchoredPosition =
                        Vector2.Lerp(
                            move.start,
                            move.end,
                            moveT
                        );

                    rect.localScale = Vector3.one;
                    continue;
                }

                rect.anchoredPosition = move.end;

                float bounceT =
                    Mathf.Clamp01(
                        (elapsed - movementDuration) /
                        Mathf.Max(
                            0.01f,
                            bounceDuration
                        )
                    );

                if (bounceT < 1f)
                {
                    float bounce =
                        Mathf.Sin(
                            bounceT * Mathf.PI
                        ) * bubbleBounceAmount;

                    rect.localScale =
                        new Vector3(
                            1f + bounce,
                            1f - bounce,
                            1f
                        );
                }
                else
                {
                    rect.localScale = Vector3.one;
                }
            }

            yield return null;
        }

        foreach (RefillMove move in moves)
        {
            if (move.piece == null)
                continue;

            RectTransform rect = move.rect;

            if (rect != null)
            {
                rect.anchoredPosition = move.end;
                rect.localScale = Vector3.one;
            }
        }
    }

    private void EnsurePuzzleViewport()
    {
        if (puzzleParent == null)
            return;

        Transform existing =
            puzzleParent.Find("PuzzleViewport");

        if (existing == null)
        {
            GameObject viewportObject =
                new GameObject(
                    "PuzzleViewport",
                    typeof(RectTransform),
                    typeof(RectMask2D)
                );

            existing = viewportObject.transform;
            existing.SetParent(
                puzzleParent,
                false
            );
        }
        else if (
            existing.GetComponent<RectMask2D>() == null)
        {
            existing.gameObject.AddComponent<RectMask2D>();
        }

        puzzleSpawnParent =
            existing.GetComponent<RectTransform>();

        float top =
            Mathf.Max(
                visibleTopY,
                visibleBottomY + 1f
            );

        float bottom =
            Mathf.Min(
                visibleBottomY,
                top - 1f
            );

        float height = top - bottom;
        float centerY = (top + bottom) * 0.5f;

        float width =
            puzzleParent.rect.width > 1f
                ? puzzleParent.rect.width
                : 1920f;

        puzzleSpawnParent.anchorMin =
            new Vector2(0.5f, 0.5f);

        puzzleSpawnParent.anchorMax =
            new Vector2(0.5f, 0.5f);

        puzzleSpawnParent.pivot =
            new Vector2(0.5f, 0.5f);

        puzzleSpawnParent.sizeDelta =
            new Vector2(width, height);

        puzzleSpawnParent.anchoredPosition =
            new Vector2(0f, centerY);

        puzzleSpawnParent.localScale =
            Vector3.one;

        puzzleSpawnParent.localRotation =
            Quaternion.identity;

        puzzleViewportOffset =
            puzzleSpawnParent.anchoredPosition;
    }

    private Vector2 ToViewportPosition(
        Vector2 puzzleParentPosition)
    {
        return puzzleParentPosition -
               puzzleViewportOffset;
    }

    private List<PouTapPuzzlePiece> FindConnectedGroup(
        PouTapPuzzlePiece start)
    {
        List<PouTapPuzzlePiece> result = new();

        if (!IsInsideBoard(
                start.Column,
                start.Row))
            return result;

        int startRow =
            start.Row - 1;

        int startColumn =
            start.Column - 1;

        if (board[startRow, startColumn] == null)
            return result;

        string targetColor =
            start.ColorName;

        bool[,] visited =
            new bool[
                currentLayout.rowsExpected,
                currentLayout.columns
            ];

        Queue<Vector2Int> queue = new();

        queue.Enqueue(
            new Vector2Int(
                startColumn,
                startRow
            )
        );

        visited[
            startRow,
            startColumn
        ] = true;

        while (queue.Count > 0)
        {
            Vector2Int cell =
                queue.Dequeue();

            PouTapPuzzlePiece piece =
                board[cell.y, cell.x];

            if (piece == null ||
                piece.ColorName != targetColor)
                continue;

            result.Add(piece);

            TryAddNeighbor(
                cell.x - 1,
                cell.y,
                targetColor,
                visited,
                queue
            );

            TryAddNeighbor(
                cell.x + 1,
                cell.y,
                targetColor,
                visited,
                queue
            );

            TryAddNeighbor(
                cell.x,
                cell.y - 1,
                targetColor,
                visited,
                queue
            );

            TryAddNeighbor(
                cell.x,
                cell.y + 1,
                targetColor,
                visited,
                queue
            );
        }

        return result;
    }

    private void TryAddNeighbor(
        int column,
        int row,
        string targetColor,
        bool[,] visited,
        Queue<Vector2Int> queue)
    {
        if (column < 0 ||
            column >= currentLayout.columns ||
            row < 0 ||
            row >= currentLayout.rowsExpected)
            return;

        if (visited[row, column])
            return;

        PouTapPuzzlePiece neighbor =
            board[row, column];

        if (neighbor == null ||
            neighbor.ColorName != targetColor)
            return;

        visited[row, column] = true;

        queue.Enqueue(
            new Vector2Int(
                column,
                row
            )
        );
    }

    private struct RefillMove
    {
        public PouTapPuzzlePiece piece;
        public RectTransform rect;   // disimpan saat dibuat, agar loop animasi tidak memanggil GetComponent tiap frame
        public Vector2 start;
        public Vector2 end;
        public float moveDuration;
    }

    private sealed class RemovalTarget
    {
        public RectTransform rect;
        public CanvasGroup canvasGroup;
        public Vector2 startPosition;
    }

    private sealed class StarDustTarget
    {
        public RectTransform rect;
        public CanvasGroup canvasGroup;
        public Vector2 source;
        public Vector2 control;
        public Vector2 target;
        public float birthDelay;
        public float life;
        public float size;
        public float rotation;
        public float drift;
    }

    private sealed class EnergyTransferTarget
    {
        public RectTransform rect;
        public CanvasGroup canvasGroup;
        public Vector2 source;
        public Vector2 control;
        public Vector2 target;
        public float delay;
        public float startScale;
        public float peakScale;
    }

    // Bukan data yang pernah melalui Unity serializer (tidak dipakai
    // sebagai SerializeField maupun JsonUtility) — [Serializable] sengaja
    // dilepas karena string[,] tidak didukung oleh Unity serializer.
    private class VirtualBoardData
    {
        public string[,] colors;
    }

    [Serializable]
    private class MatchGroupData
    {
        public string color;
        public List<Vector2Int> cells = new();
    }

    private VirtualBoardData BuildVirtualBoard(
        List<Vector2Int> emptySlots,
        string[] candidateColors)
    {
        int rows =
            currentLayout.rowsExpected;

        int columns =
            currentLayout.columns;

        VirtualBoardData result = new();
        result.colors =
            new string[
                rows,
                columns
            ];

        for (int row = 0;
             row < rows;
             row++)
        {
            for (int column = 0;
                 column < columns;
                 column++)
            {
                PouTapPuzzlePiece piece =
                    board[row, column];

                if (piece != null)
                {
                    result.colors[
                        row,
                        column
                    ] = piece.ColorName;
                }
            }
        }

        for (int i = 0;
             i < emptySlots.Count;
             i++)
        {
            Vector2Int cell =
                emptySlots[i];

            result.colors[
                cell.y,
                cell.x
            ] = candidateColors[i];
        }

        return result;
    }

    private List<MatchGroupData> FindAllVirtualMatchGroups(
        VirtualBoardData virtualBoard)
    {
        List<MatchGroupData> groups = new();

        int rows =
            currentLayout.rowsExpected;

        int columns =
            currentLayout.columns;

        bool[,] visited =
            new bool[
                rows,
                columns
            ];

        for (int row = 0;
             row < rows;
             row++)
        {
            for (int column = 0;
                 column < columns;
                 column++)
            {
                if (visited[row, column])
                    continue;

                string color =
                    virtualBoard.colors[
                        row,
                        column
                    ];

                if (string.IsNullOrEmpty(color))
                    continue;

                List<Vector2Int> cells =
                    FloodFillVirtualGroup(
                        virtualBoard.colors,
                        columns,
                        rows,
                        column,
                        row,
                        color,
                        visited
                    );

                if (cells.Count >= 3)
                {
                    MatchGroupData group = new();
                    group.color = color;
                    group.cells = cells;
                    groups.Add(group);
                }
            }
        }

        return groups;
    }

    private List<Vector2Int> FloodFillVirtualGroup(
        string[,] colors,
        int columns,
        int rows,
        int startColumn,
        int startRow,
        string targetColor,
        bool[,] visited)
    {
        List<Vector2Int> result = new();
        Queue<Vector2Int> queue = new();

        queue.Enqueue(
            new Vector2Int(
                startColumn,
                startRow
            )
        );

        visited[
            startRow,
            startColumn
        ] = true;

        while (queue.Count > 0)
        {
            Vector2Int cell =
                queue.Dequeue();

            if (colors[
                    cell.y,
                    cell.x
                ] != targetColor)
                continue;

            result.Add(cell);

            TryVisitVirtualCell(
                colors,
                columns,
                rows,
                cell.x - 1,
                cell.y,
                targetColor,
                visited,
                queue
            );

            TryVisitVirtualCell(
                colors,
                columns,
                rows,
                cell.x + 1,
                cell.y,
                targetColor,
                visited,
                queue
            );

            TryVisitVirtualCell(
                colors,
                columns,
                rows,
                cell.x,
                cell.y - 1,
                targetColor,
                visited,
                queue
            );

            TryVisitVirtualCell(
                colors,
                columns,
                rows,
                cell.x,
                cell.y + 1,
                targetColor,
                visited,
                queue
            );
        }

        return result;
    }

    private void TryVisitVirtualCell(
        string[,] colors,
        int columns,
        int rows,
        int column,
        int row,
        string targetColor,
        bool[,] visited,
        Queue<Vector2Int> queue)
    {
        if (column < 0 ||
            column >= columns ||
            row < 0 ||
            row >= rows)
            return;

        if (visited[row, column])
            return;

        if (colors[row, column] != targetColor)
            return;

        visited[row, column] = true;

        queue.Enqueue(
            new Vector2Int(
                column,
                row
            )
        );
    }

    private float CalculateMatchSpreadScore(
        List<MatchGroupData> groups)
    {
        if (groups.Count == 0)
            return float.MinValue;

        if (!spreadNewMatches)
            return 0f;

        List<Vector2> centers = new();
        HashSet<int> occupiedZones = new();

        foreach (MatchGroupData group in groups)
        {
            Vector2 center = Vector2.zero;

            foreach (Vector2Int cell in group.cells)
            {
                center += new Vector2(
                    cell.x,
                    cell.y
                );
            }

            center /= group.cells.Count;

            centers.Add(center);

            int zoneColumn = Mathf.Clamp(
                Mathf.FloorToInt(
                    center.x / currentLayout.columns * 3f
                ),
                0,
                2
            );
            int zoneRow = Mathf.Clamp(
                Mathf.FloorToInt(
                    center.y / currentLayout.rowsExpected * 3f
                ),
                0,
                2
            );

            occupiedZones.Add(zoneRow * 3 + zoneColumn);
        }

        float totalDistance = 0f;

        // Match yang tersedia saat ini saling berjauhan.
        for (int i = 0; i < centers.Count; i++)
        {
            for (int j = i + 1; j < centers.Count; j++)
            {
                totalDistance += ManhattanDistance(
                    centers[i],
                    centers[j]
                ) * 2f;
            }
        }

        // Hindari zona yang sudah sering menjadi pusat permainan terakhir.
        foreach (Vector2 center in centers)
        {
            if (recentMatchCenters.Count == 0)
                continue;

            float nearestDistance =
                float.MaxValue;

            foreach (Vector2 previousCenter
                     in recentMatchCenters)
            {
                float distance = ManhattanDistance(
                    center,
                    previousCenter
                );

                if (distance < nearestDistance)
                    nearestDistance = distance;
            }

            totalDistance +=
                nearestDistance * 1.5f;
        }

        // Tambahan skor bila match tersebar ke zona board yang berbeda.
        return totalDistance + occupiedZones.Count * 4f;
    }

    private void RememberMatchArea(
        List<PouTapPuzzlePiece> group)
    {
        if (group == null || group.Count == 0)
            return;

        Vector2 center = Vector2.zero;
        int validPieceCount = 0;

        foreach (PouTapPuzzlePiece piece in group)
        {
            if (piece == null)
                continue;

            center += new Vector2(
                piece.Column - 1,
                piece.Row - 1
            );
            validPieceCount++;
        }

        if (validPieceCount == 0)
            return;

        recentMatchCenters.Enqueue(
            center / validPieceCount
        );

        while (recentMatchCenters.Count > RememberedMatchAreas)
            recentMatchCenters.Dequeue();
    }

    private float ManhattanDistance(Vector2 first, Vector2 second)
    {
        return Mathf.Abs(first.x - second.x) +
               Mathf.Abs(first.y - second.y);
    }

    private List<Vector2Int> GetEmptySlots()
    {
        List<Vector2Int> result = new();

        int rows =
            currentLayout.rowsExpected;

        int columns =
            currentLayout.columns;

        for (int row = 0;
             row < rows;
             row++)
        {
            for (int column = 0;
                 column < columns;
                 column++)
            {
                if (board[row, column] == null)
                {
                    result.Add(
                        new Vector2Int(
                            column,
                            row
                        )
                    );
                }
            }
        }

        return result;
    }

    private string[] BuildRandomPlayableColors(
        int columns,
        int rows)
    {
        int total =
            columns * rows;

        if (total <= 0)
            return null;

        for (int attempt = 0;
             attempt < maxShuffleAttempts;
             attempt++)
        {
            string[] colors =
                new string[total];

            for (int i = 0;
                 i < colors.Length;
                 i++)
            {
                colors[i] =
                    GetRandomColor();
            }

            if (HasAtLeastOneMatch(
                    colors,
                    columns,
                    rows))
            {
                return colors;
            }
        }

        return null;
    }

    private bool HasAtLeastOneMatch(
        string[] colors,
        int columns,
        int rows)
    {
        bool[] visited =
            new bool[
                colors.Length
            ];

        for (int index = 0;
             index < colors.Length;
             index++)
        {
            if (visited[index])
                continue;

            int size =
                FloodFillIndex(
                    colors,
                    columns,
                    rows,
                    index,
                    visited
                );

            if (size >= 3)
                return true;
        }

        return false;
    }

    private int FloodFillIndex(
        string[] colors,
        int columns,
        int rows,
        int startIndex,
        bool[] visited)
    {
        string targetColor =
            colors[startIndex];

        Queue<int> queue = new();

        queue.Enqueue(
            startIndex
        );

        visited[startIndex] = true;

        int count = 0;

        while (queue.Count > 0)
        {
            int index =
                queue.Dequeue();

            count++;

            int row =
                index / columns;

            int column =
                index % columns;

            TryVisitIndex(
                colors,
                columns,
                rows,
                column - 1,
                row,
                targetColor,
                visited,
                queue
            );

            TryVisitIndex(
                colors,
                columns,
                rows,
                column + 1,
                row,
                targetColor,
                visited,
                queue
            );

            TryVisitIndex(
                colors,
                columns,
                rows,
                column,
                row - 1,
                targetColor,
                visited,
                queue
            );

            TryVisitIndex(
                colors,
                columns,
                rows,
                column,
                row + 1,
                targetColor,
                visited,
                queue
            );
        }

        return count;
    }

    private void TryVisitIndex(
        string[] colors,
        int columns,
        int rows,
        int column,
        int row,
        string targetColor,
        bool[] visited,
        Queue<int> queue)
    {
        if (column < 0 ||
            column >= columns ||
            row < 0 ||
            row >= rows)
            return;

        int index =
            row * columns +
            column;

        if (visited[index])
            return;

        if (colors[index] != targetColor)
            return;

        visited[index] = true;

        queue.Enqueue(index);
    }

    private string GetRandomColor()
    {
        return MatchColors[
            UnityEngine.Random.Range(
                0,
                MatchColors.Length
            )
        ];
    }

    private void PlacePiece(
        PouTapPuzzlePiece piece,
        int column,
        int row,
        float x,
        float y,
        string color)
    {
        RectTransform rect =
            piece.GetComponent<RectTransform>();

        if (rect == null)
        {
            Debug.LogError(
                "Tap Pou: prefab tidak memiliki RectTransform."
            );
            Destroy(piece.gameObject);
            return;
        }

        rect.anchoredPosition =
            ToViewportPosition(
                new Vector2(x, y)
            );

        rect.sizeDelta =
            new Vector2(
                135f,
                135f
            );

        piece.Initialize(
            column,
            row,
            color
        );

        AttachTapInput(piece);

        piece.gameObject.name =
            $"Puzzle - C{column} R{row} - {color}";
    }

    /// <summary>
    /// PouTapPuzzlePiece sekarang murni visual/data (tidak menangani
    /// input sendiri), supaya prefab-nya bisa dipakai bersama minigame
    /// lain (mis. Connect Pou, lihat PuzzlePieceDragInput) dengan cara
    /// interaksi berbeda. Tap Pou memakai PuzzlePieceTapInput sebagai
    /// jembatan tap -> OnPuzzleTapped di sini.
    /// </summary>
    private void AttachTapInput(PouTapPuzzlePiece piece)
    {
        PuzzlePieceTapInput tapInput =
            piece.GetComponent<PuzzlePieceTapInput>();

        if (tapInput == null)
            tapInput = piece.gameObject.AddComponent<PuzzlePieceTapInput>();

        tapInput.SetManager(this);
    }

    private PuzzleItem GetLayoutItem(
        int column,
        int row)
    {
        if (currentLayout == null ||
            currentLayout.items == null)
            return null;

        for (int i = 0;
             i < currentLayout.items.Length;
             i++)
        {
            PuzzleItem item =
                currentLayout.items[i];

            if (item.column == column &&
                item.row == row)
            {
                return item;
            }
        }

        return null;
    }

    private int GetLinearIndex(
        int column,
        int row,
        int columns)
    {
        return (row - 1) * columns +
               (column - 1);
    }

    private bool IsValidGridPosition(
        int column,
        int row,
        int columns,
        int rows)
    {
        return column >= 1 &&
               column <= columns &&
               row >= 1 &&
               row <= rows;
    }

    private bool IsInsideBoard(
        int column,
        int row)
    {
        return currentLayout != null &&
               column >= 1 &&
               column <= currentLayout.columns &&
               row >= 1 &&
               row <= currentLayout.rowsExpected;
    }

    private int CountBoardPieces()
    {
        if (board == null)
            return 0;

        int count = 0;

        for (int row = 0;
             row < board.GetLength(0);
             row++)
        {
            for (int column = 0;
                 column < board.GetLength(1);
                 column++)
            {
                if (board[row, column] != null)
                    count++;
            }
        }

        return count;
    }

    private void ClearExistingPuzzle()
    {
        if (puzzleSpawnParent == null)
            EnsurePuzzleViewport();

        if (puzzleSpawnParent == null)
        {
            board = null;
            return;
        }

        board = null;

        for (int i = puzzleSpawnParent.childCount - 1;
             i >= 0;
             i--)
        {
            GameObject child =
                puzzleSpawnParent.GetChild(i).gameObject;

            if (Application.isPlaying)
                Destroy(child);
            else
                DestroyImmediate(child);
        }
    }

    private bool ValidateSetup(
        out PuzzleLayout layout)
    {
        layout = null;

        if (puzzlePrefab == null)
        {
            Debug.LogError(
                "Tap Pou: Puzzle Prefab belum diisi."
            );
            return false;
        }

        if (puzzleParent == null)
        {
            Debug.LogError(
                "Tap Pou: Puzzle Parent belum diisi."
            );
            return false;
        }

        if (puzzleLayout == null)
        {
            Debug.LogError(
                "Tap Pou: Puzzle Layout JSON belum diisi."
            );
            return false;
        }

        try
        {
            layout =
                JsonUtility.FromJson<PuzzleLayout>(
                    puzzleLayout.text
                );
        }
        catch (Exception e)
        {
            Debug.LogError(
                $"Tap Pou: gagal membaca JSON.\n{e.Message}"
            );
            return false;
        }

        if (layout == null ||
            layout.items == null ||
            layout.items.Length == 0)
        {
            Debug.LogError(
                "Tap Pou: JSON tidak valid atau kosong."
            );
            return false;
        }

        if (layout.columns <= 0 ||
            layout.rowsExpected <= 0)
        {
            Debug.LogError(
                "Tap Pou: jumlah kolom/baris JSON tidak valid."
            );
            return false;
        }

        return true;
    }

    private float EaseInOut(float t)
    {
        return t * t * (3f - 2f * t);
    }

    private float EaseOutCubic(float t)
    {
        t -= 1f;
        return t * t * t + 1f;
    }

    private float EaseOutBack(float t, float overshoot)
    {
        float strength = 1.70158f + overshoot * 10f;
        t -= 1f;

        return 1f +
               (strength + 1f) * t * t * t +
               strength * t * t;
    }
}
