using System.Collections.Generic;
using UnityEngine;

namespace Ethrakidz.Orbitarium.EditorTools
{
    /// <summary>
    /// Mesh bentuk tak beraturan untuk benda kecil (dibuat sekali di Editor, disimpan sebagai aset → beban runtime ≈ 0).
    /// Dasarnya bola UV yang sama dengan SphereMeshBuilder (UV equirectangular tetap, jadi peta warna/normal tetap pas),
    /// lalu digeser radial: benjolan (noise 3D), kawah, dan "pinggang" dua lobus (inti Halley).
    /// Proporsi triaksial tetap diberikan skala transform (SatelliteBody/PlanetBody), jadi mesh ini rata-rata radius 0,5.
    /// Fungsi bentuk didefinisikan di arah 3D sehingga jahitan u=0/u=1 dan kutub menyambung tanpa celah.
    /// Bentuk = ILUSTRASI berdasar data ukuran triaksial dan deskripsi pengamatan (lihat CREDITS.md), bukan model bentuk asli.
    /// </summary>
    public static class ShapeMeshBuilder
    {
        public struct Crater
        {
            public float u, v;          // pusat dalam koordinat tekstur (agar sama dengan kawah di peta warna)
            public float radius;        // radius sudut (radian)
            public float depth;         // kedalaman (× radius benda)
            public float rim;           // tinggi bibir (× radius benda)
        }

        public class Spec
        {
            public string id;
            public int seed;
            public float lumps = 0.05f, lumpFreq = 1.6f;
            public int octaves = 3;
            public float waist, waistAt, waistWidth = 0.3f, lobeAsym;   // dua lobus sepanjang sumbu X (sumbu terpanjang)
            public int randomCraters;
            public float craterMin = 0.06f, craterMax = 0.16f, craterDepth = 0.18f;
            public Crater[] craters = new Crater[0];
        }

        /// <summary>Spesifikasi bentuk per benda (dibuat tiap pemanggilan; tanpa field statis).</summary>
        public static Dictionary<string, Spec> Specs()
        {
            return new Dictionary<string, Spec>
            {
                // Phobos: bergumpal, kawah Stickney (Ø ±9 km, dengan Limtoc di dalamnya). Pusat diukur dari Phobos_Color_1k.
                ["Phobos"] = new Spec
                {
                    id = "Phobos", seed = 4101, lumps = 0.06f, lumpFreq = 1.7f, randomCraters = 6, craterDepth = 0.12f,
                    craters = new[]
                    {
                        new Crater { u = 0.344f, v = 0.52f, radius = 0.28f, depth = 0.085f, rim = 0.018f },   // Stickney
                        new Crater { u = 0.347f, v = 0.44f, radius = 0.07f, depth = 0.025f, rim = 0.006f },   // Limtoc
                    },
                },
                // Deimos: lebih halus (regolit tebal), cekungan besar di belahan selatan.
                ["Deimos"] = new Spec
                {
                    id = "Deimos", seed = 4202, lumps = 0.045f, lumpFreq = 1.3f, randomCraters = 3, craterDepth = 0.08f,
                    craters = new[] { new Crater { u = 0.5f, v = 0.12f, radius = 0.55f, depth = 0.07f, rim = 0.01f } },
                },
                // Proteus: hampir kotak/bersegi, cekungan raksasa Pharos (Ø ±230 km pada benda ±420 km).
                ["Proteus"] = new Spec
                {
                    id = "Proteus", seed = 4303, lumps = 0.055f, lumpFreq = 1.2f, octaves = 2, randomCraters = 5, craterDepth = 0.1f,
                    craters = new[] { new Crater { u = 0.62f, v = 0.45f, radius = 0.6f, depth = 0.06f, rim = 0.012f } },
                },
                // Nereid: bentuk belum diketahui baik (Voyager 2 dari jauh) → benjolan ringan saja.
                ["Nereid"] = new Spec { id = "Nereid", seed = 4404, lumps = 0.04f, lumpFreq = 1.4f, randomCraters = 3, craterDepth = 0.1f },
                // Inti Halley (Giotto 1986): memanjang 16 × 8 × 7,5 km, berpinggang seperti kacang tanah, bukit & cekungan.
                ["Halley"] = new Spec
                {
                    id = "Halley", seed = 4505, lumps = 0.07f, lumpFreq = 1.8f, waist = 0.16f, waistAt = 0.12f, waistWidth = 0.28f,
                    lobeAsym = 0.07f, randomCraters = 5, craterMin = 0.08f, craterMax = 0.2f, craterDepth = 0.1f,
                },
            };
        }

