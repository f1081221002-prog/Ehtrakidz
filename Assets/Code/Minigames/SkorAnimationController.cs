using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Universal animation controller for the Score/Result popup.\n/// Challenge Completed muncul dari anchored position (0,0) lalu kembali ke posisi aslinya tanpa bounce.\n/// Fragment, Success/Result, dan Reward/Hikari tampil dengan pop + fade yang clean dan perlahan.
///
/// PASANG SCRIPT INI HANYA PADA PARENT "Skor".
/// Tidak pernah mencari GameObject berdasarkan nama.
/// Semua target diisi manual dari Inspector.
///
/// WIN:
///   Challenge Completed -> challengeWin
///   Success             -> winStars + winBase
///   Fragment Collected  -> fragmentWin
///   Hikari / Reward     -> winRewards
///
/// LOSE:
///   Challenge Completed -> challengeLose
///   Success             -> loseStars + loseBase
///   Fragment Collected  -> fragmentLose
///   Hikari / Reward     -> loseRewards
///
/// Trigger dari script lain:
///   PlayWin();
///   PlayLose();
///   ResetAnimation();
/// </summary>
public class SkorAnimationController : MonoBehaviour
{
    [System.Serializable]
    public class AnimationTarget
    {
        [Tooltip("Object UI yang akan dianimasikan. Bisa TMP_Text, Image, Panel, atau parent UI.")]
        public GameObject target;

        [Min(0.01f)]
        [Tooltip("Durasi pop-in target ini.")]
        public float duration = 0.28f;

        [Tooltip("Delay sebelum target ini mulai.")]
        public float delay = 0f;

        [Range(0.01f, 1.0f)]
        [Tooltip("Scale awal saat target muncul.")]
        public float startScale = 0.65f;

        [Range(1.0f, 1.8f)]
        [Tooltip("Scale overshoot sebelum kembali ke 1.")]
        public float overshootScale = 1.08f;

        [Tooltip("Gunakan punch kecil setelah target settle.")]
        public bool punch = true;

        [Min(0f)]
        public float punchAmount = 0.035f;

        [Tooltip("Aktifkan fade-in alpha.")]
        public bool fadeIn = true;

        [Tooltip("Khusus untuk Challenge Completed: mulai dari anchored position X=0, Y=0 lalu bergerak ke posisi aslinya.")]
        public bool moveFromZero = false;

        [Min(0.01f)]
        [Tooltip("Durasi perpindahan dari (0,0) ke posisi asli.")]
        public float moveDuration = 0.34f;

        [Header("Glitch Reveal (khusus Challenge Completed)")]
        [Tooltip(
            "Muncul dengan efek pecah/glitch seperti tulisan Challenge Completed " +
            "(blok piksel bergeser, terpisah warna, bloom, kilau lensa). " +
            "Target harus berupa Image dengan sprite. Bila aktif, animasi pop + " +
            "geser dari (0,0) diganti efek ini."
        )]
        public bool glitchReveal = false;

        [Tooltip("Warna blok glitch.")]
        public Color glitchTint = new Color(1f, 0.42f, 0.5f, 1f);

        [Tooltip("Warna blok glitch yang menyala (mendekati putih).")]
        public Color glitchHot = new Color(1f, 0.92f, 0.94f, 1f);

        [Tooltip("Warna kata bayangan besar yang menghantam di belakang judul.")]
        public Color glitchGhost = new Color(0.85f, 0.6f, 0.6f, 1f);
    }

    [Header("=== MAIN SETTINGS ===")]
    [SerializeField] private bool autoPrepareOnEnable = true;
    [SerializeField] private bool stopPreviousAnimation = true;

    [Tooltip("Skala parent Skor yang dipakai sebagai titik dasar animasi. Biasanya 1.")]
    [SerializeField] private float globalScale = 1f;

    [Header("=== CHALLENGE COMPLETED ===")]
    [Tooltip("Target untuk hasil MENANG. Contoh: Selamat!")]
    [SerializeField] private AnimationTarget challengeWin = new AnimationTarget
    {
        duration = 0.34f,
        startScale = 0.72f,
        overshootScale = 1.10f,
        punch = false,
        moveFromZero = true,
        moveDuration = 0.42f
    };

    [Tooltip("Target untuk hasil KALAH. Contoh: Kamu Gagal")]
    [SerializeField] private AnimationTarget challengeLose = new AnimationTarget
    {
        duration = 0.34f,
        startScale = 0.72f,
        overshootScale = 1.10f,
        punch = false,
        moveFromZero = true,
        moveDuration = 0.42f
    };

    [Header("=== FRAGMENT COLLECTED ===")]
    [Tooltip("Target fragment/result MENANG. Contoh: Kamu Berhasil!")]
    [SerializeField] private AnimationTarget fragmentWin = new AnimationTarget
    {
        duration = 0.30f,
        delay = 0.08f,
        startScale = 0.80f,
        overshootScale = 1.07f
    };

