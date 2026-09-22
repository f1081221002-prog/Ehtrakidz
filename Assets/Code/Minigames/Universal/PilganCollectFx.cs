using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Efek "puzzle dikoleksi" untuk minigame Pilgan: puzzle Pelangi Pixel
/// yang tertangkap pecah menjadi glow + ledakan debu bintang di tempatnya,
/// lalu komet berekor debu bintang melesat ke kotak Collected (target
/// WaveEnergy / filenergy_bar), dan begitu tiba terjadi kilatan + ledakan
/// debu bintang kecil.
///
/// KODE EFEK DISALIN DARI TapPouPuzzleManager (komet, aura, debu bintang +
/// halo, kepala bintang 4 titik, kilatan tiba, sprite prosedural, shader
/// "UI/Comet Glow" dan "UI/Additive Glow"), lalu NILAINYA disetel ulang
/// mengikuti video referensi 3.mp4 (komet tipis, jejak debu emas rapat,
/// glow orb besar di tempat puzzle hilang, kilatan besar saat tiba).
/// Sumbernya satu puzzle yang tertangkap (bukan grup match), dan kenaikan
/// energi dijalankan lewat callback onArrive tepat saat komet tiba.
///
/// Dipakai bersama oleh Pilgan, Tap Pou, dan Connect Pou. Komponen ini
/// dibuat lewat kode (Attach / AddComponent), tidak perlu diatur di Inspector.
/// </summary>
public class PilganCollectFx : MonoBehaviour
{
    [Header("ENERGY TRANSFER FX")]
    [Tooltip("Jumlah percikan debu bintang yang meledak keluar dari Collection saat comet tiba (arrival burst).")]
    [Min(4)]
    [SerializeField] private int energyTransferGlitterCount = 26;

    [Tooltip("Durasi perjalanan comet dari pusat Match ke Wave.")]
    [Min(0.05f)]
    [SerializeField] private float energyTransferDuration = 0.62f;
    [Tooltip("Seberapa lebar debu menyebar dari jalur comet.")]
    [SerializeField] private float energyTransferDustSpread = 34f;

    [Tooltip("Ukuran kepala comet.")]
    [SerializeField] private float energyTransferCometHeadSize = 90f;

    [Tooltip("Durasi flash kecil saat kepala comet tepat masuk Collection/Wave.")]
    [SerializeField] private float energyTransferArrivalImpactDuration = 0.28f;

    [Tooltip("Skala flash saat comet masuk Collection.")]
    [SerializeField] private float energyTransferArrivalImpactScale = 7f;


    [Tooltip("Jarak lengkung jalur comet.")]
    [Min(0f)]
    [SerializeField] private float energyTransferArc = 60f;

    [Tooltip("Ukuran kepala comet.")]
    [Min(8f)]
    [SerializeField] private float energyTransferGlitterSize = 24f;

    [Tooltip("Jeda awal sebelum efek transfer mulai.")]
    [Min(0f)]
    [SerializeField] private float energyTransferDelay = 0.1f;

    [Tooltip("Jumlah debu bintang kecil yang tertinggal di belakang comet.")]
    [Min(0)]
    [SerializeField] private int energyTransferTrailCount = 180;

    [Tooltip("Ukuran rata-rata debu bintang.")]
    [Min(2f)]
    [SerializeField] private float energyTransferTrailSize = 15f;

    [Tooltip("Panjang ekor comet berbasis shader.")]
    [Range(0.05f, 1f)]
    [SerializeField] private float energyTransferCometTailLength = 0.72f;

    [Tooltip("Kecerahan kepala comet.")]
    [Range(0.1f, 4f)]
    [SerializeField] private float energyTransferCometHeadBrightness = 2.2f;

    [Tooltip("Kecerahan inti comet.")]
    [Range(0f, 4f)]
    [SerializeField] private float energyTransferCometCoreBrightness = 2.0f;

    [Tooltip("Lebar ekor comet.")]
    [Range(0.1f, 2f)]
    [SerializeField] private float energyTransferCometWidth = 0.2f;

    [Tooltip("Opacity maksimum debu bintang.")]
    [Range(0.1f, 1f)]
    [SerializeField] private float energyTransferDustOpacity = 1f;

    [Tooltip("Durasi hidup debu bintang setelah dilewati comet.")]
    [Min(0.05f)]
    [SerializeField] private float energyTransferDustLifetime = 1.1f;

    [Header("PUZZLE HILANG")]
    [SerializeField] private float removeDuration = 0.38f;
    [SerializeField] private float removePopScale = 1.18f;
    [SerializeField] private float removeRiseDistance = 24f;

    [Header("GLOW ORB + PERCIKAN SAAT PUZZLE HILANG (mengikuti video 3.mp4)")]
    [SerializeField] private Color glitterColor = new Color(1f, 0.92f, 0.35f, 1f);
    [SerializeField] private float glitterDuration = 0.6f;

    [Tooltip("Diameter dasar glow orb & lingkaran halo di tempat puzzle hilang (px).")]
    [SerializeField] private float orbSize = 430f;

    [Tooltip("Jumlah bintang 4 titik di sekitar orb.")]
    [SerializeField] private int glitterStarCount = 12;

    [Tooltip("Jumlah gelembung (lingkaran tipis) di sekitar orb.")]
    [SerializeField] private int glitterBubbleCount = 9;

    [Tooltip("Jumlah debu halus (titik kecil) di sekitar orb.")]
    [SerializeField] private int glitterDustCount = 40;

    private RectTransform layer;

    private Sprite proceduralGlowSprite;
    private Sprite proceduralSparkleSprite;
    private Sprite proceduralRingSprite;

    // Sprite yang benar-benar dipakai. Diambil dari Assets/Resources/PilganFx
    // (digambar khusus mengikuti video 3.mp4); kalau file tidak ada, jatuh
    // balik ke sprite prosedural di atas.
    private Sprite glowSprite;
    private Sprite orbSprite;
    private Sprite sparkleSprite;
    private Sprite flareSprite;
    private Sprite ringSprite;
    private Sprite bubbleSprite;
    private Sprite dustSprite;

    private Shader cometGlowShader;
    private Shader additiveGlowShader;
    private Material additiveGlowMaterial;

    private readonly List<Coroutine> transferRoutines = new List<Coroutine>();
    private readonly List<GameObject> livePieces = new List<GameObject>();

    private bool bringToFront;

    /// <summary>Layer (bebas Mask) tempat semua efek dibuat. Titik tengahnya = titik tengah layer.</summary>
    public void Configure(RectTransform fxLayer, bool bringToFrontOnPlay = false)
    {
        layer = fxLayer;
        bringToFront = bringToFrontOnPlay;
    }

    /// <summary>
    /// Membuat layer efek untuk scene bergaya Tap Pou / Connect Pou dan
    /// memasang komponen ini di host. Susunan yang dicari:
    /// Canvas &gt; container gameplay &gt; (Puzzle ... isi) sehingga layer efek
    /// dibuat di container, TEPAT SETELAH objek yang memuat puzzle: di atas
    /// puzzle & Bar Energi tetapi di bawah Soal_UI, dan tidak ikut
    /// terpotong Mask milik area puzzle.
    /// </summary>
    public static PilganCollectFx Attach(GameObject host, Transform contentInsideContainer)
    {
        Canvas canvas = contentInsideContainer.GetComponentInParent<Canvas>();
        Transform root = canvas != null ? canvas.rootCanvas.transform : null;

        Transform container = contentInsideContainer;

        while (container.parent != null && container.parent != root)
            container = container.parent;

        Transform top = contentInsideContainer;

        while (top.parent != null && top.parent != container)
            top = top.parent;

        RectTransform layerRect;

        if (container == top || container.parent != root)
        {
            // Susunan tak terduga: pakai container/objek induk apa adanya.
            layerRect = CreateLayer(container as RectTransform, container.childCount);
        }
        else
        {
            layerRect = CreateLayer((RectTransform)container, top.GetSiblingIndex() + 1);
        }

        PilganCollectFx fx = host.AddComponent<PilganCollectFx>();
        fx.Configure(layerRect);
        return fx;
    }

