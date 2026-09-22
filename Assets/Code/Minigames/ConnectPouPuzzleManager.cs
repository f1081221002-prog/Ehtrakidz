using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Manager minigame Connect Pou.
///
/// SENGAJA dibuat sebagai script BARU dan TERPISAH dari
/// TapPouPuzzleManager (dipakai PouTap.unity), supaya scene Connect Pou
/// (hasil copy PouTap.unity) tidak pernah memengaruhi/menimpa mekanik
/// Tap Pou yang asli lewat perubahan pada script yang sama.
///
/// PREFAB PIECE DIPAKAI BERSAMA Tap Pou (PuzzlePiece_PouTap, prefab
/// "PuzzlePiece - Pou Tap") -- sprite, ukuran, dan JSON layout grid-nya
/// PERSIS SAMA. PuzzlePiece_PouTap sendiri murni visual/data (tidak
/// menangani input). Yang membedakan cara main Tap Pou vs Connect Pou
/// hanyalah KOMPONEN INTERAKSI yang ditempel di atasnya:
/// PuzzlePieceTapInput (tap, dipakai TapPouPuzzleManager) atau
/// PuzzlePieceDragInput (drag, dipakai manager ini) -- lihat SpawnPiece().
///
/// MEKANIK:
/// Alih-alih TAP satu piece untuk auto-mendeteksi kelompok sewarna
/// (seperti Tap Pou), user harus MENYERET (drag) jarinya melewati
/// piece-piece sewarna yang saling bersebelahan secara berurutan --
/// garis PUTIH mengikuti jalur drag. Minimal 3 piece harus ter-hubung
/// baru dianggap berhasil (match tidak akan terjadi kalau cuma 1-2
/// piece yang ter-connect).
///
/// Setiap match berhasil menambah WaveEnergy (energyPerMatch), persis
/// seperti Tap Pou -- ketika energy penuh, flow manager (lihat
/// ConnectPouFlowManager) yang menampilkan soal quiz.
/// </summary>
public class ConnectPouPuzzleManager : MonoBehaviour
{
    private const int MinimumChainLength = 3;

    [Header("PREFAB")]
    [Tooltip("Prefab piece yang SAMA dengan Tap Pou (PuzzlePiece_PouTap) -- hanya cara interaksinya yang berbeda (lihat PuzzlePieceDragInput).")]
    [SerializeField] private PuzzlePiece_PouTap puzzlePrefab;

    [Header("PARENT PUZZLE")]
    [SerializeField] private RectTransform puzzleParent;

    [Header("ENERGY")]
    [Tooltip("Wave energy yang terisi setiap Connect-3 berhasil.")]
    [SerializeField] private WaveEnergy waveEnergy;

    [Tooltip("Persentase energy yang diperoleh untuk setiap match berhasil.")]
    [Range(0f, 100f)]
    [SerializeField] private float energyPerMatch = 20f;

    [Header("PUZZLE VISIBILITY CROP")]
    [Tooltip("Batas atas visual puzzle. Bagian di atas Y ini tetap ada secara logika tetapi ter-crop.")]
    [SerializeField] private float visibleTopY = 293f;
    [Tooltip("Batas bawah area visual puzzle. Untuk Canvas 1920x1080 dengan origin center gunakan -540.")]
    [SerializeField] private float visibleBottomY = -540f;

    [Header("LAYOUT JSON")]
    [Tooltip("JSON posisi grid -- boleh memakai file yang sama dengan Tap Pou (hanya data posisi, bukan kode).")]
    [SerializeField] private TextAsset puzzleLayout;

    [Header("GENERATE")]
    [SerializeField] private bool generateOnStart = true;
    [SerializeField] private int randomSeed = 0;
    [SerializeField] private bool useRandomSeed = true;
    [Tooltip("Batas percobaan mencari susunan warna yang masih punya minimal satu kelompok 3+ yang bisa di-connect.")]
    [SerializeField] private int maxShuffleAttempts = 1000;

    [Header("GARIS CONNECT")]
    [Tooltip("Warna garis trace saat menghubungkan piece. Sesuai permintaan: PUTIH.")]
    [SerializeField] private Color lineColor = Color.white;

