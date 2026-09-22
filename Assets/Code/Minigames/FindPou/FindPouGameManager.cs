using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manager game Find Pou.
///
/// Dipasang pada GameObject manager Find Pou.
///
/// SISTEM:
/// - Ronde 1 = 2 cup
/// - Ronde 2 = 3 cup
/// - Ronde 3 = 4 cup
/// - Ronde 4 = 5 cup
/// - Setiap ronde tepat 1 Isi UTUH.
/// - Cup lainnya Isi PECAH.
/// - Satu sesi hanya menggunakan SATU desain cup.
/// - Desain cup diacak ulang hanya ketika sesi baru dimulai.
/// - Setelah jawaban benar maupun salah, lanjut ke ronde berikutnya.
///
/// KOORDINAT:
/// Cup dirapikan berdasarkan area maksimum 1503 x 702
/// yang dianggap berada di tengah Canvas 1920 x 1080.
/// Posisi parent/container tidak menjadi acuan koordinat Canvas.
/// </summary>
public class FindPouGameManager : MonoBehaviour
{
    [Header("REFERENCE - ISI MANUAL")]
    [Tooltip("Canvas yang menjadi acuan koordinat 1920x1080.")]
    [SerializeField] private RectTransform canvasReference;

    [Tooltip("Parent/container tempat semua cup runtime dibuat.")]
    [SerializeField] private RectTransform cupParent;

    [Tooltip("Prefab FindPouCup yang berisi Cup + Isi.")]
    [SerializeField] private FindPouCup cupPrefab;

    [Header("AREA CUP")]
    [Tooltip("Lebar maksimum area penempatan cup.")]
    [SerializeField] private float playAreaWidth = 1503f;

    [Tooltip("Tinggi maksimum area penempatan cup.")]
    [SerializeField] private float playAreaHeight = 702f;

    [Tooltip("Jarak target antar-cup. Script akan mengecilkan cup bila jumlahnya terlalu banyak.")]
    [SerializeField] private float preferredGap = 110f;

    [Tooltip("Jarak minimum antar-cup ketika ukuran sudah harus dikecilkan.")]
    [SerializeField] private float minimumGap = 30f;

    [Header("UKURAN DASAR PREFAB")]
    [Tooltip("Ukuran root prefab FindPouCup sebelum scaling.")]
    [SerializeField] private Vector2 baseCupSize =
        new Vector2(297f, 361f);

    [Header("GAME")]
    [SerializeField] private bool playOnStart = true;

    [Tooltip("Random generator menggunakan seed baru setiap sesi.")]
    [SerializeField] private bool randomizeSession = true;

    [Header("REVEAL SEBELUM SHUFFLE")]
    [Tooltip("Aktifkan Cup terbuka (geser ke atas) untuk menampilkan Isi sebelum diacak, seperti game Find Pou.")]
    [SerializeField] private bool enablePreShuffleReveal = true;

    [Tooltip("Jeda sebelum semua Cup mulai terbuka.")]
    [Min(0f)]
    [SerializeField] private float revealStartDelay = 0.2f;

    [Tooltip("Berapa lama Isi terlihat sebelum semua Cup ditutup kembali.")]
    [Min(0f)]
    [SerializeField] private float revealHoldDuration = 4f;

    [Tooltip(
        "Durasi gerakan Cup dari Y 0 ke Y 300 (dan sebaliknya). " +
        "Mengontrol kecepatan semua animasi naik/turun Cup -- " +
        "reveal sebelum shuffle maupun saat Cup dipilih -- " +
        "dari satu tempat ini."
    )]
    [Min(0.01f)]
    [SerializeField] private float cupMoveDuration = 3f;

    [Tooltip("Jeda setelah semua Cup tertutup kembali, sebelum shuffle dimulai.")]
    [Min(0f)]
    [SerializeField] private float revealEndDelay = 0.2f;

    [Header("BUKA CUP SAAT DIPILIH")]
    [Tooltip("Berapa lama Cup yang dipilih tetap terbuka menampilkan hasil sebelum lanjut ke ronde berikutnya.")]
    [Min(0f)]
    [SerializeField] private float answerRevealHoldDuration = 1.2f;