    private static RectTransform CreateLayer(RectTransform parent, int siblingIndex)
    {
        GameObject go = new GameObject("Collect FX Layer", typeof(RectTransform));
        go.layer = parent.gameObject.layer;

        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.localScale = Vector3.one;
        rect.SetSiblingIndex(Mathf.Clamp(siblingIndex, 0, parent.childCount - 1));
        return rect;
    }

    private RectTransform ResolveFxLayer()
    {
        return layer;
    }

    private void OnDestroy()
    {
        DestroyProceduralSprite(proceduralGlowSprite);
        DestroyProceduralSprite(proceduralSparkleSprite);
        DestroyProceduralSprite(proceduralRingSprite);

        if (additiveGlowMaterial != null)
            Destroy(additiveGlowMaterial);
    }

    private static void DestroyProceduralSprite(Sprite sprite)
    {
        if (sprite == null)
            return;

        if (sprite.texture != null)
            Destroy(sprite.texture);

        Destroy(sprite);
    }

    // ================================================================
    // API
    // ================================================================

    /// <summary>
    /// Mainkan efek koleksi untuk satu puzzle yang baru tertangkap.
    /// Puzzle (piece) dihancurkan oleh efek ini setelah animasi hilangnya
    /// selesai. onArrive dipanggil tepat saat komet tiba di target.
    /// </summary>
    public void PlayCollect(RectTransform piece, RectTransform targetRect, Action onArrive)
    {
        Vector3 sourceWorld = piece.TransformPoint(piece.rect.center);

        livePieces.Add(piece.gameObject);

        if (transferRoutines.Count > 64)
            transferRoutines.RemoveRange(0, transferRoutines.Count - 16);

        // Seperti Tap Pou: transfer dijalankan dulu, lalu puzzle
        // dipop/dihilangkan pada frame yang sama.
        transferRoutines.Add(StartCoroutine(AnimateEnergyTransfer(sourceWorld, targetRect, onArrive)));
        StartCoroutine(AnimateRemoval(piece, sourceWorld));
        BringLayerToFront();
    }

    /// <summary>
    /// Glow orb + bintang + gelembung di titik dunia tertentu (tanpa komet
    /// dan tanpa mengurus puzzle-nya). scale = ukuran relatif (1 = untuk
    /// puzzle 203 px); intensity = kecerahan (1 = penuh).
    /// </summary>
    public void PlayOrb(Vector3 sourceWorld, float scale = 1f, float intensity = 1f)
    {
        if (layer == null)
            return;

        StartCoroutine(AnimateOrb(sourceWorld, scale, intensity));
        BringLayerToFront();
    }

    /// <summary>
    /// Komet + jejak debu bintang dari titik dunia ke targetRect, lalu
    /// kilatan tiba. onArrive dipanggil tepat saat komet tiba (juga bila
    /// efek tidak bisa dimainkan, supaya energi tidak pernah hilang).
    /// </summary>
    public void PlayComet(Vector3 sourceWorld, RectTransform targetRect, Action onArrive)
    {
        if (transferRoutines.Count > 64)
            transferRoutines.RemoveRange(0, transferRoutines.Count - 16);

        transferRoutines.Add(StartCoroutine(AnimateEnergyTransfer(sourceWorld, targetRect, onArrive)));
        BringLayerToFront();
    }

    private void BringLayerToFront()
    {
        if (bringToFront && layer != null && layer.parent != null)
            layer.SetAsLastSibling();
    }

    /// <summary>
    /// Batalkan komet yang MASIH terbang (onArrive tidak akan dipanggil).
    /// Kilatan & ledakan debu yang sudah terjadi dibiarkan selesai.
    /// </summary>
    public void CancelInFlight()
    {
        foreach (Coroutine routine in transferRoutines)
        {
            if (routine != null)
                StopCoroutine(routine);
        }

        transferRoutines.Clear();

        if (layer == null)
            return;

        for (int i = layer.childCount - 1; i >= 0; i--)
        {
            Transform child = layer.GetChild(i);

            if (!child.name.StartsWith("Energy Transfer", StringComparison.Ordinal))
                continue;

            Image image = child.GetComponent<Image>();

            if (image != null && image.material != null && image.material != additiveGlowMaterial &&
                image.material != image.defaultMaterial)
                Destroy(image.material);

            Destroy(child.gameObject);
        }
    }

    /// <summary>Hentikan dan hapus SEMUA efek & puzzle yang sedang dikoleksi.</summary>
    public void ClearAll()
    {
        CancelInFlight();
        StopAllCoroutines();
        transferRoutines.Clear();

        if (layer != null)
        {
            for (int i = layer.childCount - 1; i >= 0; i--)
                Destroy(layer.GetChild(i).gameObject);
        }

        foreach (GameObject piece in livePieces)
        {
            if (piece != null)
                Destroy(piece);
        }

        livePieces.Clear();
    }

    // ================================================================
    // PUZZLE HILANG (glitter + pop) -- dari TapPouPuzzleManager.AnimateRemoval
    // ================================================================

    private IEnumerator AnimateRemoval(RectTransform piece, Vector3 sourceWorld)
    {
        if (piece == null)
            yield break;

        CanvasGroup canvasGroup = piece.GetComponent<CanvasGroup>();

        if (canvasGroup == null)
            canvasGroup = piece.gameObject.AddComponent<CanvasGroup>();

        canvasGroup.blocksRaycasts = false;

        Vector2 startPosition = piece.anchoredPosition;
        Vector2 glitterOrigin = layer.InverseTransformPoint(sourceWorld);

        List<GlitterTarget> glitters = new List<GlitterTarget>();
        CreateGlitterBurst(glitterOrigin, 0, glitters);

        float elapsed = 0f;

        float totalDuration = Mathf.Max(
            removeDuration,
            glitters.Count > 0 ? glitterDuration + 0.14f : 0f
        );

        while (elapsed < totalDuration)
        {
            elapsed += Time.deltaTime;

            if (piece != null)
            {
                float t = Mathf.Clamp01(elapsed / removeDuration);

                // 0-35%: pop membesar. Sisa waktu: mengecil sambil memudar.
                float scale = t < 0.35f
                    ? Mathf.Lerp(1f, removePopScale, EaseOutCubic(t / 0.35f))
                    : Mathf.Lerp(removePopScale, 0f, EaseInOut((t - 0.35f) / 0.65f));

                piece.localScale = Vector3.one * scale;
                piece.anchoredPosition = startPosition + Vector2.up * removeRiseDistance * EaseOutCubic(t);
                canvasGroup.alpha = 1f - EaseInOut(t);
            }

            foreach (GlitterTarget glitter in glitters)
            {
                float t = Mathf.Clamp01(
                    (elapsed - glitter.delay) /
                    Mathf.Max(
                        0.01f,
                        glitterDuration - glitter.delay
                    )
                );

                if (t <= 0f)
                    continue;

                float travel = EaseOutCubic(t);

                glitter.rect.anchoredPosition =
                    Vector2.Lerp(
                        glitter.startPosition,
                        glitter.endPosition,
                        travel
                    );
                glitter.rect.localScale = Vector3.one *
                    Mathf.Lerp(
                        glitter.startScale,
                        glitter.endScale,
                        travel
                    );
                glitter.rect.localRotation = Quaternion.Euler(
                    0f,
                    0f,
                    Mathf.Lerp(
                        glitter.startRotation,
                        glitter.endRotation,
                        travel
                    )
                );
                glitter.canvasGroup.alpha =
                    1f - EaseInOut(t);
            }

            yield return null;
        }

        if (piece != null)
        {
            livePieces.Remove(piece.gameObject);
            Destroy(piece.gameObject);
        }

        foreach (GlitterTarget glitter in glitters)
        {
            if (glitter.rect != null)
                Destroy(glitter.rect.gameObject);
        }
    }

