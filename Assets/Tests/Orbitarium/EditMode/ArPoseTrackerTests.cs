using System.Collections.Generic;
using NUnit.Framework;
using Unity.Mathematics;
using Debug = UnityEngine.Debug;

namespace Ethrakidz.Orbitarium.Tests
{
    /// <summary>Uji pelacak AR dengan gambar kamera buatan: lantai bertekstur dilihat sambil berjalan, dan ruangan jauh sambil menoleh.</summary>
    public class ArPoseTrackerTests
    {
        private const int W = 160, H = 120;
        private const float F = 138.6f;   // 60°
        private Random random;

        private static float Value(float2 q) => math.frac(math.sin(math.dot(q, new float2(127.1f, 311.7f))) * 43758.5453f);

        private static float Noise(float2 p, float cell)
        {
            p /= cell;
            float2 i = math.floor(p), f = p - i;
            f = f * f * (3f - 2f * f);
            return math.lerp(math.lerp(Value(i), Value(i + new float2(1, 0)), f.x), math.lerp(Value(i + new float2(0, 1)), Value(i + new float2(1, 1)), f.x), f.y);
        }

        /// <summary>Ubin 30 cm dengan corak samar.</summary>
        private static float Floor(float2 p)
        {
            float2 g = math.abs(math.frac(p / 0.3f) - 0.5f) * 0.3f;
            float line = math.max(g.x, g.y) > 0.146f ? -45f : 0f;
            return 115f + line + 30f * Value(math.floor(p / 0.3f)) + 40f * (Noise(p, 0.12f) - 0.5f) + 25f * (Noise(p + 7f, 0.04f) - 0.5f);
        }

        private static float Far(float3 d)
        {
            var p = new float2(math.atan2(d.x, d.z), math.asin(math.clamp(d.y, -1f, 1f)));
            return 120f + 90f * (Noise(p + 10f, 0.35f) - 0.5f) + 50f * (Noise(p + 3f, 0.09f) - 0.5f);
        }

        private float[] View(float3x3 R, float3 c, bool surface, float person)
        {
            var img = new float[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float sum = 0f;
                    for (int s = 0; s < 4; s++)
                    {
                        float3 d = math.mul(R, new float3((x + 0.25f + 0.5f * (s & 1) - W / 2f) / F, (y + 0.25f + 0.5f * (s >> 1) - H / 2f) / F, 1f));
                        sum += surface && d.y > 0.02f ? Floor((c - d * (c.y / d.y)).xz + 20f) : Far(math.normalize(d));
                    }
                    float v = sum / 4f;
                    if (person > -100f && x > person && x < person + 45 && y > 15) v = 110f + 45f * math.sin((x - person) * 0.5f) * math.sin(y * 0.35f);
                    img[y * W + x] = math.clamp(math.round(v + random.NextFloat(-5f, 5f)), 0f, 255f);
                }
            return img;
        }

        private static float3x3 Turn(float yaw, float pitch, float roll) => math.mul(math.mul(
            ArPoseTracker.Exp(new float3(0, math.radians(yaw), 0)), ArPoseTracker.Exp(new float3(math.radians(pitch), 0, 0))), ArPoseTracker.Exp(new float3(0, 0, math.radians(roll))));

        private static float3x3 Look(float3 c, float3 target)
        {
            float3 z = math.normalize(target - c), x = math.normalize(math.cross(new float3(0, 1, 0), z));
            return new float3x3(x, math.cross(z, x), z);
        }

        /// <summary>Arah bawah dunia dilihat dari kamera, seperti yang dilaporkan sensor kemiringan.</summary>
        private static float3 Down(float3x3 R) => new float3(R.c0.y, R.c1.y, R.c2.y);

        private static float2 OnScreen(float3x3 R, float3 c, float3 p)
        {
            float3 q = math.mul(math.transpose(R), p - c);
            return q.xy / q.z * F / W * 100f;
        }

