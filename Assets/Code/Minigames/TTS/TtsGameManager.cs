using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manager minigame TTS (Teka-Teki Silang).
///
/// PASANG SCRIPT DI GAMEOBJECT YANG SELALU AKTIF (mis. "Code"), BUKAN di
/// "kotak_tts" -- kotak_tts disembunyikan/ditampilkan oleh
/// TtsFlowManager (SetActive), dan manager ini tidak boleh ikut mati.
///
/// SISTEM:
/// - Kotak jawaban & penanda nomor dibuat dari JSON posisi (koordinat
///   canvas 1920x1080, origin tengah). Item bernama "No_N" -> prefab
///   bintang_tts (nomor N); item lain -> prefab kotak_input_tts dengan
///   huruf kunci = nama item.
/// - Kata (soal) DITURUNKAN dari JSON: mulai dari kotak terdekat dengan
///   penanda "No_N", lalu menelusuri kotak berurutan ke bawah (Menurun)
///   atau ke kanan (Mendatar) sesuai daftar clues. Jawaban satu kata =
///   gabungan nama item kotak-kotaknya.
/// - Beberapa huruf terisi & terkunci dari awal (prefilledLetters).
/// - Begitu semua huruf satu kata benar: kotak-kotaknya dikunci dan
///   tampilan Active muncul dengan animasi. Kotak yang dipakai dua kata
///   (persilangan) ikut Active begitu salah satu kata benar.
/// - Semua kata benar -> OnAllWordsSolved (setelah jeda supaya animasi
///   selesai).
/// </summary>
public class TtsGameManager : MonoBehaviour
{
    public enum ClueDirection
    {
        Menurun,
        Mendatar
    }

    [Serializable]
    public class ClueDefinition
    {
        [Tooltip("Nomor soal (sama dengan angka pada penanda No_N di JSON).")]
        public int number;

        public ClueDirection direction;

        public ClueDefinition()
        {
        }

        public ClueDefinition(int number, ClueDirection direction)
        {
            this.number = number;
            this.direction = direction;
        }
    }

    [Serializable]
    public class PrefilledLetter
    {
        [Tooltip("Nomor soal (kata) tempat huruf ini berada.")]
        public int clueNumber;

        [Tooltip("Huruf yang sudah terisi & terkunci dari awal (huruf pertama dari kata itu yang cocok).")]
        public string letter;

        public PrefilledLetter()
        {
        }

        public PrefilledLetter(int clueNumber, string letter)
        {
            this.clueNumber = clueNumber;
            this.letter = letter;
        }
    }

    private sealed class CellInfo
    {
        public TtsCell cell;
        public Vector2 position;
        public char letter;
        public readonly List<WordInfo> words = new();
    }

    private sealed class WordInfo
    {
        public int number;
        public ClueDirection direction;
        public string answer;
        public bool solved;
        public readonly List<CellInfo> cells = new();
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

    [Header("REFERENCE - ISI MANUAL")]
    [SerializeField] private TtsCell cellPrefab;
    [SerializeField] private TtsNumberMarker numberPrefab;

    [Tooltip("kotak_tts -- parent semua kotak & nomor (anchor tengah). Koordinat JSON dipakai RELATIF terhadap kotak_tts, jadi menggeser kotak_tts menggeser seluruh TTS sekaligus.")]
    [SerializeField] private RectTransform kotakContainer;

    [Tooltip("JSON 'TTS kotak jawaban_UNITY_POSITIONS'.")]
    [SerializeField] private TextAsset layoutJson;

    [Header("SOAL")]
    [SerializeField] private List<ClueDefinition> clues = new()
    {
        new ClueDefinition(1, ClueDirection.Menurun),
        new ClueDefinition(2, ClueDirection.Menurun),
        new ClueDefinition(3, ClueDirection.Menurun),
        new ClueDefinition(4, ClueDirection.Mendatar),
        new ClueDefinition(5, ClueDirection.Mendatar)
    };

    [Tooltip("Huruf yang sudah terisi & terkunci dari awal.")]
    [SerializeField] private List<PrefilledLetter> prefilledLetters = new()
    {
        new PrefilledLetter(1, "B"),
        new PrefilledLetter(4, "R"),
        new PrefilledLetter(5, "U"),
        new PrefilledLetter(3, "T")
    };

    [Header("DERIVASI KATA DARI JSON")]
    [Tooltip("Toleransi selisih sumbu (px) agar dua kotak dianggap satu kolom/baris (di JSON ada selisih 1px pada beberapa kolom).")]
    [Min(0f)]
    [SerializeField] private float axisTolerance = 20f;