    private IEnumerator AnimateOrb(Vector3 sourceWorld, float scale, float intensity)
    {
        Vector2 origin = layer.InverseTransformPoint(sourceWorld);

        List<GlitterTarget> glitters = new List<GlitterTarget>();
        CreateGlitterBurst(origin, 0, glitters, scale, intensity);

        float elapsed = 0f;
        float totalDuration = glitters.Count > 0 ? glitterDuration + 0.14f : 0f;

        while (elapsed < totalDuration)
        {
            elapsed += Time.deltaTime;

            foreach (GlitterTarget glitter in glitters)
            {
                float t = Mathf.Clamp01(
                    (elapsed - glitter.delay) /
                    Mathf.Max(
                        0.01f,
                        glitterDuration - glitter.delay
                    )
                );

                if (t <= 0f)
                    continue;

                float travel = EaseOutCubic(t);

                glitter.rect.anchoredPosition =
                    Vector2.Lerp(
                        glitter.startPosition,
                        glitter.endPosition,
                        travel
                    );
                glitter.rect.localScale = Vector3.one *
                    Mathf.Lerp(
                        glitter.startScale,
                        glitter.endScale,
                        travel
                    );
                glitter.rect.localRotation = Quaternion.Euler(
                    0f,
                    0f,
                    Mathf.Lerp(
                        glitter.startRotation,
                        glitter.endRotation,
                        travel
                    )
                );
                glitter.canvasGroup.alpha =
                    1f - EaseInOut(t);
            }

            yield return null;
        }

        foreach (GlitterTarget glitter in glitters)
        {
            if (glitter.rect != null)
                Destroy(glitter.rect.gameObject);
        }
    }

    /// <summary>
    /// Glow orb di tempat puzzle hilang, disusun dari pengamatan frame video
    /// 3.mp4: inti putih + halo lembut, kilau lensa 4 titik, dua cincin tipis,
    /// bintang 4 titik, gelembung (lingkaran tipis) dan debu halus di
    /// sekelilingnya. Semuanya additive dan memudar bersama.
    /// </summary>
    private void CreateGlitterBurst(
        Vector2 origin,
        int pieceIndex,
        List<GlitterTarget> glitters,
        float scale = 1f,
        float intensity = 1f)
    {
        if (layer == null || glitterDuration <= 0f)
            return;

        EnsureProceduralGlitterSprites();

        glitterIntensity = Mathf.Clamp01(intensity);

        float orb = orbSize * scale;
        // Orb kecil (puzzle sekunder) memakai lebih sedikit bintang/gelembung/debu.
        float detail = Mathf.Lerp(0.3f, 1f, Mathf.InverseLerp(0.4f, 1f, scale));

        Color white = Color.white;
        Color warm = new Color(1f, 0.97f, 0.86f, 1f);

        // Halo lembut besar.
        AddGlitter(glitters, origin, orbSprite, orb,
            new Color(1f, 1f, 1f, 0.9f), origin, 0.6f, 1.5f, 0f, 0f, 0f);

        // Inti terang.
        AddGlitter(glitters, origin, glowSprite, orb * 0.45f,
            new Color(1f, 0.97f, 0.88f, 1f), origin, 0.7f, 1.25f, 0f, 0f, 0f);

        // Kilau lensa 4 titik (garis horizontal + vertikal) tepat di inti.
        AddGlitter(glitters, origin, flareSprite, orb * 0.85f,
            warm, origin, 0.5f, 1.15f, 0f, 20f, 0f);

        // Dua cincin tipis (bagian "pusaran" orb).
        AddGlitter(glitters, origin, ringSprite, orb,
            new Color(1f, 0.92f, 0.6f, 0.8f), origin, 0.42f, 1.55f, 0f, 0f, 0f);
        AddGlitter(glitters, origin, ringSprite, orb * 0.72f,
            new Color(1f, 1f, 1f, 0.55f), origin, 0.6f, 1.3f, 0f, 0f, 0.03f);

        System.Random rng = new System.Random(pieceIndex * 7919 + Environment.TickCount);

        // Bintang 4 titik yang tersebar di sekitar orb.
        int stars = Mathf.Max(1, Mathf.RoundToInt(glitterStarCount * detail));

        for (int i = 0; i < stars; i++)
        {
            float angle = (float)(rng.NextDouble() * 360.0);
            float radius = orb * (0.28f + (float)rng.NextDouble() * 0.6f);
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            float size = (36f + (float)rng.NextDouble() * 34f) * scale;
            Vector2 start = origin + dir * radius;

            AddGlitter(glitters, start, sparkleSprite, size,
                Color.Lerp(glitterColor, white, 0.55f), start + dir * 26f * scale,
                0.5f, 1.1f, angle, angle + (i % 2 == 0 ? 90f : -90f),
                (float)rng.NextDouble() * 0.14f);
        }

        // Gelembung: lingkaran tipis kecil, melayang pelan ke atas.
        int bubbles = Mathf.RoundToInt(glitterBubbleCount * detail);

        for (int i = 0; i < bubbles; i++)
        {
            float angle = (float)(rng.NextDouble() * 360.0);
            float radius = orb * (0.22f + (float)rng.NextDouble() * 0.7f);
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            float size = (20f + (float)rng.NextDouble() * 26f) * scale;
            Vector2 start = origin + dir * radius;

            AddGlitter(glitters, start, bubbleSprite, size,
                new Color(1f, 1f, 1f, 0.75f), start + Vector2.up * 18f * scale,
                0.8f, 1f, 0f, 0f, (float)rng.NextDouble() * 0.1f);
        }

        // Debu halus (titik kecil) di seluruh area orb.
        int dust = Mathf.RoundToInt(glitterDustCount * detail);

        for (int i = 0; i < dust; i++)
        {
            float angle = (float)(rng.NextDouble() * 360.0);
            float radius = orb * (0.05f + (float)rng.NextDouble() * 0.85f);
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            float size = (7f + (float)rng.NextDouble() * 9f) * scale;
            Vector2 start = origin + dir * radius;

            AddGlitter(glitters, start, dustSprite, size,
                new Color(1f, 0.97f, 0.9f, 0.8f), start + dir * 12f * scale,
                1f, 0.8f, 0f, 0f, (float)rng.NextDouble() * 0.2f);
        }
    }

    private float glitterIntensity = 1f;