        /// <summary>Ikuti lintasan kamera lalu periksa pergeseran benda di layar (% lebar) tiap gambar.</summary>
        private void Follow(string name, ArAnchorMode mode, List<(float3x3 R, float3 c)> path, bool people, bool sensor, float medianLimit, float endLimit)
        {
            random = new Random(5);
            bool surface = mode == ArAnchorMode.Surface;
            var tracker = new ArPoseTracker(W, H, F);
            Assert.IsTrue(tracker.Place(View(path[0].R, path[0].c, surface, -999f), mode, Down(path[0].R)), "bisa ditaruh");
            // Dunia pelacak = dunia asli yang diputar mendatar saja; samakan lewat pose awal.
            float3x3 align = math.mul(path[0].R, math.transpose(tracker.Rotation));
            Assert.Greater(align.c1.y, 0.9999f, "arah bawah sama");
            float3 origin = path[0].c - math.mul(align, tracker.Position);
            float3 thing = surface ? new float3(0, -0.15f, 0) : math.mul(path[0].R, new float3(0, 0, 1.2f));

            var errors = new List<float>();
            int lost = 0;
            var watch = new System.Diagnostics.Stopwatch();
            for (int i = 1; i < path.Count; i++)
            {
                var (R, c) = path[i];
                var img = View(R, c, surface, people ? i % 150 / 150f * (W + 60) - 50f : -999f);
                watch.Start();
                if (!tracker.Track(img, sensor ? Down(R) : (float3?)null)) lost++;
                watch.Stop();
                errors.Add(math.length(OnScreen(R, c, thing) - OnScreen(math.mul(align, tracker.Rotation), math.mul(align, tracker.Position) + origin, thing)));
            }
            float end = errors[errors.Count - 1];
            errors.Sort();
            float median = errors[errors.Count / 2];
            Debug.Log($"[AR] {name}: meleset median {median:0.00}%, p95 {errors[(int)(errors.Count * 0.95f)]:0.00}%, akhir {end:0.00}% lebar layar, " +
                      $"hilang {lost}/{errors.Count}, acuan {tracker.KeyCount}, {watch.Elapsed.TotalMilliseconds / errors.Count:0.0} md/gambar");
            Assert.Less(median, medianLimit, name);
            Assert.Less(end, endLimit, name + " di akhir");
            // Saat tertutup orang, pelacak boleh membeku sebentar asalkan kembali tepat.
            Assert.Less(lost, errors.Count / (people ? 3 : 10), name + " hilang");
        }

        [Test]
        public void Floating_LookAround([Values(false, true)] bool people, [Values(true, false)] bool sensor)
        {
            var path = new List<(float3x3, float3)>();
            for (int i = 0; i < 300; i++)
            {
                float t = i / 30f;
                path.Add((Turn(30f * math.sin(1.26f * t), 6f * math.sin(0.9f * t), 3f * math.sin(0.6f * t)), float3.zero));
            }
            Follow($"menoleh (orang lewat {people}, sensor {sensor})", ArAnchorMode.Floating, path, people, sensor, 1.5f, 3f);
        }

        [Test]
        public void Surface_WalkAround_FullCircle()
        {
            var path = new List<(float3x3, float3)>();
            for (int i = 0; i < 480; i++)
            {
                float a = math.radians(360f * i / 480f), t = i / 30f;
                var c = new float3(1.2f * math.sin(a), -1f + 0.03f * math.sin(t * 6f), -1.2f * math.cos(a));
                path.Add((Look(c, new float3(0.05f * math.sin(t * 1.7f), -0.1f, 0)), c));
            }
            Follow("keliling 360 derajat", ArAnchorMode.Surface, path, false, true, 2f, 4f);
        }

        [Test]
        public void Surface_ApproachAndReturn([Values(false, true)] bool people)
        {
            var path = new List<(float3x3, float3)>();
            for (int i = 0; i < 180; i++)
            {
                float s = math.sin(math.PI * i / 180f);
                s *= s;
                var c = new float3(0.2f * s, -1f + 0.5f * s, -1.2f + 0.6f * s);
                path.Add((Look(c, new float3(0, -0.1f, 0)), c));
            }
            Follow($"mendekat-menjauh (orang lewat {people})", ArAnchorMode.Surface, path, people, true, 2f, 3f);
        }

        [Test]
        public void PlainWall_IsRefused()
        {
            var img = new float[W * H];
            for (int i = 0; i < img.Length; i++) img[i] = 180f;
            Assert.IsFalse(new ArPoseTracker(W, H, F).Place(img, ArAnchorMode.Floating, new float3(0, 1, 0)));
        }
    }
}
