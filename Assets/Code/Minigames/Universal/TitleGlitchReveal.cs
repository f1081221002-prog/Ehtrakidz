using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Efek muncul "pecah lalu tersusun" untuk judul hasil (Selamat! / Kamu
/// Gagal), mengikuti referensi video 4.mp4 (Challenge Completed):
///
///   1. Kata bayangan transparan menghantam dari sangat besar ke ukuran
///      biasa, dengan pita samar di belakang judul.
///   2. Judul dipecah jadi blok piksel memanjang yang bergeser, meleleh ke
///      samping, terpisah warna RGB dan diwarnai merah muda / putih menyala
///      (shader "UI/Title Glitch Reveal"), lalu blok-bloknya tampil
///      bertahap sampai tulisan utuh.
///   3. Bloom + kilau lensa putih-merah menyala di puncak glitch, lalu
///      memudar; bintang kilau muncul di bawah judul.
///
/// Komponen ini dipasang oleh SkorAnimationController (opsi "Glitch Reveal"
/// pada target Challenge Completed). Judul harus berupa Image dengan sprite.
/// Semua objek efek dibuat lewat kode dan dihapus saat selesai; judul asli
/// hanya disembunyikan selama efek berjalan.
/// </summary>
public class TitleGlitchReveal : MonoBehaviour
{
    private const float TotalDuration = 0.85f;
    private const float StepsPerSecond = 30f;

    private Shader glitchShader;
    private Shader additiveShader;

    private readonly List<GameObject> liveObjects = new List<GameObject>();
    private readonly List<Material> liveMaterials = new List<Material>();
    private Graphic hiddenGraphic;

    private static Sprite LoadFx(string name)
    {
        return Resources.Load<Sprite>("PilganFx/" + name);
    }

    /// <summary>True bila target adalah Image ber-sprite dan shader glitch tersedia.</summary>
    public bool CanPlay(RectTransform target)
    {
        if (target == null)
            return false;

        Image image = target.GetComponent<Image>();

        if (image == null || image.sprite == null || image.sprite.texture == null)
            return false;

        if (glitchShader == null)
            glitchShader = Shader.Find("UI/Title Glitch Reveal");

        return glitchShader != null;
    }

    private void OnDisable()
    {
        Cancel();
    }

    /// <summary>Hentikan efek: hapus semua objek efek dan tampilkan lagi judul aslinya.</summary>
    public void Cancel()
    {
        foreach (GameObject go in liveObjects)
        {
            if (go != null)
                Destroy(go);
        }

        liveObjects.Clear();

        foreach (Material material in liveMaterials)
        {
            if (material != null)
                Destroy(material);
        }

        liveMaterials.Clear();

        if (hiddenGraphic != null)
        {
            hiddenGraphic.enabled = true;
            hiddenGraphic = null;
        }
    }

    // ================================================================
    // PLAY
    // ================================================================

    public IEnumerator Play(RectTransform target, Color tint, Color hot, Color ghostTint)
    {
        if (!CanPlay(target))
            yield break;

        Cancel();

        Image image = target.GetComponent<Image>();
        Sprite sprite = image.sprite;
        Texture2D texture = sprite.texture;
        Rect tr = sprite.textureRect;

        Vector4 baseUv = new Vector4(
            tr.x / texture.width,
            tr.y / texture.height,
            tr.width / texture.width,
            tr.height / texture.height
        );

        Vector2 size = target.rect.size;
        RectTransform parent = (RectTransform)target.parent;
        int targetIndex = target.GetSiblingIndex();

        Sprite glowSprite = LoadFx("fx_glow");
        Sprite flareSprite = LoadFx("fx_flare");
        Sprite starSprite = LoadFx("fx_star");

        if (additiveShader == null)
            additiveShader = Shader.Find("UI/Additive Glow");

        // ---------- lapisan belakang: pita + kata bayangan ----------
        RectTransform back = CreateRoot("Title Glitch Back", parent, target, targetIndex);

        RectTransform band = CreateImage("Band", back, null, new Color(1f, 1f, 1f, 0f),
            new Vector2(size.x * 5f, size.y * 1.35f), false);

        RectTransform ghostMain = CreateRaw("Ghost", back, texture, baseUv, size, Vector2.zero);
        RectTransform ghostLeft = CreateRaw("Ghost Left", back, texture, baseUv, size, Vector2.zero);
        RectTransform ghostRight = CreateRaw("Ghost Right", back, texture, baseUv, size, Vector2.zero);

        // ---------- overlay glitch (anak judul, lebih besar dari sprite) ----------
        Vector2 overlaySize = new Vector2(size.x * 2f, size.y * 1.8f);
        Rect uvRect = new Rect(
            baseUv.x - baseUv.z * 0.5f,
            baseUv.y - baseUv.w * 0.4f,
            baseUv.z * 2f,
            baseUv.w * 1.8f
        );

        GameObject overlayObject = new GameObject("Title Glitch Overlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        overlayObject.layer = target.gameObject.layer;
        liveObjects.Add(overlayObject);

        RectTransform overlay = (RectTransform)overlayObject.transform;
        overlay.SetParent(target, false);
        overlay.anchorMin = overlay.anchorMax = new Vector2(0.5f, 0.5f);
        overlay.pivot = new Vector2(0.5f, 0.5f);
        overlay.anchoredPosition = Vector2.zero;
        overlay.sizeDelta = overlaySize;

        RawImage overlayRaw = overlayObject.GetComponent<RawImage>();
        overlayRaw.texture = texture;
        overlayRaw.uvRect = uvRect;
        overlayRaw.raycastTarget = false;

        Material glitchMaterial = new Material(glitchShader);
        glitchMaterial.hideFlags = HideFlags.DontSave;
        glitchMaterial.SetVector("_Base", baseUv);
        glitchMaterial.SetVector("_Pad", new Vector4(uvRect.x, uvRect.y, uvRect.width, uvRect.height));
        glitchMaterial.SetVector("_Blocks", new Vector4(22f, 14f, 0f, 0f));
        glitchMaterial.SetColor("_GlitchTint", tint);
        glitchMaterial.SetColor("_GlitchHot", hot);
        glitchMaterial.SetFloat("_Reveal", 0f);
        glitchMaterial.SetFloat("_Glitch", 0f);
        overlayRaw.material = glitchMaterial;
        liveMaterials.Add(glitchMaterial);

        // ---------- lapisan depan: bloom, kilau lensa, bintang ----------
        RectTransform front = CreateRoot("Title Glitch Front", parent, target, targetIndex + 2);

        RectTransform glowRed = glowSprite != null
            ? CreateImage("Glow Red", front, glowSprite, new Color(tint.r, tint.g, tint.b, 0f), new Vector2(size.x * 1.7f, size.y * 3.2f), true)
            : null;

        RectTransform glowWhite = glowSprite != null
            ? CreateImage("Glow White", front, glowSprite, new Color(hot.r, hot.g, hot.b, 0f), new Vector2(size.x * 0.9f, size.y * 1.6f), true)
            : null;

        RectTransform flare = flareSprite != null
            ? CreateImage("Flare", front, flareSprite, new Color(hot.r, hot.g, hot.b, 0f), new Vector2(size.x * 2.6f, size.y * 2.4f), true)
            : null;

        RectTransform star = starSprite != null
            ? CreateImage("Star", front, starSprite, new Color(1f, 1f, 1f, 0f), Vector2.one * Mathf.Max(90f, size.y * 0.75f), true)
            : null;

        if (star != null)
            star.anchoredPosition = new Vector2(-size.x * 0.05f, -size.y * 0.62f);

        // Judul asli disembunyikan selama efek (overlay menggantikannya).
        hiddenGraphic = image;
        image.enabled = false;

        float seed = Random.value * 100f;
        float t = 0f;

        while (t < TotalDuration)
        {
            t += Time.unscaledDeltaTime;
            float tt = Mathf.Min(t, TotalDuration);

            float glitch = Ramp(tt, 0.07f, 0.17f) * (1f - Ramp(tt, 0.42f, 0.74f));
            float reveal = Ramp(tt, 0.10f, 0.62f);
            float step = Mathf.Floor(tt * StepsPerSecond) + seed;

            glitchMaterial.SetFloat("_Glitch", glitch);
            glitchMaterial.SetFloat("_Reveal", reveal);
            glitchMaterial.SetFloat("_Step", step);

            // ----- pita samar -----
            SetAlpha(band, Color.white, 0.09f * Ramp(tt, 0f, 0.08f) * (1f - Ramp(tt, 0.5f, 0.85f)));

            // ----- kata bayangan menghantam dari besar -----
            float slam = EaseOutCubic(Mathf.Clamp01(tt / 0.13f));
            float ghostScale = Mathf.Lerp(3.2f, 1f, slam) * Mathf.Lerp(1f, 1.06f, Mathf.Clamp01(tt / TotalDuration));
            float ghostAlpha = Ramp(tt, 0f, 0.05f) * 0.32f * (1f - Ramp(tt, 0.45f, 0.85f));

            ghostMain.localScale = Vector3.one * ghostScale;
            ghostLeft.localScale = ghostRight.localScale = Vector3.one * Mathf.Lerp(3.2f, 1f, slam);
            ghostLeft.anchoredPosition = new Vector2(-size.x * 1.06f * Mathf.Lerp(1.6f, 1f, slam), 0f);
            ghostRight.anchoredPosition = new Vector2(size.x * 1.06f * Mathf.Lerp(1.6f, 1f, slam), 0f);

            SetRawAlpha(ghostMain, ghostTint, ghostAlpha);
            SetRawAlpha(ghostLeft, ghostTint, ghostAlpha * 0.55f);
            SetRawAlpha(ghostRight, ghostTint, ghostAlpha * 0.55f);

            // ----- bloom & kilau lensa -----
            float bloom = Ramp(tt, 0.10f, 0.38f) * (1f - Ramp(tt, 0.42f, 0.86f));
            float flash = Ramp(tt, 0.22f, 0.40f) * (1f - Ramp(tt, 0.44f, 0.70f));

            if (glowRed != null)
            {
                SetAlpha(glowRed, tint, 0.8f * bloom);
                glowRed.localScale = Vector3.one * Mathf.Lerp(0.85f, 1.15f, Ramp(tt, 0.1f, 0.5f));
            }

            if (glowWhite != null)
                SetAlpha(glowWhite, hot, 1f * bloom * bloom);

            if (flare != null)
            {
                SetAlpha(flare, hot, 0.95f * flash);
                flare.localScale = new Vector3(Mathf.Lerp(0.7f, 1.15f, Ramp(tt, 0.2f, 0.5f)), 1f, 1f);
            }

            if (star != null)
            {
                float starAlpha = Ramp(tt, 0.42f, 0.55f) * (1f - Ramp(tt, 0.68f, TotalDuration));
                SetAlpha(star, Color.white, starAlpha);
                star.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.05f, Ramp(tt, 0.42f, 0.6f));
                star.localRotation = Quaternion.Euler(0f, 0f, tt * 60f);
            }

            yield return null;
        }

        Cancel();
    }

    // ================================================================
    // HELPER
    // ================================================================

    private static float Ramp(float t, float a, float b)
    {
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));
    }

    private static float EaseOutCubic(float t)
    {
        t -= 1f;
        return t * t * t + 1f;
    }

    private static void SetAlpha(RectTransform rect, Color color, float alpha)
    {
        rect.GetComponent<Image>().color = new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha));
    }

    private static void SetRawAlpha(RectTransform rect, Color color, float alpha)
    {
        rect.GetComponent<RawImage>().color = new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha));
    }

    /// <summary>Root efek: salinan posisi/ukuran judul, disisipkan pada urutan sibling tertentu.</summary>
    private RectTransform CreateRoot(string name, RectTransform parent, RectTransform like, int siblingIndex)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = like.gameObject.layer;
        liveObjects.Add(go);

        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = like.anchorMin;
        rect.anchorMax = like.anchorMax;
        rect.pivot = like.pivot;
        rect.anchoredPosition = like.anchoredPosition;
        rect.sizeDelta = like.sizeDelta;
        rect.localScale = like.localScale;
        rect.localRotation = like.localRotation;
        rect.SetSiblingIndex(Mathf.Clamp(siblingIndex, 0, parent.childCount - 1));
        return rect;
    }

    private RectTransform CreateImage(string name, RectTransform parent, Sprite sprite, Color color, Vector2 size, bool additive)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.layer = parent.gameObject.layer;

        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;

        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;

        if (additive && additiveShader != null)
        {
            Material material = new Material(additiveShader);
            material.hideFlags = HideFlags.DontSave;
            image.material = material;
            liveMaterials.Add(material);
        }

        return rect;
    }

    private RectTransform CreateRaw(string name, RectTransform parent, Texture texture, Vector4 baseUv, Vector2 size, Vector2 position)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        go.layer = parent.gameObject.layer;

        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        RawImage raw = go.GetComponent<RawImage>();
        raw.texture = texture;
        raw.uvRect = new Rect(baseUv.x, baseUv.y, baseUv.z, baseUv.w);
        raw.color = new Color(1f, 1f, 1f, 0f);
        raw.raycastTarget = false;
        return rect;
    }
}