    private void AddGlitter(
        List<GlitterTarget> glitters,
        Vector2 startPosition,
        Sprite sprite,
        float size,
        Color color,
        Vector2 endPosition,
        float startScale,
        float endScale,
        float startRotation,
        float endRotation,
        float delay)
    {
        GameObject sparkle = new GameObject(
            "Match Glitter",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(CanvasGroup)
        );

        RectTransform rect = sparkle.GetComponent<RectTransform>();
        Image image = sparkle.GetComponent<Image>();
        CanvasGroup canvasGroup = sparkle.GetComponent<CanvasGroup>();

        rect.SetParent(layer, false);
        rect.anchoredPosition = startPosition;
        rect.sizeDelta = Vector2.one * size;
        rect.SetAsLastSibling();

        color.a *= glitterIntensity;

        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;

        if (additiveGlowMaterial != null)
            image.material = additiveGlowMaterial;

        canvasGroup.blocksRaycasts = false;

        glitters.Add(
            new GlitterTarget
            {
                rect = rect,
                canvasGroup = canvasGroup,
                startPosition = startPosition,
                endPosition = endPosition,
                startScale = startScale,
                endScale = endScale,
                startRotation = startRotation,
                endRotation = endRotation,
                delay = delay
            }
        );
    }

    // ================================================================
    // TRANSFER KOMET -- dari TapPouPuzzleManager.AnimateEnergyTransfer
    // ================================================================