    [Tooltip("Target fragment/result KALAH. Contoh: Deskripsi Kalah")]
    [SerializeField] private AnimationTarget fragmentLose = new AnimationTarget
    {
        duration = 0.30f,
        delay = 0.08f,
        startScale = 0.80f,
        overshootScale = 1.07f
    };

    [Header("=== SUCCESS / RESULT OBJECTS ===")]
    [Tooltip("Isi dengan MENANG_star1, MENANG_star2, Base, atau target lain yang ingin muncul berurutan.")]
    [SerializeField] private List<AnimationTarget> winSuccessTargets = new List<AnimationTarget>();

    [Tooltip("Isi dengan KALAH_star1, KALAH_star2, Base, atau target lain yang ingin muncul berurutan.")]
    [SerializeField] private List<AnimationTarget> loseSuccessTargets = new List<AnimationTarget>();

    [Header("=== HIKARI / REWARD ===")]
    [Tooltip("Object reward MENANG. Contoh: Angka, KonfirmasiMenang, Konfirmasi.")]
    [SerializeField] private List<AnimationTarget> winRewardTargets = new List<AnimationTarget>();

    [Tooltip("Object reward KALAH. Contoh: Angka, KonfirmasiMenang, Konfirmasi.")]
    [SerializeField] private List<AnimationTarget> loseRewardTargets = new List<AnimationTarget>();

    [Header("=== SEQUENCE TIMING ===")]
    [Min(0f)]
    [SerializeField] private float fragmentGap = 0.06f;

    [Min(0f)]
    [SerializeField] private float successGap = 0.055f;

    [Min(0f)]
    [SerializeField] private float rewardGap = 0.08f;

    [Header("=== INDIVIDUAL OBJECT ENTRANCE ===")]
    [Tooltip("Durasi otomatis setiap object bila Duration pada Element masih 0.")]
    [Min(0.05f)]
    [SerializeField] private float automaticAppearDuration = 0.55f;

    [Tooltip("Jeda sebelum seluruh group Reward/Hikari mulai.")]
    [Min(0f)]
    [SerializeField] private float rewardStagger = 0.18f;

    [Header("=== POP + FADE SPEED ===")]

    [Tooltip("Mulai dari scale ini bila Start Scale Element masih 0.")]
    [Range(0.05f, 1f)]
    [SerializeField] private float automaticStartScale = 0.72f;

    [Tooltip("Overshoot kecil agar muncul terasa hidup, tetapi tidak bounce.")]
    [Range(1f, 1.15f)]
    [SerializeField] private float automaticOvershootScale = 1.04f;

    [Header("=== HIKARI / REWARD — FADE ONLY ===")]
    // Toggle + tuning ini sengaja TIDAK dipakai di RunRewardTarget
    // (lihat komentar "Tidak ada pulse tambahan..." di sana) — Reward/
    // Hikari dibuat pop+fade polos saja by design. Field tetap ada di
    // Inspector untuk reserved/future use, jadi cuma warning "unused"
    // yang di-suppress, bukan dihapus.
#pragma warning disable 0414
    [SerializeField] private bool rewardPulse = false;

    [Range(1f, 1.35f)]
    [SerializeField] private float rewardPulseScale = 1.10f;

    [Min(0.05f)]
    [SerializeField] private float rewardPulseDuration = 0.22f;

    [Tooltip("Tambahkan sedikit rotasi untuk memberi rasa shine/reward.")]
    [SerializeField] private float rewardPunchRotation = 2.0f;
#pragma warning restore 0414

    [Header("=== OPTIONAL FLASH ===")]
    [Tooltip("Object putih/shine/flash yang akan dipop saat sequence dimulai. Kosongkan bila tidak diperlukan.")]
    [SerializeField] private GameObject sequenceFlash;

    [Range(0.01f, 1f)]
    [SerializeField] private float flashStartAlpha = 0.85f;

    [Min(0.05f)]
    [SerializeField] private float flashDuration = 0.16f;

    private readonly Dictionary<GameObject, RectTransform> rectCache =
        new Dictionary<GameObject, RectTransform>();

    private readonly Dictionary<GameObject, CanvasGroup> canvasGroupCache =
        new Dictionary<GameObject, CanvasGroup>();

    private readonly Dictionary<GameObject, Vector3> baseScaleCache =
        new Dictionary<GameObject, Vector3>();

    private readonly Dictionary<GameObject, Quaternion> baseRotationCache =
        new Dictionary<GameObject, Quaternion>();

    private readonly List<Coroutine> runningCoroutines =
        new List<Coroutine>();

    private bool isPlaying;

    /// <summary>True selama sequence PlayWin()/PlayLose() masih berjalan.</summary>
    public bool IsPlaying => isPlaying;

    private void Awake()
    {
        CacheAllTargets();

        if (autoPrepareOnEnable)
            PrepareHidden();
    }

    private void OnEnable()
    {
        if (Application.isPlaying && autoPrepareOnEnable)
            PrepareHidden();
    }

    private void OnDisable()
    {
        StopAllAnimationCoroutines();
    }

    // ================================================================
    // PUBLIC API
    // ================================================================