    [Header("SHUFFLE ANIMATION")]
    [Tooltip("Aktifkan animasi pengacakan cup sebelum user boleh memilih.")]
    [SerializeField] private bool enableShuffleAnimation = true;

    [Tooltip("Jumlah pertukaran posisi pada setiap ronde.")]
    [Min(1)]
    [SerializeField] private int shuffleMoves = 5;

    [Tooltip("Durasi satu pertukaran posisi.")]
    [Min(0.05f)]
    [SerializeField] private float shuffleMoveDuration = 0.48f;

    [Tooltip("Jeda kecil antar pertukaran.")]
    [Min(0f)]
    [SerializeField] private float shufflePause = 0.08f;

    [Tooltip("Jeda sebelum shuffle dimulai setelah cup muncul.")]
    [Min(0f)]
    [SerializeField] private float shuffleStartDelay = 0.35f;

    [Header("DEBUG")]
    [Tooltip("Tampilkan informasi desain, ronde, dan hasil di Console.")]
    [SerializeField] private bool debugLog = true;

    [Header("KONTROL EKSTERNAL (OPSIONAL)")]
    [Tooltip(
        "Jika true, game TIDAK otomatis lanjut ke ronde berikutnya " +
        "(atau selesai) setelah Cup yang dipilih selesai reveal. " +
        "Dipakai flow manager luar (mis. flow FindPou + Quiz) yang " +
        "perlu menyisipkan soal quiz dulu sebelum ronde berikutnya " +
        "dimulai. Panggil AdvanceRound() dari luar saat sudah siap " +
        "melanjutkan. Default false supaya pemakaian FindPouGameManager " +
        "yang sudah ada (tanpa flow manager luar) tidak berubah."
    )]
    [SerializeField] private bool waitForExternalAdvance = false;

    /// <summary>
    /// Dipicu tepat setelah Cup yang dipilih selesai reveal (Isi sudah
    /// terlihat), sebelum ronde berikutnya dibangun / sesi diselesaikan.
    /// Parameter: (correct, isFinalRound).
    /// </summary>
    public event Action<bool, bool> OnRoundResolved;

    private readonly List<FindPouCup> activeCups =
        new List<FindPouCup>();

    private FindPouCup.CupType currentCupType;
    private int currentRoundIndex;
    private int currentCorrectCupIndex;

    private bool sessionActive;
    private bool waitingForAnswer;
    private bool pendingCorrectResult;
    private Coroutine shuffleCoroutine;

    private const int TotalRounds = 4;

    // 2, 3, 4, 5
    private readonly int[] cupsPerRound =
    {
        2,
        3,
        4,
        5
    };

    public int CurrentRound
    {
        get { return currentRoundIndex + 1; }
    }

    public int CurrentCupCount
    {
        get
        {
            if (currentRoundIndex < 0 ||
                currentRoundIndex >= cupsPerRound.Length)
                return 0;

            return cupsPerRound[currentRoundIndex];
        }
    }

    public FindPouCup.CupType CurrentCupDesign
    {
        get { return currentCupType; }
    }

    public bool IsFinalRound
    {
        get { return currentRoundIndex >= TotalRounds - 1; }
    }

    /// <summary>
    /// Mengaktifkan/menonaktifkan mode kontrol eksternal (lihat tooltip
    /// waitForExternalAdvance). Panggil dari flow manager luar SEBELUM
    /// sesi dimulai (mis. di Start()).
    /// </summary>
    public void SetWaitForExternalAdvance(bool value)
    {
        waitForExternalAdvance = value;
    }

    /// <summary>
    /// Dipanggil dari luar (hanya berlaku saat waitForExternalAdvance
    /// true) untuk melanjutkan ke ronde berikutnya, atau menyelesaikan
    /// sesi jika ronde yang baru saja di-reveal adalah ronde terakhir.
    /// </summary>
    public void AdvanceRound()
    {
        if (!sessionActive)
            return;

        if (currentRoundIndex >= TotalRounds - 1)
        {
            FinishSession(pendingCorrectResult);
            return;
        }

        currentRoundIndex++;

        ClearCups();
        BuildCurrentRound();
    }