    [Tooltip("Jarak maksimum (px) antara dua huruf berurutan dalam satu kata.")]
    [Min(1f)]
    [SerializeField] private float maxLetterStep = 160f;

    [Header("ANIMASI & TIMING")]
    [Tooltip("Jeda antar kotak saat animasi Active satu kata dimulai (efek berurutan).")]
    [Min(0f)]
    [SerializeField] private float activeStagger = 0.08f;

    [Tooltip("Jeda setelah kata terakhir benar sebelum OnAllWordsSolved dipicu (supaya animasi Active selesai dulu).")]
    [Min(0f)]
    [SerializeField] private float allSolvedDelay = 1.2f;

    [Header("GAME")]
    [SerializeField] private bool buildOnStart = true;
    [SerializeField] private bool debugLog = true;

    /// <summary>Satu kata (soal) benar. Parameter = nomor soal.</summary>
    public event Action<int> OnWordSolved;

    /// <summary>Semua kata benar (setelah allSolvedDelay).</summary>
    public event Action OnAllWordsSolved;

    private readonly List<CellInfo> cells = new();
    private readonly List<WordInfo> words = new();
    private readonly Dictionary<TtsCell, CellInfo> cellLookup = new();
    private readonly List<GameObject> spawnedMarkers = new();

    private WordInfo currentWord;
    private bool allSolvedFired;

    public int TotalWordCount => words.Count;

    public int SolvedWordCount
    {
        get
        {
            int count = 0;

            foreach (WordInfo word in words)
            {
                if (word.solved)
                    count++;
            }

            return count;
        }
    }

    public bool IsWordSolved(int clueNumber)
    {
        WordInfo word = FindWord(clueNumber);
        return word != null && word.solved;
    }

    public string GetAnswer(int clueNumber)
    {
        WordInfo word = FindWord(clueNumber);
        return word != null ? word.answer : null;
    }

    /// <summary>Isi satu kotak (nomor soal + posisi huruf dalam kata) lewat kode.</summary>
    public void TypeLetter(int clueNumber, int letterIndex, char letter)
    {
        WordInfo word = FindWord(clueNumber);

        if (word == null || letterIndex < 0 || letterIndex >= word.cells.Count)
            return;

        word.cells[letterIndex].cell.SetLetter(letter);
    }

    private void Start()
    {
        if (buildOnStart)
            Build();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }

    public void Build()
    {
        ClearBoard();

        if (!ParseLayout(out LayoutData layout))
            return;

        List<LayoutItem> letterItems = new();
        List<LayoutItem> markerItems = new();

        foreach (LayoutItem item in layout.items)
        {
            if (IsMarker(item.name))
                markerItems.Add(item);
            else
                letterItems.Add(item);
        }

        foreach (LayoutItem item in letterItems)
            SpawnCell(item);

        // Penanda nomor dibuat SETELAH semua kotak supaya tampil di depannya
        // (di JSON, penanda menimpa pojok kiri-atas kotak huruf pertama).
        foreach (LayoutItem item in markerItems)
            SpawnMarker(item);

        BuildWords(markerItems);
        ApplyPrefilled();

        Log(
            $"TTS dibuat: {cells.Count} kotak, {markerItems.Count} nomor, " +
            $"{words.Count} kata -> {DescribeWords()}"
        );
    }

    // ================================================================
    // BUILD
    // ================================================================

    private bool ParseLayout(out LayoutData layout)
    {
        layout = null;

        if (cellPrefab == null || numberPrefab == null || kotakContainer == null)
        {
            Debug.LogError("TTS: Cell Prefab / Number Prefab / Kotak Container belum diisi.");
            return false;
        }

        if (layoutJson == null)
        {
            Debug.LogError("TTS: Layout JSON belum diisi.");
            return false;
        }

        try
        {
            layout = JsonUtility.FromJson<LayoutData>(layoutJson.text);
        }
        catch (Exception e)
        {
            Debug.LogError($"TTS: gagal membaca JSON.\n{e.Message}");
            return false;
        }

        if (layout == null || layout.items == null || layout.items.Length == 0)
        {
            Debug.LogError("TTS: JSON tidak valid atau kosong.");
            return false;
        }

        return true;
    }

    private static bool IsMarker(string itemName)
    {
        return !string.IsNullOrEmpty(itemName) &&
               itemName.StartsWith("No_", StringComparison.OrdinalIgnoreCase);
    }

