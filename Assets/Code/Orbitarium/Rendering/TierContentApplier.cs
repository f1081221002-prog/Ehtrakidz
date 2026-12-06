using System.Collections.Generic;
using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Menyesuaikan isi scene dengan tingkat grafis:
    /// Low = tanpa awan & cangkang atmosfer, cincin berlapis diganti mesh 1 lapis;
    /// Medium = semua aktif; High = + peta siang Bumi 4K (dimuat dari Resources hanya saat High, dilepas saat turun).
    /// </summary>
    public class TierContentApplier : MonoBehaviour
    {
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");

        [System.Serializable]
        public class RingSwap
        {
            public MeshFilter filter;
            public Mesh fullMesh;
            public Mesh lowMesh;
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
        [SerializeField] private MeshRenderer earthBody;
        [Tooltip("Path Resources tekstur 4K Bumi (tanpa ekstensi).")]
        [SerializeField] private string earthHighResPath = "Orbitarium/Earth_Day_4k";

        [Header("LOD ukuran layar (Medium/High)")]
        [Tooltip("Bola/cincin tebal yang radiusnya di layar di bawah nilai ini (piksel pada layar 1080p) memakai mesh low-poly.")]
        [SerializeField] private float lodLowBelowPixels = 48f;
        [SerializeField] private float lodHysteresis = 1.25f;
        [SerializeField] private int lodEveryFrames = 6;

        private Texture2D earth4k;
        private MaterialPropertyBlock block;
        private GraphicsTier tierNow = GraphicsTier.Medium;
        private Camera cam;
        private readonly Dictionary<MeshFilter, bool> lodLow = new Dictionary<MeshFilter, bool>();

        /// <summary>Jumlah filter yang saat ini memakai mesh low-poly karena LOD (untuk uji/diagnostik).</summary>
        public int LowLodCount { get; private set; }

        public bool EarthHighResLoaded => earth4k != null;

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
            ReleaseEarthHighRes();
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
            foreach (var go in mediumAndUp) if (go != null && go.activeSelf == low) go.SetActive(!low);
            foreach (var r in ringSwaps)
                if (r != null && r.filter != null) r.filter.sharedMesh = low && r.lowMesh != null ? r.lowMesh : r.fullMesh;
            if (sphereFull != null && sphereLow != null)
                foreach (var f in sphereFilters)
                    if (f != null) f.sharedMesh = low ? sphereLow : sphereFull;

            if (tier == GraphicsTier.High) LoadEarthHighRes();
            else ReleaseEarthHighRes();
        }

        private void LoadEarthHighRes()
        {
            if (earthBody == null || earth4k != null) return;
            earth4k = Resources.Load<Texture2D>(earthHighResPath);
            if (earth4k == null) return;
            block ??= new MaterialPropertyBlock();
            earthBody.GetPropertyBlock(block);
            block.SetTexture(BaseMapId, earth4k);
            earthBody.SetPropertyBlock(block);
        }

        private void ReleaseEarthHighRes()
        {
            if (earth4k == null) return;
            if (earthBody != null) earthBody.SetPropertyBlock(null);
            Resources.UnloadAsset(earth4k);
            earth4k = null;
        }
    }
}