    /// <summary>
    /// Menampilkan/menyembunyikan Cup ronde berjalan saja (mis. dipakai
    /// flow manager luar untuk menyembunyikan Cup sementara Soal_UI
    /// tampil). SENGAJA tidak memakai SetActive pada GameObject
    /// FindPouGameManager sendiri (mis. CupContainer) -- itu akan ikut
    /// menonaktifkan skrip ini dan memicu OnDisable() (yang mereset
    /// sessionActive = false), sehingga AdvanceRound() setelahnya gagal
    /// melanjutkan ke ronde berikutnya.
    /// </summary>
    public void SetCupsVisible(bool visible)
    {
        foreach (FindPouCup cup in activeCups)
        {
            if (cup != null)
                cup.gameObject.SetActive(visible);
        }
    }

    private void Start()
    {
        if (!playOnStart)
            return;

        StartNewSession();
    }

    /// <summary>
    /// Mulai sesi baru.
    /// Desain cup diacak SATU KALI dan dipakai sampai sesi selesai.
    /// </summary>
    public void StartNewSession()
    {
        if (randomizeSession)
        {
            currentCupType =
                (FindPouCup.CupType)UnityEngine.Random.Range(
                    0,
                    Enum.GetValues(
                        typeof(FindPouCup.CupType)
                    ).Length
                );
        }

        currentRoundIndex = 0;
        sessionActive = true;
        waitingForAnswer = false;

        ClearCups();
        BuildCurrentRound();

        Log(
            $"=== FIND POU SESSION START ===\n" +
            $"Desain cup: {currentCupType}\n" +
            $"Ronde: {CurrentRound}/{TotalRounds}"
        );
    }

    /// <summary>
    /// Replay = sesi baru.
    /// Desain cup akan diacak ulang.
    /// </summary>
    public void Replay()
    {
        StartNewSession();
    }

    private void BuildCurrentRound()
    {
        if (!sessionActive)
            return;

        int cupCount =
            cupsPerRound[currentRoundIndex];

        currentCorrectCupIndex =
            UnityEngine.Random.Range(
                0,
                cupCount
            );

        // Selama cup sedang shuffle, user belum boleh memilih.
        waitingForAnswer = false;

        for (int i = 0; i < cupCount; i++)
        {
            FindPouCup cup =
                Instantiate(
                    cupPrefab,
                    cupParent
                );

            cup.name =
                $"FindPouCup_{i + 1}";

            cup.gameObject.SetActive(true);

            bool isCorrect =
                i == currentCorrectCupIndex;

            cup.SetCupAndIsi(
                currentCupType,
                isCorrect
                    ? FindPouCup.IsiType.Utuh
                    : FindPouCup.IsiType.Pecah
            );

            AddClickButton(
                cup,
                i
            );

            activeCups.Add(cup);
        }

        ArrangeCups();

        SetCupButtonsInteractable(false);

        shuffleCoroutine =
            StartCoroutine(
                PlayRoundIntroSequence()
            );

        Log(
            $"Ronde {CurrentRound}: " +
            $"{cupCount} cup | " +
            $"Isi Utuh = cup #{currentCorrectCupIndex + 1}"
        );
    }

    /// <summary>
    /// Membuat setiap prefab menjadi tombol klik tanpa harus
    /// menambahkan Button manual ke setiap instance scene.
    /// </summary>
    private void AddClickButton(
        FindPouCup cup,
        int cupIndex)
    {
        Button button =
            cup.GetComponent<Button>();

        if (button == null)
            button =
                cup.gameObject.AddComponent<Button>();

        button.interactable = true;

        // Tidak menggunakan animasi bawaan Button.
        button.transition =
            Selectable.Transition.None;

        // Image child Cup dijadikan target Graphic jika tersedia.
        if (cup.CupImage != null)
        {
            cup.CupImage.raycastTarget = true;
            button.targetGraphic =
                cup.CupImage;
        }

        // Isi juga menerima raycast agar klik pada bagian Isi
        // tetap diteruskan ke Button parent.
        if (cup.IsiImage != null)
            cup.IsiImage.raycastTarget = true;

        button.onClick.RemoveAllListeners();

        int capturedIndex =
            cupIndex;

        button.onClick.AddListener(
            delegate
            {
                SelectCup(capturedIndex);
            }
        );
    }

