using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ethrakidz.Live2D
{
    /// <summary>
    /// Satu layer rig. Menempel di GameObject yang punya Image, lalu mengganti quad 4-titik milik Image
    /// dengan grid mesh yang titik-titiknya digeser oleh fungsi <see cref="deform"/> (dipasang oleh Live2DRig).
    /// Ini yang membuat gerakan "melengkung" seperti warp deformer Live2D, bukan sekadar geser/putar sprite.
    ///
    /// Asumsi: semua parent antara part dan RIG memiliki scale 1 dan tanpa rotasi, sehingga
    /// 1 unit lokal = 1 piksel gambar asli.
    /// </summary>
    [RequireComponent(typeof(Image))]
    [AddComponentMenu("Ethrakidz/Live2D/Part")]
    public class Live2DPart : BaseMeshEffect
    {
        [Tooltip("Ukuran sel grid (piksel gambar asli). Makin kecil = warp lebih halus tapi lebih berat.")]
        public float cellSize = 48f;

        /// <summary>Posisi pusat part di character space (y ke bawah). Diisi Live2DRig.</summary>
        [NonSerialized] public Vector2 centerChar;
        /// <summary>Fungsi deformasi character-space -> character-space. Null = tidak ada deformasi.</summary>
        [NonSerialized] public Func<Vector2, Vector2> deform;
        /// <summary>Bit parameter (1 &lt;&lt; (int)L2D) yang mempengaruhi part ini.</summary>
        [NonSerialized] public ulong depMask;
        [NonSerialized] public bool bound;

        static readonly List<UIVertex> s_Stream = new List<UIVertex>(6);

        public void MarkDirty()
        {
            if (graphic != null) graphic.SetVerticesDirty();
        }

        /// <summary>Opasitas part tanpa membangun ulang mesh (CanvasRenderer alpha).</summary>
        public void SetAlpha(float a)
        {
            if (graphic == null) return;
            var cr = graphic.canvasRenderer;
            if (cr != null) cr.SetAlpha(Mathf.Clamp01(a));
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            MarkDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || !bound || deform == null) return;

            // Baca quad asli Image (6 vertex = 2 segitiga) untuk mendapatkan rect & UV yang sudah memperhitungkan padding.
            s_Stream.Clear();
            vh.GetUIVertexStream(s_Stream);
            if (s_Stream.Count != 6) return;

            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < 6; i++)
            {
                Vector3 pp = s_Stream[i].position;
                if (pp.x < min.x) min.x = pp.x;
                if (pp.y < min.y) min.y = pp.y;
                if (pp.x > max.x) max.x = pp.x;
                if (pp.y > max.y) max.y = pp.y;
            }

            Vector2 uvMin = default, uvMax = default;
            for (int i = 0; i < 6; i++)
            {
                Vector3 pp = s_Stream[i].position;
                if (Mathf.Approximately(pp.x, min.x) && Mathf.Approximately(pp.y, min.y)) uvMin = s_Stream[i].uv0;
                if (Mathf.Approximately(pp.x, max.x) && Mathf.Approximately(pp.y, max.y)) uvMax = s_Stream[i].uv0;
            }
            Color32 color = s_Stream[0].color;

            float w = max.x - min.x, h = max.y - min.y;
            int cols = Mathf.Clamp(Mathf.CeilToInt(w / Mathf.Max(4f, cellSize)), 1, 64);
            int rows = Mathf.Clamp(Mathf.CeilToInt(h / Mathf.Max(4f, cellSize)), 1, 96);

            vh.Clear();
            for (int j = 0; j <= rows; j++)
            {
                float fy = (float)j / rows;
                float ly = Mathf.Lerp(min.y, max.y, fy);
                for (int i = 0; i <= cols; i++)
                {
                    float fx = (float)i / cols;
                    float lx = Mathf.Lerp(min.x, max.x, fx);

                    // local (y ke atas) -> character space (y ke bawah)
                    Vector2 c = new Vector2(centerChar.x + lx, centerChar.y - ly);
                    c = deform(c);
                    Vector3 pos = new Vector3(c.x - centerChar.x, -(c.y - centerChar.y), 0f);

                    vh.AddVert(pos, color, new Vector2(Mathf.Lerp(uvMin.x, uvMax.x, fx), Mathf.Lerp(uvMin.y, uvMax.y, fy)));
                }
            }

            int stride = cols + 1;
            for (int j = 0; j < rows; j++)
            {
                for (int i = 0; i < cols; i++)
                {
                    int a = j * stride + i;
                    int b = a + 1;
                    int c2 = a + stride;
                    int d = c2 + 1;
                    vh.AddTriangle(a, c2, d);
                    vh.AddTriangle(a, d, b);
                }
            }
        }
    }
}
