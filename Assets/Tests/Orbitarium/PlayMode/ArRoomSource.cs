using Unity.Mathematics;
using UnityEngine;

namespace Ethrakidz.Orbitarium.Tests
{
    /// <summary>Ruangan buatan sebagai pengganti kamera HP: lantai ubin di y = 0 (y ke bawah) dan dinding jauh bercorak.</summary>
    public class ArRoomSource : ArCameraSource
    {
        public float3x3 R = float3x3.identity;
        public float3 C = new float3(0, -1, 0);
        public bool Blank;
        public bool IsOpened;
        public string Message;

        private Texture2D texture;
        private Color32[] colors;

        public override string Problem => Message;
        public override Texture Texture => texture;

        public override void Open()
        {
            IsOpened = true;
            Width = 160; Height = 120;
            Focal = 125.6f;
            UprightAspect = 4f / 3f;
            Gray = new float[Width * Height];
            colors = new Color32[Width * Height];
            if (texture == null) texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
        }

        public override void Close() => IsOpened = false;

        private void OnDestroy() => Destroy(texture);

        public override bool TryGetFrame()
        {
            if (!IsOpened || Message != null) return false;
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    float sum = 0f;
                    for (int s = 0; s < 4; s++)
                    {
                        float3 d = math.mul(R, new float3((x + 0.25f + 0.5f * (s & 1) - Width / 2f) / Focal, (y + 0.25f + 0.5f * (s >> 1) - Height / 2f) / Focal, 1f));
                        sum += Blank ? 128f : d.y > 0.02f ? Floor((C - d * (C.y / d.y)).xz + 20f) : Far(math.normalize(d));
                    }
                    Gray[y * Width + x] = sum * 0.25f;
                    byte v = (byte)(sum * 0.25f);
                    colors[(Height - 1 - y) * Width + x] = new Color32(v, v, v, 255);
                }
            texture.SetPixels32(colors);
            texture.Apply();
            return true;
        }

        private static float Value(float2 q) => math.frac(math.sin(math.dot(q, new float2(127.1f, 311.7f))) * 43758.5453f);

        private static float Noise(float2 p, float cell)
        {
            p /= cell;
            float2 i = math.floor(p), f = p - i;
            f = f * f * (3f - 2f * f);
            return math.lerp(math.lerp(Value(i), Value(i + new float2(1, 0)), f.x), math.lerp(Value(i + new float2(0, 1)), Value(i + new float2(1, 1)), f.x), f.y);
        }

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
    }
}
