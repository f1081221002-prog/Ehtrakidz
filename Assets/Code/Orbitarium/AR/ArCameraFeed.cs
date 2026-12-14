using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Kamera belakang HP (atau webcam di laptop) lewat WebCamTexture, jadi jalan di semua HP berkamera.
    /// Gambarnya hanya diproses di memori: tidak disimpan dan tidak dikirim ke mana pun.
    /// </summary>
    public class ArCameraFeed : ArCameraSource
    {
        [Tooltip("Sudut pandang sisi panjang kamera (derajat). Kamera utama HP umumnya 62–68; tidak harus tepat.")]
        [SerializeField] private float longSideFov = 65f;
        [SerializeField] private int requestedWidth = 640;
        [SerializeField] private int requestedHeight = 480;

        private WebCamTexture webcam;
        private Color32[] pixels;
        private int[] samples;             // 4 contoh per piksel gambar analisis
        private int mapWidth, mapHeight, mapRotation;
        private bool mapMirrored, wanted;
        private string problem;

        public override string Problem => problem;
        public override Texture Texture => webcam;
        public override int TextureRotation => webcam != null ? ((webcam.videoRotationAngle % 360) + 360) % 360 : 0;
        public override bool TextureMirrored => webcam != null && webcam.videoVerticallyMirrored;

        public override void Open()
        {
            wanted = true;
            problem = null;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                var callbacks = new PermissionCallbacks();
                callbacks.PermissionGranted += _ => { if (wanted) StartCamera(); };
                callbacks.PermissionDenied += _ => problem = "Kamera belum diizinkan. Izinkan kamera di pengaturan HP, ya.";
                Permission.RequestUserPermission(Permission.Camera, callbacks);
                return;
            }
#endif
            StartCamera();
        }

        private void StartCamera()
        {
            if (webcam != null) return;
            var devices = WebCamTexture.devices;
            if (devices.Length == 0) { problem = "Kamera tidak ditemukan di HP ini."; return; }
            string name = devices[0].name;
            foreach (var d in devices)
                if (!d.isFrontFacing) { name = d.name; break; }   // kamera belakang pertama = kamera utama
            webcam = new WebCamTexture(name, requestedWidth, requestedHeight, 30);
            webcam.Play();
        }

        public override void Close()
        {
            wanted = false;
            if (webcam == null) return;
            webcam.Stop();
            Destroy(webcam);
            webcam = null;
            samples = null;
        }

        private void OnDisable() => Close();

        /// <summary>Aplikasi ditinggal (misalnya ada telepon): kamera dilepas sementara supaya bisa dipakai aplikasi lain.</summary>
        private void OnApplicationPause(bool paused)
        {
            if (webcam == null) return;
            if (paused) webcam.Stop(); else webcam.Play();
        }

        public override bool TryGetFrame()
        {
            if (webcam == null || !webcam.isPlaying || !webcam.didUpdateThisFrame || webcam.width < 64) return false;
            if (samples == null || mapWidth != webcam.width || mapHeight != webcam.height || mapRotation != TextureRotation || mapMirrored != TextureMirrored) BuildMap();
            webcam.GetPixels32(pixels);
            for (int i = 0, s = 0; i < Gray.Length; i++, s += 4)
            {
                int sum = 0;
                for (int k = 0; k < 4; k++)
                {
                    var p = pixels[samples[s + k]];
                    sum += p.r * 77 + p.g * 150 + p.b * 29;
                }
                Gray[i] = sum * (1f / 1024f);
            }
            return true;
        }

        /// <summary>Letak piksel kamera untuk tiap piksel gambar analisis (tegak); dihitung sekali per posisi layar.</summary>
        private void BuildMap()
        {
            mapWidth = webcam.width; mapHeight = webcam.height; mapRotation = TextureRotation; mapMirrored = TextureMirrored;
            pixels = new Color32[mapWidth * mapHeight];
            bool turned = mapRotation % 180 != 0;
            int w = turned ? mapHeight : mapWidth, h = turned ? mapWidth : mapHeight;
            float pixel = Mathf.Max(w, h) / (float)AnalysisSize;
            Width = Mathf.FloorToInt(w / pixel / 4f) * 4;
            Height = Mathf.FloorToInt(h / pixel / 4f) * 4;
            Focal = AnalysisSize * 0.5f / Mathf.Tan(longSideFov * 0.5f * Mathf.Deg2Rad);
            UprightAspect = w / (float)h;
            Gray = new float[Width * Height];
            samples = new int[Width * Height * 4];
            for (int y = 0, s = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    for (int k = 0; k < 4; k++, s++)
                    {
                        // Titik di gambar tegak, dari tengah, y ke atas, 0,5 = tepi.
                        var upright = new Vector2((x + 0.25f + 0.5f * (k & 1) - Width * 0.5f) * pixel / w, (Height * 0.5f - y - 0.25f - 0.5f * (k >> 1)) * pixel / h);
                        Vector2 t = ToTexture(upright, mapRotation, mapMirrored);
                        int tx = Mathf.Clamp((int)(t.x * mapWidth), 0, mapWidth - 1), ty = Mathf.Clamp((int)(t.y * mapHeight), 0, mapHeight - 1);
                        samples[s] = ty * mapWidth + tx;
                    }
        }

        /// <summary>Titik gambar tegak (dari tengah, -0,5..0,5) → uv tekstur kamera. Rumus yang sama dipakai shader latar.</summary>
        public static Vector2 ToTexture(Vector2 upright, int rotation, bool mirrored)
        {
            float a = rotation * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            var q = new Vector2(upright.x * c - upright.y * s, upright.x * s + upright.y * c);
            if (mirrored) q.y = -q.y;
            return q + new Vector2(0.5f, 0.5f);
        }
    }
}
