using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Isi panel "Petunjuk TTS": dua blok teks soal (Mendatar & Menurun) di
/// dalam area scroll (Areafill).
///
/// HIERARKI (semua reference diisi MANUAL di Inspector):
/// Areafill (RectMask2D + ScrollRect = area yang terlihat)
/// -> Content (parent bersama)
///    -> Mendatar (container blok: heading + Group)
///       -> Group -> BG mendatar + isi_mendatar
///    -> Menurun  (container blok: heading + Group)
///       -> Group -> BG menurun + isi_menurun
///
/// ATURAN UKURAN (hanya PANJANG/TINGGI, lebar tidak pernah berubah):
/// - LEBAR BG dan kotak teks selalu tetap seperti desain awal, jadi
///   teks yang lebih lebar dari kotaknya turun ke baris berikutnya
///   (wrap) -- tidak pernah ada scroll kiri-kanan.
/// - Selama teks masih muat di tinggi asli kotak teksnya, semua ukuran
///   TETAP seperti desain awal.
/// - Kalau teks lebih tinggi dari kotak teks aslinya, kotak teks dan BG
///   ditinggikan dengan RASIO ASLI, lalu Content ikut meninggi sehingga
///   bisa di-scroll ATAS-BAWAH di dalam Areafill.
/// - Blok kedua tetap berada di bawah blok pertama dengan jarak asli.
/// </summary>
public class TtsPetunjukPanel : MonoBehaviour
{
    [Serializable]
    public class ClueBlock
    {
        [Tooltip("Container blok ('Mendatar'/'Menurun' yang berisi heading + Group).")]
        public RectTransform container;

        [Tooltip("Gambar judul blok (gambar 'Mendatar'/'Menurun').")]
        public RectTransform heading;

        [Tooltip("'Group 4' / 'Group 3' -- pembungkus BG + teks.")]
        public RectTransform group;

        [Tooltip("'BG mendatar' / 'BG menurun'.")]
        public RectTransform background;

        [Tooltip("'isi_mendatar' / 'isi_menurun'.")]
        public TMP_Text text;
    }

    private struct Box
    {
        public float left;
        public float top;
        public float width;
        public float height;
    }

    private sealed class BlockState
    {
        public Box container;
        public Box heading;
        public Box group;
        public Box background;
        public Box text;
    }

    [Header("AREA SCROLL")]
    [Tooltip("'Areafill' -- viewport (batas area yang terlihat). Harus punya RectMask2D dan ScrollRect.")]
    [SerializeField] private RectTransform areafill;

    [Tooltip("Parent bersama blok Mendatar & Menurun (child dari Areafill).")]
    [SerializeField] private RectTransform content;

    [SerializeField] private ScrollRect scrollRect;

    [Header("BLOK TEKS (urut dari atas ke bawah)")]
    [SerializeField] private ClueBlock mendatar;
    [SerializeField] private ClueBlock menurun;

    [Header("SCROLL")]
    [Tooltip("Kecepatan scroll mouse wheel.")]
    [Min(0f)]
    [SerializeField] private float scrollSensitivity = 40f;

    private BlockState[] states;
    private ClueBlock[] blocks;
    private float originalTopPadding;
    private float originalBlockGap;
    private bool captured;

    /// <summary>
    /// Menyusun ulang tinggi BG/teks sesuai panjang teks, mengatur
    /// scroll atas-bawah, dan mengembalikan posisi scroll ke atas.
    /// Panggil saat panel akan ditampilkan (dan boleh dipanggil ulang
    /// kapan pun teks berubah). Objek panel sebaiknya sudah aktif.
    /// </summary>
    public void Prepare()
    {
        Capture();
        ApplyLayout();
    }

    private void Capture()
    {
        if (captured)
            return;

        blocks = new[] { mendatar, menurun };
        states = new BlockState[blocks.Length];

        // Semua posisi/ukuran ditangkap dari kondisi desain awal SEBELUM
        // anchor/pivot apa pun diubah, lalu disimpan dalam ruang "kiri-atas"
        // (left/top diukur dari sudut kiri-atas parent-nya).
        for (int i = 0; i < blocks.Length; i++)
        {
            ClueBlock block = blocks[i];

            states[i] = new BlockState
            {
                container = BoxOf(block.container, content),
                heading = BoxOf(block.heading, block.container),
                group = BoxOf(block.group, block.container),
                background = BoxOf(block.background, block.group),
                text = BoxOf(block.text.rectTransform, block.group)
            };
        }

        originalTopPadding = states[0].container.top;
        originalBlockGap =
            states[1].container.top -
            (states[0].container.top + states[0].container.height);

        captured = true;
    }