    private void SpawnCell(LayoutItem item)
    {
        if (string.IsNullOrEmpty(item.name) || item.name.Length != 1)
        {
            Debug.LogWarning($"TTS: item '{item.name}' dilewati (nama harus 1 huruf atau 'No_N').");
            return;
        }

        TtsCell cell = Instantiate(cellPrefab, kotakContainer);

        RectTransform rect = (RectTransform)cell.transform;
        rect.anchoredPosition = new Vector2(item.x, item.y);
        rect.sizeDelta = new Vector2(item.width, item.height);

        char letter = char.ToUpperInvariant(item.name[0]);

        cell.gameObject.name = $"TTS Kotak {letter} (C{item.column} R{item.row})";
        cell.Initialize(letter);
        cell.ValueChanged += HandleCellValueChanged;
        cell.Selected += HandleCellSelected;

        CellInfo info = new()
        {
            cell = cell,
            position = new Vector2(item.x, item.y),
            letter = letter
        };

        cells.Add(info);
        cellLookup[cell] = info;
    }

    private void SpawnMarker(LayoutItem item)
    {
        if (!TryParseMarkerNumber(item.name, out int number))
        {
            Debug.LogWarning($"TTS: penanda '{item.name}' dilewati (format harus 'No_N').");
            return;
        }

        TtsNumberMarker marker = Instantiate(numberPrefab, kotakContainer);

        RectTransform rect = (RectTransform)marker.transform;
        rect.anchoredPosition = new Vector2(item.x, item.y);
        rect.sizeDelta = new Vector2(item.width, item.height);

        marker.gameObject.name = $"TTS Nomor {number}";
        marker.SetNumber(number);

        spawnedMarkers.Add(marker.gameObject);
    }

    private static bool TryParseMarkerNumber(string itemName, out int number)
    {
        return int.TryParse(itemName.Substring(3), out number);
    }

    private void BuildWords(List<LayoutItem> markerItems)
    {
        foreach (ClueDefinition clue in clues)
        {
            LayoutItem marker = null;

            foreach (LayoutItem candidate in markerItems)
            {
                if (TryParseMarkerNumber(candidate.name, out int number) && number == clue.number)
                {
                    marker = candidate;
                    break;
                }
            }

            if (marker == null)
            {
                Debug.LogError($"TTS: penanda No_{clue.number} tidak ditemukan di JSON.");
                continue;
            }

            CellInfo start = FindNearestCell(new Vector2(marker.x, marker.y));

            if (start == null)
            {
                Debug.LogError($"TTS: tidak ada kotak huruf di dekat No_{clue.number}.");
                continue;
            }

            WordInfo word = new()
            {
                number = clue.number,
                direction = clue.direction
            };

            CellInfo current = start;

            while (current != null && !word.cells.Contains(current))
            {
                word.cells.Add(current);
                word.answer += current.letter;
                current = FindNextCell(current, clue.direction);
            }

            foreach (CellInfo info in word.cells)
                info.words.Add(word);

            words.Add(word);
        }

        foreach (CellInfo info in cells)
        {
            if (info.words.Count == 0)
            {
                Debug.LogWarning(
                    $"TTS: kotak '{info.letter}' di {info.position} tidak masuk kata mana pun."
                );
            }
        }
    }

    private CellInfo FindNearestCell(Vector2 point)
    {
        CellInfo best = null;
        float bestDistance = float.MaxValue;

        foreach (CellInfo info in cells)
        {
            float distance = (info.position - point).sqrMagnitude;

            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = info;
            }
        }

        return best;
    }

    private CellInfo FindNextCell(CellInfo from, ClueDirection direction)
    {
        CellInfo best = null;
        float bestStep = float.MaxValue;

        foreach (CellInfo candidate in cells)
        {
            if (candidate == from)
                continue;

            float step;

            if (direction == ClueDirection.Menurun)
            {
                if (Mathf.Abs(candidate.position.x - from.position.x) > axisTolerance)
                    continue;

                step = from.position.y - candidate.position.y;
            }
            else
            {
                if (Mathf.Abs(candidate.position.y - from.position.y) > axisTolerance)
                    continue;

                step = candidate.position.x - from.position.x;
            }

            if (step <= 1f || step > maxLetterStep)
                continue;

            if (step < bestStep)
            {
                bestStep = step;
                best = candidate;
            }
        }

        return best;
    }

    private void ApplyPrefilled()
    {
        foreach (PrefilledLetter prefilled in prefilledLetters)
        {
            WordInfo word = FindWord(prefilled.clueNumber);

            if (word == null || string.IsNullOrEmpty(prefilled.letter))
            {
                Debug.LogWarning($"TTS: prefilled soal {prefilled.clueNumber} tidak valid.");
                continue;
            }

            char letter = char.ToUpperInvariant(prefilled.letter[0]);
            CellInfo target = null;

            foreach (CellInfo info in word.cells)
            {
                if (info.letter == letter)
                {
                    target = info;
                    break;
                }
            }

            if (target == null)
            {
                Debug.LogWarning(
                    $"TTS: huruf '{letter}' tidak ada di kata soal {prefilled.clueNumber} ({word.answer})."
                );
                continue;
            }

            target.cell.SetPrefilled(letter);
        }
    }

