using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Roket yang dikendalikan user pada minigame Tabrak Meteor (prefab
/// "Roket_Tabrak Meteor").
///
/// PASANG SCRIPT DI ROOT PREFAB. Reference diisi MANUAL di prefab (tidak
/// mencari lewat nama).
///
/// - Jawaban BENAR -> PlayCorrectBurst(): percikan bintang keluar dari roket.
/// - Jawaban SALAH -> FlashWrong(): badan roket berkedip merah 2 detik.
/// - Setiap frame, roket ikut MEMIRING mengikuti arah gerak Y-nya sendiri
///   (dipantau dari perubahan anchoredPosition.y) -- miring ke atas saat
///   digeser naik, miring ke bawah saat digeser turun, seolah benar-benar
///   terbang, bukan cuma meluncur kaku.
///
/// Posisi (anchoredPosition) roket SEPENUHNYA dikendalikan dari luar
/// (TabrakMeteorGameManager) -- X dikunci tetap, Y mengikuti drag user.
/// </summary>
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Unity 7 siap: statis di sini aman/di-reset sendiri (lihat README)
public class TabrakMeteorRocket : MonoBehaviour
{
    [Header("REFERENCE - ISI MANUAL")]
    [Tooltip("Image 'Badan Roket' -- yang berkedip merah saat jawaban salah, DAN dipakai sebagai area tabrakan (lihat CollisionRect) -- 'Api Roket' TIDAK ikut dihitung sebagai area tabrakan.")]
    [SerializeField] private Image bodyImage;

    [Header("KEMIRINGAN SAAT NAIK/TURUN")]
    [Tooltip("Sudut kemiringan maksimum (derajat) saat roket bergerak naik/turun secepat mungkin.")]
    [Range(0f, 45f)]
    [SerializeField] private float maxTiltAngle = 22f;

    [Tooltip("Seberapa sensitif kemiringan terhadap kecepatan gerak Y (px/detik). Makin kecil = makin gampang mentok ke sudut maksimum.")]
    [Min(0.001f)]
    [SerializeField] private float tiltSensitivity = 0.08f;

    [Tooltip("Kehalusan animasi kemiringan mengejar target (semakin besar = semakin cepat/kaku, semakin kecil = semakin lembut/lamban).")]
    [Min(0.1f)]
    [SerializeField] private float tiltSmoothing = 8f;

    [Tooltip("Aktifkan bila arah miringnya kebalik (nose roket menghadap kiri, bukan kanan).")]
    [SerializeField] private bool invertTiltDirection = false;

    [Header("KEDIP MERAH (JAWABAN SALAH)")]
    [Tooltip("Total durasi berkedip merah.")]
    [Min(0.1f)]
    [SerializeField] private float wrongFlashDuration = 2f;

    [Tooltip("Berapa kali berkedip selama durasi di atas.")]
    [Min(1)]
    [SerializeField] private int wrongFlashCount = 6;

    [SerializeField] private Color wrongFlashColor = new Color(1f, 0.15f, 0.15f, 1f);

    [Header("PERCIKAN BINTANG (JAWABAN BENAR)")]
    [Min(1)]
    [SerializeField] private int burstStarCount = 14;

    [Min(1f)]
    [SerializeField] private float burstRadius = 190f;

    [Min(0.05f)]
    [SerializeField] private float burstDuration = 0.7f;

    [Min(1f)]
    [SerializeField] private float burstStarSize = 34f;

    [SerializeField] private Color burstStarColor = new Color(1f, 0.95f, 0.6f, 1f);

    public RectTransform Rect => (RectTransform)transform;

    /// <summary>
    /// Area yang dipakai untuk deteksi tabrakan -- HANYA badan roket
    /// ("Badan Roket"), TIDAK termasuk "Api Roket" (api hanya efek visual
    /// yang menjuntai di belakang, ikut dihitung tabrakan akan membuat
    /// area tabrakan terasa memanjang/tidak adil ke belakang roket).
    /// Ikut berputar/berpindah otomatis mengikuti Rect (root) karena ini
    /// child-nya.
    /// </summary>
    public RectTransform CollisionRect => bodyImage != null ? bodyImage.rectTransform : Rect;

    private static Sprite starDotSprite;
    private static Material additiveGlowMaterial;

    private Color bodyBaseColor;
    private Coroutine flashRoutine;

    private float previousY;
    private bool hasPreviousY;
    private float currentTilt;

    private void Awake()
    {
        if (bodyImage != null)
            bodyBaseColor = bodyImage.color;
    }

    private void Update()
    {
        UpdateTilt();
    }

    /// <summary>
    /// Menghitung kecepatan gerak Y roket (dari perubahan anchoredPosition
    /// antar frame, BUKAN dari input drag secara langsung -- supaya tetap
    /// jalan apa pun cara Y-nya diubah), lalu memutar roket mengejar sudut
    /// target itu secara halus.
    /// </summary>
    private void UpdateTilt()
    {
        float y = Rect.anchoredPosition.y;

        if (!hasPreviousY)
        {
            previousY = y;
            hasPreviousY = true;
            return;
        }

        float deltaTime = Mathf.Max(Time.deltaTime, 0.0001f);
        float velocityY = (y - previousY) / deltaTime;
        previousY = y;

        float targetTilt = Mathf.Clamp(velocityY * tiltSensitivity, -maxTiltAngle, maxTiltAngle);

        if (invertTiltDirection)
            targetTilt = -targetTilt;

        float smoothT = 1f - Mathf.Exp(-tiltSmoothing * deltaTime);
        currentTilt = Mathf.LerpAngle(currentTilt, targetTilt, smoothT);

        Rect.localRotation = Quaternion.Euler(0f, 0f, currentTilt);
    }

    /// <summary>Badan roket berkedip merah lalu kembali normal. Coroutine ditunggu sampai selesai oleh pemanggil.</summary>
    public Coroutine FlashWrong()
    {
        if (flashRoutine != null)
            StopCoroutine(flashRoutine);

        flashRoutine = StartCoroutine(FlashWrongRoutine());
        return flashRoutine;
    }

    private IEnumerator FlashWrongRoutine()
    {
        if (bodyImage == null)
            yield break;

        float duration = Mathf.Max(0.1f, wrongFlashDuration);
        int blinks = Mathf.Max(1, wrongFlashCount);
        float halfPeriod = duration / (blinks * 2f);

        for (int i = 0; i < blinks; i++)
        {
            yield return LerpColor(bodyImage, bodyBaseColor, wrongFlashColor, halfPeriod);
            yield return LerpColor(bodyImage, wrongFlashColor, bodyBaseColor, halfPeriod);
        }

        bodyImage.color = bodyBaseColor;
        flashRoutine = null;
    }

    private static IEnumerator LerpColor(Image image, Color from, Color to, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            image.color = Color.Lerp(from, to, Mathf.Clamp01(elapsed / duration));

            yield return null;
        }

        image.color = to;
    }

    /// <summary>Percikan bintang keluar dari roket menandakan jawaban benar.</summary>
    public Coroutine PlayCorrectBurst()
    {
        return StartCoroutine(BurstRoutine());
    }

    private IEnumerator BurstRoutine()
    {
        RectTransform parent = Rect.parent as RectTransform;

        if (parent == null)
            yield break;

        Sprite dot = EnsureStarDotSprite();
        Material glowMaterial = EnsureAdditiveGlowMaterial();

        int count = Mathf.Max(1, burstStarCount);
        List<RectTransform> stars = new List<RectTransform>(count);
        List<Vector2> directions = new List<Vector2>(count);

        for (int i = 0; i < count; i++)
        {
            GameObject starObject = new GameObject("Rocket Star Spark", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            starObject.layer = gameObject.layer;

            RectTransform starRect = (RectTransform)starObject.transform;
            starRect.SetParent(parent, false);
            starRect.anchorMin = new Vector2(0.5f, 0.5f);
            starRect.anchorMax = new Vector2(0.5f, 0.5f);
            starRect.pivot = new Vector2(0.5f, 0.5f);
            starRect.sizeDelta = Vector2.one * burstStarSize;
            starRect.anchoredPosition = Rect.anchoredPosition;
            starRect.localScale = Vector3.one;
            starRect.SetAsLastSibling();

            Image starImage = starObject.GetComponent<Image>();
            starImage.sprite = dot;
            starImage.color = burstStarColor;
            starImage.raycastTarget = false;

            // Material additive glow DIBAGIKAN (satu instance dipakai
            // semua bintang & semua ledakan) -- kalau tiap bintang dibuat
            // Material sendiri-sendiri (new Material(shader)), instance
            // itu TIDAK PERNAH ikut ter-Destroy bareng GameObject-nya dan
            // jadi bocor memori tiap kali jawaban benar ditabrak.
            if (glowMaterial != null)
                starImage.material = glowMaterial;

            float angle = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.35f, 0.35f);

            stars.Add(starRect);
            directions.Add(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
        }

        // Paksa Canvas langsung menghitung ulang batch render supaya
        // bintang yang baru dibuat pasti tergambar mulai frame ini,
        // bukan menunggu siklus rebuild berikutnya.
        Canvas.ForceUpdateCanvases();

        Vector2 origin = Rect.anchoredPosition;
        float duration = Mathf.Max(0.05f, burstDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            float eased = 1f - (1f - t) * (1f - t);

            for (int i = 0; i < stars.Count; i++)
            {
                if (stars[i] == null)
                    continue;

                stars[i].anchoredPosition = origin + directions[i] * (burstRadius * eased);
                stars[i].localScale = Vector3.one * Mathf.Lerp(1f, 0.15f, t);

                Image starImage = stars[i].GetComponent<Image>();
                Color color = starImage.color;
                color.a = 1f - t;
                starImage.color = color;
            }

            yield return null;
        }

        foreach (RectTransform star in stars)
        {
            if (star != null)
                Destroy(star.gameObject);
        }
    }

    /// <summary>Sprite bulat solid (dibuat lewat kode) dipakai untuk percikan bintang.</summary>
    private static Sprite EnsureStarDotSprite()
    {
        if (starDotSprite != null)
            return starDotSprite;

        const int size = 32;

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

        starDotSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        starDotSprite.hideFlags = HideFlags.DontSave;

        return starDotSprite;
    }

    private static Material EnsureAdditiveGlowMaterial()
    {
        if (additiveGlowMaterial != null)
            return additiveGlowMaterial;

        Shader shader = Shader.Find("UI/Additive Glow");

        if (shader == null)
        {
            Debug.LogWarning(
                "TabrakMeteorRocket: shader 'UI/Additive Glow' tidak ditemukan -- percikan " +
                "bintang tetap muncul tapi memakai material UI default (tidak menyala)."
            );
            return null;
        }

        additiveGlowMaterial = new Material(shader) { hideFlags = HideFlags.DontSave };
        return additiveGlowMaterial;
    }
}