    private void ApplyLayout()
    {
        float previousBottom = 0f;

        for (int i = 0; i < blocks.Length; i++)
        {
            ClueBlock block = blocks[i];
            BlockState state = states[i];

            // Lebar kotak teks TETAP (state.text.width): teks yang lebih
            // lebar turun ke baris berikutnya, jadi yang bertambah hanya tinggi.
            Vector2 preferred = MeasureText(block.text, state.text.width);

            float scaleY = state.text.height > 0.01f
                ? Mathf.Max(1f, preferred.y / state.text.height)
                : 1f;

            Box group = new()
            {
                left = state.group.left,
                top = state.group.top,
                width = state.group.width,
                height = state.group.height * scaleY
            };

            Box background = new()
            {
                left = state.background.left,
                top = state.background.top * scaleY,
                width = state.background.width,
                height = state.background.height * scaleY
            };

            Box text = new()
            {
                left = state.text.left,
                top = state.text.top * scaleY,
                width = state.text.width,
                height = state.text.height * scaleY
            };

            float containerHeight = Mathf.Max(
                state.container.height,
                group.top + group.height
            );

            float containerTop = i == 0
                ? state.container.top
                : previousBottom + originalBlockGap;

            SetTopLeft(
                block.container,
                state.container.left,
                containerTop,
                state.container.width,
                containerHeight
            );

            SetTopLeft(block.heading, state.heading);
            SetTopLeft(block.group, group);
            SetTopLeft(block.background, background);
            SetTopLeft(block.text.rectTransform, text);

            previousBottom = containerTop + containerHeight;
        }

        float viewportWidth = areafill.rect.width;
        float viewportHeight = areafill.rect.height;

        // Lebar Content SELALU sama dengan Areafill; hanya tingginya yang
        // bisa lebih besar dari Areafill.
        float contentHeight = Mathf.Max(viewportHeight, previousBottom + originalTopPadding);

        SetTopLeft(content, 0f, 0f, viewportWidth, contentHeight);

        scrollRect.content = content;
        scrollRect.viewport = areafill;
        scrollRect.horizontal = false;
        scrollRect.vertical = contentHeight > viewportHeight + 0.5f;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = scrollSensitivity;
        scrollRect.StopMovement();

        content.anchoredPosition = Vector2.zero;
    }

    private static Vector2 MeasureText(TMP_Text text, float width)
    {
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Overflow;
        text.horizontalAlignment = HorizontalAlignmentOptions.Left;
        text.verticalAlignment = VerticalAlignmentOptions.Top;
        text.ForceMeshUpdate();

        return text.GetPreferredValues(text.text, width, Mathf.Infinity);
    }

    /// <summary>
    /// Posisi/ukuran child dalam ruang "kiri-atas" parent-nya (left/top
    /// diukur ke kanan/ke bawah dari sudut kiri-atas parent), tidak
    /// peduli anchor/pivot yang dipakai child maupun parent.
    /// </summary>
    private static Box BoxOf(RectTransform child, RectTransform parent)
    {
        Rect parentRect = parent.rect;
        Rect childRect = child.rect;
        Vector3 localPosition = child.localPosition;

        return new Box
        {
            left = localPosition.x + childRect.xMin - parentRect.xMin,
            top = parentRect.yMax - (localPosition.y + childRect.yMax),
            width = childRect.width,
            height = childRect.height
        };
    }

    private static void SetTopLeft(RectTransform target, Box box)
    {
        SetTopLeft(target, box.left, box.top, box.width, box.height);
    }

    private static void SetTopLeft(
        RectTransform target,
        float left,
        float top,
        float width,
        float height)
    {
        target.anchorMin = new Vector2(0f, 1f);
        target.anchorMax = new Vector2(0f, 1f);
        target.pivot = new Vector2(0f, 1f);
        target.sizeDelta = new Vector2(width, height);
        target.anchoredPosition = new Vector2(left, -top);
    }
}
