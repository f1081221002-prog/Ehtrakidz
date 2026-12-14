using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ethrakidz.Live2D
{
    /// <summary>
    /// Air mata untuk emosi sedih: mata berkaca-kaca (kilau basah di kelopak bawah) + tetes yang menggenang di sudut luar mata
    /// lalu meluncur di pipi, berulang. Digambar sebagai lapisan UI di atas RawImage karakter (tanpa aset; tekstur dibuat lewat kode),
    /// posisinya mengikuti kotak mata model tiap frame. Dibuat otomatis oleh Live2DCubismView; kadarnya dari Live2DEmotionPreset.tears.
    /// </summary>
    [AddComponentMenu("")]
    [RequireComponent(typeof(CanvasRenderer))]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Unity 7 siap: statis di sini aman/di-reset sendiri (lihat README)
    public class Live2DTears : MaskableGraphic
    {
        /// <summary>Satu keping gambar: kotak di ruang uv RenderTexture karakter (0..1, y ke atas), kotak di atlas, warna.</summary>
        public struct Quad { public Rect uv; public Rect tex; public Color color; }

        [Tooltip("Lama satu siklus tetes (detik).")] public float cycle = 3.4f;
        [Tooltip("Ukuran tetes relatif lebar mata.")] public float dropSize = 0.30f;
        [Tooltip("Jarak jatuh tetes relatif lebar mata.")] public float fallDistance = 1.25f;
        [Tooltip("Kekuatan kilau basah di kelopak bawah (0 = mati).")] [Range(0f, 1f)] public float wetness = 0.5f;

        readonly List<Quad> quads = new List<Quad>();
        public IReadOnlyList<Quad> Quads => quads;
        /// <summary>uvRect RawImage karakter (lebar negatif = tampilan dicerminkan).</summary>
        public Rect sourceUv = new Rect(0f, 0f, 1f, 1f);
        float clock;

        // ---- emosi kikuk: tetes keringat di pelipis (digambar di atas rambut, gaya komik) + rona pipi. Diisi Live2DCubismView tiap frame.
        /// <summary>Kadar tetes keringat (0..1) dan rona pipi (0..1).</summary>
        [System.NonSerialized] public float sweat, blush;
        /// <summary>Sisi tetes: -1 kiri layar, +1 kanan layar, 0 = otomatis (sisi wajah yang lebih lebar; wajah lurus = kanan, berlawanan arah lirikan).</summary>
        [System.NonSerialized] public float sweatSide;
        /// <summary>Geseran tetes (satuan lebar mata; x menjauhi wajah, y ke atas) dan pengali ukurannya.</summary>
        [System.NonSerialized] public Vector2 sweatOffset;
        [System.NonSerialized] public float sweatSize = 1f;

        static readonly Rect TexDrop = new Rect(1f / 128f, 1f / 96f, 62f / 128f, 94f / 96f);
        static readonly Rect TexGlow = new Rect(65f / 128f, 1f / 96f, 62f / 128f, 94f / 96f);
        static Texture2D atlas;
        public static Texture2D Atlas { get { if (atlas == null) atlas = BuildAtlas(); return atlas; } }
        public override Texture mainTexture => Atlas;

        protected override void Awake() { base.Awake(); raycastTarget = false; }

        /// <summary>
        /// Susun keping air mata frame ini. <paramref name="eyes"/> = kotak mata di ruang uv RenderTexture; <paramref name="aspect"/> = lebar/tinggi RT
        /// (agar tetes tidak gepeng). amount 0 = tidak ada yang digambar.
        /// </summary>
        public void Tick(float dt, float amount, Rect eyeA, Rect eyeB, bool hasA, bool hasB, float aspect)
        {
            bool had = quads.Count > 0;
            quads.Clear();
            if ((amount > 0.01f || sweat > 0.01f || blush > 0.01f) && (hasA || hasB))
            {
                clock += dt;
                Emote(eyeA, eyeB, hasA, hasB, aspect);
                if (amount <= 0.01f) hasA = hasB = false;
                float mid = hasA && hasB ? 0.5f * (eyeA.center.x + eyeB.center.x) : (hasA ? eyeA.center.x + 1f : eyeB.center.x - 1f);
                if (hasA) Eye(eyeA, eyeA.center.x < mid ? -1f : 1f, 0f, amount, aspect);
                if (hasB) Eye(eyeB, eyeB.center.x < mid ? -1f : 1f, 0.47f, amount, aspect);
            }
            if (had || quads.Count > 0) SetVerticesDirty();
        }

        void Eye(Rect box, float outer, float phase, float amount, float aspect)
        {
            float w = box.width, cx = box.center.x, yb = box.yMin, hEye = box.height;
            // 1) berkaca-kaca: pita terang lembut di sepanjang kelopak bawah (menimpa bagian bawah iris & putih mata)
            if (wetness > 0f)
            {
                float shimmer = 0.85f + 0.15f * Mathf.Sin(clock * 2.3f + phase * 9f);
                Add(new Vector2(cx, yb + hEye * 0.07f), new Vector2(w * 0.78f, hEye * 0.24f), TexGlow, new Color(0.90f, 0.96f, 1f, wetness * amount * shimmer));
                // kilau kecil di sudut dalam
                Add(new Vector2(cx - outer * w * 0.20f, yb + hEye * 0.26f), new Vector2(w * 0.14f, w * 0.14f * aspect), TexGlow, new Color(1f, 1f, 1f, 0.9f * amount * shimmer));
            }
            // 2) tetes: tumbuh di sudut luar kelopak bawah -> menggantung -> meluncur di pipi sambil memudar
            float p = Mathf.Repeat(clock / Mathf.Max(0.5f, cycle) + phase, 1f);
            float grow = Smooth(Mathf.Clamp01(p / 0.42f));
            float f = Mathf.Clamp01((p - 0.58f) / 0.42f);
            float fall = f * f * (0.55f + 0.45f * f);                       // lambat dulu, lalu makin cepat
            float dw = w * dropSize * (0.40f + 0.60f * grow);
            float dh = dw * 1.5f * aspect * (1f + 0.22f * f);
            float wob = (1f - f) * 0.04f * Mathf.Sin(clock * 5.1f + phase * 7f) * dw;
            float x = cx + outer * w * (0.27f + 0.05f * fall);
            float top = yb + hEye * 0.10f - fall * w * fallDistance * aspect;
            float a = amount * (1f - Smooth(Mathf.Clamp01((f - 0.62f) / 0.38f)));
            // jejak basah dari kelopak ke tetes
            float lid = yb + hEye * 0.10f, trail = lid - (top - dh * 0.35f);
            if (trail > 0f) Add(new Vector2(x, lid - trail * 0.5f), new Vector2(dw * 0.42f, trail * 1.15f), TexGlow, new Color(0.72f, 0.88f, 1f, 0.55f * a));
            Add(new Vector2(x + wob, top - dh * 0.5f), new Vector2(dw, dh), TexDrop, new Color(1f, 1f, 1f, a));
        }

        /// <summary>Rona pipi di bawah tiap mata + satu tetes keringat besar di pelipis yang muncul, meluncur pelan, lalu memudar (berulang).</summary>
        void Emote(Rect eyeA, Rect eyeB, bool hasA, bool hasB, float aspect)
        {
            if (!hasA) eyeA = eyeB; if (!hasB) eyeB = eyeA;
            Rect L = eyeA.center.x <= eyeB.center.x ? eyeA : eyeB, R = eyeA.center.x <= eyeB.center.x ? eyeB : eyeA;
            float W = Mathf.Max(L.width, R.width);
            if (blush > 0.01f)
            {
                // mata sisi jauh (wajah 3/4) lebih sempit -> ronanya ikut kecil dan digeser ke tengah wajah agar tidak keluar dari pipi
                for (int k = 0; k < 2; k++)
                {
                    Rect e = k == 0 ? L : R; float w = e.width, sgn = k == 0 ? 1f : -1f, far = Mathf.Clamp01((W - w) / Mathf.Max(1e-6f, W) * 3f);
                    Add(new Vector2(e.center.x + sgn * w * 0.22f * far, e.yMin - W * 0.30f * aspect), new Vector2(w * 0.95f, W * 0.42f * aspect), TexGlow, new Color(1f, 0.38f, 0.42f, 0.34f * blush * (1f - 0.35f * far)));
                }
            }
            if (sweat > 0.01f)
            {
                float s = Mathf.Abs(sweatSide) > 0.5f ? Mathf.Sign(sweatSide) : (L.width > R.width * 1.15f ? -1f : 1f);
                Rect e = s < 0f ? L : R;
                float p = Mathf.Repeat(clock / Mathf.Max(0.5f, cycle), 1f);
                float pop = Mathf.Clamp01(p / 0.10f); float sc = pop < 1f ? Smooth(pop) * (1f + 0.25f * Mathf.Sin(pop * Mathf.PI)) : 1f;
                float slide = Smooth(Mathf.Clamp01((p - 0.10f) / 0.76f));
                float a = sweat * (1f - Smooth(Mathf.Clamp01((p - 0.86f) / 0.14f)));
                float dw = W * 0.42f * sweatSize * sc, dh = dw * 1.5f * aspect;
                float x = (s < 0f ? e.xMin : e.xMax) + s * W * (0.12f + sweatOffset.x);
                float y = e.yMax + W * aspect * (0.78f + sweatOffset.y - 0.42f * slide);
                Add(new Vector2(x, y), new Vector2(dw, dh), TexDrop, new Color(1f, 1f, 1f, a));
            }
        }

        void Add(Vector2 center, Vector2 size, Rect tex, Color c)
        {
            if (c.a <= 0.003f) return;
            quads.Add(new Quad { uv = new Rect(center - size * 0.5f, size), tex = tex, color = c });
        }

        static float Smooth(float t) { return t * t * (3f - 2f * t); }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (quads.Count == 0 || Mathf.Abs(sourceUv.width) < 1e-5f || Mathf.Abs(sourceUv.height) < 1e-5f) return;
            Rect r = rectTransform.rect;
            for (int i = 0; i < quads.Count; i++)
            {
                var q = quads[i];
                float x0 = r.xMin + (q.uv.xMin - sourceUv.x) / sourceUv.width * r.width, x1 = r.xMin + (q.uv.xMax - sourceUv.x) / sourceUv.width * r.width;
                float y0 = r.yMin + (q.uv.yMin - sourceUv.y) / sourceUv.height * r.height, y1 = r.yMin + (q.uv.yMax - sourceUv.y) / sourceUv.height * r.height;
                Color32 c = q.color * color;
                int k = vh.currentVertCount;
                vh.AddVert(new Vector3(x0, y0), c, new Vector2(q.tex.xMin, q.tex.yMin));
                vh.AddVert(new Vector3(x0, y1), c, new Vector2(q.tex.xMin, q.tex.yMax));
                vh.AddVert(new Vector3(x1, y1), c, new Vector2(q.tex.xMax, q.tex.yMax));
                vh.AddVert(new Vector3(x1, y0), c, new Vector2(q.tex.xMax, q.tex.yMin));
                vh.AddTriangle(k, k + 1, k + 2); vh.AddTriangle(k, k + 2, k + 3);
            }
        }

        // Atlas 128x96 (alpha lurus): kiri = tetes (runcing di atas, bulat di bawah, tepi biru + kilau putih), kanan = kilau lembut.
        static Texture2D BuildAtlas()
        {
            const int W = 128, H = 96;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = "Live2DTearsAtlas", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[W * H];
            const float R = 22f, cy = -22f, tip = 44f;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < 64; x++)
                {
                    float X = x + 0.5f - 32f, Y = y + 0.5f - 48f;
                    float d = Y <= cy ? R - Mathf.Sqrt(X * X + (Y - cy) * (Y - cy)) : R * Mathf.Pow(Mathf.Clamp01(1f - (Y - cy) / (tip - cy)), 0.85f) - Mathf.Abs(X);
                    float a = Mathf.Clamp01(d);
                    float inner = Mathf.Clamp01((d - 1.5f) / 5f);
                    Color c = Color.Lerp(new Color(0.30f, 0.58f, 0.92f, 0.95f), new Color(0.74f, 0.90f, 1f, 0.90f), inner);
                    float hx = (X + 8f) / 5f, hy = (Y - cy - 7f) / 8f; float hi = Mathf.Clamp01(1.3f - (hx * hx + hy * hy)); hi = hi * hi;
                    float lx = (X - 8f) / 7f, ly = (Y - cy + 9f) / 5f; float lo = 0.5f * Mathf.Clamp01(1.2f - (lx * lx + ly * ly));
                    float wgt = Mathf.Clamp01(hi + lo);
                    c = Color.Lerp(c, new Color(1f, 1f, 1f, 1f), wgt);
                    c.a *= a;
                    px[y * W + x] = c;
                    // kilau lembut (gaussian) di separuh kanan
                    float gx = (x + 0.5f - 32f) / 30f, gy = (y + 0.5f - 48f) / 46f; float g = Mathf.Clamp01(1f - (gx * gx + gy * gy)); g = g * g * (3f - 2f * g);
                    px[y * W + x + 64] = new Color(1f, 1f, 1f, g);
                }
            t.SetPixels32(px); t.Apply(false, false);
            return t;
        }
    }
}