    [Min(1f)]
    [SerializeField] private float lineThickness = 28f;

    [Tooltip("Seberapa besar piece membesar saat sedang terpilih di dalam chain.")]
    [SerializeField] private float selectedPieceScale = 1.12f;

    [Header("ANIMASI")]
    [Min(0.01f)]
    [SerializeField] private float removeDuration = 0.24f;
    [SerializeField] private float removePopScale = 1.2f;
    [Min(0.01f)]
    [SerializeField] private float gravityDuration = 0.28f;
    [Min(0.01f)]
    [SerializeField] private float refillDuration = 0.32f;
    [Min(0.01f)]
    [SerializeField] private float initialDropDuration = 0.8f;
    [SerializeField] private float initialDropOffset = 500f;

    [Header("EFEK ENERGI KE WAVE (PilganCollectFx)")]
    [Tooltip(
        "Efek koleksi memakai PilganCollectFx (sama dengan Pilgan & Tap Pou; " +
        "pengaturannya ada di PilganCollectFx.cs): glow orb + bintang di puzzle " +
        "yang match, lalu komet berekor debu bintang terbang ke Wave, baru " +
        "energy bertambah (Wave putih + naik + glow) tepat saat komet tiba."
    )]
    [SerializeField] private bool enableEnergyTransferEffect = true;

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
        public int columns;
        public int rowsExpected;
        public PuzzleItem[] items;
    }

    [Serializable]
    private class PuzzleItem
    {
        public int column;
        public int row;
        public float x;
        public float y;
    }

    private RectTransform spawnParent;
    private Vector2 viewportOffset;
    private PuzzleLayout currentLayout;
    private PuzzlePiece_PouTap[,] board;
    private Vector2[,] cellPositions;
    private bool isBusy;

    // Chain (drag) state.
    private readonly List<PuzzlePiece_PouTap> chain = new();
    private string chainColorName;
    private bool isChaining;

    private PilganCollectFx collectFx;
    private PuzzlePiece_PouTap currentSourcePiece;

    // White trace line, drawn with a pool of stretched Image segments
    // (straight parts) plus a pool of round "joint" dots on top of every
    // point (piece centers + live pointer tip) -- the dots cover the
    // seam where two segments meet at a corner and give the line round
    // caps at both ends, instead of the sharp rectangle corners you get
    // from segments alone.
    private RectTransform lineContainer;
    private readonly List<RectTransform> lineSegmentPool = new();
    private readonly List<RectTransform> lineJointPool = new();
    private Sprite lineDotSprite;

    private void Start()
    {
        ResolveWaveEnergy();

        if (generateOnStart)
            GeneratePuzzle();
    }

    private void ResolveWaveEnergy()
    {
        if (waveEnergy != null)
            return;

        waveEnergy = FindAnyObjectByType<WaveEnergy>();
    }

    [ContextMenu("Generate Puzzle")]
    public void GeneratePuzzle()
    {
        ResolveWaveEnergy();

        if (!ValidateSetup(out PuzzleLayout layout))
            return;

        EnsureViewport();
        ClearExistingPuzzle();
        CancelChain();

        currentLayout = layout;
        isBusy = false;

        if (waveEnergy != null)
            waveEnergy.SetPercent(0f);

        UnityEngine.Random.InitState(
            useRandomSeed ? Environment.TickCount : randomSeed
        );

        int rows = currentLayout.rowsExpected;
        int columns = currentLayout.columns;

        board = new PuzzlePiece_PouTap[rows, columns];
        cellPositions = new Vector2[rows, columns];

        foreach (PuzzleItem item in currentLayout.items)
        {
            if (!IsValidCell(item.column, item.row, columns, rows))
                continue;

            cellPositions[item.row - 1, item.column - 1] =
                ToViewportPosition(new Vector2(item.x, item.y));
        }

        string[] colors = BuildRandomSolvableColors(rows, columns);

        foreach (PuzzleItem item in currentLayout.items)
        {
            if (!IsValidCell(item.column, item.row, columns, rows))
                continue;

            int index = (item.row - 1) * columns + (item.column - 1);

            SpawnPiece(item.column, item.row, colors[index]);
        }

        EnsureLineContainer();

        if (Application.isPlaying)
            StartCoroutine(AnimateInitialDrop());
    }

    private PuzzlePiece_PouTap SpawnPiece(int column, int row, string colorName)
    {
        PuzzlePiece_PouTap piece = Instantiate(puzzlePrefab, spawnParent);

        RectTransform rect = RectOf(piece);
        rect.sizeDelta = new Vector2(135f, 135f);
        rect.anchoredPosition = cellPositions[row - 1, column - 1];

        piece.Initialize(column, row, colorName);
        AttachDragInput(piece);
        piece.gameObject.name = $"ConnectPou - C{column} R{row} - {colorName}";

        board[row - 1, column - 1] = piece;

        return piece;
    }

    /// <summary>
    /// PuzzlePiece_PouTap murni visual/data -- Connect Pou menempelkan
    /// PuzzlePieceDragInput sendiri di sini supaya piece yang sama tidak
    /// pernah tahu-menahu soal TapPouPuzzleManager.
    /// </summary>
    private void AttachDragInput(PuzzlePiece_PouTap piece)
    {
        PuzzlePieceDragInput dragInput = piece.GetComponent<PuzzlePieceDragInput>();

        if (dragInput == null)
            dragInput = piece.gameObject.AddComponent<PuzzlePieceDragInput>();

        dragInput.SetManager(this);
    }

    private static RectTransform RectOf(PuzzlePiece_PouTap piece)
    {
        return piece.transform as RectTransform;
    }

    private IEnumerator AnimateInitialDrop()
    {
        isBusy = true;

        List<(RectTransform rect, Vector2 start, Vector2 end)> moves = new();

        for (int row = 0; row < board.GetLength(0); row++)
        {
            for (int col = 0; col < board.GetLength(1); col++)
            {
                PuzzlePiece_PouTap piece = board[row, col];

                if (piece == null)
                    continue;

                RectTransform pieceRect = RectOf(piece);
                Vector2 end = pieceRect.anchoredPosition;
                Vector2 start = end + Vector2.up * initialDropOffset;

                pieceRect.anchoredPosition = start;

                moves.Add((pieceRect, start, end));
            }
        }

        yield return AnimateMoves(moves, Mathf.Max(0.05f, initialDropDuration));

        isBusy = false;
    }

    // ================================================================
    // CHAIN / DRAG
    // ================================================================

    public void BeginChain(PuzzlePiece_PouTap piece, PointerEventData eventData)
    {
        if (isBusy || piece == null)
            return;

        CancelChain();

        chain.Add(piece);
        chainColorName = piece.ColorName;
        isChaining = true;

        SetPieceSelected(piece, true);
        UpdateDragPointer(eventData);
    }

    public void TryExtendChain(PuzzlePiece_PouTap piece)
    {
        if (!isChaining || piece == null)
            return;

        // Backtrack: hovering the piece right before the last one un-selects
        // the last piece -- standard "connect" chain behaviour.
        if (chain.Count >= 2 && chain[chain.Count - 2] == piece)
        {
            PuzzlePiece_PouTap last = chain[chain.Count - 1];
            chain.RemoveAt(chain.Count - 1);
            SetPieceSelected(last, false);
            return;
        }

        if (chain.Contains(piece))
            return;

        if (piece.ColorName != chainColorName)
            return;

        PuzzlePiece_PouTap previous = chain[chain.Count - 1];

        if (!IsAdjacent(previous, piece))
            return;

        chain.Add(piece);
        SetPieceSelected(piece, true);
    }

    public void UpdateDragPointer(PointerEventData eventData)
    {
        if (!isChaining || spawnParent == null)
            return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                spawnParent,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 local))
        {
            RefreshLine(local);
        }
    }

    public void EndChain()
    {
        if (!isChaining)
            return;

        isChaining = false;

        List<PuzzlePiece_PouTap> matched =
            chain.Count >= MinimumChainLength
                ? new List<PuzzlePiece_PouTap>(chain)
                : null;

        foreach (PuzzlePiece_PouTap piece in chain)
            SetPieceSelected(piece, false);

        chain.Clear();
        HideLine();

        if (matched != null)
            StartCoroutine(ProcessSuccessfulChain(matched));
    }

    private void CancelChain()
    {
        foreach (PuzzlePiece_PouTap piece in chain)
        {
            if (piece != null)
                SetPieceSelected(piece, false);
        }

        chain.Clear();
        isChaining = false;
        HideLine();
    }

    private bool IsAdjacent(PuzzlePiece_PouTap a, PuzzlePiece_PouTap b)
    {
        int dc = Mathf.Abs(a.Column - b.Column);
        int dr = Mathf.Abs(a.Row - b.Row);

        return dc + dr == 1;
    }

    private void SetPieceSelected(PuzzlePiece_PouTap piece, bool selected)
    {
        if (piece == null)
            return;

        RectOf(piece).localScale = Vector3.one * (selected ? selectedPieceScale : 1f);
    }

    // ================================================================
    // GARIS PUTIH (LINE RENDERING)
    // ================================================================

    private void EnsureLineContainer()
    {
        if (lineContainer != null)
            return;

        GameObject containerObject = new GameObject(
            "ConnectLine",
            typeof(RectTransform)
        );

        lineContainer = containerObject.GetComponent<RectTransform>();
        lineContainer.SetParent(spawnParent, false);
        lineContainer.anchorMin = new Vector2(0.5f, 0.5f);
        lineContainer.anchorMax = new Vector2(0.5f, 0.5f);
        lineContainer.pivot = new Vector2(0.5f, 0.5f);
        lineContainer.anchoredPosition = Vector2.zero;
        lineContainer.SetAsLastSibling();
    }

    private RectTransform CreateLineSegment()
    {
        GameObject segmentObject = new GameObject(
            "Line Segment",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );

        RectTransform rect = segmentObject.GetComponent<RectTransform>();
        rect.SetParent(lineContainer, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        Image image = segmentObject.GetComponent<Image>();
        image.color = lineColor;
        image.raycastTarget = false;

        return rect;
    }

    private RectTransform CreateLineJoint()
    {
        GameObject jointObject = new GameObject(
            "Line Joint",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );

        RectTransform rect = jointObject.GetComponent<RectTransform>();
        rect.SetParent(lineContainer, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        Image image = jointObject.GetComponent<Image>();
        image.sprite = EnsureLineDotSprite();
        image.color = lineColor;
        image.raycastTarget = false;

        return rect;
    }

    /// <summary>
    /// Sprite bulat solid (dibuat lewat kode, tidak perlu asset gambar)
    /// dipakai sebagai "joint" di setiap titik garis -- ini yang membuat
    /// belokan dan kedua ujung garis terlihat ROUND, bukan siku persegi.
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

    private void RefreshLine(Vector2? livePointer)
    {
        // Piece baru (hasil refill setelah match) selalu ditambahkan
        // sebagai sibling PALING AKHIR di spawnParent, sehingga akan
        // tergambar DI ATAS lineContainer kalau posisinya tidak
        // dipaksa ke depan lagi di sini setiap kali garis digambar --
        // itu sebabnya garis kadang terlihat di belakang piece tertentu
        // (yang baru saja di-refill) padahal seharusnya selalu di depan.
        if (lineContainer != null)
            lineContainer.SetAsLastSibling();

        List<Vector2> points = new(chain.Count + 1);

        foreach (PuzzlePiece_PouTap piece in chain)
            points.Add(RectOf(piece).anchoredPosition);

        if (livePointer.HasValue)
            points.Add(livePointer.Value);

        int neededSegments = Mathf.Max(0, points.Count - 1);

        while (lineSegmentPool.Count < neededSegments)
            lineSegmentPool.Add(CreateLineSegment());

        for (int i = 0; i < neededSegments; i++)
        {
            RectTransform segment = lineSegmentPool[i];
            Vector2 a = points[i];
            Vector2 b = points[i + 1];
            Vector2 direction = b - a;
            float length = direction.magnitude;

            segment.gameObject.SetActive(true);
            segment.anchoredPosition = (a + b) * 0.5f;
            segment.sizeDelta = new Vector2(Mathf.Max(1f, length), lineThickness);
            segment.localRotation = Quaternion.Euler(
                0f,
                0f,
                Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg
            );
        }

        for (int i = neededSegments; i < lineSegmentPool.Count; i++)
            lineSegmentPool[i].gameObject.SetActive(false);

        int neededJoints = points.Count;

        while (lineJointPool.Count < neededJoints)
            lineJointPool.Add(CreateLineJoint());

        for (int i = 0; i < neededJoints; i++)
        {
            RectTransform joint = lineJointPool[i];

            joint.gameObject.SetActive(true);
            joint.anchoredPosition = points[i];
            joint.sizeDelta = Vector2.one * lineThickness;
            joint.SetAsLastSibling();
        }

        for (int i = neededJoints; i < lineJointPool.Count; i++)
            lineJointPool[i].gameObject.SetActive(false);
    }

    private void HideLine()
    {
        foreach (RectTransform segment in lineSegmentPool)
        {
            if (segment != null)
                segment.gameObject.SetActive(false);
        }

        foreach (RectTransform joint in lineJointPool)
        {
            if (joint != null)
                joint.gameObject.SetActive(false);
        }
    }

    // ================================================================
    // MATCH -> REMOVE -> GRAVITY -> REFILL
    // ================================================================

    private IEnumerator ProcessSuccessfulChain(List<PuzzlePiece_PouTap> matched)
    {
        isBusy = true;

        // Sumber efek energi = piece TERAKHIR di chain (titik user
        // melepas drag) -- diambil SEBELUM piece-nya dihancurkan.
        PuzzlePiece_PouTap sourcePiece = matched[matched.Count - 1];
        currentSourcePiece = sourcePiece;

        Vector3 sourceWorld =
            sourcePiece != null
                ? RectOf(sourcePiece).TransformPoint(RectOf(sourcePiece).rect.center)
                : Vector3.zero;

        if (enableEnergyTransferEffect && sourcePiece != null)
            PlayEnergyTransfer(sourceWorld);
        else if (waveEnergy != null)
            AddWaveEnergy();

        HashSet<int> affectedColumns = new();

        foreach (PuzzlePiece_PouTap piece in matched)
        {
            if (piece == null)
                continue;

            affectedColumns.Add(piece.Column - 1);
            board[piece.Row - 1, piece.Column - 1] = null;
        }

        yield return AnimateRemoval(matched);

        foreach (PuzzlePiece_PouTap piece in matched)
        {
            if (piece != null)
                Destroy(piece.gameObject);
        }

        yield return AnimateGravityAndRefill(affectedColumns);

        EnsureSolvable();

        isBusy = false;
    }

    /// <summary>
    /// AddPercentAndFill (bukan AddPercent) supaya Wave benar-benar naik
    /// bertahap sambil sementara berubah putih (white fill highlight),
    /// persis seperti Tap Pou -- AddPercent saja hanya memindahkan target
    /// tanpa memicu highlight putih itu.
    /// </summary>
    private void AddWaveEnergy()
    {
        if (waveEnergy == null)
            return;

        waveEnergy.AddPercentAndFill(
            energyPerMatch,
            waveEnergy.GetCollectGlowDuration()
        );

        waveEnergy.PlayCollectGlow();
    }

    /// <summary>
    /// Komet + jejak debu bintang (PilganCollectFx) dari piece terakhir chain
    /// menuju Wave. Energy + Wave glow dimulai TEPAT saat komet tiba.
    /// </summary>
    private void PlayEnergyTransfer(Vector3 sourceWorld)
    {
        if (waveEnergy == null)
            return;

        RectTransform targetRect = waveEnergy.GetCollectTargetRect();

        EnsureCollectFx();

        if (collectFx == null || targetRect == null)
        {
            AddWaveEnergy();
            return;
        }

        collectFx.PlayComet(sourceWorld, targetRect, OnEnergyTransferArrived);
    }

    private void OnEnergyTransferArrived()
    {
        if (waveEnergy == null || !waveEnergy.gameObject.activeInHierarchy)
            return;

        AddWaveEnergy();
    }

    private void EnsureCollectFx()
    {
        if (collectFx != null || puzzleParent == null)
            return;

        collectFx = PilganCollectFx.Attach(gameObject, puzzleParent);
    }

    private IEnumerator AnimateRemoval(List<PuzzlePiece_PouTap> matched)
    {
        List<(RectTransform rect, CanvasGroup group)> targets = new();

        foreach (PuzzlePiece_PouTap piece in matched)
        {
            if (piece == null)
                continue;

            CanvasGroup group = piece.GetComponent<CanvasGroup>();

            if (group == null)
                group = piece.gameObject.AddComponent<CanvasGroup>();

            group.blocksRaycasts = false;

            RectTransform pieceRect = RectOf(piece);
            targets.Add((pieceRect, group));

            if (enableEnergyTransferEffect)
            {
                EnsureCollectFx();

                if (collectFx != null)
                {
                    // Piece terakhir chain = orb penuh; sisanya lebih kecil
                    // & redup supaya chain panjang tidak jadi gumpalan cahaya.
                    float sizeScale = Mathf.Clamp(
                        pieceRect.rect.width * pieceRect.lossyScale.x / 203f,
                        0.5f,
                        1.2f
                    );

                    bool isSource = piece == currentSourcePiece;

                    collectFx.PlayOrb(
                        pieceRect.TransformPoint(pieceRect.rect.center),
                        isSource ? sizeScale : sizeScale * 0.55f,
                        isSource ? 1f : 0.65f
                    );
                }
            }
        }

        float duration = Mathf.Max(0.01f, removeDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            float scale = t < 0.4f
                ? Mathf.Lerp(1f, removePopScale, t / 0.4f)
                : Mathf.Lerp(removePopScale, 0f, (t - 0.4f) / 0.6f);

            foreach ((RectTransform rect, CanvasGroup group) target in targets)
            {
                if (target.rect == null)
                    continue;

                target.rect.localScale = Vector3.one * scale;
                target.group.alpha = 1f - t;
            }

            yield return null;
        }
    }

    private IEnumerator AnimateGravityAndRefill(HashSet<int> affectedColumns)
    {
        int rows = board.GetLength(0);

        List<(RectTransform rect, Vector2 start, Vector2 end)> moves = new();

        foreach (int col in affectedColumns)
        {
            List<PuzzlePiece_PouTap> remaining = new();

            for (int row = 0; row < rows; row++)
            {
                PuzzlePiece_PouTap piece = board[row, col];

                if (piece != null)
                    remaining.Add(piece);

                board[row, col] = null;
            }

            int emptyCount = rows - remaining.Count;

            for (int i = 0; i < remaining.Count; i++)
            {
                PuzzlePiece_PouTap piece = remaining[i];
                int newRow = emptyCount + i + 1;

                board[newRow - 1, col] = piece;
                piece.SetGridPosition(col + 1, newRow);

                RectTransform pieceRect = RectOf(piece);
                Vector2 start = pieceRect.anchoredPosition;
                Vector2 end = cellPositions[newRow - 1, col];

                moves.Add((pieceRect, start, end));
            }

            for (int row = 1; row <= emptyCount; row++)
            {
                string colorName = MatchColors[
                    UnityEngine.Random.Range(0, MatchColors.Length)
                ];

                PuzzlePiece_PouTap piece = SpawnPiece(col + 1, row, colorName);
                RectTransform pieceRect = RectOf(piece);

                Vector2 end = cellPositions[row - 1, col];
                Vector2 start = end + Vector2.up * initialDropOffset;

                pieceRect.anchoredPosition = start;

                moves.Add((pieceRect, start, end));
            }
        }

        float duration = Mathf.Max(gravityDuration, refillDuration);

        yield return AnimateMoves(moves, duration);
    }

    private IEnumerator AnimateMoves(
        List<(RectTransform rect, Vector2 start, Vector2 end)> moves,
        float duration)
    {
        if (moves.Count == 0)
            yield break;

        float elapsed = 0f;
        duration = Mathf.Max(0.01f, duration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = EaseOutCubic(Mathf.Clamp01(elapsed / duration));

            foreach ((RectTransform rect, Vector2 start, Vector2 end) move in moves)
            {
                if (move.rect != null)
                    move.rect.anchoredPosition = Vector2.Lerp(move.start, move.end, t);
            }

            yield return null;
        }

        foreach ((RectTransform rect, Vector2 start, Vector2 end) move in moves)
        {
            if (move.rect != null)
                move.rect.anchoredPosition = move.end;
        }
    }

    // ================================================================
    // EFEK ENERGI KE WAVE (ditulis baru khusus Connect Pou -- lebih
    // sederhana dari comet Tap Pou, TIDAK memakai shader khusus, hanya
    // Image biasa + sprite bulat dari EnsureLineDotSprite() supaya bisa
    // dipakai lagi untuk garis connect DAN efek ini).
    // ================================================================

    // ================================================================
    // SOLVABILITY (generation & post-match safety net)
    // ================================================================

    private string[] BuildRandomSolvableColors(int rows, int columns)
    {
        string[] colors = new string[rows * columns];
        int attempts = Mathf.Max(1, maxShuffleAttempts);

        for (int attempt = 0; attempt < attempts; attempt++)
        {
            for (int i = 0; i < colors.Length; i++)
                colors[i] = MatchColors[UnityEngine.Random.Range(0, MatchColors.Length)];

            if (HasAnyGroupOfAtLeastThree(colors, rows, columns))
                return colors;
        }

        Debug.LogWarning(
            $"Connect Pou: gagal membuat board yang pasti bisa di-connect " +
            $"setelah {attempts} percobaan -- memakai susunan terakhir."
        );

        return colors;
    }

    private bool HasAnyGroupOfAtLeastThree(string[] colorsFlat, int rows, int columns)
    {
        bool[] visited = new bool[colorsFlat.Length];
        Queue<int> queue = new();

        for (int start = 0; start < colorsFlat.Length; start++)
        {
            if (visited[start])
                continue;

            string color = colorsFlat[start];
            int count = 0;

            queue.Clear();
            queue.Enqueue(start);
            visited[start] = true;

            while (queue.Count > 0)
            {
                int index = queue.Dequeue();
                count++;

                int row = index / columns;
                int col = index % columns;

                TryEnqueueSameColor(row - 1, col, color, colorsFlat, rows, columns, visited, queue);
                TryEnqueueSameColor(row + 1, col, color, colorsFlat, rows, columns, visited, queue);
                TryEnqueueSameColor(row, col - 1, color, colorsFlat, rows, columns, visited, queue);
                TryEnqueueSameColor(row, col + 1, color, colorsFlat, rows, columns, visited, queue);
            }

            if (count >= MinimumChainLength)
                return true;
        }

        return false;
    }

    private void TryEnqueueSameColor(
        int row,
        int col,
        string color,
        string[] colorsFlat,
        int rows,
        int columns,
        bool[] visited,
        Queue<int> queue)
    {
        if (row < 0 || row >= rows || col < 0 || col >= columns)
            return;

        int index = row * columns + col;

        if (visited[index] || colorsFlat[index] != color)
            return;

        visited[index] = true;
        queue.Enqueue(index);
    }

    private void EnsureSolvable()
    {
        int rows = board.GetLength(0);
        int columns = board.GetLength(1);

        string[] flat = new string[rows * columns];

        for (int row = 0; row < rows; row++)
        {
            for (int col = 0; col < columns; col++)
            {
                PuzzlePiece_PouTap piece = board[row, col];
                flat[row * columns + col] = piece != null ? piece.ColorName : string.Empty;
            }
        }

        int safety = 0;

        while (!HasAnyGroupOfAtLeastThree(flat, rows, columns) && safety < 200)
        {
            safety++;

            int a = UnityEngine.Random.Range(0, flat.Length);
            int b = UnityEngine.Random.Range(0, flat.Length);

            (flat[a], flat[b]) = (flat[b], flat[a]);

            int rowA = a / columns, colA = a % columns;
            int rowB = b / columns, colB = b % columns;

            PuzzlePiece_PouTap pieceA = board[rowA, colA];
            PuzzlePiece_PouTap pieceB = board[rowB, colB];

            if (pieceA != null)
                pieceA.SetPuzzleColor(flat[a]);

            if (pieceB != null)
                pieceB.SetPuzzleColor(flat[b]);
        }
    }

    // ================================================================
    // SETUP HELPERS
    // ================================================================

    private void EnsureViewport()
    {
        if (puzzleParent == null)
            return;

        Transform existing = puzzleParent.Find("ConnectPouViewport");

        if (existing == null)
        {
            GameObject viewportObject = new GameObject(
                "ConnectPouViewport",
                typeof(RectTransform),
                typeof(RectMask2D)
            );

            existing = viewportObject.transform;
            existing.SetParent(puzzleParent, false);
        }
        else if (existing.GetComponent<RectMask2D>() == null)
        {
            existing.gameObject.AddComponent<RectMask2D>();
        }

        spawnParent = existing.GetComponent<RectTransform>();

        float top = Mathf.Max(visibleTopY, visibleBottomY + 1f);
        float bottom = Mathf.Min(visibleBottomY, top - 1f);
        float height = top - bottom;
        float centerY = (top + bottom) * 0.5f;

        float width = puzzleParent.rect.width > 1f
            ? puzzleParent.rect.width
            : 1920f;

        spawnParent.anchorMin = new Vector2(0.5f, 0.5f);
        spawnParent.anchorMax = new Vector2(0.5f, 0.5f);
        spawnParent.pivot = new Vector2(0.5f, 0.5f);
        spawnParent.sizeDelta = new Vector2(width, height);
        spawnParent.anchoredPosition = new Vector2(0f, centerY);
        spawnParent.localScale = Vector3.one;
        spawnParent.localRotation = Quaternion.identity;

        viewportOffset = spawnParent.anchoredPosition;
    }

    private Vector2 ToViewportPosition(Vector2 puzzleParentPosition)
    {
        return puzzleParentPosition - viewportOffset;
    }

    private void ClearExistingPuzzle()
    {
        if (spawnParent == null)
            EnsureViewport();

        board = null;

        if (spawnParent == null)
            return;

        for (int i = spawnParent.childCount - 1; i >= 0; i--)
        {
            Transform child = spawnParent.GetChild(i);

            if (child == lineContainer)
                continue;

            if (Application.isPlaying)
                Destroy(child.gameObject);
            else
                DestroyImmediate(child.gameObject);
        }
    }

    private bool IsValidCell(int column, int row, int columns, int rows)
    {
        return column >= 1 && column <= columns && row >= 1 && row <= rows;
    }

    private bool ValidateSetup(out PuzzleLayout layout)
    {
        layout = null;

        if (puzzlePrefab == null)
        {
            Debug.LogError("Connect Pou: Puzzle Prefab belum diisi.");
            return false;
        }

        if (puzzleParent == null)
        {
            Debug.LogError("Connect Pou: Puzzle Parent belum diisi.");
            return false;
        }

        if (puzzleLayout == null)
        {
            Debug.LogError("Connect Pou: Puzzle Layout JSON belum diisi.");
            return false;
        }

        try
        {
            layout = JsonUtility.FromJson<PuzzleLayout>(puzzleLayout.text);
        }
        catch (Exception e)
        {
            Debug.LogError($"Connect Pou: gagal membaca JSON.\n{e.Message}");
            return false;
        }

        if (layout == null || layout.items == null || layout.items.Length == 0)
        {
            Debug.LogError("Connect Pou: JSON tidak valid atau kosong.");
            return false;
        }

        if (layout.columns <= 0 || layout.rowsExpected <= 0)
        {
            Debug.LogError("Connect Pou: jumlah kolom/baris JSON tidak valid.");
            return false;
        }

        return true;
    }

    private static float EaseOutCubic(float t)
    {
        t = Mathf.Clamp01(t);
        float oneMinus = 1f - t;
        return 1f - oneMinus * oneMinus * oneMinus;
    }

    private void OnDisable()
    {
        CancelChain();
    }

    private void OnDestroy()
    {
        // Sprite + texture titik garis dibuat lewat kode (DontSave), jadi tidak
        // ikut dibersihkan otomatis saat scene ditutup.
        if (lineDotSprite == null)
            return;

        if (lineDotSprite.texture != null)
            Destroy(lineDotSprite.texture);

        Destroy(lineDotSprite);
        lineDotSprite = null;
    }
}