    /// <summary>
    /// User memilih salah satu cup.
    /// Benar maupun salah -> tetap lanjut ke ronde berikutnya.
    /// </summary>
    public void SelectCup(int cupIndex)
    {
        if (!sessionActive ||
            !waitingForAnswer)
            return;

        if (cupIndex < 0 ||
            cupIndex >= activeCups.Count)
            return;

        waitingForAnswer = false;

        // Cup lain langsung dikunci begitu salah satu dipilih,
        // supaya user tidak bisa memilih lebih dari satu cup.
        SetCupButtonsInteractable(false);

        if (shuffleCoroutine != null)
        {
            StopCoroutine(shuffleCoroutine);
            shuffleCoroutine = null;
        }

        bool correct =
            cupIndex ==
            currentCorrectCupIndex;

        FindPouCup selectedCup =
            activeCups[cupIndex];

        Log(
            $"Ronde {CurrentRound}: " +
            $"User memilih cup #{cupIndex + 1} → " +
            $"{(correct ? "BENAR" : "SALAH")}"
        );

        // Saat dipilih, tidak mengubah desain.
        // Semua cup tetap menggunakan desain sesi yang sama.

        shuffleCoroutine =
            StartCoroutine(
                PlayAnswerRevealSequence(
                    selectedCup,
                    correct
                )
            );
    }

    /// <summary>
    /// Cup yang dipilih digeser ke atas untuk menampilkan Isi
    /// (Utuh/Pecah) sebagai bukti jawaban, ditahan sebentar,
    /// lalu game lanjut ke ronde berikutnya atau selesai.
    /// </summary>
    private IEnumerator PlayAnswerRevealSequence(
        FindPouCup selectedCup,
        bool correct)
    {
        if (selectedCup != null)
        {
            selectedCup.SetCupOpenDuration(cupMoveDuration);

            Coroutine openRoutine =
                selectedCup.OpenCup();

            if (openRoutine != null)
                yield return openRoutine;
        }

        if (answerRevealHoldDuration > 0f)
            yield return new WaitForSecondsRealtime(
                answerRevealHoldDuration
            );

        shuffleCoroutine = null;

        bool isFinalRound =
            currentRoundIndex >= TotalRounds - 1;

        pendingCorrectResult = correct;

        OnRoundResolved?.Invoke(correct, isFinalRound);

        if (waitForExternalAdvance)
        {
            // Flow manager luar yang memanggil AdvanceRound() saat siap
            // (mis. setelah soal quiz dijawab).
            yield break;
        }

        if (isFinalRound)
        {
            FinishSession(correct);
            yield break;
        }

        currentRoundIndex++;

        ClearCups();
        BuildCurrentRound();
    }

    private void SetCupButtonsInteractable(bool value)
    {
        foreach (FindPouCup cup in activeCups)
        {
            if (cup == null)
                continue;

            Button button =
                cup.GetComponent<Button>();

            if (button != null)
                button.interactable = value;
        }
    }

    /// <summary>
    /// Urutan pembuka ronde, seperti game Find Pou:
    /// Cup naik menampilkan Isi -> tahan sebentar -> Cup turun
    /// menutupi Isi -> baru shuffle dimulai.
    /// </summary>
    private IEnumerator PlayRoundIntroSequence()
    {
        // Pastikan semua cup dalam keadaan tertutup sebelum memulai.
        foreach (FindPouCup cup in activeCups)
        {
            if (cup != null)
                cup.SetCupOpenImmediately(false);
        }

        if (enablePreShuffleReveal)
        {
            yield return PlayRevealAllCups();
        }

        if (enableShuffleAnimation)
        {
            yield return PlayShuffleAnimation();
        }
        else
        {
            SetCupButtonsInteractable(true);
            waitingForAnswer = true;
        }

        shuffleCoroutine = null;
    }