        // ---------- bentuk ----------

        private static Vector3 DirFromUV(float u, float v)
        {
            float lat = (v - 0.5f) * Mathf.PI, lon = u * 2f * Mathf.PI;
            float cl = Mathf.Cos(lat);
            return new Vector3(-cl * Mathf.Cos(lon), Mathf.Sin(lat), -cl * Mathf.Sin(lon));
        }

        private static float Hash(int x, int y, int z, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1103515245u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f * 2f - 1f;
            }
        }

        private static float ValueNoise(Vector3 p, int seed)
        {
            int xi = Mathf.FloorToInt(p.x), yi = Mathf.FloorToInt(p.y), zi = Mathf.FloorToInt(p.z);
            float fx = p.x - xi, fy = p.y - yi, fz = p.z - zi;
            float sx = fx * fx * fx * (fx * (fx * 6f - 15f) + 10f);
            float sy = fy * fy * fy * (fy * (fy * 6f - 15f) + 10f);
            float sz = fz * fz * fz * (fz * (fz * 6f - 15f) + 10f);
            float Lerp3(int dx, int dy) => Mathf.Lerp(Hash(xi + dx, yi + dy, zi, seed), Hash(xi + dx, yi + dy, zi + 1, seed), sz);
            float a = Mathf.Lerp(Lerp3(0, 0), Lerp3(1, 0), sx);
            float b = Mathf.Lerp(Lerp3(0, 1), Lerp3(1, 1), sx);
            return Mathf.Lerp(a, b, sy);
        }

        private static float Fbm(Vector3 p, int octaves, int seed)
        {
            float sum = 0f, amp = 1f, norm = 0f;
            for (int o = 0; o < octaves; o++)
            {
                sum += ValueNoise(p, seed + o * 31) * amp;
                norm += amp;
                p = p * 2.03f + new Vector3(17.1f, 3.7f, 9.2f);
                amp *= 0.5f;
            }
            return sum / norm;
        }

        private struct CraterDir { public Vector3 c; public float radius, depth, rim; }

        private static List<CraterDir> CraterList(Spec s)
        {
            var list = new List<CraterDir>();
            foreach (var k in s.craters) list.Add(new CraterDir { c = DirFromUV(k.u, k.v), radius = k.radius, depth = k.depth, rim = k.rim });
            var rng = new System.Random(s.seed * 7 + 1);
            for (int i = 0; i < s.randomCraters; i++)
            {
                // Titik acak seragam di bola.
                float z = (float)rng.NextDouble() * 2f - 1f, a = (float)rng.NextDouble() * Mathf.PI * 2f, r = Mathf.Sqrt(1f - z * z);
                float rad = Mathf.Lerp(s.craterMin, s.craterMax, (float)rng.NextDouble());
                list.Add(new CraterDir { c = new Vector3(r * Mathf.Cos(a), z, r * Mathf.Sin(a)), radius = rad,
                                         depth = rad * s.craterDepth, rim = rad * s.craterDepth * 0.25f });
            }
            return list;
        }

