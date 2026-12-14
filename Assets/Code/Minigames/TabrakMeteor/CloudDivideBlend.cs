using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mereproduksi mode blend "Divide" (Bagi) Photoshop untuk semua Image
/// yang menjadi ANAK LANGSUNG GameObject ini (dipakai di "Group 2" --
/// awan1..awan8 pada Tabrak Meteor).
///
/// PASANG SCRIPT DI GAMEOBJECT "Group 2" (parent-nya awan-awan itu).
///
/// KENAPA PERLU INI:
/// PSD di-export dengan layer awan memakai blend mode Divide di Photoshop,
/// tapi PNG per-layer hasil export hanya berisi warna piksel layer itu
/// sendiri -- rumus "dibagi dengan warna di belakangnya" hilang. Diimpor
/// biasa ke UI Image (alpha blend), awan jadi terlihat flat/pekat, bukan
/// menyatu & menyala seperti aslinya di Photoshop.
///
/// CARA KERJA:
/// Setiap awan diberi Material sendiri memakai shader "UI/Divide Blend".
/// Tiap frame, posisi dunia rect awan itu dipetakan ke area yang persis
/// sama pada 'Backdrop Image' (mis. BG) -- shader lalu menghitung
/// hasil = backdrop / awan (rumus Divide Photoshop) dan mencampurnya balik
/// sesuai alpha awan, persis seperti blend mode + opacity layer di
/// Photoshop.
///
/// CATATAN: backdrop yang dipakai hanya SATU layer (Backdrop Image), bukan
/// tumpukan penuh semua layer PSD. Di area yang tidak tertumpuk sesama awan
/// (mayoritas gambar) hasilnya identik dengan Photoshop; di area kecil
/// tempat dua awan saling menumpuk, hasilnya bisa sedikit berbeda karena
/// Unity tidak merantai pembagian bertingkat seperti Photoshop.
/// </summary>
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Unity 7 siap: statis di sini aman/di-reset sendiri (lihat README)
public class CloudDivideBlend : MonoBehaviour
{
    [Tooltip("Image yang ada TEPAT DI BELAKANG awan-awan ini (mis. 'BG').")]
    [SerializeField] private Image backdropImage;

    [Tooltip("Shader 'UI/Divide Blend'. Kosongkan untuk memakai Shader.Find otomatis.")]
    [SerializeField] private Shader divideShader;

    private static Shader cachedShader;

    private readonly List<Image> targets = new List<Image>();
    private readonly Dictionary<Image, Material> materials = new Dictionary<Image, Material>();

    // Dipakai ulang tiap panggilan ComputeBackdropUvRect (lihat di bawah)
    // supaya tidak alokasi Vector3[4] baru 8x tiap frame (LateUpdate ->
    // RefreshAll -> 1x per awan) -- sampah kecil yang terus-menerus ini
    // bisa memicu GC berkala dan terasa seperti hentakan/stutter pada
    // gerakan (mis. parallax Group 2 yang seharusnya mulus).
    private readonly Vector3[] cornerBuffer = new Vector3[4];

    private void Awake()
    {
        BuildMaterials();
    }

    private void OnEnable()
    {
        RefreshAll();
    }

    private void LateUpdate()
    {
        // Dihitung ulang tiap frame (bukan sekali saja) supaya tetap benar
        // kalau nanti "Group 3"/awan digerakkan (mis. parallax) -- untuk
        // sejumlah kecil awan ini nyaris tanpa biaya performa.
        RefreshAll();
    }

    private void OnDestroy()
    {
        foreach (Material material in materials.Values)
        {
            if (material != null)
                Destroy(material);
        }
    }

    private void BuildMaterials()
    {
        targets.Clear();

        Shader shader = ResolveShader();

        if (shader == null)
        {
            Debug.LogError("CloudDivideBlend: shader 'UI/Divide Blend' tidak ditemukan.");
            return;
        }

        if (backdropImage == null)
        {
            Debug.LogError("CloudDivideBlend: Backdrop Image belum diisi.");
            return;
        }

        for (int i = 0; i < transform.childCount; i++)
        {
            Image image = transform.GetChild(i).GetComponent<Image>();

            if (image == null)
                continue;

            Material material = new Material(shader) { name = $"Divide ({image.name})" };
            image.material = material;
            materials[image] = material;
            targets.Add(image);
        }
    }

    private Shader ResolveShader()
    {
        if (divideShader != null)
            return divideShader;

        if (cachedShader == null)
            cachedShader = Shader.Find("UI/Divide Blend");

        return cachedShader;
    }

    private void RefreshAll()
    {
        if (backdropImage == null || backdropImage.sprite == null)
            return;

        RectTransform backdropRect = backdropImage.rectTransform;
        Sprite backdropSprite = backdropImage.sprite;
        Texture backdropTexture = backdropSprite.texture;

        foreach (Image image in targets)
        {
            if (image == null || !materials.TryGetValue(image, out Material material))
                continue;

            material.SetTexture("_BackdropTex", backdropTexture);
            material.SetVector(
                "_BackdropRect",
                ComputeBackdropUvRect((RectTransform)image.transform, backdropRect, backdropSprite, cornerBuffer)
            );
        }
    }

    /// <summary>
    /// UV rect pada tekstur backdrop yang persis berada di belakang 'target'
    /// secara visual, dihitung dari posisi dunia (bukan koordinat tetap) --
    /// supaya tetap benar walau target/backdrop berpindah atau berbeda
    /// skala. Ikut memperhitungkan sub-rect sprite backdrop di dalam
    /// teksturnya (aman walau backdrop dikemas di Sprite Atlas, selama
    /// tidak dikemas dengan rotasi).
    /// </summary>
    private static Vector4 ComputeBackdropUvRect(RectTransform target, RectTransform backdrop, Sprite backdropSprite, Vector3[] corners)
    {
        target.GetWorldCorners(corners); // 0 = kiri-bawah, 2 = kanan-atas

        Vector3 bottomLeft = backdrop.InverseTransformPoint(corners[0]);
        Vector3 topRight = backdrop.InverseTransformPoint(corners[2]);

        Rect rect = backdrop.rect;

        float localUMin = Mathf.InverseLerp(rect.xMin, rect.xMax, bottomLeft.x);
        float localVMin = Mathf.InverseLerp(rect.yMin, rect.yMax, bottomLeft.y);
        float localUMax = Mathf.InverseLerp(rect.xMin, rect.xMax, topRight.x);
        float localVMax = Mathf.InverseLerp(rect.yMin, rect.yMax, topRight.y);

        Rect spritePixelRect = backdropSprite.rect;
        Texture spriteTexture = backdropSprite.texture;

        float texUMin = spritePixelRect.xMin / spriteTexture.width;
        float texVMin = spritePixelRect.yMin / spriteTexture.height;
        float texUMax = spritePixelRect.xMax / spriteTexture.width;
        float texVMax = spritePixelRect.yMax / spriteTexture.height;

        return new Vector4(
            Mathf.LerpUnclamped(texUMin, texUMax, localUMin),
            Mathf.LerpUnclamped(texVMin, texVMax, localVMin),
            Mathf.LerpUnclamped(texUMin, texUMax, localUMax),
            Mathf.LerpUnclamped(texVMin, texVMax, localVMax)
        );
    }
}