    /// <summary>
    /// Semua Cup digeser ke atas bersamaan untuk menampilkan Isi,
    /// ditahan sebentar, lalu digeser turun kembali menutupinya.
    /// </summary>
    private IEnumerator PlayRevealAllCups()
    {
        if (activeCups.Count == 0)
            yield break;

        if (revealStartDelay > 0f)
            yield return new WaitForSecondsRealtime(
                revealStartDelay
            );

        List<Coroutine> routines =
            new List<Coroutine>(activeCups.Count);

        foreach (FindPouCup cup in activeCups)
        {
            if (cup != null)
            {
                cup.SetCupOpenDuration(cupMoveDuration);
                routines.Add(cup.OpenCup());
            }
        }

        foreach (Coroutine routine in routines)
        {
            if (routine != null)
                yield return routine;
        }

        if (revealHoldDuration > 0f)
            yield return new WaitForSecondsRealtime(
                revealHoldDuration
            );

        routines.Clear();

        foreach (FindPouCup cup in activeCups)
        {
            if (cup != null)
                routines.Add(cup.CloseCup());
        }

        foreach (Coroutine routine in routines)
        {
            if (routine != null)
                yield return routine;
        }

        if (revealEndDelay > 0f)
            yield return new WaitForSecondsRealtime(
                revealEndDelay
            );
    }

    private IEnumerator PlayShuffleAnimation()
    {
        if (activeCups.Count <= 1)
        {
            SetCupButtonsInteractable(true);
            waitingForAnswer = true;
            yield break;
        }

        if (shuffleStartDelay > 0f)
            yield return new WaitForSecondsRealtime(
                shuffleStartDelay
            );

        // Posisi slot tetap. Cup ditukar di antara slot-slot tersebut.
        List<Vector3> slotPositions =
            new List<Vector3>(
                activeCups.Count
            );

        List<Vector3> slotScales =
            new List<Vector3>(
                activeCups.Count
            );

        for (int i = 0; i < activeCups.Count; i++)
        {
            RectTransform rect =
                activeCups[i] != null
                    ? activeCups[i].transform as RectTransform
                    : null;

            if (rect == null)
            {
                slotPositions.Add(Vector3.zero);
                slotScales.Add(Vector3.one);
                continue;
            }

            slotPositions.Add(rect.position);
            slotScales.Add(rect.localScale);
        }

        // Urutan cup diacak secara logika, tetapi setiap perpindahan
        // selalu memakai slot yang sudah ada di Canvas.
        List<int> cupAtSlot =
            new List<int>(activeCups.Count);

        for (int i = 0; i < activeCups.Count; i++)
            cupAtSlot.Add(i);

        int moves =
            Mathf.Max(
                1,
                shuffleMoves
            );

        for (int move = 0; move < moves; move++)
        {
            int slotA =
                UnityEngine.Random.Range(
                    0,
                    activeCups.Count
                );

            int slotB =
                UnityEngine.Random.Range(
                    0,
                    activeCups.Count
                );

            // Hindari swap dengan slot yang sama.
            int safety = 0;

            while (
                slotB == slotA &&
                safety < 10
            )
            {
                slotB =
                    UnityEngine.Random.Range(
                        0,
                        activeCups.Count
                    );

                safety++;
            }

            if (slotA == slotB)
                continue;

            int cupIndexA =
                cupAtSlot[slotA];

            int cupIndexB =
                cupAtSlot[slotB];

            FindPouCup cupA =
                activeCups[cupIndexA];

            FindPouCup cupB =
                activeCups[cupIndexB];

            if (cupA == null ||
                cupB == null)
                continue;

            yield return StartCoroutine(
                AnimateCupSwap(
                    cupA,
                    slotPositions[slotB], // cupA pindah KE slot B
                    cupB,
                    slotPositions[slotA] // cupB pindah KE slot A
                )
            );

            // Tukar pemetaan cup ↔ slot setelah animasi selesai.
            cupAtSlot[slotA] = cupIndexB;
            cupAtSlot[slotB] = cupIndexA;

            if (shufflePause > 0f)
                yield return new WaitForSecondsRealtime(
                    shufflePause
                );
        }

        // Kunci semua slot kembali tepat ke posisi yang dihitung.
        for (int slot = 0; slot < cupAtSlot.Count; slot++)
        {
            int cupIndex =
                cupAtSlot[slot];

            if (cupIndex < 0 ||
                cupIndex >= activeCups.Count)
                continue;

            FindPouCup cup =
                activeCups[cupIndex];

            if (cup == null)
                continue;

            RectTransform rect =
                cup.transform as RectTransform;

            if (rect == null)
                continue;

            rect.position =
                slotPositions[slot];

            rect.localScale =
                slotScales[cupIndex];
        }

        SetCupButtonsInteractable(true);

        waitingForAnswer = true;

        Log(
            $"Ronde {CurrentRound}: " +
            $"shuffle selesai. User sekarang boleh memilih."
        );
    }