    private IEnumerator AnimateEnergyTransfer(
        Vector3 sourceWorld,
        RectTransform targetRect,
        Action onArrive)
    {
        RectTransform fxLayer = ResolveFxLayer();

        if (targetRect == null || fxLayer == null)
        {
            onArrive?.Invoke();
            yield break;
        }

        EnsureProceduralGlitterSprites();

        Vector3 targetWorld = targetRect.TransformPoint(targetRect.rect.center);

        Vector2 source = fxLayer.InverseTransformPoint(sourceWorld);
        Vector2 target = fxLayer.InverseTransformPoint(targetWorld);
        Vector2 travel = target - source;

        if (travel.sqrMagnitude < 0.01f)
        {
            onArrive?.Invoke();
            yield break;
        }

        Vector2 direction = travel.normalized;
        Vector2 perpendicular = new Vector2(-direction.y, direction.x);

        cometGlowShader ??= Shader.Find("UI/Comet Glow");

        if (cometGlowShader == null)
        {
            Debug.LogError(
                "Pilgan: Shader 'UI/Comet Glow' tidak ditemukan. " +
                "Pastikan UI_Comet_Glow.shader berada di dalam folder Assets."
            );
            onArrive?.Invoke();
            yield break;
        }

        float totalTravelDuration =
            Mathf.Max(0.05f, energyTransferDuration);

        // ============================================================
        // COMET CORE
        // ============================================================

        GameObject cometObject = new GameObject(
            "Energy Transfer Comet",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(CanvasGroup)
        );

        RectTransform cometRect =
            cometObject.GetComponent<RectTransform>();

        Image cometImage =
            cometObject.GetComponent<Image>();

        CanvasGroup cometAlpha =
            cometObject.GetComponent<CanvasGroup>();

        cometRect.SetParent(fxLayer, false);
        cometRect.SetAsLastSibling();

        Material cometMaterial =
            new Material(cometGlowShader);

        cometMaterial.hideFlags = HideFlags.DontSave;

        cometMaterial.SetColor(
            "_Color",
            new Color(1f, 0.96f, 0.62f, 1f)
        );

        cometMaterial.SetFloat(
            "_Head",
            energyTransferCometHeadBrightness
        );

        cometMaterial.SetFloat(
            "_TailLength",
            energyTransferCometTailLength
        );

        cometMaterial.SetFloat(
            "_TailPower",
            2.15f
        );

        cometMaterial.SetFloat(
            "_Softness",
            0.16f
        );

        cometMaterial.SetFloat(
            "_Core",
            // Diperkecil karena kepala sekarang digambar terpisah
            // pakai sprite bintang (headStarImage) yang tidak kepotong.
            // _Core di shader cuma jadi "isi" glow tipis di balik
            // bintangnya, bukan bentuk utama kepala lagi.
            energyTransferCometCoreBrightness * 0.35f
        );

        cometMaterial.SetFloat(
            "_CoreSize",
            0.05f
        );

        // Shader bergerak lokal ke arah kanan.
        // RectTransform diputar mengikuti arah travel.
        cometMaterial.SetVector(
            "_Direction",
            new Vector4(1f, 0f, 0f, 0f)
        );

        cometImage.material = cometMaterial;
        cometImage.raycastTarget = false;

        // PENTING: panjang comet TIDAK BOLEH lebih panjang dari jarak
        // tempuh sebenarnya. Sebelumnya minimum di-clamp ke 190px, padahal
        // match yang berdekatan (grid ke grid sebelah) jaraknya bisa cuma
        // ~100-150px — akibatnya comet dari awal sudah "penuh" menutupi
        // seluruh jalur dan kelihatan diam/statis alih-alih meluncur cepat.
        float cometLength =
            Mathf.Clamp(
                travel.magnitude * 0.42f,
                60f,
                420f
            );

        cometLength =
            Mathf.Min(
                cometLength,
                travel.magnitude * 0.9f
            );

        // Lebar comet ikut menyesuaikan panjangnya supaya comet pendek
        // (match berdekatan) tidak jadi kelihatan gemuk/kotak.
        float cometWidth =
            Mathf.Max(
                energyTransferGlitterSize,
                64f
            ) * energyTransferCometWidth *
            Mathf.Clamp01(cometLength / 190f);

        cometWidth = Mathf.Max(cometWidth, 14f);

        // Margin ekstra di sisi kepala supaya glow-nya punya "ruang" buat
        // memudar ke 0 sebelum ketemu tepi mesh yang sesungguhnya — ini
        // yang menghilangkan efek "kepotong rata" di ujung comet.
        float cometHeadMargin =
            Mathf.Max(20f, cometWidth * 1.4f);

        float cometTotalLength =
            cometLength + cometHeadMargin;

        float cometHeadUv =
            cometLength / cometTotalLength;

        cometMaterial.SetFloat("_HeadUv", cometHeadUv);
        cometMaterial.SetFloat(
            "_AspectRatio",
            cometWidth / cometTotalLength
        );

        cometRect.sizeDelta =
            new Vector2(cometTotalLength, cometWidth);

        float rotation =
            Mathf.Atan2(direction.y, direction.x) *
            Mathf.Rad2Deg;

        cometRect.localRotation =
            Quaternion.Euler(0f, 0f, rotation);

        cometAlpha.alpha = 0f;

        // ============================================================
        // SECONDARY AURA
        // ============================================================

        GameObject auraObject = new GameObject(
            "Energy Transfer Comet Aura",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(CanvasGroup)
        );

        RectTransform auraRect =
            auraObject.GetComponent<RectTransform>();

        Image auraImage =
            auraObject.GetComponent<Image>();

        CanvasGroup auraAlpha =
            auraObject.GetComponent<CanvasGroup>();

        auraRect.SetParent(fxLayer, false);
        auraRect.SetAsLastSibling();

        Material auraMaterial =
            new Material(cometGlowShader);

        auraMaterial.hideFlags = HideFlags.DontSave;

        auraMaterial.SetColor(
            "_Color",
            new Color(1f, 1f, 0.82f, 1f)
        );

        auraMaterial.SetFloat("_Head", 1.3f);
        auraMaterial.SetFloat(
            "_TailLength",
            Mathf.Clamp01(energyTransferCometTailLength * 1.22f)
        );
        auraMaterial.SetFloat("_TailPower", 2.7f);
        auraMaterial.SetFloat("_Softness", 0.42f);
        auraMaterial.SetFloat("_Core", 0.25f);
        auraMaterial.SetFloat("_CoreSize", 0.1f);
        auraMaterial.SetVector(
            "_Direction",
            new Vector4(1f, 0f, 0f, 0f)
        );

        auraImage.material = auraMaterial;
        auraImage.raycastTarget = false;

        float auraLength = cometLength * 1.08f;
        float auraWidth = cometWidth * 1.7f;

        float auraHeadMargin =
            Mathf.Max(20f, auraWidth * 1.4f);

        float auraTotalLength =
            auraLength + auraHeadMargin;

        float auraHeadUv =
            auraLength / auraTotalLength;

        auraMaterial.SetFloat("_HeadUv", auraHeadUv);
        auraMaterial.SetFloat(
            "_AspectRatio",
            auraWidth / auraTotalLength
        );

        auraRect.sizeDelta =
            new Vector2(auraTotalLength, auraWidth);

        auraRect.localRotation =
            Quaternion.Euler(0f, 0f, rotation);

        auraAlpha.alpha = 0f;

        // ============================================================
        // STAR DUST
        // ============================================================
        // Setiap partikel debu = SPARK (bintang kecil tajam) + HALO
        // (lingkaran glow lembut di belakangnya) yang bergerak bareng.
        // Ini yang bikin trail keliatan "berisi & bercahaya", bukan
        // cuma titik-titik kecil yang gampang ilang di background rame.

        List<EnergyDustTarget> dust = new();

        // Jaga-jaga: kalau field ini kebetulan ke-set 0/kecil banget di
        // Inspector scene tertentu, tetap paksa ada jumlah debu yang
        // masuk akal supaya trail-nya nggak pernah kosong total.
        int dustCount = energyTransferTrailCount;

        // Ukuran dasar debu dinaikkan + diberi batas bawah, karena 12px
        // (default lama) nyaris tak kelihatan di grid yang padat/ramai.
        float dustBaseSize = energyTransferTrailSize;

        for (int i = 0; i < dustCount; i++)
        {
            float pathT =
                UnityEngine.Random.Range(0.04f, 0.94f);

            float lateral =
                UnityEngine.Random.Range(
                    -energyTransferDustSpread,
                    energyTransferDustSpread
                );

            float vertical =
                lateral *
                UnityEngine.Random.Range(0.65f, 1.15f);

            Vector2 basePath =
                EvaluateQuadraticPath(
                    source,
                    target,
                    Vector2.Lerp(source, target, 0.5f) +
                    perpendicular *
                    energyTransferArc
                , pathT);

            float size =
                dustBaseSize *
                UnityEngine.Random.Range(0.55f, 1.6f);

            if (i % 9 == 0)
                size *= 1.8f;

            Color dustColor =
                Color.Lerp(
                    new Color(1f, 0.86f, 0.28f, 1f),
                    Color.white,
                    UnityEngine.Random.Range(0.15f, 0.75f)
                );

            // -------- SPARK (bintang tajam, selalu ada) --------

            GameObject sparkObject = new GameObject(
                "Energy Transfer Star Dust Spark",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(CanvasGroup)
            );

            RectTransform dustRect =
                sparkObject.GetComponent<RectTransform>();

            Image dustImage =
                sparkObject.GetComponent<Image>();

            CanvasGroup dustCanvasGroup =
                sparkObject.GetComponent<CanvasGroup>();

            dustRect.SetParent(fxLayer, false);

            dustImage.sprite = sparkleSprite;
            dustImage.color = dustColor;
            dustImage.raycastTarget = false;
            if (additiveGlowMaterial != null)
                dustImage.material = additiveGlowMaterial;
            dustCanvasGroup.blocksRaycasts = false;
            dustCanvasGroup.alpha = 0f;

            dustRect.sizeDelta = Vector2.one * size;

            dustRect.localRotation =
                Quaternion.Euler(
                    0f,
                    0f,
                    UnityEngine.Random.Range(0f, 360f)
                );

            dustRect.anchoredPosition = basePath;

            // -------- HALO (glow lembut, menemani sebagian besar spark) --------
            // Dibuat pada mayoritas partikel (bukan cuma 1 dari 5 seperti
            // sebelumnya) supaya trail terasa penuh sama cahaya kecil
            // yang saling melengkapi debu bintangnya.

            RectTransform haloRect = null;
            CanvasGroup haloCanvasGroup = null;
            float haloOpacityScale = 0f;

            if (i % 4 != 0)
            {
                GameObject haloObject = new GameObject(
                    "Energy Transfer Star Dust Halo",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image),
                    typeof(CanvasGroup)
                );

                haloRect = haloObject.GetComponent<RectTransform>();
                Image haloImage = haloObject.GetComponent<Image>();
                haloCanvasGroup = haloObject.GetComponent<CanvasGroup>();

                haloRect.SetParent(fxLayer, false);
                // Halo digambar DI BAWAH spark supaya sparknya tetap
                // jadi titik paling tajam/terang di tengah glow.
                haloRect.SetAsFirstSibling();

                haloImage.sprite = glowSprite;
                haloImage.color = Color.Lerp(
                    dustColor,
                    new Color(1f, 0.95f, 0.8f, 1f),
                    0.4f
                );
                haloImage.raycastTarget = false;
                if (additiveGlowMaterial != null)
                    haloImage.material = additiveGlowMaterial;
                haloCanvasGroup.blocksRaycasts = false;
                haloCanvasGroup.alpha = 0f;

                haloRect.sizeDelta = Vector2.one * size * 2.6f;
                haloRect.anchoredPosition = basePath;

                haloOpacityScale =
                    UnityEngine.Random.Range(0.28f, 0.5f);
            }

            dust.Add(
                new EnergyDustTarget
                {
                    rect = dustRect,
                    canvasGroup = dustCanvasGroup,
                    haloRect = haloRect,
                    haloCanvasGroup = haloCanvasGroup,
                    haloOpacityScale = haloOpacityScale,
                    pathT = pathT,
                    lateral = vertical,
                    size = size,
                    delay =
                        Mathf.Lerp(
                            0.02f,
                            totalTravelDuration * 0.88f,
                            pathT
                        ) +
                        UnityEngine.Random.Range(
                            -0.035f,
                            0.055f
                        ),
                    lifetime =
                        energyTransferDustLifetime *
                        UnityEngine.Random.Range(
                            0.75f,
                            1.35f
                        ),
                    rotationSpeed =
                        UnityEngine.Random.Range(
                            -240f,
                            240f
                        )
                }
            );
        }

        // ============================================================
        // HEAD STAR (ujung comet, bentuk bintang 4-titik)
        // ============================================================
        // Sebelumnya "kepala" comet cuma glow bulat dari shader (_Core)
        // yang pusatnya persis di tepi mesh (UV.x = 1) — separuh
        // lingkarannya kepotong sama batas quad, makanya keliatan
        // "terpotong" di ujung. Sprite bintang terpisah ini simetris
        // (bukan bagian dari quad comet yang memanjang), jadi nggak
        // pernah kepotong, dan bentuknya emang bintang 4-titik.

        GameObject headStarObject = new GameObject(
            "Energy Transfer Comet Head Star",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(CanvasGroup)
        );

