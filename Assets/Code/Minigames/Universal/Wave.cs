using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class WaveEnergy : BaseMeshEffect
{
    [Header("ENERGY")]
    [Range(0f, 100f)]
    public float currentPercent = 0f;

    public float fillSpeed = 15f;

    [Header("FILL HIGHLIGHT")]
    [Tooltip("Shader yang mengganti RGB PNG Wave menjadi putih sementara Wave sedang bergerak naik.")]
    [SerializeField] private string fillHighlightShaderName = "UI/White Alpha Fill";

    [Tooltip("Kekuatan putih highlight. 1 = putih penuh.")]
    [Range(0f, 1f)]
    [SerializeField] private float fillHighlightStrength = 1f;

    private Material originalFillMaterial;
    private Material whiteFillMaterial;
    private bool whiteFillHighlightActive;


    [Header("LIQUID WAVE")]
    public float waveHeight = 6f;

    public float waveSpeed = 4f;

    [Range(40, 100)]
    public int wavePoints = 80;

    [Header("COLLECT GLOW")]
    [Tooltip("Durasi glow saat energy dari Match sampai ke Wave.")]
    [Min(0.05f)]
    [SerializeField] private float collectGlowDuration = 0.52f;

    [Tooltip("Seberapa besar kotak membesar saat glow.")]
    [Min(0f)]
    [SerializeField] private float collectGlowScale = 1.12f;

    [Tooltip("Ketebalan garis glow utama.")]
    [Min(1f)]
    [SerializeField] private float collectGlowThickness = 6f;

    [Tooltip("Warna garis glow.")]
    [SerializeField] private Color collectGlowColor =
        new Color(1f, 0.9f, 0.35f, 1f);

    [Header("COLLECT GLOW TARGET")]
    [Tooltip("Drag object filenergy_bar ke sini. Glow akan mengikuti ukuran dan posisi objek ini.")]
    [SerializeField] private RectTransform collectGlowTarget;

    [Tooltip("Glow luar dibuat lebih besar supaya garis collected benar-benar terlihat.")]
    [Min(0f)]
    [SerializeField] private float collectGlowOuterScale = 1.08f;

    [Tooltip("Intensitas flash garis saat energy tiba.")]
    [Range(0.5f, 3f)]
    [SerializeField] private float collectGlowIntensity = 2.2f;

    [Header("COLLECT GLOW SHINE (mengikuti referensi 3.mp4)")]
    [Tooltip(
        "Aktifkan supaya bentuk collected benar-benar BERCAHAYA (additive glow, " +
        "seperti efek Collected pada video referensi 3.mp4 -- sama seperti orb " +
        "PilganCollectFx) alih-alih hanya berganti warna datar. Nonaktifkan untuk " +
        "kembali ke gaya lama (garis warna solid) kalau shader tidak tersedia."
    )]
    [SerializeField] private bool useShineGlow = true;

    [Tooltip("Warna hangat inti cahaya & halo (dicampur dengan collectGlowColor).")]
    [SerializeField] private Color collectShineWarmColor =
        new Color(1f, 0.97f, 0.85f, 1f);

    [Tooltip("Ukuran halo lembut di belakang bentuk, relatif terhadap sisi tersempit target (mis. lebar bar).")]
    [Min(0f)]
    [SerializeField] private float collectHaloScale = 3.4f;

    [Tooltip("Kecerahan halo lembut.")]
    [Range(0f, 3f)]
    [SerializeField] private float collectHaloIntensity = 1.1f;

    [Tooltip("Ukuran inti terang (flash putih) di tengah target, relatif terhadap sisi tersempit target.")]
    [Min(0f)]
    [SerializeField] private float collectCoreScale = 1.35f;

    [Tooltip("Ukuran kilau silang (lens flare) yang menyambar sesaat, relatif terhadap sisi tersempit target.")]
    [Min(0f)]
    [SerializeField] private float collectFlareScale = 4.6f;

    [Tooltip("Kecerahan kilau silang.")]
    [Range(0f, 3f)]
    [SerializeField] private float collectFlareIntensity = 1f;

    [Header("COLLECT LIGHT & GLITTER")]
    [Tooltip("Jumlah glitter putih yang mengelilingi target saat collected.")]
    [Min(4)]
    [SerializeField] private int collectLightParticleCount = 22;

    [Tooltip("Ukuran masing-masing glitter putih.")]
    [Min(4f)]
    [SerializeField] private float collectLightParticleSize = 24f;

    [Tooltip("Seberapa jauh glitter berada di luar tepi target.")]
    [Min(0f)]
    [SerializeField] private float collectLightRadius = 10f;

    [Tooltip("Kecepatan glitter mengitari perimeter target. 0 = diam, nilai lebih kecil = lebih lambat.")]
    [Min(0f)]
    [SerializeField] private float collectLightOrbitSpeed = 0.55f;

    [Tooltip("Kecepatan kedipan glitter. Nilai kecil membuat gerak lebih tenang dan tidak ramai berkedip.")]
    [Min(0f)]
    [SerializeField] private float collectLightTwinkleSpeed = 2.5f;

    [Tooltip("Kekuatan perubahan terang-gelap glitter. 0 = tanpa kedip.")]
    [Range(0f, 1f)]
    [SerializeField] private float collectLightTwinkleAmount = 0.18f;

    [Tooltip("Intensitas cahaya putih yang mengelilingi target.")]
    [Range(0.1f, 3f)]
    [SerializeField] private float collectLightIntensity = 1.9f;

    [Tooltip("Warna dasar glitter/cahaya. Putih memberi hasil seperti video.")]
    [SerializeField] private Color collectLightColor = Color.white;

    private Image image;
    private GameObject collectGlowOuterObject;
    private GameObject collectGlowFrameObject;
    private Image collectGlowOuterImage;
    private Image collectGlowFrameImage;
    private CanvasGroup collectGlowOuterGroup;
    private CanvasGroup collectGlowFrameGroup;
    private readonly List<RectTransform> collectGlowOutlineRects = new();
    private readonly List<Image> collectGlowOutlineImages = new();
    private readonly List<CanvasGroup> collectGlowOutlineGroups = new();

    private readonly List<RectTransform> collectLightParticleRects = new();
    private readonly List<Image> collectLightParticleImages = new();
    private readonly List<CanvasGroup> collectLightParticleGroups = new();
    private readonly List<float> collectLightParticlePhases = new();

    private Sprite collectLightSparkleSprite;

    // ================================================================
    // SHINE (halo + inti + flare) -- sama gayanya dengan PilganCollectFx,
    // supaya Collected di sini bercahaya identik dengan video referensi.
    // ================================================================
    private Shader additiveGlowShader;
    private Material additiveGlowMaterial;
    private Sprite shineHaloSprite;
    private Sprite shineFlareSprite;
    private Sprite shineStarSprite;

    private GameObject collectGlowHaloObject;
    private GameObject collectGlowCoreObject;
    private GameObject collectGlowFlareObject;
    private Image collectGlowHaloImage;
    private Image collectGlowCoreImage;
    private Image collectGlowFlareImage;
    private CanvasGroup collectGlowHaloGroup;
    private CanvasGroup collectGlowCoreGroup;
    private CanvasGroup collectGlowFlareGroup;

    private Coroutine collectGlowRoutine;
    private Coroutine fillSyncRoutine;
    private float targetPercent;
    private float savedFillSpeed;
    private bool hasTemporaryFillSpeed;


    protected override void OnEnable()
    {
        base.OnEnable();

        image = GetComponent<Image>();
        originalFillMaterial = image.material;
        whiteFillHighlightActive = false;

        // ==========================================
        // EDITOR:
        // JANGAN UBAH APAPUN
        // ==========================================

        if (!Application.isPlaying)
            return;


        // ==========================================
        // PLAY SAJA
        // ==========================================

        // Frame glow dibuat melalui kode, jadi tidak perlu prefab/script tambahan.
        CreateCollectGlowObjects();

        image.type = Image.Type.Simple;

        // Energy selalu dimulai dari 0% dan hanya berubah melalui SetPercent.
        currentPercent = 0f;
        targetPercent = 0f;

        graphic.SetVerticesDirty();
    }


    private void EnableWhiteFillHighlight()
    {
        if (image == null)
            return;

        Shader shader = Shader.Find(fillHighlightShaderName);
        if (shader == null)
        {
            Debug.LogWarning(
                $"WaveEnergy: Shader '{fillHighlightShaderName}' tidak ditemukan. Pastikan Wave_WhiteAlpha.shader berada di dalam Assets."
            );
            return;
        }

        if (whiteFillMaterial == null || whiteFillMaterial.shader != shader)
        {
            if (whiteFillMaterial != null)
                Destroy(whiteFillMaterial);

            whiteFillMaterial = new Material(shader);
            whiteFillMaterial.name = "Wave White Fill Runtime";
            whiteFillMaterial.hideFlags = HideFlags.DontSave;
        }

        if (whiteFillMaterial.HasProperty("_MainTex"))
            whiteFillMaterial.SetTexture("_MainTex", image.mainTexture);

        if (whiteFillMaterial.HasProperty("_Color"))
        {
            whiteFillMaterial.SetColor(
                "_Color",
                new Color(
                    fillHighlightStrength,
                    fillHighlightStrength,
                    fillHighlightStrength,
                    1f
                )
            );
        }

        image.material = whiteFillMaterial;
        whiteFillHighlightActive = true;
    }

    private void RestoreWhiteFillHighlight()
    {
        if (image == null || !whiteFillHighlightActive)
            return;

        image.material = originalFillMaterial;
        whiteFillHighlightActive = false;
    }

    private void CreateCollectGlowObjects()
    {
        RectTransform target = GetCollectTargetRect();
        if (target == null)
            return;

        Image targetImage = target.GetComponent<Image>();
        if (targetImage == null || targetImage.sprite == null)
            return;

        EnsureCollectLightSprite();
        EnsureAdditiveGlowMaterial();
        EnsureShineSprites();

        if (collectGlowFrameObject != null &&
            collectGlowOuterObject != null &&
            collectGlowOutlineRects.Count == 8 &&
            collectGlowHaloObject != null &&
            collectGlowCoreObject != null &&
            collectGlowFlareObject != null)
        {
            SyncAllGlowTransforms(target);
            ApplyTargetSpriteProperties(collectGlowOuterImage, targetImage);
            ApplyTargetSpriteProperties(collectGlowFrameImage, targetImage);
            for (int i = 0; i < collectGlowOutlineImages.Count; i++)
                ApplyTargetSpriteProperties(collectGlowOutlineImages[i], targetImage);
            return;
        }

        DestroyGlowObjects();

        // Halo lembut & inti terang di BELAKANG bentuk -- sumber "cahaya"
        // yang menyebar keluar dari target, seperti bloom di video referensi.
        collectGlowHaloObject = CreateShineImageObject(
            "Collect Glow Halo",
            target,
            shineHaloSprite,
            out collectGlowHaloImage,
            out collectGlowHaloGroup
        );

        collectGlowCoreObject = CreateShineImageObject(
            "Collect Glow Core",
            target,
            shineHaloSprite,
            out collectGlowCoreImage,
            out collectGlowCoreGroup
        );

        // Semua glow BENTUK memakai SPRITE ASLI target.
        // Area alpha 0 dari filenergy_bar tetap alpha 0 pada glow.
        collectGlowOuterObject = CreateGlowImageObject(
            "Collect Glow Soft",
            target,
            targetImage,
            out collectGlowOuterImage,
            out collectGlowOuterGroup
        );

        collectGlowFrameObject = CreateGlowImageObject(
            "Collect Glow Shape",
            target,
            targetImage,
            out collectGlowFrameImage,
            out collectGlowFrameGroup
        );

        Vector2[] offsets = GetGlowOffsets();

        for (int i = 0; i < offsets.Length; i++)
        {
            Image outlineImage;
            CanvasGroup outlineGroup;

            GameObject outlineObject = CreateGlowImageObject(
                "Collect Glow Outline",
                target,
                targetImage,
                out outlineImage,
                out outlineGroup
            );

            RectTransform outlineRect =
                outlineObject.GetComponent<RectTransform>();

            outlineRect.anchoredPosition +=
                offsets[i] * collectGlowThickness;

            collectGlowOutlineRects.Add(outlineRect);
            collectGlowOutlineImages.Add(outlineImage);
            collectGlowOutlineGroups.Add(outlineGroup);
        }

        // Kilau silang (lens flare) di ATAS bentuk -- kilatan sesaat.
        collectGlowFlareObject = CreateShineImageObject(
            "Collect Glow Flare",
            target,
            shineFlareSprite,
            out collectGlowFlareImage,
            out collectGlowFlareGroup
        );

        ApplyTargetSpriteProperties(collectGlowOuterImage, targetImage);
        ApplyTargetSpriteProperties(collectGlowFrameImage, targetImage);
        for (int i = 0; i < collectGlowOutlineImages.Count; i++)
            ApplyTargetSpriteProperties(collectGlowOutlineImages[i], targetImage);

        collectGlowHaloGroup.alpha = 0f;
        collectGlowCoreGroup.alpha = 0f;
        collectGlowOuterGroup.alpha = 0f;
        collectGlowFrameGroup.alpha = 0f;
        collectGlowFlareGroup.alpha = 0f;
        foreach (CanvasGroup group in collectGlowOutlineGroups)
            group.alpha = 0f;

        // Urutan render: halo (paling belakang) -> inti -> bentuk (outer,
        // outline, frame) -> flare -> glitter (ditaruh di atas semua di
        // AnimateCollectGlow/CreateCollectLightParticles).
        collectGlowHaloObject.transform.SetAsLastSibling();
        collectGlowCoreObject.transform.SetAsLastSibling();
        collectGlowOuterObject.transform.SetAsLastSibling();
        foreach (RectTransform rect in collectGlowOutlineRects)
            rect.SetAsLastSibling();
        collectGlowFrameObject.transform.SetAsLastSibling();
        collectGlowFlareObject.transform.SetAsLastSibling();

        SyncAllGlowTransforms(target);
    }

    private void EnsureAdditiveGlowMaterial()
    {
        if (additiveGlowMaterial != null)
            return;

        additiveGlowShader ??= Shader.Find("UI/Additive Glow");

        if (additiveGlowShader == null)
        {
            Debug.LogWarning(
                "WaveEnergy: Shader 'UI/Additive Glow' tidak ditemukan -- Collect " +
                "Glow jatuh balik ke alpha blend biasa (tidak bercahaya)."
            );
            return;
        }

        additiveGlowMaterial = new Material(additiveGlowShader);
        additiveGlowMaterial.hideFlags = HideFlags.DontSave;
    }

    /// <summary>
    /// Sprite halo/flare/bintang dari Assets/Resources/PilganFx (dibuat khusus
    /// mengikuti video referensi 3.mp4; sama seperti PilganCollectFx). Kalau
    /// filenya tidak ada, jatuh balik ke sprite kilau prosedural yang sudah ada.
    /// </summary>
    private void EnsureShineSprites()
    {
        if (shineHaloSprite != null)
            return;

        shineHaloSprite = Resources.Load<Sprite>("PilganFx/fx_glow");
        shineFlareSprite = Resources.Load<Sprite>("PilganFx/fx_flare") ?? shineHaloSprite;
        shineStarSprite = Resources.Load<Sprite>("PilganFx/fx_star") ?? collectLightSparkleSprite;

        if (shineHaloSprite == null)
            shineHaloSprite = collectLightSparkleSprite;
    }

    /// <summary>
    /// Objek shine bebas-bentuk (halo/inti/flare): TIDAK mengikuti siluet
    /// target seperti CreateGlowImageObject, hanya diposisikan di tengah
    /// target dan diberi sprite + material additive.
    /// </summary>
    private GameObject CreateShineImageObject(
        string objectName,
        RectTransform target,
        Sprite sprite,
        out Image glowImage,
        out CanvasGroup glowGroup)
    {
        GameObject glowObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(CanvasGroup)
        );

        RectTransform rect = glowObject.GetComponent<RectTransform>();
        glowImage = glowObject.GetComponent<Image>();
        glowGroup = glowObject.GetComponent<CanvasGroup>();

        rect.SetParent(target.parent, false);
        rect.anchorMin = target.anchorMin;
        rect.anchorMax = target.anchorMax;
        rect.pivot = target.pivot;
        rect.localRotation = Quaternion.identity;

        glowImage.sprite = sprite;
        glowImage.type = Image.Type.Simple;
        glowImage.preserveAspect = false;
        glowImage.color = Color.white;
        glowImage.raycastTarget = false;

        if (useShineGlow && additiveGlowMaterial != null)
            glowImage.material = additiveGlowMaterial;

        glowGroup.blocksRaycasts = false;
        glowGroup.interactable = false;

        return glowObject;
    }

    private GameObject CreateGlowImageObject(
        string objectName,
        RectTransform target,
        Image targetImage,
        out Image glowImage,
        out CanvasGroup glowGroup)
    {
        GameObject glowObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(CanvasGroup)
        );

        SetupGlowImage(
            glowObject,
            target,
            out glowImage,
            out glowGroup
        );

        ApplyTargetSpriteProperties(glowImage, targetImage);
        glowImage.color = Color.white;
        glowImage.raycastTarget = false;
        glowGroup.blocksRaycasts = false;
        glowGroup.interactable = false;

        return glowObject;
    }

    private void ApplyTargetSpriteProperties(
        Image glowImage,
        Image targetImage)
    {
        if (glowImage == null || targetImage == null)
            return;

        glowImage.sprite = targetImage.sprite;
        glowImage.type = targetImage.type;
        glowImage.preserveAspect = targetImage.preserveAspect;
        glowImage.fillCenter = targetImage.fillCenter;
        glowImage.fillMethod = targetImage.fillMethod;
        glowImage.fillAmount = targetImage.fillAmount;
        glowImage.fillClockwise = targetImage.fillClockwise;
        glowImage.fillOrigin = targetImage.fillOrigin;

        // Bentuknya sendiri (siluet target) dibuat BERCAHAYA lewat blend
        // additive, bukan memakai material datar target apa adanya --
        // supaya "collected" terlihat menyala, bukan cuma berganti warna.
        glowImage.material =
            useShineGlow && additiveGlowMaterial != null
                ? additiveGlowMaterial
                : targetImage.material;
    }

    private Vector2[] GetGlowOffsets()
    {
        return new Vector2[]
        {
            new Vector2(-1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(0f, -1f),
            new Vector2(0f, 1f),
            new Vector2(-0.707f, -0.707f),
            new Vector2(-0.707f, 0.707f),
            new Vector2(0.707f, -0.707f),
            new Vector2(0.707f, 0.707f)
        };
    }

    private void DestroyGlowObjects()
    {
        if (collectGlowOuterObject != null)
            Destroy(collectGlowOuterObject);
        if (collectGlowFrameObject != null)
            Destroy(collectGlowFrameObject);
        if (collectGlowHaloObject != null)
            Destroy(collectGlowHaloObject);
        if (collectGlowCoreObject != null)
            Destroy(collectGlowCoreObject);
        if (collectGlowFlareObject != null)
            Destroy(collectGlowFlareObject);

        foreach (RectTransform rect in collectGlowOutlineRects)
        {
            if (rect != null)
                Destroy(rect.gameObject);
        }

        collectGlowOutlineRects.Clear();
        collectGlowOutlineImages.Clear();
        collectGlowOutlineGroups.Clear();

        collectGlowOuterObject = null;
        collectGlowFrameObject = null;
        collectGlowOuterImage = null;
        collectGlowFrameImage = null;
        collectGlowOuterGroup = null;
        collectGlowFrameGroup = null;

        collectGlowHaloObject = null;
        collectGlowCoreObject = null;
        collectGlowFlareObject = null;
        collectGlowHaloImage = null;
        collectGlowCoreImage = null;
        collectGlowFlareImage = null;
        collectGlowHaloGroup = null;
        collectGlowCoreGroup = null;
        collectGlowFlareGroup = null;

        foreach (RectTransform rect in collectLightParticleRects)
        {
            if (rect != null)
                Destroy(rect.gameObject);
        }

        collectLightParticleRects.Clear();
        collectLightParticleImages.Clear();
        collectLightParticleGroups.Clear();
        collectLightParticlePhases.Clear();
    }

    private void SetupGlowImage(
        GameObject glowObject,
        RectTransform target,
        out Image glowImage,
        out CanvasGroup glowGroup)
    {
        RectTransform rect = glowObject.GetComponent<RectTransform>();
        glowImage = glowObject.GetComponent<Image>();
        glowGroup = glowObject.GetComponent<CanvasGroup>();

        rect.SetParent(target.parent, false);
        rect.anchorMin = target.anchorMin;
        rect.anchorMax = target.anchorMax;
        rect.pivot = target.pivot;
        rect.anchoredPosition = target.anchoredPosition;
        rect.sizeDelta = target.sizeDelta;
        rect.localRotation = target.localRotation;
        rect.localScale = target.localScale;

        glowGroup.blocksRaycasts = false;
        glowGroup.interactable = false;
    }


    private void EnsureCollectLightSprite()
    {
        if (collectLightSparkleSprite != null)
            return;

        const int size = 64;
        Texture2D texture = new Texture2D(
            size,
            size,
            TextureFormat.RGBA32,
            false
        );

        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.hideFlags = HideFlags.DontSave;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = (x / (size - 1f)) * 2f - 1f;
                float py = (y / (size - 1f)) * 2f - 1f;

                float center = Mathf.Clamp01(
                    1f - new Vector2(px, py).magnitude / 0.42f
                );

                float horizontal = Mathf.Clamp01(
                    1f - Mathf.Abs(py) / 0.045f
                ) * Mathf.Clamp01(1f - Mathf.Abs(px));

                float vertical = Mathf.Clamp01(
                    1f - Mathf.Abs(px) / 0.045f
                ) * Mathf.Clamp01(1f - Mathf.Abs(py));

                float diagonalA = Mathf.Clamp01(
                    1f - Mathf.Abs(px - py) / 0.06f
                ) * 0.7f;

                float diagonalB = Mathf.Clamp01(
                    1f - Mathf.Abs(px + py) / 0.06f
                ) * 0.7f;

                float alpha = Mathf.Max(
                    center,
                    Mathf.Max(
                        horizontal,
                        Mathf.Max(
                            vertical,
                            Mathf.Max(diagonalA, diagonalB)
                        )
                    )
                );

                texture.SetPixel(
                    x,
                    y,
                    new Color(1f, 1f, 1f, alpha)
                );
            }
        }

        texture.Apply();

        collectLightSparkleSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            size
        );

        collectLightSparkleSprite.hideFlags = HideFlags.DontSave;
    }

    private void CreateCollectLightParticles(RectTransform target)
    {
        if (target == null)
            return;

        EnsureCollectLightSprite();
        EnsureAdditiveGlowMaterial();
        EnsureShineSprites();

        int required = Mathf.Max(4, collectLightParticleCount);

        if (collectLightParticleRects.Count == required)
            return;

        foreach (RectTransform rect in collectLightParticleRects)
        {
            if (rect != null)
                Destroy(rect.gameObject);
        }

        collectLightParticleRects.Clear();
        collectLightParticleImages.Clear();
        collectLightParticleGroups.Clear();
        collectLightParticlePhases.Clear();

        Transform parent = target.parent;
        if (parent == null)
            return;

        for (int i = 0; i < required; i++)
        {
            GameObject particle = new GameObject(
                "Collect Light Glitter",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(CanvasGroup)
            );

            RectTransform rect = particle.GetComponent<RectTransform>();
            Image particleImage = particle.GetComponent<Image>();
            CanvasGroup particleGroup = particle.GetComponent<CanvasGroup>();

            rect.SetParent(parent, false);
            rect.anchorMin = target.anchorMin;
            rect.anchorMax = target.anchorMax;
            rect.pivot = target.pivot;
            rect.sizeDelta = Vector2.one * collectLightParticleSize;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;

            particleImage.sprite = shineStarSprite != null ? shineStarSprite : collectLightSparkleSprite;
            particleImage.type = Image.Type.Simple;
            particleImage.color = collectLightColor;
            particleImage.raycastTarget = false;

            // Additive: glitter yang saling tumpang tindih benar-benar
            // menyala/menumpuk terang, bukan sekadar menutupi satu sama lain.
            if (useShineGlow && additiveGlowMaterial != null)
                particleImage.material = additiveGlowMaterial;

            particleGroup.blocksRaycasts = false;
            particleGroup.interactable = false;
            particleGroup.alpha = 0f;

            rect.SetAsLastSibling();

            collectLightParticleRects.Add(rect);
            collectLightParticleImages.Add(particleImage);
            collectLightParticleGroups.Add(particleGroup);
            collectLightParticlePhases.Add(
                (i / (float)required) * Mathf.PI * 2f +
                Random.Range(-0.18f, 0.18f)
            );
        }
    }

    private Vector2 GetPerimeterPosition(
        RectTransform target,
        float progress,
        float radius)
    {
        Rect rect = target.rect;

        // Glitter mengikuti perimeter Collect Glow secara konsisten.
        // Untuk filenergy_bar yang berbentuk kapsul/pill, jalurnya terdiri dari
        // 2 garis vertikal + 2 semicircle, sehingga TIDAK berubah menjadi dua
        // setengah lingkaran terpisah di atas dan bawah.
        float baseScale = Mathf.Max(0.01f, collectGlowScale);
        float halfWidth = Mathf.Max(0f, rect.width * 0.5f * baseScale);
        float halfHeight = Mathf.Max(0f, rect.height * 0.5f * baseScale);

        float offset = Mathf.Max(0f, radius);

        // Radius sudut dasar mengikuti bentuk glow. Untuk pill vertikal,
        // cornerRadius = halfWidth.
        float cornerRadius = Mathf.Min(halfWidth, halfHeight);

        // Glitter berada sedikit di luar perimeter glow basic.
        float pathRadius = cornerRadius + offset;

        // Pusat lengkungan atas/bawah atau kiri/kanan.
        float cornerCenterX = Mathf.Max(0f, halfWidth - cornerRadius);
        float cornerCenterY = Mathf.Max(0f, halfHeight - cornerRadius);

        // Empat segmen lurus + empat quarter-circle.
        float topBottomStraight = cornerCenterX * 2f;
        float leftRightStraight = cornerCenterY * 2f;
        float quarterArcLength = 0.5f * Mathf.PI * pathRadius;

        float totalLength =
            topBottomStraight * 2f +
            leftRightStraight * 2f +
            quarterArcLength * 4f;

        if (totalLength <= 0.001f)
            return Vector2.zero;

        float distance = Mathf.Repeat(progress, 1f) * totalLength;

        // MULAI DARI ATAS-KIRI -> ATAS-KANAN.
        if (distance < topBottomStraight)
        {
            float t = topBottomStraight > 0.001f
                ? distance / topBottomStraight
                : 0.5f;

            return new Vector2(
                Mathf.Lerp(-cornerCenterX, cornerCenterX, t),
                cornerCenterY + pathRadius
            );
        }

        distance -= topBottomStraight;

        // KUADRAN KANAN-ATAS.
        if (distance < quarterArcLength)
        {
            float t = quarterArcLength > 0.001f
                ? distance / quarterArcLength
                : 0f;

            float angle = Mathf.Lerp(90f, 0f, t) * Mathf.Deg2Rad;

            return new Vector2(
                cornerCenterX + pathRadius * Mathf.Cos(angle),
                cornerCenterY + pathRadius * Mathf.Sin(angle)
            );
        }

        distance -= quarterArcLength;

        // SISI KANAN: atas -> bawah.
        if (distance < leftRightStraight)
        {
            float t = leftRightStraight > 0.001f
                ? distance / leftRightStraight
                : 0.5f;

            return new Vector2(
                halfWidth + offset,
                Mathf.Lerp(cornerCenterY, -cornerCenterY, t)
            );
        }

        distance -= leftRightStraight;

        // KUADRAN KANAN-BAWAH.
        if (distance < quarterArcLength)
        {
            float t = quarterArcLength > 0.001f
                ? distance / quarterArcLength
                : 0f;

            float angle = Mathf.Lerp(0f, -90f, t) * Mathf.Deg2Rad;

            return new Vector2(
                cornerCenterX + pathRadius * Mathf.Cos(angle),
                -cornerCenterY + pathRadius * Mathf.Sin(angle)
            );
        }

        distance -= quarterArcLength;

        // BAWAH: kanan -> kiri.
        if (distance < topBottomStraight)
        {
            float t = topBottomStraight > 0.001f
                ? distance / topBottomStraight
                : 0.5f;

            return new Vector2(
                Mathf.Lerp(cornerCenterX, -cornerCenterX, t),
                -halfHeight - offset
            );
        }

        distance -= topBottomStraight;

        // KUADRAN KIRI-BAWAH.
        if (distance < quarterArcLength)
        {
            float t = quarterArcLength > 0.001f
                ? distance / quarterArcLength
                : 0f;

            float angle = Mathf.Lerp(-90f, -180f, t) * Mathf.Deg2Rad;

            return new Vector2(
                -cornerCenterX + pathRadius * Mathf.Cos(angle),
                -cornerCenterY + pathRadius * Mathf.Sin(angle)
            );
        }

        distance -= quarterArcLength;

        // SISI KIRI: bawah -> atas.
        if (distance < leftRightStraight)
        {
            float t = leftRightStraight > 0.001f
                ? distance / leftRightStraight
                : 0.5f;

            return new Vector2(
                -halfWidth - offset,
                Mathf.Lerp(-cornerCenterY, cornerCenterY, t)
            );
        }

        distance -= leftRightStraight;

        // KUADRAN KIRI-ATAS: kembali ke titik awal.
        float leftTopT = quarterArcLength > 0.001f
            ? Mathf.Clamp01(distance / quarterArcLength)
            : 0f;

        float leftTopAngle = Mathf.Lerp(180f, 90f, leftTopT) * Mathf.Deg2Rad;

        return new Vector2(
            -cornerCenterX + pathRadius * Mathf.Cos(leftTopAngle),
            cornerCenterY + pathRadius * Mathf.Sin(leftTopAngle)
        );
    }

    private void AnimateCollectLight(
        RectTransform target,
        float elapsed,
        float duration)
    {
        if (target == null ||
            collectLightParticleRects.Count == 0)
            return;

        int count = collectLightParticleRects.Count;

        for (int i = 0; i < count; i++)
        {
            RectTransform rect = collectLightParticleRects[i];
            CanvasGroup group = collectLightParticleGroups[i];

            if (rect == null || group == null)
                continue;

            float phase = collectLightParticlePhases[i];

            // Glitter bergerak sepanjang perimeter dengan kecepatan yang
            // benar-benar dikontrol oleh Inspector (cycles per second).
            float progress =
                Mathf.Repeat(
                    (i / (float)count) +
                    elapsed * collectLightOrbitSpeed,
                    1f
                );

            Vector2 pos = GetPerimeterPosition(
                target,
                progress,
                collectLightRadius
            );

            rect.anchoredPosition =
                target.anchoredPosition + pos;

            float pulseBase =
                0.5f + 0.5f *
                Mathf.Sin(elapsed * collectLightTwinkleSpeed * Mathf.PI * 2f + phase);

            float pulse =
                1f - collectLightTwinkleAmount * 0.55f +
                pulseBase * collectLightTwinkleAmount;

            float edgeFlash =
                Mathf.Sin(Mathf.Clamp01(elapsed / duration) * Mathf.PI);

            float alpha =
                Mathf.Clamp01(
                    edgeFlash *
                    pulse *
                    collectLightIntensity
                );

            group.alpha = alpha;

            float scale =
                Mathf.Lerp(
                    0.45f,
                    1.15f,
                    pulse
                );

            // Sedikit scale pulse. Kecepatannya mengikuti kontrol twinkle,
            // sehingga tidak terjadi blink-blink ramai yang sulit dikontrol.
            float twinkle =
                1f +
                Mathf.Max(
                    0f,
                    Mathf.Sin(elapsed * collectLightTwinkleSpeed * Mathf.PI * 2f + phase)
                ) * (0.10f + collectLightTwinkleAmount * 0.20f);

            rect.localScale =
                Vector3.one * scale * twinkle;

            rect.localRotation =
                Quaternion.Euler(
                    0f,
                    0f,
                    Mathf.Sin(elapsed * 8f + phase) * 18f
                );

            collectLightParticleImages[i].color =
                new Color(
                    collectLightColor.r,
                    collectLightColor.g,
                    collectLightColor.b,
                    1f
                );
        }
    }

    /// <summary>
    /// Object yang menjadi tujuan glitter dan sumber ukuran/posisi glow.
    /// Jika target belum diisi, fallback ke Image yang memakai WaveEnergy.
    /// </summary>
    public RectTransform GetCollectTargetRect()
    {
        if (collectGlowTarget != null)
            return collectGlowTarget;

        return image != null
            ? image.rectTransform
            : GetComponent<RectTransform>();
    }

    public bool HasCollectGlowTarget()
    {
        return collectGlowTarget != null;
    }

    /// <summary>
    /// Durasi yang dipakai oleh glow collected. TapPouPuzzleManager memakai
    /// nilai ini agar kenaikan Wave dimulai bersamaan dengan glow.
    /// </summary>
    public float GetCollectGlowDuration()
    {
        return Mathf.Max(0.05f, collectGlowDuration);
    }

    public void PlayCollectGlow()
    {
        if (!Application.isPlaying)
            return;

        CreateCollectGlowObjects();

        RectTransform targetRect = GetCollectTargetRect();
        if (targetRect != null)
            CreateCollectLightParticles(targetRect);

        if (collectGlowFrameObject == null)
            return;

        if (collectGlowRoutine != null)
            StopCoroutine(collectGlowRoutine);

        collectGlowRoutine =
            StartCoroutine(AnimateCollectGlow());
    }

    /// <summary>
    /// Menambah target energy dan membuat Wave bergerak menuju target
    /// selama durasi yang diberikan, supaya gerakan Wave sinkron dengan FX.
    /// </summary>
    public void AddPercentAndFill(float percent, float duration)
    {
        float safeDuration = Mathf.Max(0.05f, duration);
        float oldFillSpeed = fillSpeed;

        targetPercent = Mathf.Clamp(
            targetPercent + percent,
            0f,
            100f
        );

        float distance = Mathf.Abs(targetPercent - currentPercent);
        fillSpeed = distance > 0.001f
            ? distance / safeDuration
            : oldFillSpeed;

        hasTemporaryFillSpeed = true;
        savedFillSpeed = oldFillSpeed;

        if (fillSyncRoutine != null)
            StopCoroutine(fillSyncRoutine);

        fillSyncRoutine = StartCoroutine(RestoreFillSpeedAfter(safeDuration));

        // Gunakan shader replacement, bukan Image.color/tint. Ini membuat PNG berwarna
        // benar-benar berubah menjadi putih sementara, tetapi alpha PNG tetap utuh.
        EnableWhiteFillHighlight();
        graphic.SetVerticesDirty();
    }

    private IEnumerator RestoreFillSpeedAfter(float duration)
    {
        yield return new WaitForSeconds(Mathf.Max(0.05f, duration));

        if (hasTemporaryFillSpeed)
        {
            fillSpeed = savedFillSpeed;
            hasTemporaryFillSpeed = false;
        }

        RestoreWhiteFillHighlight();
        fillSyncRoutine = null;
    }

    private IEnumerator AnimateCollectGlow()
    {
        RectTransform target = GetCollectTargetRect();
        Image targetImage = target != null
            ? target.GetComponent<Image>()
            : null;

        if (target == null || targetImage == null || targetImage.sprite == null)
            yield break;

        CreateCollectGlowObjects();

        if (collectGlowFrameObject == null ||
            collectGlowOuterObject == null)
            yield break;

        ApplyTargetSpriteProperties(collectGlowOuterImage, targetImage);
        ApplyTargetSpriteProperties(collectGlowFrameImage, targetImage);
        for (int i = 0; i < collectGlowOutlineImages.Count; i++)
            ApplyTargetSpriteProperties(collectGlowOutlineImages[i], targetImage);

        SyncAllGlowTransforms(target);
        CreateCollectLightParticles(target);

        foreach (RectTransform rect in collectLightParticleRects)
        {
            if (rect != null)
                rect.SetAsLastSibling();
        }

        // Flare tetap paling depan di antara lapisan bentuk (dibuat lagi
        // di sini karena CreateCollectLightParticles bisa saja membuat
        // objeknya belakangan pada frame pertama).
        if (collectGlowFlareObject != null)
            collectGlowFlareObject.transform.SetAsLastSibling();
        foreach (RectTransform rect in collectLightParticleRects)
        {
            if (rect != null)
                rect.SetAsLastSibling();
        }

        float duration = Mathf.Max(0.05f, collectGlowDuration);
        float elapsed = 0f;

        collectGlowFrameGroup.alpha = 0f;
        collectGlowOuterGroup.alpha = 0f;
        foreach (CanvasGroup group in collectGlowOutlineGroups)
            group.alpha = 0f;

        if (collectGlowHaloGroup != null)
            collectGlowHaloGroup.alpha = 0f;
        if (collectGlowCoreGroup != null)
            collectGlowCoreGroup.alpha = 0f;
        if (collectGlowFlareGroup != null)
            collectGlowFlareGroup.alpha = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // Flash collected yang jelas: sangat terang di awal,
            // lalu melemah sampai hilang.
            float flash = Mathf.Sin(t * Mathf.PI);
            float impact = 1f - Mathf.Clamp01(t / 0.3f);

            AnimateShine(target, t, impact);

            collectGlowFrameGroup.alpha =
                Mathf.Clamp01(flash * 1.15f);
            collectGlowOuterGroup.alpha =
                Mathf.Clamp01(flash * 0.62f);

            float pulse = Mathf.Lerp(
                1f,
                collectGlowScale,
                EaseOutCubic(t)
            );

            RectTransform frameRect =
                collectGlowFrameObject.GetComponent<RectTransform>();
            RectTransform outerRect =
                collectGlowOuterObject.GetComponent<RectTransform>();

            frameRect.localScale = target.localScale * pulse;
            outerRect.localScale =
                target.localScale *
                Mathf.Lerp(
                    1f,
                    collectGlowOuterScale,
                    EaseOutCubic(t)
                );

            for (int i = 0; i < collectGlowOutlineGroups.Count; i++)
            {
                collectGlowOutlineGroups[i].alpha =
                    Mathf.Clamp01(flash * (0.8f + impact * 0.2f));

                collectGlowOutlineRects[i].localScale =
                    target.localScale *
                    Mathf.Lerp(
                        1f,
                        collectGlowOuterScale + 0.055f,
                        EaseOutCubic(t)
                    );

                float shimmer =
                    0.82f +
                    Mathf.Sin(Time.time * 34f + i * 0.8f) * 0.18f;

                Color whiteLight = Color.Lerp(
                    collectGlowColor,
                    Color.white,
                    0.9f
                );

                collectGlowOutlineImages[i].color =
                    new Color(
                        Mathf.Clamp01(whiteLight.r * (0.9f + 0.25f * shimmer)),
                        Mathf.Clamp01(whiteLight.g * (0.9f + 0.25f * shimmer)),
                        Mathf.Clamp01(whiteLight.b * (0.9f + 0.25f * shimmer)),
                        1f
                    );
            }

            AnimateCollectLight(
                target,
                elapsed,
                duration
            );

            float brightness =
                Mathf.Lerp(1f, collectGlowIntensity, impact);

            // Inti collected memakai putih terang agar terlihat sebagai cahaya,
            // bukan sekadar perubahan warna sprite.
            float whiteMix = Mathf.Clamp01(0.78f + impact * 0.22f);

            Color warmGlow = new Color(
                Mathf.Clamp01(collectGlowColor.r * brightness),
                Mathf.Clamp01(collectGlowColor.g * brightness),
                Mathf.Clamp01(collectGlowColor.b * brightness),
                1f
            );

            collectGlowFrameImage.color =
                Color.Lerp(
                    warmGlow,
                    Color.white,
                    whiteMix
                );

            collectGlowOuterImage.color =
                Color.Lerp(
                    new Color(
                        Mathf.Clamp01(collectGlowColor.r * (brightness + 0.08f)),
                        Mathf.Clamp01(collectGlowColor.g * (brightness + 0.08f)),
                        Mathf.Clamp01(collectGlowColor.b * (brightness + 0.08f)),
                        1f
                    ),
                    Color.white,
                    0.88f
                );

            yield return null;
        }

        collectGlowFrameGroup.alpha = 0f;
        collectGlowOuterGroup.alpha = 0f;
        foreach (CanvasGroup group in collectGlowOutlineGroups)
            group.alpha = 0f;

        foreach (CanvasGroup group in collectLightParticleGroups)
            group.alpha = 0f;

        if (collectGlowHaloGroup != null)
            collectGlowHaloGroup.alpha = 0f;
        if (collectGlowCoreGroup != null)
            collectGlowCoreGroup.alpha = 0f;
        if (collectGlowFlareGroup != null)
            collectGlowFlareGroup.alpha = 0f;

        collectGlowRoutine = null;
    }

    /// <summary>
    /// Halo lembut + inti terang + kilau silang -- lapisan "cahaya" bebas
    /// bentuk yang membuat Collected benar-benar bersinar, seperti video
    /// referensi 3.mp4 (sama gayanya dengan PilganCollectFx).
    /// </summary>
    private void AnimateShine(RectTransform target, float t, float impact)
    {
        if (!useShineGlow)
            return;

        Color shineColor = Color.Lerp(collectGlowColor, collectShineWarmColor, 0.8f);

        // ---- Halo: muncul cepat, memudar perlahan, sedikit membesar. ----
        if (collectGlowHaloObject != null && collectGlowHaloGroup != null)
        {
            float haloIn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.12f, t));
            float haloOut = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, t));

            collectGlowHaloGroup.alpha =
                Mathf.Clamp01(haloIn * haloOut * collectHaloIntensity);

            collectGlowHaloObject.GetComponent<RectTransform>().localScale =
                target.localScale *
                Mathf.Lerp(0.65f, 1.25f, EaseOutCubic(t));

            collectGlowHaloImage.color = shineColor;
        }

        // ---- Inti: kilatan singkat & terang di awal (mengikuti impact). ----
        if (collectGlowCoreObject != null && collectGlowCoreGroup != null)
        {
            collectGlowCoreGroup.alpha = Mathf.Clamp01(impact * 1.4f);

            collectGlowCoreObject.GetComponent<RectTransform>().localScale =
                target.localScale *
                Mathf.Lerp(0.5f, 1f, EaseOutCubic(Mathf.Clamp01(t / 0.18f)));

            collectGlowCoreImage.color =
                Color.Lerp(shineColor, Color.white, 0.9f);
        }

        // ---- Flare: kilau silang, muncul & hilang sesaat, sedikit berputar. ----
        if (collectGlowFlareObject != null && collectGlowFlareGroup != null)
        {
            float flareIn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.10f, t));
            float flareOut = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.20f, 0.55f, t));

            collectGlowFlareGroup.alpha =
                Mathf.Clamp01(flareIn * flareOut * collectFlareIntensity);

            RectTransform flareRect = collectGlowFlareObject.GetComponent<RectTransform>();

            flareRect.localScale =
                target.localScale *
                Mathf.Lerp(0.5f, 1.2f, EaseOutCubic(Mathf.Clamp01(t / 0.22f)));

            flareRect.localRotation = Quaternion.Euler(0f, 0f, t * 40f);

            collectGlowFlareImage.color = Color.Lerp(shineColor, Color.white, 0.85f);
        }
    }

    private void SyncAllGlowTransforms(RectTransform target)
    {
        if (target == null)
            return;

        SyncGlowTransform(
            collectGlowFrameObject != null
                ? collectGlowFrameObject.GetComponent<RectTransform>()
                : null,
            target,
            Vector2.zero
        );

        SyncGlowTransform(
            collectGlowOuterObject != null
                ? collectGlowOuterObject.GetComponent<RectTransform>()
                : null,
            target,
            Vector2.zero
        );

        Vector2[] offsets = GetGlowOffsets();
        for (int i = 0; i < collectGlowOutlineRects.Count && i < offsets.Length; i++)
        {
            SyncGlowTransform(
                collectGlowOutlineRects[i],
                target,
                offsets[i] * collectGlowThickness
            );
        }

        // Shine (halo/inti/flare): bebas bentuk, dipusatkan pada target dan
        // diukur dari sisi tersempitnya (mis. lebar bar), supaya untuk pill
        // tegak yang panjang, cahayanya tetap terasa sebagai satu titik
        // sumber di tengah -- bukan lonjong memanjang mengikuti tingginya.
        float shineBase = Mathf.Max(
            1f,
            Mathf.Min(target.rect.width, target.rect.height)
        );

        SyncShineTransform(
            collectGlowHaloObject != null ? collectGlowHaloObject.GetComponent<RectTransform>() : null,
            target,
            shineBase * collectHaloScale
        );

        SyncShineTransform(
            collectGlowCoreObject != null ? collectGlowCoreObject.GetComponent<RectTransform>() : null,
            target,
            shineBase * collectCoreScale
        );

        SyncShineTransform(
            collectGlowFlareObject != null ? collectGlowFlareObject.GetComponent<RectTransform>() : null,
            target,
            shineBase * collectFlareScale
        );
    }

    private void SyncShineTransform(
        RectTransform glowRect,
        RectTransform target,
        float size)
    {
        if (glowRect == null || target == null)
            return;

        glowRect.SetParent(target.parent, false);
        glowRect.anchorMin = target.anchorMin;
        glowRect.anchorMax = target.anchorMax;
        glowRect.pivot = target.pivot;
        glowRect.anchoredPosition = target.anchoredPosition;
        glowRect.sizeDelta = Vector2.one * size;
    }

    private void SyncGlowTransform(
        RectTransform glowRect,
        RectTransform target,
        Vector2 extraOffset)
    {
        if (glowRect == null || target == null)
            return;

        glowRect.SetParent(target.parent, false);
        glowRect.anchorMin = target.anchorMin;
        glowRect.anchorMax = target.anchorMax;
        glowRect.pivot = target.pivot;
        glowRect.anchoredPosition =
            target.anchoredPosition + extraOffset;
        glowRect.sizeDelta = target.sizeDelta;
        glowRect.localRotation = target.localRotation;
    }

    private float EaseOutCubic(float t)
    {
        t = Mathf.Clamp01(t);
        return 1f - Mathf.Pow(1f - t, 3f);
    }

    private new void OnDestroy()
    {
        if (collectGlowRoutine != null)
            StopCoroutine(collectGlowRoutine);

        if (fillSyncRoutine != null)
            StopCoroutine(fillSyncRoutine);

        RestoreWhiteFillHighlight();

        if (whiteFillMaterial != null)
        {
            Destroy(whiteFillMaterial);
            whiteFillMaterial = null;
        }

        if (additiveGlowMaterial != null)
        {
            Destroy(additiveGlowMaterial);
            additiveGlowMaterial = null;
        }

        DestroyGlowObjects();

        // Sprite + texture kilau dibuat lewat kode (DontSave), jadi tidak ikut
        // dibersihkan otomatis saat scene ditutup.
        if (collectLightSparkleSprite != null)
        {
            if (collectLightSparkleSprite.texture != null)
                Destroy(collectLightSparkleSprite.texture);

            Destroy(collectLightSparkleSprite);
            collectLightSparkleSprite = null;
        }
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        // PENTING: kalau GameObject ini (mis. "Bar Energi") di-SetActive(false)
        // SAAT white fill highlight masih berjalan (coroutine AddPercentAndFill
        // belum sempat selesai), Unity otomatis membunuh fillSyncRoutine TANPA
        // pernah memanggil RestoreWhiteFillHighlight(). Material jadi macet di
        // whiteFillMaterial, lalu OnEnable() berikutnya salah menyimpan warna
        // putih itu sebagai originalFillMaterial — Wave jadi putih permanen.
        // Dengan restore paksa di sini (sebelum object benar-benar nonaktif),
        // originalFillMaterial yang tersimpan masih pasti warna asli.
        if (collectGlowRoutine != null)
        {
            StopCoroutine(collectGlowRoutine);
            collectGlowRoutine = null;
        }

        if (fillSyncRoutine != null)
        {
            StopCoroutine(fillSyncRoutine);
            fillSyncRoutine = null;
        }

        if (hasTemporaryFillSpeed)
        {
            fillSpeed = savedFillSpeed;
            hasTemporaryFillSpeed = false;
        }

        RestoreWhiteFillHighlight();
    }


    private void Update()
    {
        // ==========================================
        // KUNCI UTAMA
        // ==========================================

        if (!Application.isPlaying)
            return;


        // ==========================================
        // ENERGY BERGERAK
        // ==========================================

        currentPercent = Mathf.MoveTowards(
            currentPercent,
            targetPercent,
            fillSpeed * Time.deltaTime
        );


        // ==========================================
        // UPDATE MESH HANYA SAAT PLAY
        // ==========================================

        graphic.SetVerticesDirty();
    }

    /// <summary>
    /// Mengatur target energy dalam persen. Nilai dibatasi antara 0% dan 100%.
    /// </summary>
    public void SetPercent(float percent)
    {
        targetPercent = Mathf.Clamp(percent, 0f, 100f);
        graphic.SetVerticesDirty();
    }

    /// <summary>
    /// Menambah energy dari nilai target saat ini.
    /// </summary>
    public void AddPercent(float percent)
    {
        SetPercent(targetPercent + percent);
    }


    public override void ModifyMesh(VertexHelper vh)
    {
        // ==========================================
        // PALING PENTING:
        //
        // KALAU BUKAN PLAY,
        // JANGAN SENTUH MESH SAMA SEKALI.
        // ==========================================

        if (!Application.isPlaying)
            return;


        if (!IsActive())
            return;


        if (image == null)
            image = GetComponent<Image>();


        if (image.sprite == null)
            return;


        Rect rect =
            image.rectTransform.rect;


        float width =
            rect.width;

        float height =
            rect.height;


        // ==========================================
        // PERSENTASE
        // ==========================================

        float percent =
            Mathf.Clamp01(
                currentPercent / 100f
            );

        // Pada 0%, jangan gambar cairan sama sekali.
        if (percent <= 0f)
        {
            vh.Clear();
            return;
        }


        float fillHeight =
            height * percent;


        float bottom =
            rect.yMin;


        float surface =
            bottom + fillHeight;


        // ==========================================
        // UV SPRITE
        // ==========================================

        Vector4 uv =
            UnityEngine.Sprites.DataUtility
            .GetOuterUV(image.sprite);


        float uvLeft =
            uv.x;

        float uvRight =
            uv.z;

        float uvBottom =
            uv.y;

        float uvTop =
            uv.w;


        int points =
            Mathf.Max(
                40,
                wavePoints
            );


        vh.Clear();


        // ==========================================
        // BAGIAN BAWAH
        // ==========================================

        for (int i = 0; i <= points; i++)
        {
            float t =
                i / (float)points;


            float x =
                Mathf.Lerp(
                    rect.xMin,
                    rect.xMax,
                    t
                );


            float uvX =
                Mathf.Lerp(
                    uvLeft,
                    uvRight,
                    t
                );


            AddVertex(
                vh,
                new Vector2(
                    x,
                    bottom
                ),
                new Vector2(
                    uvX,
                    uvBottom
                )
            );
        }


        // ==========================================
        // SATU WAVE
        // ==========================================

        float time =
            Time.time * waveSpeed;


        for (int i = 0; i <= points; i++)
        {
            float t =
                i / (float)points;


            float x =
                Mathf.Lerp(
                    rect.xMin,
                    rect.xMax,
                    t
                );


            float wave =
                Mathf.Sin(
                    t * Mathf.PI * 2f
                    + time
                ) * waveHeight;


            float y =
                surface + wave;


            // ======================================
            // UV
            // ======================================

            float normalizedY =
                Mathf.Clamp01(
                    (y - bottom)
                    / height
                );


            float uvY =
                Mathf.Lerp(
                    uvBottom,
                    uvTop,
                    normalizedY
                );


            float uvX =
                Mathf.Lerp(
                    uvLeft,
                    uvRight,
                    t
                );


            AddVertex(
                vh,
                new Vector2(
                    x,
                    y
                ),
                new Vector2(
                    uvX,
                    uvY
                )
            );
        }


        // ==========================================
        // TRIANGLE
        // ==========================================

        int bottomStart = 0;

        int topStart =
            points + 1;


        for (int i = 0; i < points; i++)
        {
            int bl =
                bottomStart + i;

            int br =
                bottomStart + i + 1;

            int tl =
                topStart + i;

            int tr =
                topStart + i + 1;


            vh.AddTriangle(
                bl,
                tl,
                tr
            );


            vh.AddTriangle(
                bl,
                tr,
                br
            );
        }
    }


    private void AddVertex(
        VertexHelper vh,
        Vector2 position,
        Vector2 uv
    )
    {
        UIVertex vertex =
            UIVertex.simpleVert;


        vertex.position =
            position;


        vertex.color =
            image.color;


        vertex.uv0 =
            uv;


        vh.AddVert(vertex);
    }
}