    /// <summary>
    /// Menukar posisi dua cup dengan geseran horizontal murni.
    /// Hanya sumbu X yang berubah -- Y dan Z tetap dikunci ke nilai
    /// awal masing-masing cup, sehingga tidak ada efek melompat
    /// atau terangkat seperti animasi shuffle sebelumnya.
    /// </summary>
    private IEnumerator AnimateCupSwap(
        FindPouCup cupA,
        Vector3 targetA,
        FindPouCup cupB,
        Vector3 targetB)
    {
        RectTransform rectA =
            cupA.transform as RectTransform;

        RectTransform rectB =
            cupB.transform as RectTransform;

        if (rectA == null ||
            rectB == null)
            yield break;

        Vector3 startA =
            rectA.position;

        Vector3 startB =
            rectB.position;

        float timer = 0f;
        float duration =
            Mathf.Max(
                0.05f,
                shuffleMoveDuration
            );

        while (timer < duration)
        {
            timer +=
                Time.unscaledDeltaTime;

            float t =
                Mathf.Clamp01(
                    timer / duration
                );

            float eased =
                EaseInOutCubic(t);

            // Hanya X yang di-lerp. Y dan Z tetap dari posisi awal
            // masing-masing cup -- tidak ada gerakan vertikal.
            Vector3 posA = startA;
            posA.x =
                Mathf.Lerp(
                    startA.x,
                    targetA.x,
                    eased
                );

            Vector3 posB = startB;
            posB.x =
                Mathf.Lerp(
                    startB.x,
                    targetB.x,
                    eased
                );

            rectA.position = posA;
            rectB.position = posB;

            yield return null;
        }

        rectA.position = targetA;
        rectB.position = targetB;
    }

    private float EaseInOutCubic(float t)
    {
        t = Mathf.Clamp01(t);

        return t < 0.5f
            ? 4f * t * t * t
            : 1f -
              Mathf.Pow(
                  -2f * t + 2f,
                  3f
              ) /
              2f;
    }

    private void FinishSession(bool lastAnswerCorrect)
    {
        sessionActive = false;
        waitingForAnswer = false;

        Log(
            $"=== FIND POU SESSION SELESAI ===\n" +
            $"Ronde terakhir: " +
            $"{(lastAnswerCorrect ? "BENAR" : "SALAH")}\n" +
            $"Desain yang digunakan: {currentCupType}"
        );
    }

    private float GetAdaptiveGap(int count)
    {
        float adaptiveGap;

        switch (count)
        {
            case 2:
                adaptiveGap = 150f;
                break;

            case 3:
                adaptiveGap = 110f;
                break;

            case 4:
                adaptiveGap = 75f;
                break;

            case 5:
                adaptiveGap = 55f;
                break;

            default:
                adaptiveGap = preferredGap;
                break;
        }

        adaptiveGap = Mathf.Max(
            minimumGap,
            adaptiveGap
        );

        // Preferred Gap hanya memperlebar ronde 2-3.
        // Ronde 4-5 tetap memakai jarak adaptif agar cup tidak
        // dipaksa mengecil berlebihan.
        if (count <= 3)
        {
            adaptiveGap = Mathf.Max(
                adaptiveGap,
                preferredGap
            );
        }

        return adaptiveGap;
    }