    /// <summary>Memainkan sequence hasil MENANG.</summary>
    public void PlayWin()
    {
        PlayResult(true);
    }

    /// <summary>Memainkan sequence hasil KALAH.</summary>
    public void PlayLose()
    {
        PlayResult(false);
    }

    /// <summary>Menghentikan animasi dan mengembalikan semua target ke kondisi siap.</summary>
    public void ResetAnimation()
    {
        StopAllAnimationCoroutines();
        CacheAllTargets();
        PrepareHidden();
    }

    /// <summary>Versi umum bila hasil ingin dikendalikan bool.</summary>
    public void PlayResult(bool won)
    {
        if (!gameObject.activeInHierarchy)
            return;

        if (stopPreviousAnimation)
            StopAllAnimationCoroutines();

        CacheAllTargets();
        PrepareHidden();

        runningCoroutines.Add(
            StartCoroutine(
                PlaySequenceRoutine(won)
            )
        );
    }

    // ================================================================
    // MAIN SEQUENCE
    // ================================================================

    private IEnumerator PlaySequenceRoutine(bool won)
    {
        isPlaying = true;

        AnimationTarget challenge =
            won ? challengeWin : challengeLose;

        AnimationTarget fragment =
            won ? fragmentWin : fragmentLose;

        List<AnimationTarget> successTargets =
            won ? winSuccessTargets : loseSuccessTargets;

        List<AnimationTarget> rewardTargets =
            won ? winRewardTargets : loseRewardTargets;

        // 1. Optional flash pembuka
        if (sequenceFlash != null)
        {
            runningCoroutines.Add(
                StartCoroutine(PlayFlash(sequenceFlash))
            );
        }

        // 2. CHALLENGE COMPLETED
        yield return RunTarget(challenge);

        // 3. SUCCESS / RESULT OBJECTS
        // Semua target Success/Result muncul BERSAMAAN, sesudah jeda
        // singkat dari Challenge Completed.
        // Mereka tetap menggunakan animasi masing-masing, tetapi
        // tidak menunggu Element 0 selesai sebelum Element 1/2 mulai.
        if (successTargets != null && successTargets.Count > 0)
            yield return new WaitForSecondsRealtime(
                Mathf.Max(0f, successGap)
            );

        yield return RunTargetsTogether(successTargets);

        // 4. FRAGMENT COLLECTED
        if (fragment != null && fragment.target != null)
            yield return new WaitForSecondsRealtime(
                Mathf.Max(
                    0.10f,
                    fragmentGap
                )
            );

        yield return RunTarget(fragment);

        // 5. HIKARI / REWARD
        for (int i = 0; i < rewardTargets.Count; i++)
        {
            AnimationTarget target = rewardTargets[i];

            if (target == null || target.target == null)
                continue;

            yield return new WaitForSecondsRealtime(
                Mathf.Max(0f, target.delay)
            );

            yield return RunRewardTarget(target);

            float nextRewardGap =
                rewardStagger > 0f
                    ? rewardStagger
                    : rewardGap;

            if (nextRewardGap > 0f &&
                i < rewardTargets.Count - 1)
                yield return new WaitForSecondsRealtime(
                    nextRewardGap
                );
        }

        isPlaying = false;
    }

    /// <summary>
    /// Menjalankan semua target di dalam satu group secara bersamaan.
    /// Setiap target tetap memakai animasinya sendiri.
    /// </summary>
    private IEnumerator RunTargetsTogether(
        List<AnimationTarget> targets)
    {
        if (targets == null || targets.Count == 0)
            yield break;

        int validCount = 0;

        for (int i = 0; i < targets.Count; i++)
        {
            if (targets[i] != null &&
                targets[i].target != null)
            {
                validCount++;
            }
        }

        if (validCount == 0)
            yield break;

        int completedCount = 0;

        for (int i = 0; i < targets.Count; i++)
        {
            AnimationTarget target = targets[i];

            if (target == null || target.target == null)
                continue;

            StartCoroutine(
                RunTargetAndReport(
                    target,
                    () => completedCount++
                )
            );
        }

        while (completedCount < validCount)
            yield return null;
    }

    private IEnumerator RunTargetAndReport(
        AnimationTarget settings,
        System.Action onComplete)
    {
        yield return RunTarget(settings);

        onComplete?.Invoke();
    }

    private IEnumerator RunTarget(AnimationTarget settings)
    {
        if (settings == null || settings.target == null)
            yield break;

        if (settings.glitchReveal && GetGlitchReveal().CanPlay(GetRect(settings.target)))
        {
            yield return RunGlitchTarget(settings);
        }
        else if (settings.moveFromZero)
        {
            yield return RunChallengeTarget(settings);
        }
        else
        {
            yield return RunFadeOnlyTarget(settings);
        }
    }

    private TitleGlitchReveal glitchRevealFx;

