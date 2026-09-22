using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Graphic UI custom yang menggambar GARIS MULUS dari serangkaian titik
/// (bukan Image bulat yang ditumpuk-tumpuk). Setiap titik punya alpha
/// sendiri yang di-interpolasi otomatis oleh GPU di sepanjang garis —
/// jadi bisa bikin gradient "lemah di kedua ujung, kuat di tengah" yang
/// beneran mulus, bukan tampilan dot-dot terpisah.
///
/// Titik-titik & alpha-nya di-set dari luar lewat SetPoints(), biasanya
/// dipanggil setiap frame oleh script yang menghitung jalur (mis.
/// DiamondBorderGlow). Semua titik HARUS dalam local space RectTransform
/// komponen ini sendiri (sama seperti anchoredPosition anak lain di
/// parent yang sama, kalau RectTransform ini anchoredPosition-nya (0,0)
/// dan tidak di-rotate/scale).
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class UIGradientLine : MaskableGraphic
{
    [Tooltip("Lebar garis dalam pixel.")]
    [SerializeField] private float thickness = 10f;

    public float Thickness
    {
        get => thickness;
        set
        {
            if (Mathf.Approximately(thickness, value))
                return;

            thickness = value;
            SetVerticesDirty();
        }
    }

    private readonly List<Vector2> points = new();
    private readonly List<float> pointAlphas = new();

    public override Texture mainTexture => s_WhiteTexture;

    /// <summary>
    /// Set ulang titik-titik garis. alphas[i] mengontrol seberapa terang
    /// titik ke-i (0 = tak terlihat, 1 = warna penuh sesuai `color`).
    /// Panjang alphas boleh lebih pendek dari points (sisanya dianggap 1).
    /// </summary>
    public void SetPoints(IReadOnlyList<Vector2> newPoints, IReadOnlyList<float> alphas)
    {
        points.Clear();
        pointAlphas.Clear();

        for (int i = 0; i < newPoints.Count; i++)
        {
            points.Add(newPoints[i]);
            pointAlphas.Add(
                alphas != null && i < alphas.Count
                    ? Mathf.Clamp01(alphas[i])
                    : 1f
            );
        }

        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        if (points.Count < 2)
            return;

        float halfThickness = Mathf.Max(0.01f, thickness) * 0.5f;

        for (int i = 0; i < points.Count; i++)
        {
            // Arah garis di titik ini = rata-rata arah segmen sebelum &
            // sesudahnya, supaya sambungan antar segmen tetap mulus
            // (tidak ada celah/lipatan tajam di titik belok).
            Vector2 dir;

            if (i == 0)
                dir = (points[1] - points[0]);
            else if (i == points.Count - 1)
                dir = (points[i] - points[i - 1]);
            else
                dir = (points[i + 1] - points[i - 1]);

            if (dir.sqrMagnitude < 0.0001f)
                dir = Vector2.right;

            dir.Normalize();

            Vector2 normal = new Vector2(-dir.y, dir.x) * halfThickness;

            Color32 c = color;
            c.a = (byte)Mathf.RoundToInt(c.a * pointAlphas[i]);

            UIVertex vTop = UIVertex.simpleVert;
            vTop.color = c;
            vTop.position = points[i] + normal;
            vTop.uv0 = Vector2.zero;

            UIVertex vBottom = UIVertex.simpleVert;
            vBottom.color = c;
            vBottom.position = points[i] - normal;
            vBottom.uv0 = Vector2.zero;

            vh.AddVert(vTop);
            vh.AddVert(vBottom);
        }

        for (int i = 0; i < points.Count - 1; i++)
        {
            int baseIndex = i * 2;

            vh.AddTriangle(baseIndex, baseIndex + 1, baseIndex + 2);
            vh.AddTriangle(baseIndex + 1, baseIndex + 3, baseIndex + 2);
        }
    }
}
