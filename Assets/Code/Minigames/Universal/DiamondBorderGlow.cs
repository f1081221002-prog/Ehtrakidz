using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Efek cahaya yang presisi mengelilingi keliling BELAH KETUPAT (rhombus),
/// dipasang di icon "Energi". Dua lapis efek, sama seperti reference video
/// (tombol "Light Night & Variations" / "Courier's Garden"):
///
///   EFEK 1 - Traveling soft light:
///     Segmen cahaya putih lembut yang terus menerus "berjalan" mengitari
///     keliling ketupat dalam loop (seperti comet yang muter terus).
///
///   EFEK 2 - Scattered fading halo:
///     5-10 titik halo kecil (ukuran acak) tersebar di sepanjang keliling
///     ketupat. Mereka TIDAK berpindah tempat — cuma alpha-nya fade in/out
///     bergantian di posisi masing-masing, jadi kesannya seperti ikut
///     "mengelilingi" ketupat walau sebenarnya statis + berkedip.
///
/// CARA PASANG:
///   1. Tempel script ini pada sebuah GameObject (boleh GameObject baru,
///      kosong, di dalam Canvas yang sama dengan icon Energi).
///   2. Isi "Diamond Bounds" dengan RectTransform yang PERSIS membatasi
///      bentuk belah ketupat di gambar (lihat catatan presisi di bawah).
///   3. Nyalakan "Show Debug Gizmo" untuk melihat garis ketupat yang
///      dihitung script ini di Scene view (garis kuning) — geser/ubah
///      "Size Override" & "Center Offset" sampai garis itu pas nempel
///      persis di tepi gambar ketupatnya.
///
/// CATATAN PRESISI:
///   RectTransform "BG Tap Pou" biasanya JAUH lebih besar dari bentuk
///   ketupat itu sendiri (background penuh + macam-macam elemen lain
///   digambar di situ). JANGAN pakai RectTransform besar itu langsung.
///   Cara paling akurat: buat child RectTransform KOSONG baru di Unity,
///   lalu di Scene view resize & posisikan kotaknya sampai PERSIS
///   membingkai bentuk ketupat (4 sudutnya nyentuh 4 ujung ketupat).
///   RectTransform kosong itulah yang di-assign ke "Diamond Bounds".
/// </summary>
public class DiamondBorderGlow : MonoBehaviour
{
    [Header("TARGET DIAMOND")]
    [Tooltip(
        "RectTransform yang batas width/height-nya PERSIS mengikuti " +
        "bentuk belah ketupat di gambar. Titik-titik efek akan jadi " +
        "child dari RectTransform ini, jadi otomatis ikut posisi/scale " +
        "kalau diamond ini digerakkan/di-animasikan."
    )]
    [SerializeField] private RectTransform diamondBounds;

    [Tooltip(
        "Geser pusat ketupat manual kalau perlu (px, di ruang lokal " +
        "diamondBounds). Biarkan (0,0) kalau sudah pas."
    )]
    [SerializeField] private Vector2 centerOffset = Vector2.zero;

    [Tooltip(
        "Kalau X dan Y > 0, dipakai sebagai lebar/tinggi ketupat alih-alih " +
        "otomatis dari diamondBounds.rect.size. Berguna kalau bentuk " +
        "ketupat di gambar tidak mengisi penuh RectTransform-nya."
    )]
    [SerializeField] private Vector2 sizeOverride = Vector2.zero;

    [Header("EFFECT 1 — TRAVELING SOFT LIGHT (garis, bukan dot)")]
    [SerializeField] private bool enableTravelingLight = true;

    [Tooltip("Berapa detik untuk 1 putaran penuh mengelilingi ketupat.")]
    [Min(0.2f)]
    [SerializeField] private float travelDuration = 6f;

    [Tooltip("Panjang segmen garis cahaya, dalam fraksi keliling (0-1).")]
    [Range(0.05f, 0.6f)]
    [SerializeField] private float travelSegmentLength = 0.221f;

    [Tooltip(
        "Jumlah titik sampel pembentuk garis (makin banyak = makin mulus " +
        "melengkung mengikuti sudut ketupat)."
    )]
    [Range(4, 60)]
    [SerializeField] private int travelPointCount = 60;

    [Tooltip("Lebar garis cahaya, dalam pixel.")]
    [SerializeField] private float travelLineThickness = 3f;

    [SerializeField] private Color travelColor = new Color(1f, 1f, 1f, 1f);

    [Tooltip("Pengali kecerahan keseluruhan garis (di atas kurva alpha di bawah).")]
    [SerializeField] private float travelBrightness = 1.5f;

    [SerializeField] private bool travelClockwise = true;