    private TitleGlitchReveal GetGlitchReveal()
    {
        if (glitchRevealFx == null)
        {
            glitchRevealFx = GetComponent<TitleGlitchReveal>();

            if (glitchRevealFx == null)
                glitchRevealFx = gameObject.AddComponent<TitleGlitchReveal>();
        }

        return glitchRevealFx;
    }

    /// <summary>
    /// Challenge Completed dengan efek pecah/glitch (TitleGlitchReveal):
    /// - mulai tepat dari anchored position (0,0), seperti animasi asli
    ///   (RunChallengeTarget) -- BUKAN langsung di posisi aslinya;
    /// - glitch/pecah dimainkan SAAT masih di tengah (0,0);
    /// - begitu glitch selesai dan tulisan sudah utuh, baru bergerak ke
    ///   posisi asli (sama seperti FASE 2 pada RunChallengeTarget).
    /// </summary>
    private IEnumerator RunGlitchTarget(AnimationTarget settings)
    {
        RectTransform rect = GetRect(settings.target);
        CanvasGroup group = GetCanvasGroup(settings.target);

        if (rect == null)
            yield break;

        Vector3 baseScale =
            GetBaseScale(settings.target) * globalScale;

        Quaternion baseRotation =
            GetBaseRotation(settings.target);

        Vector2 basePosition =
            rect.anchoredPosition;

        yield return new WaitForSecondsRealtime(
            Mathf.Max(0f, settings.delay)
        );

        settings.target.SetActive(true);

        // SELALU mulai dari X=0, Y=0 -- sama seperti Challenge Completed
        // yang tidak memakai Glitch Reveal.
        rect.anchoredPosition = Vector2.zero;
        rect.localRotation = baseRotation;
        rect.localScale = baseScale;

        if (group != null)
            group.alpha = 1f;

        // ============================================================
        // FASE 1 — PECAH/GLITCH, TETAP DI TENGAH (0,0)
        // ============================================================
        yield return GetGlitchReveal().Play(
            rect,
            settings.glitchTint,
            settings.glitchHot,
            settings.glitchGhost
        );

        rect.anchoredPosition = Vector2.zero;
        rect.localScale = baseScale;

        if (group != null)
            group.alpha = 1f;

        // ============================================================
        // FASE 2 — DARI (0,0) KE POSISI ASLI (sama seperti RunChallengeTarget)
        // ============================================================
        float moveDuration =
            Mathf.Max(0.01f, settings.moveDuration);

        float elapsed = 0f;

        while (elapsed < moveDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed / moveDuration
                );

            float eased =
                EaseInOutCubic(t);

            rect.anchoredPosition =
                Vector2.Lerp(
                    Vector2.zero,
                    basePosition,
                    eased
                );

            rect.localScale = baseScale;

            yield return null;
        }

        rect.anchoredPosition = basePosition;
        rect.localScale = baseScale;
        rect.localRotation = baseRotation;