        RectTransform headStarRect =
            headStarObject.GetComponent<RectTransform>();

        Image headStarImage =
            headStarObject.GetComponent<Image>();

        CanvasGroup headStarAlpha =
            headStarObject.GetComponent<CanvasGroup>();

        headStarRect.SetParent(fxLayer, false);
        headStarRect.SetAsLastSibling();

        headStarImage.sprite = sparkleSprite;
        headStarImage.color = new Color(1f, 0.98f, 0.9f, 1f);
        headStarImage.raycastTarget = false;
        if (additiveGlowMaterial != null)
            headStarImage.material = additiveGlowMaterial;

        headStarAlpha.blocksRaycasts = false;
        headStarAlpha.alpha = 0f;

        headStarRect.sizeDelta =
            Vector2.one * energyTransferCometHeadSize * 0.62f;

        // ============================================================
        // COMET MOVEMENT
        // ============================================================

        float elapsed = -Mathf.Max(0f, energyTransferDelay);

        while (elapsed < totalTravelDuration)
        {
            elapsed += Time.deltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed /
                    totalTravelDuration
                );

            float moveT =
                EaseInOutCubic(t);

            Vector2 control =
                Vector2.Lerp(
                    source,
                    target,
                    0.5f
                ) +
                perpendicular *
                energyTransferArc;

            Vector2 headPosition =
                EvaluateQuadraticPath(
                    source,
                    target,
                    control,
                    moveT
                );

            // Posisi RectTransform = TITIK TENGAH quad. Karena sekarang
            // quad punya margin ekstra di sisi kepala (biar glow-nya bisa
            // memudar tanpa kepotong), titik kepala LOGIS (headPosition,
            // termasuk saat t=1 harus tepat di `target`) ada di
            // (objLength/2 - margin/2) dari titik tengah, BUKAN di
            // setengah panjang TOTAL mesh lagi.
            float halfLength =
                (cometLength * 0.5f) -
                (cometHeadMargin * 0.5f);

            Vector2 cometCenter =
                headPosition -
                direction * halfLength;

            cometRect.anchoredPosition =
                cometCenter;

            float auraLogicalLength = cometLength * 1.08f;

            float auraHalfLength =
                (auraLogicalLength * 0.5f) -
                (auraHeadMargin * 0.5f);

            auraRect.anchoredPosition =
                headPosition -
                direction * auraHalfLength;

            // Head star selalu persis di ujung jalur (headPosition),
            // sama sekali tidak bergantung pada bentuk/lebar quad comet
            // yang memanjang, jadi tidak pernah kepotong.
            headStarRect.anchoredPosition =
                headPosition;

            // ========================================================
            // COMET ALPHA
            // ========================================================

