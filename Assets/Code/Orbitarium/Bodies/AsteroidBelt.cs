using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Sabuk asteroid utama (antara Mars dan Jupiter) yang hemat:
    /// - semua asteroid digabung dalam SATU mesh (1 draw call), dibuat saat runtime dengan seed tetap (tidak ada aset besar);
    /// - orbit Kepler tiap asteroid dihitung di GPU (vertex shader AsteroidBelt) dari elemen orbit yang disimpan di UV,
    ///   sehingga CPU tidak menghitung posisi apa pun per frame dan tidak ada alokasi memori per frame;
    /// - jumlah yang digambar mengikuti tingkat grafis (rentang index submesh, tanpa membuat mesh baru);
    /// - sebaran a mengikuti DeMeo & Carry (2014) dengan celah Kirkwood (resonansi 3:1, 5:2, 7:3, 2:1 dengan Jupiter).
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class AsteroidBelt : MonoBehaviour
    {
        private static readonly int DaysId = Shader.PropertyToID("_OrbitariumDays");

        [SerializeField] private SimulationSettings settings;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private OrbitariumPipelineSwitcher switcher;
        [SerializeField] private int seed = 20261204;

        // Celah Kirkwood (SA, setengah lebar) dari resonansi gerak rata-rata dengan Jupiter.
        private static readonly Vector2[] KirkwoodGaps =
            { new Vector2(2.502f, 0.025f), new Vector2(2.825f, 0.018f), new Vector2(2.958f, 0.014f), new Vector2(3.279f, 0.03f) };

        private Mesh mesh;
        private int totalCount;
        private const int VertsPerRock = 12, IndicesPerRock = 60;

        public int DrawnCount { get; private set; }
        public float InnerDisplayRadius => settings.DisplaySemiMajorAxis(settings.beltInnerAU);
        public float OuterDisplayRadius => settings.DisplaySemiMajorAxis(settings.beltOuterAU);

        public void Configure(SimulationSettings simulationSettings, SimulationClock simulationClock, OrbitariumPipelineSwitcher pipelineSwitcher)
        {
            settings = simulationSettings; clock = simulationClock; switcher = pipelineSwitcher;
            GetComponent<MeshFilter>().sharedMesh = null;   // dibuat saat runtime
        }

        private void Awake() => Build();

        private void OnEnable()
        {
            if (switcher != null) switcher.TierChanged += ApplyTier;
            if (switcher != null && switcher.IsApplied) ApplyTier(switcher.CurrentTier);
        }

        private void OnDisable()
        {
            if (switcher != null) switcher.TierChanged -= ApplyTier;
        }

        private void OnDestroy()
        {
            if (mesh == null) return;
            if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh);
        }

        private void LateUpdate()
        {
            if (clock != null) Shader.SetGlobalFloat(DaysId, (float)clock.DaysSinceJ2000);
        }

        public void ApplyTier(GraphicsTier tier)
        {
            if (mesh == null || settings == null) return;
            int n = tier == GraphicsTier.Low ? settings.asteroidCountLow : tier == GraphicsTier.Medium ? settings.asteroidCountMedium : settings.asteroidCountHigh;
            n = Mathf.Clamp(n, 0, totalCount);
            DrawnCount = n;
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, n * IndicesPerRock), MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
        }

        private float SampleSemiMajorAxis(System.Random r)
        {
            // Kepadatan dasar: naik dari tepi dalam, puncak di tengah sabuk; celah Kirkwood sangat jarang.
            for (int guard = 0; guard < 100; guard++)
            {
                float a = Mathf.Lerp(settings.beltInnerAU, settings.beltOuterAU, (float)r.NextDouble());
                float t = Mathf.InverseLerp(settings.beltInnerAU, settings.beltOuterAU, a);
                float density = 0.45f + 0.55f * Mathf.Sin(t * Mathf.PI);
                foreach (var g in KirkwoodGaps)
                    if (Mathf.Abs(a - g.x) < g.y) density *= 0.06f;
                if (r.NextDouble() < density) return a;
            }
            return 2.7f;
        }

        private static float Rayleigh(System.Random r, float sigma) =>
            sigma * Mathf.Sqrt(-2f * Mathf.Log(Mathf.Max(1e-6f, 1f - (float)r.NextDouble())));

        public void Build()
        {
            if (settings == null) return;
            totalCount = Mathf.Max(settings.asteroidCountHigh, Mathf.Max(settings.asteroidCountMedium, settings.asteroidCountLow));
            var r = new System.Random(seed);

            // Ikosahedron dasar (12 titik, 20 segitiga).
            float p = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var ico = new[]
            {
                new Vector3(-1, p, 0), new Vector3(1, p, 0), new Vector3(-1, -p, 0), new Vector3(1, -p, 0),
                new Vector3(0, -1, p), new Vector3(0, 1, p), new Vector3(0, -1, -p), new Vector3(0, 1, -p),
                new Vector3(p, 0, -1), new Vector3(p, 0, 1), new Vector3(-p, 0, -1), new Vector3(-p, 0, 1),
            };
            for (int i = 0; i < ico.Length; i++) ico[i] = ico[i].normalized;
            int[] icoTris =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
            };

            int vCount = totalCount * VertsPerRock;
            var verts = new List<Vector3>(vCount);
            var normals = new List<Vector3>(vCount);
            var colors = new List<Color32>(vCount);
            var uv0 = new List<Vector4>(vCount);   // a_tampil, e, M0 (rad), n (rad/hari)
            var uv1 = new List<Vector4>(vCount);   // i, Ω, ω (rad), laju putar (rad/detik)
            var uv2 = new List<Vector2>(vCount);   // radius tampil, seed sumbu putar
            var tris = new int[totalCount * IndicesPerRock];

            for (int k = 0; k < totalCount; k++)
            {
                float a = SampleSemiMajorAxis(r);
                float e = Mathf.Min(0.3f, Rayleigh(r, 0.08f));
                float inc = Mathf.Min(30f, Rayleigh(r, 7f)) * Mathf.Deg2Rad;
                float node = (float)r.NextDouble() * Mathf.PI * 2f;
                float argp = (float)r.NextDouble() * Mathf.PI * 2f;
                float m0 = (float)r.NextDouble() * Mathf.PI * 2f;
                float periodDays = 365.25636f * Mathf.Pow(a, 1.5f);          // Hukum Kepler III
                float n = Mathf.PI * 2f / periodDays;
                float aDisp = settings.DisplaySemiMajorAxis(a);
                // Ukuran tampil: banyak yang kecil, sedikit yang besar (lebih kecil dari Ceres).
                float size = Mathf.Lerp(0.03f, 0.16f, Mathf.Pow((float)r.NextDouble(), 3f));
                float spin = Mathf.Lerp(0.2f, 1.6f, (float)r.NextDouble()) * (r.NextDouble() < 0.5 ? -1f : 1f);
                float axisSeed = (float)r.NextDouble() * 1000f;
                var stretch = new Vector3(Mathf.Lerp(0.7f, 1.4f, (float)r.NextDouble()), Mathf.Lerp(0.6f, 1.0f, (float)r.NextDouble()), Mathf.Lerp(0.7f, 1.2f, (float)r.NextDouble()));
                byte g = (byte)Mathf.Lerp(95, 175, (float)r.NextDouble());
                var col = new Color32((byte)Mathf.Min(255, g + 12), g, (byte)Mathf.Max(0, g - 14), 255);   // abu kecokelatan

                int baseV = verts.Count;
                for (int v = 0; v < VertsPerRock; v++)
                {
                    float bump = Mathf.Lerp(0.8f, 1.15f, (float)r.NextDouble());
                    Vector3 pv = Vector3.Scale(ico[v], stretch) * bump;
                    verts.Add(pv);
                    normals.Add(Vector3.Scale(ico[v], new Vector3(1f / stretch.x, 1f / stretch.y, 1f / stretch.z)).normalized);
                    colors.Add(col);
                    uv0.Add(new Vector4(aDisp, e, m0, n));
                    uv1.Add(new Vector4(inc, node, argp, spin));
                    uv2.Add(new Vector2(size, axisSeed));
                }
                for (int t = 0; t < IndicesPerRock; t++) tris[k * IndicesPerRock + t] = baseV + icoTris[t];
            }

            if (mesh == null) mesh = new Mesh { name = "AsteroidBelt_Runtime", hideFlags = HideFlags.DontSave };
            mesh.Clear();
            mesh.indexFormat = vCount > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uv0);
            mesh.SetUVs(1, uv1);
            mesh.SetUVs(2, uv2);
            mesh.SetTriangles(tris, 0, false);
            float outer = OuterDisplayRadius * 1.4f + 10f;
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(outer * 2f, outer, outer * 2f));
            GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = GetComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            ApplyTier(switcher != null && switcher.IsApplied ? switcher.CurrentTier : GraphicsTier.High);
        }
    }
}