        /// <summary>Radius relatif (≈1) untuk arah satuan d.</summary>
        private static float Radius(Spec s, List<CraterDir> craters, Vector3 d)
        {
            float r = 1f + s.lumps * Fbm(d * s.lumpFreq + new Vector3(5.3f, 1.7f, 8.9f), s.octaves, s.seed);
            if (s.waist > 0f)
            {
                float w = (d.x - s.waistAt) / s.waistWidth;
                r *= 1f - s.waist * Mathf.Exp(-w * w) * (1f - Mathf.Abs(d.x) * 0.5f);
            }
            r *= 1f + s.lobeAsym * d.x;
            foreach (var k in craters)
            {
                float t = Mathf.Acos(Mathf.Clamp(Vector3.Dot(d, k.c), -1f, 1f)) / k.radius;
                if (t > 2f) continue;
                float bowl = t < 1f ? -k.depth * (1f - t * t) : 0f;
                float rim = k.rim * Mathf.Exp(-((t - 1f) / 0.22f) * ((t - 1f) / 0.22f));
                r += bowl + rim;
            }
            return r;
        }

        private static Vector3 Point(Spec s, List<CraterDir> craters, Vector3 d)
        {
            d.Normalize();
            return d * Radius(s, craters, d);
        }

        /// <summary>Bangun mesh (diameter rata-rata 1, seperti bola SphereMeshBuilder).</summary>
        public static Mesh Build(Spec s, int longitudeSegments, int latitudeSegments, string name)
        {
            var craters = CraterList(s);
            int cols = longitudeSegments + 1, rows = latitudeSegments + 1;
            var verts = new Vector3[cols * rows];
            var normals = new Vector3[verts.Length];
            var tangents = new Vector4[verts.Length];
            var uvs = new Vector2[verts.Length];
            var radii = new float[verts.Length];
            double sum = 0;
            const float h = 0.004f;

            for (int y = 0; y < rows; y++)
            {
                float v = (float)y / latitudeSegments;
                for (int x = 0; x < cols; x++)
                {
                    float u = (float)x / longitudeSegments;
                    Vector3 d = DirFromUV(u, v);
                    int i = y * cols + x;
                    radii[i] = Radius(s, craters, d);
                    sum += radii[i];
                    uvs[i] = new Vector2(u, v);

                    // Normal dari beda hingga di dua arah tangen 3D (berlaku juga di kutub & jahitan).
                    Vector3 t1 = Vector3.Cross(d, Mathf.Abs(d.y) < 0.99f ? Vector3.up : Vector3.right).normalized;
                    Vector3 t2 = Vector3.Cross(d, t1);
                    Vector3 pa = Point(s, craters, d + t1 * h), pb = Point(s, craters, d - t1 * h);
                    Vector3 pc = Point(s, craters, d + t2 * h), pd = Point(s, craters, d - t2 * h);
                    Vector3 n = Vector3.Cross(pc - pd, pa - pb).normalized;
                    if (Vector3.Dot(n, d) < 0f) n = -n;
                    normals[i] = n;

                    // Tangen = arah bujur bertambah (timur), sama dengan SphereMeshBuilder, diproyeksikan tegak lurus normal.
                    float lon = u * 2f * Mathf.PI;
                    var e = new Vector3(Mathf.Sin(lon), 0f, -Mathf.Cos(lon));
                    Vector3 t = (e - n * Vector3.Dot(n, e)).normalized;
                    tangents[i] = new Vector4(t.x, t.y, t.z, -1f);
                }
            }

            // Rata-rata radius dinormalkan ke 0,5 (ukuran tampil tetap ditentukan skala transform).
            float scale = 0.5f / (float)(sum / verts.Length);
            for (int y = 0; y < rows; y++)
            for (int x = 0; x < cols; x++)
            {
                int i = y * cols + x;
                verts[i] = DirFromUV((float)x / longitudeSegments, (float)y / latitudeSegments) * (radii[i] * scale);
            }

            var tris = new int[longitudeSegments * latitudeSegments * 6];
            int k = 0;
            for (int y = 0; y < latitudeSegments; y++)
            for (int x = 0; x < longitudeSegments; x++)
            {
                int a = y * cols + x, b = a + 1, c = a + cols, dd = c + 1;
                tris[k++] = a; tris[k++] = c; tris[k++] = b;
                tris[k++] = b; tris[k++] = c; tris[k++] = dd;
            }

            var mesh = new Mesh { name = name };
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.tangents = tangents;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
