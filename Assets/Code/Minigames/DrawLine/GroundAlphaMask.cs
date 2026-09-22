using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Membaca kanal alpha PNG "Batas Tanah" untuk dipakai sebagai batas
/// tabrakan Ufo pada minigame Draw Line -- piksel dengan alpha BUKAN 0
/// dianggap tanah/tembok padat, piksel alpha 0 dianggap area terbuka
/// (langit/rongga) tempat Ufo boleh melayang atau lubang hitam boleh
/// muncul.
///
/// PASANG SCRIPT DI GAMEOBJECT YANG PUNYA Image "Batas Tanah". Texture
/// sprite-nya WAJIB "Read/Write Enabled" di Import Settings (sudah
/// diaktifkan manual di .meta), kalau tidak GetPixels32() akan melempar
/// exception saat Awake.
///
/// Semua titik yang diterima/dikembalikan method di sini memakai
/// "ruang lokal" RectTransform ini sendiri (sama seperti anchoredPosition
/// relatif ke pivot/rect, BUKAN posisi layar).
/// </summary>
[RequireComponent(typeof(Image))]
public class GroundAlphaMask : MonoBehaviour
{
    private Image image;
    private Texture2D texture;
    private Rect spriteRect;
    // Hanya menyimpan "apakah alpha != 0" per piksel (1 byte), bukan Color32[]
    // penuh (4 byte/piksel) -- IsGround() memang cuma butuh info itu.
    private bool[] solid;
    private int textureWidth;
    private int textureHeight;
    private bool ready;

    public RectTransform Rect => (RectTransform)transform;

    private void Awake()
    {
        image = GetComponent<Image>();

        if (image == null || image.sprite == null || image.sprite.texture == null)
        {
            Debug.LogError("GroundAlphaMask: Image/Sprite/Texture tidak lengkap.");
            return;
        }

        texture = image.sprite.texture;
        spriteRect = image.sprite.rect;

        if (!texture.isReadable)
        {
            Debug.LogError(
                "GroundAlphaMask: Texture '" + texture.name + "' tidak Read/Write " +
                "Enabled -- aktifkan di Import Settings supaya alpha bisa dibaca saat runtime."
            );
            return;
        }

        textureWidth = texture.width;
        textureHeight = texture.height;

        int count = textureWidth * textureHeight;
        solid = new bool[count];

        Unity.Collections.NativeArray<Color32> raw = default;

        // Untuk format RGBA32, baca langsung dari memori tekstur (tanpa salinan
        // Color32[] sebesar ~6 MB). Format lain memakai GetPixels32() seperti semula.
        if (texture.format == TextureFormat.RGBA32)
            raw = texture.GetRawTextureData<Color32>();

        if (raw.IsCreated && raw.Length >= count)
        {
            for (int i = 0; i < count; i++)
                solid[i] = raw[i].a != 0;
        }
        else
        {
            Color32[] pixels = texture.GetPixels32();

            for (int i = 0; i < count; i++)
                solid[i] = pixels[i].a != 0;
        }

        ready = true;
    }

    /// <summary>True kalau titik (ruang lokal RectTransform ini) berada pada piksel alpha != 0 (tanah/tembok padat).</summary>
    public bool IsGround(Vector2 localPoint)
    {
        if (!ready)
            return false;

        Rect localRect = Rect.rect;

        float u = Mathf.InverseLerp(localRect.xMin, localRect.xMax, localPoint.x);
        float v = Mathf.InverseLerp(localRect.yMin, localRect.yMax, localPoint.y);

        if (u < 0f || u > 1f || v < 0f || v > 1f)
            return false;

        int px = Mathf.Clamp(Mathf.FloorToInt(spriteRect.x + u * spriteRect.width), 0, textureWidth - 1);
        int py = Mathf.Clamp(Mathf.FloorToInt(spriteRect.y + v * spriteRect.height), 0, textureHeight - 1);

        return solid[py * textureWidth + px];
    }

    /// <summary>True kalau titik ada DI DALAM area gambar ini DAN alpha-nya 0 (area terbuka, bukan di luar gambar sama sekali).</summary>
    public bool IsOpenInsideImage(Vector2 localPoint)
    {
        return ready && Rect.rect.Contains(localPoint) && !IsGround(localPoint);
    }
}
