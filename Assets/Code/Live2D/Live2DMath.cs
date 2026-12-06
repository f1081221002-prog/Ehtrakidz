using UnityEngine;

namespace Ethrakidz.Live2D
{
    /// <summary>
    /// Fungsi matematika kecil yang dipakai semua deformer.
    ///
    /// KOORDINAT: semua deformer bekerja di "character space" = piksel gambar asli
    /// (2170 x 4606), origin di kiri-ATAS, sumbu Y ke BAWAH (sama dengan koordinat PSD).
    /// Konversi ke koordinat UI dilakukan sekali di Live2DPart.
    /// </summary>
    public static class Live2DMath
    {
        public static float Smooth01(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        /// <summary>0 di x=a, 1 di x=b (a boleh lebih besar dari b), halus di antaranya.</summary>
        public static float SmoothStep(float a, float b, float x)
        {
            if (Mathf.Approximately(a, b)) return x < a ? 0f : 1f;
            return Smooth01((x - a) / (b - a));
        }

        /// <summary>Lonceng parabola: 1 di u=0, 0 di |u|>=1.</summary>
        public static float Bell(float u)
        {
            float v = 1f - u * u;
            return v > 0f ? v : 0f;
        }

        /// <summary>Rotasi searah jarum jam (secara visual) di ruang Y-ke-bawah.</summary>
        public static Vector2 RotateCW(Vector2 p, Vector2 pivot, float degrees)
        {
            if (degrees == 0f) return p;
            float r = degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(r), s = Mathf.Sin(r);
            float dx = p.x - pivot.x, dy = p.y - pivot.y;
            return new Vector2(pivot.x + dx * c - dy * s, pivot.y + dx * s + dy * c);
        }

        /// <summary>
        /// Membengkokkan "helai" yang menggantung dari root ke bawah. deg positif = ujung bergerak ke KANAN.
        /// Sudut rotasi bertambah progresif sepanjang helai (t^power) sehingga hasilnya melengkung, bukan kaku.
        /// </summary>
        public static Vector2 Bend(Vector2 p, Vector2 root, float length, float deg, float power)
        {
            if (deg == 0f) return p;
            float t = (p.y - root.y) / length;
            if (t <= 0f) return p;
            if (t > 1.15f) t = 1.15f;
            float w = Mathf.Pow(t, power);
            return RotateCW(p, root, -deg * w);
        }
    }
}