        if (group != null)
            group.alpha = 1f;
    }

    /// <summary>
    /// Challenge Completed:
    /// - mulai tepat dari anchored position (0,0)
    /// - muncul smooth, tanpa overshoot/bounce
    /// - setelah muncul, bergerak ke posisi asli
    /// - ketika sudah sampai posisi asli, langsung berhenti
    /// </summary>
    private IEnumerator RunChallengeTarget(AnimationTarget settings)
    {
        RectTransform rect = GetRect(settings.target);
        CanvasGroup group = GetCanvasGroup(settings.target);

        if (rect == null)
            yield break;

        Vector3 baseScale =
            GetBaseScale(settings.target);

        Quaternion baseRotation =
            GetBaseRotation(settings.target);

        Vector2 basePosition =
            rect.anchoredPosition;

        yield return new WaitForSecondsRealtime(
            Mathf.Max(0f, settings.delay)
        );

        settings.target.SetActive(true);

        if (group != null)
            group.alpha = settings.fadeIn ? 0f : 1f;

        float startScale =
            Mathf.Clamp(
                settings.startScale,
                0.01f,
                1f
            );

        // SELALU mulai dari X=0, Y=0.
        rect.anchoredPosition = Vector2.zero;
        rect.localRotation = baseRotation;
        rect.localScale =
            baseScale *
            (startScale * globalScale);

        // ============================================================
        // FASE 1 — MUNCUL
        // Tidak memakai EaseOutBack.
        // Tidak ada overshoot.
        // Tidak ada bounce.
        // ============================================================
        float appearDuration =
            Mathf.Max(0.01f, settings.duration);

        float elapsed = 0f;

        while (elapsed < appearDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed / appearDuration
                );

            float eased =
                EaseOutCubic(t);

            float scale =
                Mathf.Lerp(
                    startScale,
                    1f,
                    eased
                );

            rect.localScale =
                baseScale *
                (scale * globalScale);

            if (group != null && settings.fadeIn)
                group.alpha =
                    Mathf.SmoothStep(
                        0f,
                        1f,
                        t
                    );

            yield return null;
        }

        // Kunci persis pada skala akhir sebelum berpindah.
        rect.localScale =
            baseScale * globalScale;

        if (group != null)
            group.alpha = 1f;

        // ============================================================
        // FASE 2 — DARI (0,0) KE POSISI ASLI
        // Tidak ada overshoot dan tidak ada punch.
        // ============================================================
        float moveDuration =
            Mathf.Max(0.01f, settings.moveDuration);

        elapsed = 0f;

        while (elapsed < moveDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed / moveDuration
                );

            float eased =
                EaseInOutCubic(t);

            rect.anchoredPosition =
                Vector2.Lerp(
                    Vector2.zero,
                    basePosition,
                    eased
                );

            // Scale DIPAKU pada nilai final.
            // Jadi tidak mungkin ada denyut saat tiba.
            rect.localScale =
                baseScale * globalScale;

            yield return null;
        }

        // FINAL STATE — langsung diam.
        rect.anchoredPosition = basePosition;
        rect.localScale =
            baseScale * globalScale;
        rect.localRotation = baseRotation;

        if (group != null)
            group.alpha = 1f;
    }

    /// <summary>
    /// Setiap object dianimasikan dengan animasinya sendiri; group Success/Result dapat dijalankan bersamaan.
    /// Object tidak digabung menjadi satu animasi.
    ///
    /// Bila Element baru dibuat di Inspector dan nilainya masih 0,
    /// script menggunakan nilai otomatis yang aman agar animasi tidak
    /// muncul instan/bersamaan.
    /// </summary>
    private IEnumerator RunFadeOnlyTarget(AnimationTarget settings)
    {
        if (settings == null || settings.target == null)
            yield break;

        RectTransform rect = GetRect(settings.target);
        CanvasGroup group = GetCanvasGroup(settings.target);

        if (rect == null)
            yield break;

        Vector3 baseScale =
            GetBaseScale(settings.target);

        Quaternion baseRotation =
            GetBaseRotation(settings.target);

        Vector2 basePosition =
            rect.anchoredPosition;

        // ============================================================
        // NILAI FALLBACK UNTUK ELEMENT BARU
        // Unity dapat menyimpan property list baru sebagai 0.
        // Jangan sampai itu membuat object muncul instan.
        // ============================================================
        float duration =
            settings.duration > 0.01f
                ? settings.duration
                : automaticAppearDuration;

        float startScale =
            settings.startScale > 0.01f
                ? settings.startScale
                : automaticStartScale;

        float overshoot =
            settings.overshootScale > 1.001f
                ? settings.overshootScale
                : automaticOvershootScale;

        bool useFade =
            settings.fadeIn || group != null;

        yield return new WaitForSecondsRealtime(
            Mathf.Max(0f, settings.delay)
        );

        settings.target.SetActive(true);

        rect.anchoredPosition = basePosition;
        rect.localRotation = baseRotation;
        rect.localScale =
            baseScale *
            (Mathf.Clamp(startScale, 0.05f, 1f) *
             globalScale);

        if (group != null)
            group.alpha = useFade ? 0f : 1f;

        float elapsed = 0f;

        // ============================================================
        // SETIAP OBJECT: FADE + SCALE SENDIRI
        // ============================================================
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed / duration
                );

            // 0 -> 0.78 : membesar sampai sedikit overshoot
            // 0.78 -> 1  : settle sangat halus ke ukuran asli
            float scale;

            if (t < 0.78f)
            {
                float appearT =
                    Mathf.InverseLerp(
                        0f,
                        0.78f,
                        t
                    );

                scale =
                    Mathf.Lerp(
                        Mathf.Clamp(
                            startScale,
                            0.05f,
                            1f
                        ),
                        overshoot,
                        EaseOutCubic(appearT)
                    );
            }
            else
            {
                float settleT =
                    Mathf.InverseLerp(
                        0.78f,
                        1f,
                        t
                    );

                scale =
                    Mathf.Lerp(
                        overshoot,
                        1f,
                        EaseInOutCubic(settleT)
                    );
            }

            rect.localScale =
                baseScale *
                (scale * globalScale);

            // Posisi dan rotasi tetap.
            rect.anchoredPosition = basePosition;
            rect.localRotation = baseRotation;

            if (group != null && useFade)
                group.alpha =
                    EaseInOutCubic(t);

            yield return null;
        }

        // FINAL — langsung diam.
        rect.anchoredPosition = basePosition;
        rect.localScale =
            baseScale * globalScale;
        rect.localRotation = baseRotation;

        if (group != null)
            group.alpha = 1f;
    }

    private IEnumerator RunRewardTarget(AnimationTarget settings)
    {
        // Reward/Hikari juga satu per satu.
        // Tidak ada pulse tambahan setelah object selesai muncul.
        yield return RunFadeOnlyTarget(settings);
    }

    private IEnumerator PlayFlash(GameObject flashObject)
    {
        if (flashObject == null)
            yield break;

        CanvasGroup group =
            GetCanvasGroup(flashObject);

        RectTransform rect =
            GetRect(flashObject);

        if (group == null)
            yield break;

        flashObject.SetActive(true);

        Vector3 baseScale =
            rect != null
                ? GetBaseScale(flashObject) * globalScale
                : Vector3.one;

        if (rect != null)
            rect.localScale = baseScale * 0.82f;

        group.alpha = 0f;

        float half =
            Mathf.Max(0.025f, flashDuration * 0.35f);

        float elapsed = 0f;

        while (elapsed < half)
        {
            elapsed += Time.unscaledDeltaTime;

            float t =
                Mathf.Clamp01(elapsed / half);

            group.alpha =
                Mathf.SmoothStep(
                    0f,
                    flashStartAlpha,
                    t
                );

            if (rect != null)
            {
                float scale =
                    Mathf.Lerp(0.82f, 1.05f, EaseOutCubic(t));

                rect.localScale =
                    baseScale * scale;
            }

            yield return null;
        }

        elapsed = 0f;

        while (elapsed < half)
        {
            elapsed += Time.unscaledDeltaTime;

            float t =
                Mathf.Clamp01(elapsed / half);

            group.alpha =
                Mathf.SmoothStep(
                    flashStartAlpha,
                    0f,
                    t
                );

            if (rect != null)
            {
                float scale =
                    Mathf.Lerp(1.05f, 1f, EaseOutCubic(t));

                rect.localScale =
                    baseScale * scale;
            }

            yield return null;
        }

        group.alpha = 0f;

        if (rect != null)
            rect.localScale = baseScale;

        flashObject.SetActive(false);
    }

    // ================================================================
    // PREPARE / CACHE
    // ================================================================

    private void PrepareHidden()
    {
        HideTarget(challengeWin);
        HideTarget(challengeLose);

        HideTarget(fragmentWin);
        HideTarget(fragmentLose);

        HideTargetList(winSuccessTargets);
        HideTargetList(loseSuccessTargets);

        HideTargetList(winRewardTargets);
        HideTargetList(loseRewardTargets);

        if (sequenceFlash != null)
        {
            CanvasGroup flashGroup =
                GetCanvasGroup(sequenceFlash);

            if (flashGroup != null)
                flashGroup.alpha = 0f;

            sequenceFlash.SetActive(false);
        }
    }

    private void HideTarget(AnimationTarget settings)
    {
        if (settings == null || settings.target == null)
            return;

        RectTransform rect =
            GetRect(settings.target);

        CanvasGroup group =
            GetCanvasGroup(settings.target);

        if (rect != null)
            rect.localScale =
                GetBaseScale(settings.target) * globalScale;

        if (group != null)
            group.alpha = 0f;

        settings.target.SetActive(false);
    }

    private void HideTargetList(List<AnimationTarget> list)
    {
        if (list == null)
            return;

        for (int i = 0; i < list.Count; i++)
            HideTarget(list[i]);
    }

    private void CacheAllTargets()
    {
        CacheTarget(challengeWin);
        CacheTarget(challengeLose);

        CacheTarget(fragmentWin);
        CacheTarget(fragmentLose);

        CacheList(winSuccessTargets);
        CacheList(loseSuccessTargets);

        CacheList(winRewardTargets);
        CacheList(loseRewardTargets);

        if (sequenceFlash != null)
            CacheObject(sequenceFlash);
    }

    private void CacheList(List<AnimationTarget> list)
    {
        if (list == null)
            return;

        for (int i = 0; i < list.Count; i++)
            CacheTarget(list[i]);
    }

    private void CacheTarget(AnimationTarget settings)
    {
        if (settings == null || settings.target == null)
            return;

        CacheObject(settings.target);
    }

    private void CacheObject(GameObject obj)
    {
        if (obj == null)
            return;

        RectTransform rect =
            obj.GetComponent<RectTransform>();

        CanvasGroup group =
            obj.GetComponent<CanvasGroup>();

        if (rect != null)
        {
            if (!rectCache.ContainsKey(obj))
                rectCache.Add(obj, rect);

            if (!baseScaleCache.ContainsKey(obj))
                baseScaleCache.Add(obj, rect.localScale);

            if (!baseRotationCache.ContainsKey(obj))
                baseRotationCache.Add(obj, rect.localRotation);
        }

        if (group == null)
        {
            // CanvasGroup dibuat otomatis supaya fade bekerja tanpa
            // perlu script tambahan pada child.
            group = obj.GetComponent<CanvasGroup>();

            if (group == null)
                group = obj.AddComponent<CanvasGroup>();
        }

        if (!canvasGroupCache.ContainsKey(obj))
            canvasGroupCache.Add(obj, group);
    }

    private RectTransform GetRect(GameObject obj)
    {
        if (obj == null)
            return null;

        if (rectCache.TryGetValue(obj, out RectTransform rect))
            return rect;

        rect = obj.GetComponent<RectTransform>();

        if (rect != null)
        {
            rectCache[obj] = rect;

            if (!baseScaleCache.ContainsKey(obj))
                baseScaleCache[obj] = rect.localScale;

            if (!baseRotationCache.ContainsKey(obj))
                baseRotationCache[obj] = rect.localRotation;
        }

        return rect;
    }

    private CanvasGroup GetCanvasGroup(GameObject obj)
    {
        if (obj == null)
            return null;

        if (canvasGroupCache.TryGetValue(
                obj,
                out CanvasGroup group))
            return group;

        group = obj.GetComponent<CanvasGroup>();

        if (group == null)
            group = obj.AddComponent<CanvasGroup>();

        canvasGroupCache[obj] = group;

        return group;
    }

    private Vector3 GetBaseScale(GameObject obj)
    {
        if (obj == null)
            return Vector3.one;

        if (baseScaleCache.TryGetValue(
                obj,
                out Vector3 scale))
            return scale;

        RectTransform rect =
            GetRect(obj);

        scale =
            rect != null
                ? rect.localScale
                : Vector3.one;

        baseScaleCache[obj] = scale;
        return scale;
    }

    private Quaternion GetBaseRotation(GameObject obj)
    {
        if (obj == null)
            return Quaternion.identity;

        if (baseRotationCache.TryGetValue(
                obj,
                out Quaternion rotation))
            return rotation;

        RectTransform rect =
            GetRect(obj);

        rotation =
            rect != null
                ? rect.localRotation
                : Quaternion.identity;

        baseRotationCache[obj] = rotation;
        return rotation;
    }

    private void StopAllAnimationCoroutines()
    {
        for (int i = 0; i < runningCoroutines.Count; i++)
        {
            if (runningCoroutines[i] != null)
                StopCoroutine(runningCoroutines[i]);
        }

        runningCoroutines.Clear();

        StopAllCoroutines();

        if (glitchRevealFx != null)
            glitchRevealFx.Cancel();

        isPlaying = false;
    }

    // ================================================================
    // CURVES
    // ================================================================

    private static float EaseOutCubic(float t)
    {
        t = Mathf.Clamp01(t);
        float oneMinus = 1f - t;
        return 1f - oneMinus * oneMinus * oneMinus;
    }

    private static float EaseInCubic(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * t;
    }

    private static float EaseInOutCubic(float t)
    {
        t = Mathf.Clamp01(t);

        if (t < 0.5f)
            return 4f * t * t * t;

        float f = -2f * t + 2f;

        return 1f - (f * f * f) / 2f;
    }

    private static float EaseOutBack(float t)
    {
        t = Mathf.Clamp01(t);

        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;

        float x = t - 1f;

        return 1f +
               c3 * x * x * x +
               c1 * x * x;
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(SkorAnimationController))]
public class SkorAnimationControllerEditor : Editor
{
    private SerializedProperty autoPrepareOnEnable;
    private SerializedProperty stopPreviousAnimation;
    private SerializedProperty globalScale;