    [Tooltip(
        "Profil alpha DI SEPANJANG garis, dari ujung awal (waktu=0) ke " +
        "ujung akhir (waktu=1). Default: lemah-lemah di kedua ujung, " +
        "paling kuat persis di tengah — tapi bisa diubah bebas di sini, " +
        "termasuk bikin salah satu ujung lebih terang dari ujung lainnya " +
        "kalau mau efek 'kepala comet' lagi."
    )]
    [SerializeField]
    private AnimationCurve travelAlphaCurve = new AnimationCurve(
        new Keyframe(0f, 0f),
        new Keyframe(0.5f, 1f),
        new Keyframe(1f, 0f)
    );

    [Header("EFFECT 2 — SCATTERED FADING HALO")]
    [SerializeField] private bool enableHaloDots = true;

    [Tooltip("Jumlah titik halo yang tersebar mengelilingi ketupat (5-10 disarankan).")]
    [Range(2, 16)]
    [SerializeField] private int haloCount = 9;

    [SerializeField] private Vector2 haloSizeRange = new Vector2(10f, 26f);

    [Tooltip("Rentang durasi satu siklus fade in-out per titik halo (detik).")]
    [SerializeField] private Vector2 haloFadeCycleRange = new Vector2(1.4f, 3.2f);

    [SerializeField] private Color haloColor = new Color(1f, 0.97f, 0.85f, 1f);

    [Range(0.05f, 1f)]
    [SerializeField] private float haloMaxOpacity = 0.73f;

    [Header("DEBUG")]
    [Tooltip("Gambar garis ketupat (kuning) di Scene view untuk bantu presisi alignment.")]
    [SerializeField] private bool showDebugGizmo = true;

    private Shader additiveGlowShader;
    private Material additiveGlowMaterial;
    private Sprite glowSprite;
    private Sprite starSprite;

    private readonly Vector2[] diamondCorners = new Vector2[4];

    private UIGradientLine travelLine;
    private readonly List<Vector2> travelLinePoints = new();
    private readonly List<float> travelLineAlphas = new();

    private sealed class HaloDot
    {
        public RectTransform rect;
        public CanvasGroup canvasGroup;
        public float perimeterT;
        public float cyclePeriod;
        public float phase;
    }

    private readonly List<HaloDot> haloDots = new();

    // Offset waktu acak PER-INSTANCE. Tanpa ini, kalau script ini dipasang
    // di lebih dari satu objek dengan Travel Duration yang sama, semuanya
    // akan bergerak identik/sinkron (karena semua baca Time.time yang
    // sama persis). Dengan offset acak ini, tiap objek "mulai" dari titik
    // berbeda di siklusnya sendiri, jadi kelihatan lebih hidup/organik,
    // bukan seragam kayak dikoordinasi.
    private float instanceTimeOffset;

    private void Start()
    {
        if (diamondBounds == null)
        {
            Debug.LogWarning(
                "DiamondBorderGlow: 'Diamond Bounds' belum diisi. " +
                "Efek tidak akan muncul sampai field ini diisi RectTransform " +
                "yang membingkai bentuk ketupat."
            );
            return;
        }

        instanceTimeOffset = UnityEngine.Random.Range(0f, 10000f);

        EnsureResources();

        if (enableTravelingLight)
            BuildTravelingLight();

        if (enableHaloDots)
            BuildHaloDots();
    }

    private void OnDestroy()
    {
        if (additiveGlowMaterial != null)
            Destroy(additiveGlowMaterial);

        // Sprite + texture dibuat lewat kode (DontSave), jadi tidak ikut
        // dibersihkan otomatis saat scene ditutup.
        DestroyProceduralSprite(glowSprite);
        DestroyProceduralSprite(starSprite);
    }

    private static void DestroyProceduralSprite(Sprite sprite)
    {
        if (sprite == null)
            return;

        if (sprite.texture != null)
            Destroy(sprite.texture);

        Destroy(sprite);
    }

    private void Update()
    {
        if (diamondBounds == null)
            return;

        if (enableTravelingLight)
            UpdateTravelingLight();

        if (enableHaloDots)
            UpdateHaloDots();
    }

    // ================================================================
    // SETUP
    // ================================================================

    private void EnsureResources()
    {
        additiveGlowShader ??= Shader.Find("UI/Additive Glow");

        if (additiveGlowShader == null)
        {
            Debug.LogWarning(
                "DiamondBorderGlow: Shader 'UI/Additive Glow' tidak ditemukan. " +
                "Pastikan UI_Additive_Glow.shader ada di dalam folder Assets " +
                "(shader yang sama dipakai efek comet Tap Pou). Efek akan " +
                "jatuh balik ke alpha blend biasa (lebih flat)."
            );
        }
        else if (additiveGlowMaterial == null)
        {
            additiveGlowMaterial = new Material(additiveGlowShader);
            additiveGlowMaterial.hideFlags = HideFlags.DontSave;
        }

        if (glowSprite == null)
            glowSprite = CreateRadialSprite(false);

        if (starSprite == null)
            starSprite = CreateRadialSprite(true);
    }