    private void ClearBoard()
    {
        foreach (CellInfo info in cells)
        {
            if (info.cell == null)
                continue;

            info.cell.ValueChanged -= HandleCellValueChanged;
            info.cell.Selected -= HandleCellSelected;

            DestroyTarget(info.cell.gameObject);
        }

        foreach (GameObject marker in spawnedMarkers)
        {
            if (marker != null)
                DestroyTarget(marker);
        }

        cells.Clear();
        words.Clear();
        cellLookup.Clear();
        spawnedMarkers.Clear();

        currentWord = null;
        allSolvedFired = false;
    }

    private static void DestroyTarget(GameObject target)
    {
        if (Application.isPlaying)
            Destroy(target);
        else
            DestroyImmediate(target);
    }

    // ================================================================
    // INPUT & PENGECEKAN
    // ================================================================

    private void HandleCellSelected(TtsCell cell)
    {
        if (!cellLookup.TryGetValue(cell, out CellInfo info) || info.words.Count == 0)
            return;

        if (currentWord != null && !currentWord.solved && info.words.Contains(currentWord))
            return;

        currentWord = FirstUnsolvedWord(info) ?? info.words[0];
    }

    private void HandleCellValueChanged(TtsCell cell)
    {
        if (!cellLookup.TryGetValue(cell, out CellInfo info))
            return;

        bool solvedSomething = false;

        foreach (WordInfo word in info.words)
        {
            if (EvaluateWord(word))
                solvedSomething = true;
        }

        if (allSolvedFired)
            return;

        if (SolvedWordCount == words.Count && words.Count > 0)
        {
            allSolvedFired = true;
            StartCoroutine(AllSolvedRoutine());
            return;
        }

        if (solvedSomething)
        {
            ReleaseFocus();
            return;
        }

        AdvanceFocus(info);
    }

    /// <summary>True kalau kata ini BARU SAJA benar.</summary>
    private bool EvaluateWord(WordInfo word)
    {
        if (word.solved)
            return false;

        foreach (CellInfo info in word.cells)
        {
            if (info.cell.CurrentLetter != info.letter)
                return false;
        }

        word.solved = true;

        for (int i = 0; i < word.cells.Count; i++)
        {
            TtsCell cell = word.cells[i].cell;

            cell.Lock();

            if (!cell.IsActiveShown)
                cell.ShowActive(i * activeStagger);
        }

        Log($"Soal {word.number} ({word.answer}) benar. {SolvedWordCount}/{words.Count}.");
        OnWordSolved?.Invoke(word.number);

        return true;
    }

    private void AdvanceFocus(CellInfo from)
    {
        if (from.cell.CurrentLetter == '\0')
            return;

        WordInfo word = currentWord != null && from.words.Contains(currentWord)
            ? currentWord
            : FirstUnsolvedWord(from);

        if (word == null || word.solved)
            return;

        int index = word.cells.IndexOf(from);

        for (int i = index + 1; i < word.cells.Count; i++)
        {
            TtsCell next = word.cells[i].cell;

            if (!next.IsLocked)
            {
                StartCoroutine(FocusNextFrame(next));
                return;
            }
        }
    }

    private IEnumerator FocusNextFrame(TtsCell cell)
    {
        yield return null;

        if (cell != null && !cell.IsLocked)
            cell.Focus();
    }

    private static void ReleaseFocus()
    {
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
    }

    private IEnumerator AllSolvedRoutine()
    {
        ReleaseFocus();

        if (allSolvedDelay > 0f)
            yield return new WaitForSeconds(allSolvedDelay);

        Log("Semua soal TTS terjawab.");
        OnAllWordsSolved?.Invoke();
    }

    // ================================================================
    // HELPER
    // ================================================================

    private WordInfo FindWord(int clueNumber)
    {
        foreach (WordInfo word in words)
        {
            if (word.number == clueNumber)
                return word;
        }

        return null;
    }

    private static WordInfo FirstUnsolvedWord(CellInfo info)
    {
        foreach (WordInfo word in info.words)
        {
            if (!word.solved)
                return word;
        }

        return null;
    }

    private string DescribeWords()
    {
        List<string> parts = new();

        foreach (WordInfo word in words)
            parts.Add($"{word.number}.{word.direction}={word.answer}");

        return string.Join(", ", parts);
    }

    private void Log(string message)
    {
        if (debugLog)
            Debug.Log($"TtsGameManager: {message}");
    }
}