    private SerializedProperty challengeWin;
    private SerializedProperty challengeLose;

    private SerializedProperty fragmentWin;
    private SerializedProperty fragmentLose;

    private SerializedProperty winSuccessTargets;
    private SerializedProperty loseSuccessTargets;

    private SerializedProperty winRewardTargets;
    private SerializedProperty loseRewardTargets;

    private SerializedProperty fragmentGap;
    private SerializedProperty successGap;
    private SerializedProperty rewardGap;

    private SerializedProperty automaticAppearDuration;
    private SerializedProperty rewardStagger;
    private SerializedProperty automaticStartScale;
    private SerializedProperty automaticOvershootScale;

    private SerializedProperty rewardPulse;
    private SerializedProperty rewardPulseScale;
    private SerializedProperty rewardPulseDuration;
    private SerializedProperty rewardPunchRotation;

    private SerializedProperty sequenceFlash;
    private SerializedProperty flashStartAlpha;
    private SerializedProperty flashDuration;

    private void OnEnable()
    {
        autoPrepareOnEnable =
            serializedObject.FindProperty("autoPrepareOnEnable");

        stopPreviousAnimation =
            serializedObject.FindProperty("stopPreviousAnimation");

        globalScale =
            serializedObject.FindProperty("globalScale");

        challengeWin =
            serializedObject.FindProperty("challengeWin");

        challengeLose =
            serializedObject.FindProperty("challengeLose");

        fragmentWin =
            serializedObject.FindProperty("fragmentWin");

        fragmentLose =
            serializedObject.FindProperty("fragmentLose");

        winSuccessTargets =
            serializedObject.FindProperty("winSuccessTargets");

        loseSuccessTargets =
            serializedObject.FindProperty("loseSuccessTargets");

        winRewardTargets =
            serializedObject.FindProperty("winRewardTargets");

        loseRewardTargets =
            serializedObject.FindProperty("loseRewardTargets");

        fragmentGap =
            serializedObject.FindProperty("fragmentGap");

        successGap =
            serializedObject.FindProperty("successGap");

        rewardGap =
            serializedObject.FindProperty("rewardGap");

        automaticAppearDuration =
            serializedObject.FindProperty("automaticAppearDuration");

        rewardStagger =
            serializedObject.FindProperty("rewardStagger");

        automaticStartScale =
            serializedObject.FindProperty("automaticStartScale");

        automaticOvershootScale =
            serializedObject.FindProperty("automaticOvershootScale");

        rewardPulse =
            serializedObject.FindProperty("rewardPulse");

        rewardPulseScale =
            serializedObject.FindProperty("rewardPulseScale");

        rewardPulseDuration =
            serializedObject.FindProperty("rewardPulseDuration");

        rewardPunchRotation =
            serializedObject.FindProperty("rewardPunchRotation");

        sequenceFlash =
            serializedObject.FindProperty("sequenceFlash");

        flashStartAlpha =
            serializedObject.FindProperty("flashStartAlpha");

        flashDuration =
            serializedObject.FindProperty("flashDuration");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.HelpBox(
            "Universal Result Animation\n\n" +
            "Script cukup dipasang pada parent SKOR.\n" +
            "Semua object dimasukkan manual dari Inspector.\n" +
            "Nama GameObject tidak pernah digunakan.",
            MessageType.Info
        );

        DrawSection("MAIN SETTINGS",
            autoPrepareOnEnable,
            stopPreviousAnimation,
            globalScale
        );

        DrawSection("CHALLENGE COMPLETED",
            challengeWin,
            challengeLose
        );

        DrawSection("FRAGMENT COLLECTED",
            fragmentWin,
            fragmentLose
        );

        DrawListSection(
            "SUCCESS / RESULT — MENANG",
            winSuccessTargets,
            "Contoh: Menang Star 1, Menang Star 2, Base"
        );

        DrawListSection(
            "SUCCESS / RESULT — KALAH",
            loseSuccessTargets,
            "Contoh: Kalah Star 1, Kalah Star 2, Base"
        );

        DrawListSection(
            "HIKARI / REWARD — MENANG",
            winRewardTargets,
            "Contoh: Angka, KonfirmasiMenang, Konfirmasi"
        );

        DrawListSection(
            "HIKARI / REWARD — KALAH",
            loseRewardTargets,
            "Contoh: Angka, KonfirmasiMenang, Konfirmasi"
        );

        DrawSection("SEQUENCE TIMING",
            fragmentGap,
            successGap,
            rewardGap
        );

        DrawSection("INDIVIDUAL OBJECT ENTRANCE",
            automaticAppearDuration,
            rewardStagger,
            automaticStartScale,
            automaticOvershootScale
        );

        DrawSection("HIKARI / REWARD",
            rewardPulse
        );

        if (rewardPulse.boolValue)
        {
            EditorGUI.indentLevel++;

            EditorGUILayout.PropertyField(
                rewardPulseScale,
                new GUIContent("Pulse Scale")
            );

            EditorGUILayout.PropertyField(
                rewardPulseDuration,
                new GUIContent("Pulse Duration")
            );

            EditorGUILayout.PropertyField(
                rewardPunchRotation,
                new GUIContent("Punch Rotation")
            );

            EditorGUI.indentLevel--;
        }

        DrawSection("OPTIONAL FLASH",
            sequenceFlash,
            flashStartAlpha,
            flashDuration
        );

        EditorGUILayout.Space(8);

        if (GUILayout.Button(
                "PLAY MENANG DI EDITOR PLAY MODE",
                GUILayout.Height(30)))
        {
            if (!Application.isPlaying)
            {
                EditorUtility.DisplayDialog(
                    "Play Mode diperlukan",
                    "Masuk Play Mode terlebih dahulu.",
                    "OK"
                );
            }
            else
            {
                ((SkorAnimationController)target).PlayWin();
            }
        }

        if (GUILayout.Button(
                "PLAY KALAH DI EDITOR PLAY MODE",
                GUILayout.Height(30)))
        {
            if (!Application.isPlaying)
            {
                EditorUtility.DisplayDialog(
                    "Play Mode diperlukan",
                    "Masuk Play Mode terlebih dahulu.",
                    "OK"
                );
            }
            else
            {
                ((SkorAnimationController)target).PlayLose();
            }
        }

        if (GUILayout.Button(
                "RESET ANIMATION",
                GUILayout.Height(26)))
        {
            ((SkorAnimationController)target).ResetAnimation();
            EditorUtility.SetDirty(target);
        }

        serializedObject.ApplyModifiedProperties();
    }

    private static void DrawSection(
        string title,
        params SerializedProperty[] properties)
    {
        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField(
            title,
            EditorStyles.boldLabel
        );

        EditorGUI.indentLevel++;

        for (int i = 0; i < properties.Length; i++)
        {
            if (properties[i] != null)
                EditorGUILayout.PropertyField(
                    properties[i],
                    true
                );
        }

        EditorGUI.indentLevel--;
    }

    private static void DrawListSection(
        string title,
        SerializedProperty list,
        string help)
    {
        EditorGUILayout.Space(5);

        EditorGUILayout.LabelField(
            title,
            EditorStyles.boldLabel
        );

        EditorGUILayout.HelpBox(
            help,
            MessageType.None
        );

        EditorGUILayout.PropertyField(
            list,
            true
        );
    }
}
#endif