    private void BuildTravelingLight()
    {
        GameObject go = new GameObject(
            "Diamond Glow Travel Line",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(UIGradientLine)
        );

        RectTransform rect = go.GetComponent<RectTransform>();
        travelLine = go.GetComponent<UIGradientLine>();

        rect.SetParent(diamondBounds, false);
        rect.SetAsLastSibling();

        // Rect ini cuma wadah mesh custom (bukan Image biasa), jadi
        // anchoredPosition dibiarkan (0,0) tanpa rotasi/scale supaya
        // local space-nya PERSIS sama dengan local space diamondBounds
        // — titik-titik dari EvaluateDiamondPerimeter() bisa langsung
        // dipakai apa adanya sebagai posisi vertex.
        rect.anchoredPosition = Vector2.zero;
        rect.localRotation = Quaternion.identity;
        rect.localScale = Vector3.one;

        travelLine.raycastTarget = false;
        travelLine.color = travelColor;

        if (additiveGlowMaterial != null)
            travelLine.material = additiveGlowMaterial;
    }

    private void BuildHaloDots()
    {
        int count = Mathf.Max(2, haloCount);

        for (int i = 0; i < count; i++)
        {
            GameObject go = new GameObject(
                $"Diamond Glow Halo {i}",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(CanvasGroup)
            );

            RectTransform rect = go.GetComponent<RectTransform>();
            Image image = go.GetComponent<Image>();
            CanvasGroup group = go.GetComponent<CanvasGroup>();

            rect.SetParent(diamondBounds, false);
            rect.SetAsLastSibling();

            // Selang-seling bentuk bulat lembut & bintang kecil supaya
            // variatif, sama seperti debu bintang di efek comet.
            image.sprite = (i % 3 == 0) ? starSprite : glowSprite;
            image.color = haloColor;
            image.raycastTarget = false;

            if (additiveGlowMaterial != null)
                image.material = additiveGlowMaterial;

            group.blocksRaycasts = false;

            float size = Mathf.Lerp(
                haloSizeRange.x,
                haloSizeRange.y,
                UnityEngine.Random.value
            );

            rect.sizeDelta = Vector2.one * size;

            // Sebar merata mengelilingi keliling ketupat, dengan sedikit
            // jitter supaya tidak terlihat kaku/berjarak sama persis.
            float evenT = (i + 0.5f) / count;
            float jitter = UnityEngine.Random.Range(
                -0.5f / count * 0.7f,
                0.5f / count * 0.7f
            );

            float perimeterT = Mathf.Repeat(evenT + jitter, 1f);

            rect.anchoredPosition =
                EvaluateDiamondPerimeter(perimeterT);

            haloDots.Add(
                new HaloDot
                {
                    rect = rect,
                    canvasGroup = group,
                    perimeterT = perimeterT,
                    cyclePeriod = Mathf.Lerp(
                        haloFadeCycleRange.x,
                        haloFadeCycleRange.y,
                        UnityEngine.Random.value
                    ),
                    phase = UnityEngine.Random.Range(0f, Mathf.PI * 2f)
                }
            );
        }
    }

    // ================================================================
    // PER-FRAME UPDATE
    // ================================================================

    private void UpdateTravelingLight()
    {
        if (travelLine == null)
            return;

        float direction = travelClockwise ? 1f : -1f;

        float baseT = Mathf.Repeat(
            ((Time.time + instanceTimeOffset) / Mathf.Max(0.01f, travelDuration)) * direction,
            1f
        );

        int count = Mathf.Max(2, travelPointCount);

        travelLinePoints.Clear();
        travelLineAlphas.Clear();

        for (int i = 0; i < count; i++)
        {
            // u = 0 di ujung awal garis, u = 1 di ujung akhir garis.
            // Titik dihasilkan berurutan (monotonic) sepanjang keliling
            // supaya garisnya nyambung mulus, tidak melompat-lompat.
            float u = (float)i / (count - 1);

            float pointT = Mathf.Repeat(
                baseT - u * travelSegmentLength * direction,
                1f
            );

            travelLinePoints.Add(EvaluateDiamondPerimeter(pointT));

            float alpha =
                Mathf.Clamp01(travelAlphaCurve.Evaluate(u)) *
                travelBrightness;

            travelLineAlphas.Add(alpha);
        }

        travelLine.Thickness = travelLineThickness;
        travelLine.color = travelColor;
        travelLine.SetPoints(travelLinePoints, travelLineAlphas);
    }