            float cometIn =
                Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.Clamp01(t / 0.10f)
                );

            float cometOut =
                1f -
                Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.InverseLerp(
                        0.90f,
                        1f,
                        t
                    )
                );

            float cometAlphaValue =
                cometIn * cometOut;

            cometAlpha.alpha =
                cometAlphaValue;

            auraAlpha.alpha =
                cometAlphaValue * 0.36f;

            // Head star TIDAK ikut memudar di akhir (cometOut) seperti
            // ekornya — dia harus tetap terang persis sampai t=1 supaya
            // "nyentuh" target dengan mulus lalu disambung oleh flash +
            // 4-star di titik yang sama, tanpa jeda/putus.
            float headStarPulse =
                1f +
                Mathf.Sin(t * Mathf.PI * 9f) * 0.12f;

            headStarAlpha.alpha = cometIn;

            headStarRect.localScale =
                Vector3.one * headStarPulse;

            headStarRect.localRotation =
                Quaternion.Euler(0f, 0f, t * 140f);

            // Sedikit pulse, tetapi bukan kedipan cepat.
            float pulse =
                1f +
                Mathf.Sin(
                    t * Mathf.PI * 4f
                ) * 0.045f;

            cometRect.localScale =
                Vector3.one * pulse;

            auraRect.localScale =
                Vector3.one * (1.02f + pulse * 0.02f);

            // ========================================================
            // STAR DUST BEHIND COMET
            // ========================================================

            for (int i = 0; i < dust.Count; i++)
            {
                EnergyDustTarget particle = dust[i];

                if (particle.rect == null)
                    continue;

                // Debu baru muncul setelah comet melewati area ini.
                float age =
                    elapsed - particle.delay;

                if (age <= 0f)
                {
                    particle.canvasGroup.alpha = 0f;
                    if (particle.haloCanvasGroup != null)
                        particle.haloCanvasGroup.alpha = 0f;
                    continue;
                }

                float life =
                    Mathf.Clamp01(
                        age /
                        Mathf.Max(
                            0.01f,
                            particle.lifetime
                        )
                    );

                if (life >= 1f)
                {
                    particle.canvasGroup.alpha = 0f;
                    if (particle.haloCanvasGroup != null)
                        particle.haloCanvasGroup.alpha = 0f;
                    continue;
                }

                // Posisi debu sedikit tertarik mundur dari jalur.
                float dustPathT =
                    Mathf.Clamp01(
                        particle.pathT +
                        Mathf.Sin(
                            age * 7f +
                            particle.pathT * 11f
                        ) * 0.018f
                    );

                Vector2 dustPosition =
                    EvaluateQuadraticPath(
                        source,
                        target,
                        control,
                        dustPathT
                    );

                dustPosition +=
                    perpendicular *
                    particle.lateral *
                    (0.45f + 0.55f * life);

                // Pada awal muncul debu sedikit menyembur,
                // kemudian menghilang perlahan.
                float appear =
                    Mathf.SmoothStep(
                        0f,
                        1f,
                        Mathf.Clamp01(
                            age / 0.06f
                        )
                    );

                float fade =
                    1f -
                    Mathf.SmoothStep(
                        0f,
                        1f,
                        Mathf.InverseLerp(
                            0.52f,
                            1f,
                            life
                        )
                    );

                particle.rect.anchoredPosition =
                    dustPosition;

                particle.rect.localScale =
                    Vector3.one *
                    Mathf.Lerp(
                        0.35f,
                        1f,
                        appear
                    ) *
                    Mathf.Lerp(
                        1f,
                        0.7f,
                        life
                    );

                particle.rect.localRotation *=
                    Quaternion.Euler(
                        0f,
                        0f,
                        particle.rotationSpeed *
                        Time.deltaTime
                    );

                // Twinkle: kelap-kelip cepat per-partikel supaya terasa
                // seperti debu bintang yang berkedip, bukan glow statis.
                float twinkle =
                    0.72f +
                    0.28f *
                    Mathf.Sin(
                        (elapsed * 13f) +
                        particle.pathT * 37f +
                        i * 2.4f
                    );

                particle.canvasGroup.alpha =
                    energyTransferDustOpacity *
                    appear *
                    fade *
                    twinkle;

                // Halo ikut posisi & fade yang sama dengan spark-nya,
                // tapi lebih lembut (dikali haloOpacityScale) dan tanpa
                // ikut ngedip cepat (biar nggak "berkelahi" visual sama
                // spark-nya sendiri).
                if (particle.haloRect != null &&
                    particle.haloCanvasGroup != null)
                {
                    particle.haloRect.anchoredPosition =
                        dustPosition;

                    particle.haloRect.localScale =
                        Vector3.one *
                        Mathf.Lerp(0.6f, 1f, appear) *
                        Mathf.Lerp(1f, 0.75f, life);

                    particle.haloCanvasGroup.alpha =
                        particle.haloOpacityScale *
                        appear *
                        fade;
                }
            }

            yield return null;
        }

        // ============================================================
        // IMPACT AT WAVE
        // ============================================================

        PlayCollectionArrivalFlash(target);
        CreateArrivalGlitterBurst(target);

        if (cometRect != null)
            Destroy(cometObject);

        if (auraRect != null)
            Destroy(auraObject);

        if (headStarRect != null)
            Destroy(headStarObject);

        if (cometMaterial != null)
            Destroy(cometMaterial);

        if (auraMaterial != null)
            Destroy(auraMaterial);

        foreach (EnergyDustTarget particle in dust)
        {
            if (particle.rect != null)
                Destroy(particle.rect.gameObject);

            if (particle.haloRect != null)
                Destroy(particle.haloRect.gameObject);
        }

        // Komet sudah benar-benar masuk ke target: energi + glow Wave
        // dimulai pada frame yang sama.
        onArrive?.Invoke();
    }

    private static Vector2 EvaluateQuadraticPath(
        Vector2 start,
        Vector2 end,
        Vector2 control,
        float t)
    {
        float u = 1f - t;

        return
            (u * u * start) +
            (2f * u * t * control) +
            (t * t * end);
    }

    private static float EaseInOutCubic(float t)
    {
        t = Mathf.Clamp01(t);

        return t < 0.5f
            ? 4f * t * t * t
            : 1f -
              Mathf.Pow(
                  -2f * t + 2f,
                  3f
              ) / 2f;
    }

    private static Sprite LoadFx(string name)
    {
        return Resources.Load<Sprite>("PilganFx/" + name);
    }

    private void LoadFxSprites()
    {
        if (glowSprite != null)
            return;

        glowSprite = LoadFx("fx_glow") ?? proceduralGlowSprite;
        sparkleSprite = LoadFx("fx_star") ?? proceduralSparkleSprite;
        ringSprite = LoadFx("fx_ring") ?? proceduralRingSprite;
        orbSprite = LoadFx("fx_orb") ?? glowSprite;
        flareSprite = LoadFx("fx_flare") ?? sparkleSprite;
        bubbleSprite = LoadFx("fx_bubble") ?? ringSprite;
        dustSprite = LoadFx("fx_dust") ?? glowSprite;
    }

    private void EnsureProceduralGlitterSprites()
    {
        if (proceduralGlowSprite == null)
            proceduralGlowSprite = CreateProceduralSprite(0);

        if (proceduralSparkleSprite == null)
            proceduralSparkleSprite = CreateProceduralSprite(1);

        if (proceduralRingSprite == null)
            proceduralRingSprite = CreateProceduralSprite(2);

        LoadFxSprites();

        EnsureAdditiveGlowMaterial();
    }

    /// <summary>
    /// Menyiapkan material additive untuk semua sparkle/debu bintang.
    /// Dipakai di match-glitter burst, star dust trail comet,
    /// dan flash saat comet masuk Collection, supaya semuanya benar-benar
    /// "menyala" dan menyatu, bukan sekadar PNG transparan bertumpuk.
    /// </summary>
    private void EnsureAdditiveGlowMaterial()
    {
        if (additiveGlowMaterial != null)
            return;

        additiveGlowShader ??= Shader.Find("UI/Additive Glow");

        if (additiveGlowShader == null)
        {
            Debug.LogWarning(
                "Pilgan: Shader 'UI/Additive Glow' tidak ditemukan. " +
                "Pastikan UI_Additive_Glow.shader ada di dalam folder Assets. " +
                "Sparkle akan jatuh balik ke alpha blend biasa (lebih flat)."
            );
            return;
        }

        additiveGlowMaterial = new Material(additiveGlowShader);
        additiveGlowMaterial.hideFlags = HideFlags.DontSave;
    }

    private void PlayCollectionArrivalFlash(Vector2 target)
    {
        RectTransform fxLayer = ResolveFxLayer();

        if (fxLayer == null ||
            glowSprite == null)
            return;

        GameObject flash = new GameObject(
            "Energy Collection Impact",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(CanvasGroup)
        );

        RectTransform rect =
            flash.GetComponent<RectTransform>();

        Image image =
            flash.GetComponent<Image>();

        CanvasGroup group =
            flash.GetComponent<CanvasGroup>();

        rect.SetParent(fxLayer, false);
        rect.SetAsLastSibling();
        rect.anchoredPosition = target;
        rect.sizeDelta =
            Vector2.one * energyTransferCometHeadSize;

        image.sprite = glowSprite;
        image.color =
            new Color(1f, 0.96f, 0.78f, 1f);
        image.raycastTarget = false;
        if (additiveGlowMaterial != null)
            image.material = additiveGlowMaterial;

        group.blocksRaycasts = false;
        group.alpha = 0f;

        StartCoroutine(
            AnimateCollectionArrivalFlash(
                rect,
                group
            )
        );

        // ============================================================
        // STAR SPIKE (silang bintang / lens-flare)
        // ============================================================
        // Ini elemen yang bikin flash-nya keliatan "kece" seperti di
        // reference: bukan cuma bulatan glow, tapi ada silang cahaya
        // 4 arah yang melebar & bertahan sedikit lebih lama dari core.

        GameObject spike = new GameObject(
            "Energy Collection Impact Spike",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(CanvasGroup)
        );

        RectTransform spikeRect =
            spike.GetComponent<RectTransform>();

        Image spikeImage =
            spike.GetComponent<Image>();

        CanvasGroup spikeGroup =
            spike.GetComponent<CanvasGroup>();

        spikeRect.SetParent(fxLayer, false);
        spikeRect.SetAsLastSibling();
        spikeRect.anchoredPosition = target;
        spikeRect.sizeDelta =
            Vector2.one * energyTransferCometHeadSize * 2.6f;

        spikeImage.sprite = flareSprite;
        spikeImage.color = new Color(1f, 1f, 0.92f, 1f);
        spikeImage.raycastTarget = false;
        if (additiveGlowMaterial != null)
            spikeImage.material = additiveGlowMaterial;

        spikeGroup.blocksRaycasts = false;
        spikeGroup.alpha = 0f;

        StartCoroutine(
            AnimateCollectionArrivalSpike(
                spikeRect,
                spikeGroup
            )
        );
    }

    private IEnumerator AnimateCollectionArrivalSpike(
        RectTransform rect,
        CanvasGroup group)
    {
        // Rays hidup sedikit lebih lama dari core glow supaya ada kesan
        // "menyebar lalu memudar", bukan berbarengan pas dengan core.
        float duration =
            Mathf.Max(
                0.01f,
                energyTransferArrivalImpactDuration * 1.8f
            );

        float startScale = 0.15f;
        float peakScale = 1.15f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            if (rect != null)
            {
                float scale =
                    t < 0.22f
                        ? Mathf.Lerp(
                            startScale,
                            peakScale,
                            EaseOutCubic(t / 0.22f)
                        )
                        : Mathf.Lerp(
                            peakScale,
                            peakScale * 1.35f,
                            EaseInOut((t - 0.22f) / 0.78f)
                        );

                rect.localScale = Vector3.one * scale;

                rect.localRotation =
                    Quaternion.Euler(0f, 0f, t * 26f);
            }

            if (group != null)
            {
                group.alpha =
                    t < 0.16f
                        ? Mathf.InverseLerp(0f, 0.16f, t)
                        : 1f - Mathf.SmoothStep(
                            0f,
                            1f,
                            Mathf.InverseLerp(0.16f, 1f, t)
                        );
            }

            yield return null;
        }

        if (rect != null)
            Destroy(rect.gameObject);
    }

    /// <summary>
    /// Ledakan kecil debu bintang yang menyembur keluar dari titik
    /// Collection tepat saat comet tiba, menyatu dengan flash inti.
    /// Menggunakan energyTransferGlitterCount (sebelumnya tidak dipakai).
    /// </summary>
    private void CreateArrivalGlitterBurst(Vector2 target)
    {
        RectTransform fxLayer = ResolveFxLayer();

        if (fxLayer == null || energyTransferGlitterCount <= 0)
            return;

        EnsureProceduralGlitterSprites();

        for (int i = 0; i < energyTransferGlitterCount; i++)
        {
            float angle = UnityEngine.Random.Range(0f, 360f);

            Vector2 direction = new Vector2(
                Mathf.Cos(angle * Mathf.Deg2Rad),
                Mathf.Sin(angle * Mathf.Deg2Rad)
            );

            GameObject sparkle = new GameObject(
                "Arrival Glitter",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(CanvasGroup)
            );

            RectTransform rect = sparkle.GetComponent<RectTransform>();
            Image image = sparkle.GetComponent<Image>();
            CanvasGroup group = sparkle.GetComponent<CanvasGroup>();

            rect.SetParent(fxLayer, false);
            rect.SetAsLastSibling();
            rect.anchoredPosition = target;

            bool isBig = i % 6 == 0;

            rect.sizeDelta = Vector2.one *
                energyTransferTrailSize *
                (isBig ? 2.4f : UnityEngine.Random.Range(0.8f, 1.5f));

            image.sprite = sparkleSprite;
            image.color = Color.Lerp(
                new Color(1f, 0.95f, 0.7f, 1f),
                Color.white,
                UnityEngine.Random.Range(0.2f, 0.8f)
            );
            image.raycastTarget = false;
            if (additiveGlowMaterial != null)
                image.material = additiveGlowMaterial;

            group.blocksRaycasts = false;
            group.alpha = 0f;

            float travelDistance = UnityEngine.Random.Range(
                energyTransferDustSpread * 0.8f,
                energyTransferDustSpread * 2.2f
            );

            StartCoroutine(
                AnimateArrivalGlitterParticle(
                    rect,
                    image,
                    group,
                    target,
                    target + direction * travelDistance,
                    UnityEngine.Random.Range(0.32f, 0.55f)
                )
            );
        }
    }

    private IEnumerator AnimateArrivalGlitterParticle(
        RectTransform rect,
        Image image,
        CanvasGroup group,
        Vector2 startPosition,
        Vector2 endPosition,
        float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration && rect != null)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            float eased = EaseOutCubic(t);

            rect.anchoredPosition = Vector2.Lerp(
                startPosition,
                endPosition,
                eased
            );

            rect.localScale = Vector3.one *
                Mathf.Lerp(1f, 0.3f, t);

            group.alpha = 1f -
                Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.InverseLerp(0.25f, 1f, t)
                );

            yield return null;
        }

        if (rect != null)
            Destroy(rect.gameObject);
    }

    private IEnumerator AnimateCollectionArrivalFlash(
        RectTransform rect,
        CanvasGroup group)
    {
        float duration =
            Mathf.Max(
                0.01f,
                energyTransferArrivalImpactDuration
            );

        float startScale = 0.25f;
        float peakScale =
            Mathf.Max(
                0.1f,
                energyTransferArrivalImpactScale
            );

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed / duration
                );

            if (rect != null)
            {
                float scale =
                    t < 0.32f
                        ? Mathf.Lerp(
                            startScale,
                            peakScale,
                            EaseOutCubic(t / 0.32f)
                        )
                        : Mathf.Lerp(
                            peakScale,
                            0f,
                            EaseInOut(
                                (t - 0.32f) / 0.68f
                            )
                        );

                rect.localScale =
                    Vector3.one * scale;
            }

            if (group != null)
            {
                group.alpha =
                    t < 0.22f
                        ? Mathf.InverseLerp(
                            0f,
                            0.22f,
                            t
                        )
                        : 1f -
                          Mathf.InverseLerp(
                              0.22f,
                              1f,
                              t
                          );
            }

            yield return null;
        }

        if (rect != null)
            Destroy(rect.gameObject);
    }

    private Sprite CreateProceduralSprite(int shape)
    {
        const int textureSize = 64;

        Texture2D texture = new Texture2D(
            textureSize,
            textureSize,
            TextureFormat.RGBA32,
            false
        );

        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.hideFlags = HideFlags.DontSave;

        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float px = (x / (textureSize - 1f)) * 2f - 1f;
                float py = (y / (textureSize - 1f)) * 2f - 1f;
                float radius = new Vector2(px, py).magnitude;
                float alpha;

                if (shape == 0)
                {
                    alpha = Mathf.Pow(
                        Mathf.Clamp01(1f - radius),
                        2.4f
                    );
                }
                else if (shape == 1)
                {
                    float center = Mathf.Clamp01(
                        1f - radius / 0.38f
                    );
                    float horizontalRay =
                        Mathf.Clamp01(1f - Mathf.Abs(py) / 0.055f) *
                        Mathf.Clamp01(1f - Mathf.Abs(px));
                    float verticalRay =
                        Mathf.Clamp01(1f - Mathf.Abs(px) / 0.055f) *
                        Mathf.Clamp01(1f - Mathf.Abs(py));

                    alpha = Mathf.Max(
                        center,
                        Mathf.Max(horizontalRay, verticalRay)
                    );
                }
                else
                {
                    // Lingkaran tipis seperti bubble/halo pada referensi.
                    float outer = Mathf.Clamp01(
                        1f - Mathf.Abs(radius - 0.78f) / 0.09f
                    );
                    float inner = Mathf.Clamp01(
                        1f - Mathf.Abs(radius - 0.48f) / 0.035f
                    ) * 0.28f;

                    alpha = Mathf.Max(outer, inner);
                }

                texture.SetPixel(
                    x,
                    y,
                    new Color(1f, 1f, 1f, alpha)
                );
            }
        }

        texture.Apply();

        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, textureSize, textureSize),
            new Vector2(0.5f, 0.5f),
            textureSize
        );
sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }

    private static float EaseInOut(float t)
    {
        return t * t * (3f - 2f * t);
    }

    private static float EaseOutCubic(float t)
    {
        t -= 1f;
        return t * t * t + 1f;
    }

    private sealed class GlitterTarget
    {
        public RectTransform rect;
        public CanvasGroup canvasGroup;
        public Vector2 startPosition;
        public Vector2 endPosition;
        public float startScale;
        public float endScale;
        public float startRotation;
        public float endRotation;
        public float delay;
    }

    private sealed class EnergyDustTarget
    {
        // "Spark" = titik tajam/bintang kecil (utama).
        public RectTransform rect;
        public CanvasGroup canvasGroup;

        // "Halo" = lingkaran glow lembut yang menemani spark, bikin
        // debu keliatan lebih "berisi" & bercahaya, bukan cuma titik
        // kecil doang. Boleh null kalau particle ini tidak dapat halo.
        public RectTransform haloRect;
        public CanvasGroup haloCanvasGroup;
        public float haloOpacityScale;

        public float pathT;
        public float lateral;
        public float size;
        public float delay;
        public float lifetime;
        public float rotationSpeed;
    }
}
