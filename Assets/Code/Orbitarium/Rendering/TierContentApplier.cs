using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Menyesuaikan isi scene dengan tingkat grafis:
    /// Low = tanpa awan & cangkang atmosfer, cincin berlapis diganti mesh 1 lapis;
    /// Medium = semua aktif; High = + peta siang Bumi 4K serta Jupiter & Saturnus 4K
    /// (dimuat dari Resources hanya saat High, dilepas saat turun).
    /// Benda kecil tak beraturan (Phobos, Deimos, Proteus, Nereid, inti Halley) memakai mesh bentuknya sendiri,
    /// dengan versi low-poly untuk Low dan untuk LOD ukuran layar.
    /// </summary>
    // Setelah OrbitCameraController (100): LOD ukuran layar harus memakai posisi kamera frame INI. Kalau tidak,
    // saat waktu berjalan cepat benda yang difokus (mis. Phobos) sudah pindah beberapa unit sementara kamera
    // masih di posisi frame lalu → dianggap jauh/kecil → tertahan di mesh low-poly.
    [DefaultExecutionOrder(200)]
    public class TierContentApplier : MonoBehaviour
    {
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        // Dibaca shader Matahari (OrbitariumNoise.hlsl): 1 = Rendah, jalur ringan (tanpa prominensa/fakula, noise 1 oktaf).
        private static readonly int LowTierId = Shader.PropertyToID("_OrbitariumLowTier");

        [System.Serializable]
        public class RingSwap
        {
            public MeshFilter filter;
            public Mesh fullMesh;
            public Mesh lowMesh;
        }

        /// <summary>Mesh bentuk tak beraturan: versi penuh (Medium/High) dan low-poly (Low/LOD).</summary>
        [System.Serializable]
        public class ShapeSwap
        {
            public MeshFilter filter;
            public Mesh fullMesh;
            public Mesh lowMesh;
        }

        /// <summary>Tekstur warna resolusi tinggi (Resources) yang hanya dipakai di High.</summary>
        [System.Serializable]
        public class HighResSwap
        {
            public MeshRenderer renderer;
            [Tooltip("Path Resources tanpa ekstensi, mis. Orbitarium/Jupiter_Color_4k.")]
            public string resourcePath;
            [System.NonSerialized] public Texture2D loaded;
        }

        [SerializeField] private OrbitariumPipelineSwitcher switcher;
        [SerializeField] private List<GameObject> mediumAndUp = new List<GameObject>();   // awan, atmosfer
        [SerializeField] private List<RingSwap> ringSwaps = new List<RingSwap>();
        [Tooltip("Mesh bola Matahari/planet: Low memakai versi low-poly (64×32) alih-alih 128×64.")]
        [SerializeField] private List<MeshFilter> sphereFilters = new List<MeshFilter>();
        [SerializeField] private Mesh sphereFull;
        [SerializeField] private Mesh sphereLow;

        public void ConfigureSpheres(List<MeshFilter> filters, Mesh full, Mesh low)
        {
            sphereFilters = filters; sphereFull = full; sphereLow = low;
        }

        [Tooltip("Benda kecil tak beraturan: mesh bentuk sendiri (penuh / low-poly).")]
        [SerializeField] private List<ShapeSwap> shapeSwaps = new List<ShapeSwap>();
        public void ConfigureShapes(List<ShapeSwap> swaps) => shapeSwaps = swaps;

        [Tooltip("Tekstur 4K tambahan khusus High (Jupiter, Saturnus).")]
        [SerializeField] private List<HighResSwap> highResSwaps = new List<HighResSwap>();
        public void ConfigureHighRes(List<HighResSwap> swaps) => highResSwaps = swaps;

        /// <summary>Jumlah tekstur 4K tambahan yang sedang dimuat (untuk uji/diagnostik).</summary>
        public int ExtraHighResLoaded { get; private set; }

        [SerializeField] private MeshRenderer earthBody;
        [Tooltip("Path Resources tekstur 4K Bumi (tanpa ekstensi).")]
        [SerializeField] private string earthHighResPath = "Orbitarium/Earth_Day_4k";

        [Header("LOD ukuran layar (Medium/High)")]
        [Tooltip("Bola/cincin tebal yang radiusnya di layar di bawah nilai ini (piksel pada layar 1080p) memakai mesh low-poly.")]
        [SerializeField] private float lodLowBelowPixels = 48f;
        [SerializeField] private float lodHysteresis = 1.25f;
        [SerializeField] private int lodEveryFrames = 6;

        private Texture2D earth4k;
        private Coroutine highResRoutine;
        private MaterialPropertyBlock block;
        private GraphicsTier tierNow = GraphicsTier.Medium;
        private Camera cam;
        private readonly Dictionary<MeshFilter, bool> lodLow = new Dictionary<MeshFilter, bool>();

        /// <summary>Jumlah filter yang saat ini memakai mesh low-poly karena LOD (untuk uji/diagnostik).</summary>
        public int LowLodCount { get; private set; }

        public bool EarthHighResLoaded => earth4k != null;

        /// <summary>Tekstur 4K masih dimuat di latar.</summary>
        public bool HighResLoading => highResRoutine != null;

        /// <summary>Benda yang sedang memakai tekstur 4K.</summary>
        public IEnumerable<MeshRenderer> HighResRenderers
        {
            get
            {
                if (earth4k != null) yield return earthBody;
                foreach (var h in highResSwaps) if (h != null && h.loaded != null) yield return h.renderer;
            }
        }

        public void Configure(OrbitariumPipelineSwitcher pipelineSwitcher, List<GameObject> optional, List<RingSwap> rings, MeshRenderer earth)
        {
            switcher = pipelineSwitcher; mediumAndUp = optional; ringSwaps = rings; earthBody = earth;
        }

        private void OnEnable()
        {
            if (switcher == null) return;
            switcher.TierChanged += Apply;
            if (switcher.IsApplied) Apply(switcher.CurrentTier);
        }

        private void OnDisable()
        {
            if (switcher != null) switcher.TierChanged -= Apply;
            if (highResRoutine != null) StopCoroutine(highResRoutine);
            highResRoutine = null;
            ReleaseHighRes();
        }

        private void LateUpdate()
        {
            if (tierNow == GraphicsTier.Low || sphereLow == null || sphereFull == null) return;
            if (lodEveryFrames > 1 && Time.frameCount % lodEveryFrames != 0) return;
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            float pxPerUnitAt1 = Screen.height * 0.5f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float threshold = lodLowBelowPixels * Screen.height / 1080f;
            Vector3 camPos = cam.transform.position;
            int lowCount = 0;
            foreach (var f in sphereFilters)
            {
                if (f == null) continue;
                bool useLow = IsSmall(f.transform, f.transform.lossyScale.x * 0.5f, camPos, pxPerUnitAt1, threshold, f);
                var target = useLow ? sphereLow : sphereFull;
                if (f.sharedMesh != target) f.sharedMesh = target;
                if (useLow) lowCount++;
            }
            foreach (var r in ringSwaps)
            {
                if (r == null || r.filter == null || r.lowMesh == null) continue;
                // Radius luar cincin (satuan mesh × skala) menentukan ukuran di layar.
                float radius = r.fullMesh.bounds.extents.x * r.filter.transform.lossyScale.x;
                bool useLow = IsSmall(r.filter.transform, radius, camPos, pxPerUnitAt1, threshold, r.filter);
                var target = useLow ? r.lowMesh : r.fullMesh;
                if (r.filter.sharedMesh != target) r.filter.sharedMesh = target;
                if (useLow) lowCount++;
            }
            foreach (var s in shapeSwaps)
            {
                if (s == null || s.filter == null || s.fullMesh == null || s.lowMesh == null) continue;
                bool useLow = IsSmall(s.filter.transform, s.filter.transform.lossyScale.x * 0.5f, camPos, pxPerUnitAt1, threshold, s.filter);
                var target = useLow ? s.lowMesh : s.fullMesh;
                if (s.filter.sharedMesh != target) s.filter.sharedMesh = target;
                if (useLow) lowCount++;
            }
            LowLodCount = lowCount;
        }

        private bool IsSmall(Transform t, float worldRadius, Vector3 camPos, float pxPerUnitAt1, float threshold, MeshFilter key)
        {
            float dist = Mathf.Max(0.01f, Vector3.Distance(camPos, t.position));
            float px = worldRadius / dist * pxPerUnitAt1;
            lodLow.TryGetValue(key, out bool wasLow);
            // Histeresis: kembali ke mesh penuh hanya setelah cukup besar, agar tidak berkedip bolak-balik.
            bool low = wasLow ? px < threshold * lodHysteresis : px < threshold;
            lodLow[key] = low;
            return low;
        }

        public void Apply(GraphicsTier tier)
        {
            tierNow = tier;
            lodLow.Clear();
            bool low = tier == GraphicsTier.Low;
            Shader.SetGlobalFloat(LowTierId, low ? 1f : 0f);
            foreach (var go in mediumAndUp) if (go != null && go.activeSelf == low) go.SetActive(!low);
            foreach (var r in ringSwaps)
                if (r != null && r.filter != null) r.filter.sharedMesh = low && r.lowMesh != null ? r.lowMesh : r.fullMesh;
            if (sphereFull != null && sphereLow != null)
                foreach (var f in sphereFilters)
                    if (f != null) f.sharedMesh = low ? sphereLow : sphereFull;
            foreach (var s in shapeSwaps)
                if (s != null && s.filter != null && s.fullMesh != null)
                    s.filter.sharedMesh = low && s.lowMesh != null ? s.lowMesh : s.fullMesh;

            if (tier != GraphicsTier.High) ReleaseHighRes();
            else if (highResRoutine == null) highResRoutine = StartCoroutine(LoadHighRes());
        }

        /// <summary>
        /// Tekstur 4K dimuat di latar satu per satu: planet memakai tekstur biasa dulu, lalu menajam. Dulu semuanya dimuat sekaligus
        /// dan layar berhenti sepertiga detik. Tingkat boleh berubah selagi memuat; hasil yang tidak jadi dipakai langsung dilepas.
        /// </summary>
        private IEnumerator LoadHighRes()
        {
            if (earthBody != null && earth4k == null)
            {
                var request = Resources.LoadAsync<Texture2D>(earthHighResPath);
                yield return request;
                if (tierNow == GraphicsTier.High) Show(earthBody, earth4k = request.asset as Texture2D);
                else Unload(request.asset);
            }
            foreach (var h in highResSwaps)
            {
                if (tierNow != GraphicsTier.High) break;
                if (h == null || h.renderer == null || string.IsNullOrEmpty(h.resourcePath) || h.loaded != null) continue;
                var request = Resources.LoadAsync<Texture2D>(h.resourcePath);
                yield return request;
                if (tierNow != GraphicsTier.High) { Unload(request.asset); break; }
                h.loaded = request.asset as Texture2D;
                if (h.loaded == null) continue;
                Show(h.renderer, h.loaded);
                ExtraHighResLoaded++;
            }
            highResRoutine = null;
        }

        private void Show(MeshRenderer target, Texture2D texture)
        {
            if (texture == null) return;
            // Blok yang ada (data gerhana) dipertahankan; hanya peta warna yang diganti.
            block ??= new MaterialPropertyBlock();
            target.GetPropertyBlock(block);
            block.SetTexture(BaseMapId, texture);
            target.SetPropertyBlock(block);
        }

        private static void Unload(Object asset)
        {
            if (asset != null) Resources.UnloadAsset(asset);
        }

        private void ReleaseHighRes()
        {
            if (earth4k != null)
            {
                if (earthBody != null) earthBody.SetPropertyBlock(null);
                Unload(earth4k);
                earth4k = null;
            }
            foreach (var h in highResSwaps)
            {
                if (h == null || h.loaded == null) continue;
                // Blok dikosongkan (data gerhana diisi ulang EclipseShadowSystem pada frame berikutnya).
                if (h.renderer != null) h.renderer.SetPropertyBlock(null);
                Unload(h.loaded);
                h.loaded = null;
            }
            ExtraHighResLoaded = 0;
        }
    }
}