    private void UpdateHaloDots()
    {
        foreach (HaloDot dot in haloDots)
        {
            if (dot.rect == null || dot.canvasGroup == null)
                continue;

            // Breathing fade in/out halus (bukan sinus mentah yang linear
            // di sekitar puncak) — dikuadratkan supaya terasa "muncul lalu
            // menghilang" bukan berkedip datar.
            float wave =
                Mathf.Sin(
                    ((Time.time + instanceTimeOffset) / Mathf.Max(0.01f, dot.cyclePeriod)) *
                    Mathf.PI * 2f +
                    dot.phase
                ) * 0.5f + 0.5f;

            float eased = wave * wave * (3f - 2f * wave); // smoothstep

            dot.canvasGroup.alpha = eased * haloMaxOpacity;

            float scale = Mathf.Lerp(0.7f, 1f, eased);
            dot.rect.localScale = Vector3.one * scale;
        }
    }

    // ================================================================
    // GEOMETRI BELAH KETUPAT
    // ================================================================

    private Vector2[] GetDiamondCorners()
    {
        Vector2 size =
            (sizeOverride.x > 0f && sizeOverride.y > 0f)
                ? sizeOverride
                : (diamondBounds != null
                    ? diamondBounds.rect.size
                    : Vector2.zero);

        Vector2 center =
            (diamondBounds != null
                ? diamondBounds.rect.center
                : Vector2.zero) + centerOffset;

        float halfW = size.x * 0.5f;
        float halfH = size.y * 0.5f;

        // Array dipakai ulang (bukan dibuat baru tiap panggilan) karena method
        // ini dipanggil puluhan kali per frame dari UpdateTravelingLight.
        diamondCorners[0] = center + new Vector2(0f, halfH);   // atas
        diamondCorners[1] = center + new Vector2(halfW, 0f);   // kanan
        diamondCorners[2] = center + new Vector2(0f, -halfH);  // bawah
        diamondCorners[3] = center + new Vector2(-halfW, 0f);  // kiri

        return diamondCorners;
    }

    /// <summary>
    /// t = 0..1 berputar 1x mengelilingi keliling ketupat (atas → kanan
    /// → bawah → kiri → kembali ke atas), searah jarum jam.
    /// </summary>
    private Vector2 EvaluateDiamondPerimeter(float t)
    {
        Vector2[] corners = GetDiamondCorners();

        t = Mathf.Repeat(t, 1f);
        float scaled = t * 4f;
        int segment = Mathf.Clamp(Mathf.FloorToInt(scaled), 0, 3);
        float localT = scaled - segment;

        Vector2 a = corners[segment];
        Vector2 b = corners[(segment + 1) % 4];

        return Vector2.Lerp(a, b, localT);
    }

    // ================================================================
    // PROCEDURAL SPRITE (glow bulat lembut & bintang 4-titik kecil)
    // ================================================================

    private Sprite CreateRadialSprite(bool star)
    {
        const int size = 64;

        Texture2D texture = new Texture2D(
            size, size, TextureFormat.RGBA32, false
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
                float radius = new Vector2(px, py).magnitude;

                float alpha;

                if (!star)
                {
                    alpha = Mathf.Pow(Mathf.Clamp01(1f - radius), 2.2f);
                }
                else
                {
                    float centerBlob =
                        Mathf.Clamp01(1f - radius / 0.34f);

                    float horizontalRay =
                        Mathf.Clamp01(1f - Mathf.Abs(py) / 0.05f) *
                        Mathf.Clamp01(1f - Mathf.Abs(px));

                    float verticalRay =
                        Mathf.Clamp01(1f - Mathf.Abs(px) / 0.05f) *
                        Mathf.Clamp01(1f - Mathf.Abs(py));

                    alpha = Mathf.Max(
                        centerBlob,
                        Mathf.Max(horizontalRay, verticalRay)
                    );
                }

                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();

        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            size
        );
        sprite.hideFlags = HideFlags.DontSave;

        return sprite;
    }

    // ================================================================
    // DEBUG GIZMO — bantu alignment presisi di Scene view
    // ================================================================

    private void OnDrawGizmos()
    {
        if (!showDebugGizmo || diamondBounds == null)
            return;

        Vector2[] corners = GetDiamondCorners();

        Gizmos.color = Color.yellow;

        for (int i = 0; i < corners.Length; i++)
        {
            Vector3 a = diamondBounds.TransformPoint(corners[i]);
            Vector3 b = diamondBounds.TransformPoint(
                corners[(i + 1) % corners.Length]
            );

            Gizmos.DrawLine(a, b);
        }
    }
}
