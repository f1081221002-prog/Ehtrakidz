using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace Ethrakidz.Orbitarium
{
    /// <summary>Floating = objek melayang, hanya arah HP yang dilacak. Surface = objek di lantai/meja, posisi HP ikut dilacak.</summary>
    public enum ArAnchorMode { Floating, Surface }

    /// <summary>
    /// Pelacak gerak HP dari gambar kamera saja: tanpa ARCore, tanpa kartu penanda, tanpa giroskop.
    /// Titik-titik bertekstur dari gambar acuan (keyframe) dicocokkan ke gambar baru dengan Gauss-Newton langsung pada piramida gambar.
    /// - Floating: titik dianggap sangat jauh → 3 arah putaran.
    /// - Surface: titik dianggap berada di satu bidang datar (arah bawah dari sensor kemiringan) → putaran + posisi.
    /// Orang lewat dan benda yang bukan bagian bidang diabaikan dengan bobot Tukey dan catatan titik yang sering tidak cocok.
    /// Koordinat: x kanan, y BAWAH, z depan (tangan kanan). Satuan Surface: tinggi kamera di atas bidang saat ditaruh = 1.
    /// Kelas biasa tanpa Unity API, supaya bisa diuji tanpa scene.
    /// </summary>
    public sealed class ArPoseTracker
    {
        private const int Levels = 3;
        private const int MaxKeys = 80;
        private const int MinPoints = 40;
        private const float MinDownSlope = 0.17f;          // arah yang hampir sejajar bidang tidak dipakai
        private const float GravityWeight = 300f;
        private static int PointBudget(int level) => level == 0 ? 500 : level == 1 ? 300 : 160;
        private static int Iterations(int level) => level == 0 ? 5 : level == 1 ? 7 : 10;

        private sealed class Layer
        {
            public int count;
            public float3[] point;     // bidang: titik dunia; jauh: arah satuan
            public float[] value;      // terang di gambar acuan
            public float[] weight;     // gradien sangat kuat tidak boleh mendominasi
            public float[] bad;        // seberapa sering titik ini tidak cocok (bukan bagian bidang / benda bergerak)
        }

        private sealed class Key
        {
            public float3x3 R;
            public float3 c;
            public float far;          // jarak ke pose sekarang, untuk mengurutkan
            public readonly Layer[] layers = new Layer[Levels];
        }

        private struct Fit
        {
            public float3x3 R;
            public float3 c;
            public float quality, inliers;
            public float Score => quality * inliers;
            public bool Good => quality > 0.8f && inliers > 0.6f;
        }

        public readonly int Width, Height;
        public readonly float Focal;

        private readonly float[][] image = new float[Levels][], gradX = new float[Levels][], gradY = new float[Levels][];
        private readonly List<Key> keys = new List<Key>();
        private readonly Comparison<Key> byDistance = (x, y) => x.far.CompareTo(y.far);
        // Penanda tiap titik pada pencocokan terakhir / terbaik: 0 tak terlihat, 1 cocok, 2 tidak cocok.
        private readonly byte[][] flags = new byte[Levels][], bestFlags = new byte[Levels][];
        private readonly float[] err, seenValue, jac, tukey;
        private readonly int[] index;
        private readonly int[] histogram = new int[512];
        private readonly double[,] A = new double[6, 6];
        private readonly double[] b = new double[6], step = new double[6];

        private float3x3 deltaR = float3x3.identity;
        private float3 deltaC;
        private int relocalize;

        public ArAnchorMode Mode { get; private set; }
        /// <summary>Putaran kamera → dunia.</summary>
        public float3x3 Rotation { get; private set; } = float3x3.identity;
        public float3 Position { get; private set; }
        public bool HasAnchor => keys.Count > 0;
        /// <summary>Berapa gambar berturut-turut gagal dicocokkan; 0 = terlacak.</summary>
        public int LostFrames { get; private set; }
        public float Quality { get; private set; }
        public int KeyCount => keys.Count;

        /// <param name="focal">Panjang fokus dalam piksel gambar ini.</param>
        public ArPoseTracker(int width, int height, float focal)
        {
            if (width % 4 != 0 || height % 4 != 0) throw new ArgumentException("Ukuran gambar harus kelipatan 4");
            Width = width; Height = height; Focal = focal;
            int max = 0;
            for (int l = 0; l < Levels; l++)
            {
                int n = (width >> l) * (height >> l), cells = CellCount(l);
                image[l] = new float[n]; gradX[l] = new float[n]; gradY[l] = new float[n];
                flags[l] = new byte[cells]; bestFlags[l] = new byte[cells];
                max = math.max(max, cells);
            }
            err = new float[max]; seenValue = new float[max]; tukey = new float[max]; index = new int[max]; jac = new float[max * 6];
        }

        // ---------------- API ----------------

        /// <summary>
        /// Mulai melacak dari gambar ini. down = arah bawah terukur di koordinat kamera.
        /// False jika gambarnya terlalu polos, atau (Surface) kamera tidak mengarah ke bawah.
        /// </summary>
        public bool Place(float[] gray, ArAnchorMode mode, float3 down)
        {
            keys.Clear();
            Mode = mode; LostFrames = 0; deltaR = float3x3.identity; deltaC = 0f; Quality = 0f;
            Rotation = LevelRotation(math.normalizesafe(down, new float3(0, 1, 0)));
            Position = mode == ArAnchorMode.Surface ? new float3(0, -1, 0) : float3.zero;
            BuildPyramid(gray);
            var key = MakeKey();
            if (key.layers[0].count < MinPoints || key.layers[1].count < MinPoints / 2 || key.layers[2].count < MinPoints / 2) return false;
            keys.Add(key);
            Quality = 1f;
            return true;
        }

        public void Clear() => keys.Clear();

        /// <summary>Titik bidang yang dilihat arah kamera ini (Surface). False jika arahnya tidak mengenai bidang di depan.</summary>
        public bool TryHitSurface(float3 cameraDirection, out float3 point)
        {
            float3 d = math.normalize(math.mul(Rotation, cameraDirection));
            point = default;
            if (d.y < MinDownSlope) return false;
            point = Position + d * (-Position.y / d.y);
            return true;
        }

        /// <summary>
        /// Cocokkan gambar baru. down: arah bawah di koordinat kamera (null jika tidak ada sensornya);
        /// turn: putaran kamera sejak gambar terakhir menurut giroskop (null jika tidak ada).
        /// </summary>
        public bool Track(float[] gray, float3? down, float3x3? turn = null)
        {
            if (keys.Count == 0) return false;
            BuildPyramid(gray);
            float3x3 R = Rotation;
            float3 c = Position;
            foreach (var key in keys) key.far = Distance(key, R, c);
            keys.Sort(byDistance);
            Key used = keys[0];
            var best = new Fit { R = R, c = c };
            bool done = turn.HasValue && Try(used, Orthonormal(math.mul(R, turn.Value)), c, down, ref best, ref used);
            done = done || Try(keys[0], Orthonormal(math.mul(R, deltaR)), c + deltaC, down, ref best, ref used);
            done = done || Try(keys[0], R, c, down, ref best, ref used);
            for (int k = 1; k < 3 && k < keys.Count && !done; k++) done = Try(keys[k], R, c, down, ref best, ref used);

            bool jump = AngleDeg(R, best.R) > 15f || math.length(best.c - c) > 0.25f;
            if (LostFrames > 8 && !done)
            {
                // Hilang cukup lama: coba satu gambar acuan lain tiap frame, dari posisi saat acuan itu diambil.
                var key = keys[relocalize++ % keys.Count];
                best = new Fit { R = R, c = c };
                Try(key, key.R, key.c, down, ref best, ref used);
                jump = !best.Good;
            }
            Quality = best.Score;
            if (best.quality < 0.55f || best.inliers < 0.3f || jump)
            {
                LostFrames++;
                deltaR = float3x3.identity; deltaC = 0f;
                if (turn.HasValue) Rotation = Orthonormal(math.mul(R, turn.Value));
                return false;
            }

            Learn(used);
            deltaR = LostFrames > 0 ? float3x3.identity : Orthonormal(math.mul(math.transpose(R), best.R));
            deltaC = LostFrames > 0 ? float3.zero : best.c - c;
            LostFrames = 0;
            Rotation = best.R; Position = best.c;
            float nearest = float.MaxValue;
            foreach (var key in keys) nearest = math.min(nearest, Distance(key, best.R, best.c));
            if (nearest > 14f && best.Good) AddKey(used);
            return true;
        }

        private void AddKey(Key used)
        {
            var key = MakeKey();
            if (key.layers[0].count < MinPoints) return;
            Inherit(key, used);
            if (keys.Count >= MaxKeys) keys.RemoveAt(keys.Count - 1);   // yang terjauh dari sini
            keys.Add(key);
        }

        // ---------------- Gambar ----------------

        private void BuildPyramid(float[] gray)
        {
            int w = Width, h = Height;
            for (int y = 0; y < h; y++)
            {
                int up = y > 0 ? -w : 0, dn = y < h - 1 ? w : 0;
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    image[0][i] = (2f * gray[i] + gray[i + up] + gray[i + dn] + gray[x > 0 ? i - 1 : i] + gray[x < w - 1 ? i + 1 : i]) / 6f;
                }
            }
            for (int l = 1; l < Levels; l++)
            {
                int pw = Width >> (l - 1), cw = Width >> l, ch = Height >> l;
                var src = image[l - 1];
                var dst = image[l];
                for (int y = 0; y < ch; y++)
                    for (int x = 0; x < cw; x++)
                    {
                        int i = 2 * y * pw + 2 * x;
                        dst[y * cw + x] = 0.25f * (src[i] + src[i + 1] + src[i + pw] + src[i + pw + 1]);
                    }
            }
            for (int l = 0; l < Levels; l++)
            {
                int lw = Width >> l, lh = Height >> l;
                float[] I = image[l], gx = gradX[l], gy = gradY[l];
                for (int y = 1; y < lh - 1; y++)
                    for (int x = 1; x < lw - 1; x++)
                    {
                        int i = y * lw + x;
                        gx[i] = 0.5f * (I[i + 1] - I[i - 1]);
                        gy[i] = 0.5f * (I[i + lw] - I[i - lw]);
                    }
            }
        }

        private int CellSize(int l) => math.max(1, (int)math.ceil(math.sqrt((Width >> l) * (Height >> l) / (float)PointBudget(l))));

        private int CellCount(int l)
        {
            int n = CellSize(l);
            return ((Width >> l) / n) * ((Height >> l) / n);
        }

        /// <summary>Titik acuan: gradien terkuat di tiap petak, jadi titiknya tersebar merata.</summary>
        private Key MakeKey()
        {
            bool surface = Mode == ArAnchorMode.Surface;
            var key = new Key { R = Rotation, c = Position };
            for (int l = 0; l < Levels; l++)
            {
                int w = Width >> l, h = Height >> l, n = CellSize(l), cells = CellCount(l);
                float f = Focal / (1 << l);
                var layer = new Layer { point = new float3[cells], value = new float[cells], weight = new float[cells], bad = new float[cells] };
                float[] gx = gradX[l], gy = gradY[l];
                for (int cy = 0; cy < h / n; cy++)
                    for (int cx = 0; cx < w / n; cx++)
                    {
                        float top = 1f;
                        int at = -1;
                        float3 dir = default;
                        for (int y = math.max(2, cy * n); y < math.min(h - 2, (cy + 1) * n); y++)
                            for (int x = math.max(2, cx * n); x < math.min(w - 2, (cx + 1) * n); x++)
                            {
                                int i = y * w + x;
                                float g = gx[i] * gx[i] + gy[i] * gy[i];
                                if (g <= top) continue;
                                float3 d = math.normalize(math.mul(Rotation, new float3((x + 0.5f - w * 0.5f) / f, (y + 0.5f - h * 0.5f) / f, 1f)));
                                if (surface && d.y < MinDownSlope) continue;
                                top = g; at = i; dir = d;
                            }
                        if (at < 0) continue;
                        int k = layer.count++;
                        layer.point[k] = surface ? Position + dir * (-Position.y / dir.y) : dir;
                        layer.value[k] = image[l][at];
                        layer.weight[k] = 144f / (144f + top);
                    }
                key.layers[l] = layer;
            }
            return key;
        }

        // ---------------- Pencocokan ----------------

        private bool Try(Key key, float3x3 R, float3 c, float3? down, ref Fit best, ref Key used)
        {
            var fit = Align(key, R, c, down);
            if (fit.Score > best.Score)
            {
                best = fit; used = key;
                for (int l = 0; l < Levels; l++) Array.Copy(flags[l], bestFlags[l], key.layers[l].count);
            }
            return fit.Good;
        }

        private Fit Align(Key key, float3x3 R0, float3 c0, float3? down)
        {
            bool surface = Mode == ArAnchorMode.Surface;
            int dof = surface ? 6 : 3;
            float3x3 Rc = math.transpose(R0);
            float3 t = surface ? -math.mul(Rc, c0) : float3.zero;
            var fit = new Fit { R = R0, c = c0 };
            var failed = fit;
            for (int l = Levels - 1; l >= 0; l--)
            {
                var layer = key.layers[l];
                if (layer.count < 20) return failed;
                for (int i = 0; i < layer.count; i++) tukey[i] = 1f;
                int n = 0;
                float meanA = 0f, meanB = 0f, scale = 1f;
                for (int it = 0; it < Iterations(l); it++)
                {
                    n = Project(layer, l, Rc, t, surface);
                    if (n < math.max(15, layer.count / 5)) return failed;
                    float gain = Compare(layer, n, out meanA, out meanB, out scale);
                    Accumulate(layer, n, dof, gain, scale);
                    if (down.HasValue) AddGravity(Rc.c1, down.Value);
                    for (int r = 0; r < dof; r++)
                    {
                        A[r, r] = A[r, r] * 1.001 + 1e-6;
                        for (int s = 0; s < r; s++) A[r, s] = A[s, r];
                    }
                    if (!Solve(dof)) return failed;
                    var dR = Exp(-new float3((float)step[0], (float)step[1], (float)step[2]));
                    Rc = math.mul(dR, Rc);
                    if (surface) t = math.mul(dR, t) - new float3((float)step[3], (float)step[4], (float)step[5]);
                    double size = 0.0;
                    for (int r = 0; r < dof; r++) size += step[r] * step[r];
                    if (size < 4e-8) break;
                }
                Grade(layer, l, n, meanA, meanB, scale, ref fit);
            }
            Rc = Orthonormal(Rc);
            fit.R = math.transpose(Rc);
            fit.c = surface ? -math.mul(fit.R, t) : c0;
            bool valid = math.all(math.isfinite(fit.c)) && math.all(math.isfinite(fit.R.c0)) && math.all(math.isfinite(fit.R.c1));
            return valid && !(surface && fit.c.y > -0.1f) ? fit : failed;
        }

        /// <summary>Proyeksikan titik acuan ke gambar sekarang; isi terang, turunan, dan indeks titik yang terlihat.</summary>
        private int Project(Layer layer, int l, float3x3 Rc, float3 t, bool surface)
        {
            int w = Width >> l, h = Height >> l, n = 0;
            float f = Focal / (1 << l);
            float[] I = image[l], gx = gradX[l], gy = gradY[l];
            for (int i = 0; i < layer.count; i++)
            {
                float3 p = math.mul(Rc, layer.point[i]) + t;
                if (!(p.z > 0.05f)) continue;
                float iz = 1f / p.z, x = p.x * iz, y = p.y * iz;
                float u = x * f + w * 0.5f - 0.5f, v = y * f + h * 0.5f - 0.5f;
                if (!(u >= 1f && u < w - 2 && v >= 1f && v < h - 2)) continue;
                int ix = (int)u, iy = (int)v, o = iy * w + ix;
                float a = u - ix, q = v - iy, w00 = (1 - a) * (1 - q), w10 = a * (1 - q), w01 = (1 - a) * q, w11 = a * q;
                seenValue[n] = I[o] * w00 + I[o + 1] * w10 + I[o + w] * w01 + I[o + w + 1] * w11;
                float gu = (gx[o] * w00 + gx[o + 1] * w10 + gx[o + w] * w01 + gx[o + w + 1] * w11) * f;
                float gv = (gy[o] * w00 + gy[o + 1] * w10 + gy[o + w] * w01 + gy[o + w + 1] * w11) * f;
                int j = n * 6;
                jac[j] = -x * y * gu - (1f + y * y) * gv;
                jac[j + 1] = (1f + x * x) * gu + x * y * gv;
                jac[j + 2] = -y * gu + x * gv;
                if (surface) { jac[j + 3] = gu * iz; jac[j + 4] = gv * iz; jac[j + 5] = -(x * gu + y * gv) * iz; }
                index[n++] = i;
            }
            return n;
        }

        /// <summary>Selisih terang setelah gain dan bias disamakan, beserta bobot Tukey untuk titik yang tidak cocok.</summary>
        private float Compare(Layer layer, int n, out float meanA, out float meanB, out float scale)
        {
            meanA = meanB = 0f; scale = 1f;
            float gain = 1f;
            for (int pass = 0; pass < 2; pass++)
            {
                float sw = 0f, sa = 0f, sb = 0f, saa = 0f, sab = 0f;
                for (int k = 0; k < n; k++)
                {
                    float q = tukey[index[k]];
                    sw += q; sa += q * seenValue[k]; sb += q * layer.value[index[k]];
                }
                meanA = sa / sw; meanB = sb / sw;
                for (int k = 0; k < n; k++)
                {
                    float q = tukey[index[k]], da = seenValue[k] - meanA;
                    saa += q * da * da; sab += q * da * (layer.value[index[k]] - meanB);
                }
                gain = math.clamp(sab / (saa + 1e-6f), 0.4f, 2.5f);
                for (int k = 0; k < n; k++) err[k] = (seenValue[k] - meanA) * gain - (layer.value[index[k]] - meanB);
                scale = 1.4826f * MedianAbs(n) + 1f;
                float cut = 1f / (4f * scale);
                for (int k = 0; k < n; k++)
                {
                    float r = err[k] * cut, s = math.max(0f, 1f - r * r);
                    tukey[index[k]] = s * s + 1e-6f;
                }
            }
            return gain;
        }

        private void Accumulate(Layer layer, int n, int dof, float gain, float scale)
        {
            Array.Clear(A, 0, 36);
            Array.Clear(b, 0, 6);
            float inv = 1f / (scale * scale);
            for (int k = 0; k < n; k++)
            {
                int i = index[k], j = k * 6;
                float bad = 1f + 4f * layer.bad[i], q = tukey[i] * layer.weight[i] / (bad * bad) * inv;
                for (int r = 0; r < dof; r++)
                {
                    float jr = jac[j + r] * gain * q;
                    b[r] += jr * err[k];
                    for (int s = r; s < dof; s++) A[r, s] += jr * jac[j + s] * gain;
                }
            }
        }

        /// <summary>Sensor kemiringan menahan arah atas-bawah, jadi orang lewat tidak bisa memiringkan objek.</summary>
        private void AddGravity(float3 d, float3 measured)   // d = arah bawah dunia dilihat dari kamera
        {
            float3 e = d - measured;
            // Turunan d terhadap putaran ω adalah ω × d.
            float3 jx = new float3(0, -d.z, d.y), jy = new float3(d.z, 0, -d.x), jz = new float3(-d.y, d.x, 0);
            b[0] += GravityWeight * math.dot(jx, e);
            b[1] += GravityWeight * math.dot(jy, e);
            b[2] += GravityWeight * math.dot(jz, e);
            A[0, 0] += GravityWeight * math.dot(jx, jx);
            A[0, 1] += GravityWeight * math.dot(jx, jy);
            A[0, 2] += GravityWeight * math.dot(jx, jz);
            A[1, 1] += GravityWeight * math.dot(jy, jy);
            A[1, 2] += GravityWeight * math.dot(jy, jz);
            A[2, 2] += GravityWeight * math.dot(jz, jz);
        }

        private void Grade(Layer layer, int l, int n, float meanA, float meanB, float scale, ref Fit fit)
        {
            float cc = 0f, ca = 0f, cb = 0f;
            int close = 0;
            float limit = 2.5f * math.max(scale * 0.5f, 4f), outlier = 3f * math.max(scale, 3f);
            Array.Clear(flags[l], 0, layer.count);
            for (int k = 0; k < n; k++)
            {
                float q = tukey[index[k]], da = seenValue[k] - meanA, db = layer.value[index[k]] - meanB, e = math.abs(err[k]);
                cc += q * da * db; ca += q * da * da; cb += q * db * db;
                if (e < limit) close++;
                flags[l][index[k]] = (byte)(e > outlier ? 2 : 1);
            }
            float seen = n / (float)layer.count;
            fit.quality = cc / math.sqrt(ca * cb + 1e-9f);
            fit.inliers = close / (float)n * seen / math.max(seen, 0.35f);
        }

        private float MedianAbs(int n)
        {
            Array.Clear(histogram, 0, histogram.Length);
            for (int k = 0; k < n; k++) histogram[math.clamp((int)(math.abs(err[k]) * 4f), 0, 511)]++;
            int half = n / 2, sum = 0;
            for (int i = 0; i < 512; i++)
            {
                sum += histogram[i];
                if (sum > half) return (i + 0.5f) * 0.25f;
            }
            return 128f;
        }

        private bool Solve(int n)   // Cholesky: A x = b, hasil di step
        {
            for (int i = 0; i < n; i++)
                for (int j = 0; j <= i; j++)
                {
                    double s = A[i, j];
                    for (int k = 0; k < j; k++) s -= A[i, k] * A[j, k];
                    if (i != j) A[i, j] = s / A[j, j];
                    else if (s > 1e-12) A[i, i] = Math.Sqrt(s);
                    else return false;
                }
            for (int i = 0; i < n; i++)
            {
                double s = b[i];
                for (int k = 0; k < i; k++) s -= A[i, k] * step[k];
                step[i] = s / A[i, i];
            }
            for (int i = n - 1; i >= 0; i--)
            {
                double s = step[i];
                for (int k = i + 1; k < n; k++) s -= A[k, i] * step[k];
                step[i] = s / A[i, i];
            }
            return true;
        }

        // ---------------- Titik yang bukan bagian bidang ----------------

        private void Learn(Key key)
        {
            for (int l = 0; l < Levels; l++)
            {
                var layer = key.layers[l];
                for (int i = 0; i < layer.count; i++)
                    if (bestFlags[l][i] != 0) layer.bad[i] = math.clamp(layer.bad[i] + (bestFlags[l][i] == 2 ? 0.25f : -0.1f), 0f, 3f);
            }
        }

        /// <summary>Acuan baru mewarisi catatan titik buruk dari acuan sebelumnya yang jatuh di tempat yang sama.</summary>
        private void Inherit(Key target, Key source)
        {
            float3x3 Rc = math.transpose(Rotation);
            float3 origin = Mode == ArAnchorMode.Surface ? Position : float3.zero;
            for (int l = 0; l < Levels; l++)
            {
                float f = Focal / (1 << l), reach = 9f / (1 << l) + 1f;
                Layer from = source.layers[l], to = target.layers[l];
                for (int i = 0; i < to.count; i++)
                {
                    float3 q = math.mul(Rc, to.point[i] - origin);
                    float2 at = q.xy / q.z * f;
                    float nearest = reach * reach;
                    for (int k = 0; k < from.count; k++)
                    {
                        if (from.bad[k] <= 0.5f) continue;
                        float3 p = math.mul(Rc, from.point[k] - origin);
                        if (p.z < 0.05f) continue;
                        float d = math.lengthsq(p.xy / p.z * f - at);
                        if (d < nearest) { nearest = d; to.bad[i] = math.min(1.5f, from.bad[k]); }
                    }
                }
            }
        }

        // ---------------- Matematika ----------------

        private float Distance(Key key, float3x3 R, float3 c) =>
            AngleDeg(key.R, R) + (Mode == ArAnchorMode.Surface ? 60f * math.length(key.c - c) / math.max(0.3f, -c.y) : 0f);

        /// <summary>Putaran kamera → dunia dengan arah bawah yang diketahui dan arah mendatar kamera = +z dunia.</summary>
        private static float3x3 LevelRotation(float3 down)
        {
            float3 ahead = new float3(0, 0, 1) - down * down.z;
            if (math.lengthsq(ahead) < 0.02f) ahead = new float3(0, -1, 0) + down * down.y;   // kamera lurus ke bawah: atas gambar = depan
            float3 z = math.normalize(ahead), x = math.cross(down, z);
            return math.transpose(new float3x3(x, down, z));
        }

        public static float AngleDeg(float3x3 a, float3x3 b) =>
            math.degrees(math.acos(math.clamp((math.dot(a.c0, b.c0) + math.dot(a.c1, b.c1) + math.dot(a.c2, b.c2) - 1f) * 0.5f, -1f, 1f)));

        /// <summary>Vektor putaran (radian) → matriks.</summary>
        public static float3x3 Exp(float3 w)
        {
            float a = math.length(w);
            if (a < 1e-9f) return float3x3.identity;
            float3 k = w / a;
            math.sincos(a, out float s, out float c);
            float v = 1f - c;
            return new float3x3(
                c + k.x * k.x * v, k.x * k.y * v - k.z * s, k.x * k.z * v + k.y * s,
                k.y * k.x * v + k.z * s, c + k.y * k.y * v, k.y * k.z * v - k.x * s,
                k.z * k.x * v - k.y * s, k.z * k.y * v + k.x * s, c + k.z * k.z * v);
        }

        public static float3x3 Orthonormal(float3x3 m)
        {
            float3 x = math.normalize(m.c0), y = math.normalize(m.c1 - x * math.dot(x, m.c1));
            return new float3x3(x, y, math.cross(x, y));
        }
    }
}
