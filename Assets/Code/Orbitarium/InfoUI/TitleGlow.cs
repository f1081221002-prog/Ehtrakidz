using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Efek cahaya di belakang nama objek yang melebar mengikuti panjang nama. Yang memanjang hanya lengkung cahaya
    /// di tengah, dengan tarikan yang naik dan turun perlahan; bintang dan lingkaran di kedua ujung tidak ikut tertarik.
    /// Nama yang lebih pendek dari acuan memakai lebar asli gambar.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class TitleGlow : BaseMeshEffect
    {
        [Tooltip("Lebar tulisan yang pas dengan gambar asli (\"Bumi\").")]
        [SerializeField] private float referenceTextWidth = 216f;
        [Tooltip("Bagian gambar yang boleh memanjang, dalam piksel dari kiri.")]
        [SerializeField] private float stretchFrom = 104f;
        [SerializeField] private float stretchTo = 262f;

        private const int Columns = 32;

        /// <summary>Tambahan lebar dari gambar asli.</summary>
        public float Extra { get; private set; }

        public void Fit(TMP_Text title)
        {
            title.ForceMeshUpdate(true);
            Extra = Mathf.Max(0f, title.textBounds.size.x - referenceTextWidth);
            graphic.SetVerticesDirty();
        }

        /// <summary>Letak sebuah titik gambar asli (piksel dari kiri) setelah dilebarkan, dihitung dari tengah.</summary>
        public float PositionOf(float x)
        {
            float t = Mathf.Clamp01((x - stretchFrom) / (stretchTo - stretchFrom));
            float eased = t - Mathf.Sin(t * 2f * Mathf.PI) / (2f * Mathf.PI);   // tarikan 0 di kedua batas, jadi tidak ada patahan
            return x - graphic.rectTransform.rect.width * 0.5f + Extra * (eased - 0.5f);
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || Extra <= 0f || vh.currentVertCount != 4) return;
            UIVertex min = default, max = default;
            vh.PopulateUIVertex(ref min, 0);   // kiri bawah
            vh.PopulateUIVertex(ref max, 2);   // kanan atas
            vh.Clear();

            // Unity memangkas tepi kosong gambar, jadi sudut kotaknya belum tentu sama dengan tepi gambar.
            var rect = graphic.rectTransform.rect;
            float first = min.position.x - rect.xMin, last = max.position.x - rect.xMin;
            for (int i = 0; i < Columns + 3; i++)
            {
                float x = i == 0 ? first : i == Columns + 2 ? last : Mathf.Lerp(stretchFrom, stretchTo, (i - 1f) / Columns);
                var v = min;
                v.position.x = rect.center.x + PositionOf(x);
                v.uv0.x = Mathf.Lerp(min.uv0.x, max.uv0.x, (x - first) / (last - first));
                vh.AddVert(v);
                v.position.y = max.position.y;
                v.uv0.y = max.uv0.y;
                vh.AddVert(v);
                if (i == 0) continue;
                int k = i * 2;
                vh.AddTriangle(k - 2, k - 1, k + 1);
                vh.AddTriangle(k - 2, k + 1, k);
            }
        }
    }
}