    /// <summary>
    /// Menata 2-5 cup dalam satu baris.
    /// Area selalu menggunakan ukuran maksimum playAreaWidth x playAreaHeight.
    ///
    /// Cup akan:
    /// - tetap proporsional
    /// - mengecil hanya jika diperlukan
    /// - selalu center secara horizontal dan vertikal
    /// - tetap berada pada area Canvas yang ditentukan
    /// </summary>
    private void ArrangeCups()
    {
        int count =
            activeCups.Count;

        if (count <= 0 ||
            canvasReference == null)
            return;

        // Jarak dibuat adaptif berdasarkan jumlah cup.
        // 2 cup lebih renggang, 4-5 cup lebih rapat agar ukuran cup
        // tetap besar dan nyaman dilihat.
        float gap = GetAdaptiveGap(count);

        float totalBaseWidth =
            count * baseCupSize.x +
            (count - 1) * gap;

        float scale = 1f;

        if (totalBaseWidth > playAreaWidth)
        {
            float availableWidth =
                playAreaWidth -
                (count - 1) * gap;

            scale =
                availableWidth /
                (count * baseCupSize.x);

            scale =
                Mathf.Clamp(
                    scale,
                    0.1f,
                    1f
                );
        }

        float actualWidth =
            baseCupSize.x *
            scale;

        float actualHeight =
            baseCupSize.y *
            scale;

        // Safety check tinggi.
        if (actualHeight > playAreaHeight)
        {
            float heightScale =
                playAreaHeight /
                baseCupSize.y;

            scale =
                Mathf.Min(
                    scale,
                    heightScale
                );

            actualWidth =
                baseCupSize.x *
                scale;

            actualHeight =
                baseCupSize.y *
                scale;
        }

        float totalWidth =
            count * actualWidth +
            (count - 1) * gap;

        float startX =
            -totalWidth * 0.5f +
            actualWidth * 0.5f;

        float y = 0f;

        for (int i = 0; i < count; i++)
        {
            FindPouCup cup =
                activeCups[i];

            if (cup == null)
                continue;

            RectTransform rect =
                cup.transform as RectTransform;

            if (rect == null)
                continue;

            float x =
                startX +
                i *
                (actualWidth + gap);

            // Posisi berdasarkan Canvas 1920x1080.
            Vector2 canvasCoordinate =
                new Vector2(
                    x,
                    y
                );

            rect.position =
                CanvasCoordinateToWorldPosition(
                    canvasCoordinate
                );

            rect.localScale =
                Vector3.one * scale;

            rect.localRotation =
                Quaternion.identity;
        }

        Log(
            $"Layout {count} cup | " +
            $"Scale = {scale:0.000} | " +
            $"Cup = {actualWidth:0.0}x{actualHeight:0.0} | " +
            $"Area = {playAreaWidth}x{playAreaHeight}"
        );
    }

    private Vector3 CanvasCoordinateToWorldPosition(
        Vector2 canvasCoordinate)
    {
        Vector2 canvasLocalPoint =
            canvasReference.rect.center +
            canvasCoordinate;

        return canvasReference.TransformPoint(
            canvasLocalPoint
        );
    }

    private void ClearCups()
    {
        for (int i =
                 activeCups.Count - 1;
             i >= 0;
             i--)
        {
            FindPouCup cup =
                activeCups[i];

            if (cup != null)
                Destroy(cup.gameObject);
        }

        activeCups.Clear();
    }

    private void OnDisable()
    {
        if (shuffleCoroutine != null)
        {
            StopCoroutine(shuffleCoroutine);
            shuffleCoroutine = null;
        }

        ClearCups();

        sessionActive = false;
        waitingForAnswer = false;
    }

    private void Log(string message)
    {
        if (!debugLog)
            return;

        Debug.Log(
            "FindPouGameManager:\n" +
            message
        );
    }
}
