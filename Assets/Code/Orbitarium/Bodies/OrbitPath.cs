using System.Collections.Generic;
using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Garis orbit elips 3D sebagai pita (ribbon) dengan ketebalan konstan di layar.
    /// Mesh hanya berisi pecahan putaran dari letak benda (-0,5..0,5), paling rapat di dekat benda; shader OrbitLine menghitung
    /// titik elipsnya RELATIF terhadap benda. Jadi garis selalu tepat melewati benda, mulus dari dekat, dan tidak bergetar
    /// walaupun benda bergerak cepat atau berada ribuan unit dari Matahari.
    /// Sumber orbit: planet/planet katai (PlanetData, heliosentris) ATAU satelit (SatelliteBody, kerangka planet induk).
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    [DefaultExecutionOrder(120)]   // setelah kamera (100) dan mode AR (110): tata surya sudah di letak akhirnya
    public class OrbitPath : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_OrbitColor");
        private static readonly int PlanetPosId = Shader.PropertyToID("_PlanetPos");
        private static readonly int PlanetRadiusId = Shader.PropertyToID("_PlanetRadius");
        private static readonly int StyleId = Shader.PropertyToID("_OrbitStyle");
        private static readonly int StyleBId = Shader.PropertyToID("_OrbitStyleB");
        private static readonly int AxisAId = Shader.PropertyToID("_OrbitA");
        private static readonly int AxisBId = Shader.PropertyToID("_OrbitB");
        private static readonly int AnomalyId = Shader.PropertyToID("_OrbitAnomaly");
        private static readonly int RadialId = Shader.PropertyToID("_OrbitRadial");

        [SerializeField] private PlanetData data;
        [SerializeField] private SatelliteBody satellite;
        [SerializeField] private SimulationSettings settings;
        [SerializeField] private SimulationClock clock;
        [Tooltip("Pengali tebal & kepekatan (satelit: lebih tipis & redup).")]
        [SerializeField] private float styleScale = 1f;

        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock block;
        [SerializeField, HideInInspector] private Mesh bakedRibbon;   // diisi hanya di salinan scene (build/Play), dipakai bersama

        private Mesh mesh;
        private Vector3 axisA, axisB;       // sumbu elips (setengah sumbu panjang & pendek) dalam ruang lokal

        public PlanetData Data => data;
        public SatelliteBody Satellite => satellite;
        public Mesh RibbonMesh => bakedRibbon != null ? bakedRibbon : mesh;

        // Orbit sangat lonjong (komet) perlu titik lebih rapat agar tikungan perihelion tetap mulus.
        /// <summary>Jumlah ruas pita; 0 bila datanya belum lengkap.</summary>
        public int SegmentCount => !Valid ? 0 : Mathf.Max(512, data != null && data.eccentricity > 0.5 ? 1024 : settings.orbitSegments);

        public void UseBakedRibbon(Mesh ribbon) => bakedRibbon = ribbon;
        /// <summary>0 = garis tidak terlihat, 1 = penuh; dipakai untuk memunculkan garis perlahan.</summary>
        public float Fade { get; set; } = 1f;

        public void Configure(PlanetData planetData, SimulationSettings simulationSettings, SimulationClock simulationClock, Material material)
        {
            data = planetData; satellite = null;
            settings = simulationSettings;
            clock = simulationClock;
            styleScale = 1f;
            GetComponent<MeshRenderer>().sharedMaterial = material;
            GetComponent<MeshFilter>().sharedMesh = null; // mesh pita dibuat saat runtime (tidak disimpan di scene)
        }

        public void ConfigureSatellite(SatelliteBody sat, SimulationSettings simulationSettings, SimulationClock simulationClock, Material material)
        {
            satellite = sat; data = null;
            settings = simulationSettings;
            clock = simulationClock;
            styleScale = 0.6f;
            GetComponent<MeshRenderer>().sharedMaterial = material;
            GetComponent<MeshFilter>().sharedMesh = null;
        }

        private void Start() => Rebuild();   // Start: SatelliteBody.ApplyStatic (jarak orbit tampil) sudah berjalan

        private void OnDestroy()
        {
            if (mesh == null) return;
            if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh);
        }

        private bool Valid => settings != null && (data != null || (satellite != null && satellite.Data != null));

        private Vector3 PointAt(double E) => satellite != null
            ? satellite.LocalPositionFromE(E)
            : KeplerOrbit.PositionFromEccentricAnomaly(data, settings, E);

        /// <summary>Hitung ulang orbit (panggil jika eksentrisitas/inklinasi/skala berubah).</summary>
        public void Rebuild()
        {
            if (!Valid) return;
            if (satellite != null) satellite.ApplyStatic();
            ReadAxes();
            if (bakedRibbon == null && mesh == null)
            {
                mesh = CreateRibbon(SegmentCount);
                mesh.hideFlags = HideFlags.DontSave;
            }
            GetComponent<MeshFilter>().sharedMesh = RibbonMesh;
            meshRenderer = GetComponent<MeshRenderer>();
            // Titiknya dihitung di GPU dan mesh-nya dipakai bersama, jadi batasnya diisi per benda dari elipsnya.
            var bounds = new Bounds(PointAt(0.0), Vector3.zero);
            for (int i = 1; i < 64; i++) bounds.Encapsulate(PointAt(2.0 * System.Math.PI * i / 64));
            bounds.Expand(2f + bounds.size.magnitude * 0.01f);
            meshRenderer.localBounds = bounds;
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            meshRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            PushProperties(clock != null ? clock.DaysSinceJ2000 : SimulationClock.InitialDays(settings));
        }

        /// <summary>Pita polos: isinya hanya bergantung pada jumlah ruas, jadi satu mesh cukup untuk semua orbit.</summary>
        public static Mesh CreateRibbon(int n)
        {
            var pos = new List<Vector3>((n + 1) * 2);
            var uv = new List<Vector2>((n + 1) * 2);
            for (int i = 0; i <= n; i++)
            {
                float x = 2f * i / n - 1f;
                float s = 0.5f * x * (0.1f + 0.9f * x * x);
                for (int side = -1; side <= 1; side += 2)
                {
                    pos.Add(Vector3.zero);
                    uv.Add(new Vector2(s, side));
                }
            }
            var tris = new int[n * 6];
            for (int i = 0, k = 0; i < n; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                tris[k++] = a; tris[k++] = c; tris[k++] = b;
                tris[k++] = b; tris[k++] = c; tris[k++] = d;
            }

            var ribbon = new Mesh { name = "OrbitRibbon_" + n };
            ribbon.SetVertices(pos);
            ribbon.SetUVs(0, uv);
            ribbon.SetTriangles(tris, 0);
            return ribbon;
        }

        /// <summary>Elips = pusat + axisA·cos E + axisB·sin E. Orbit RadialMapped (komet) disimpan dalam SA, dipetakan di shader.</summary>
        private void ReadAxes()
        {
            double a, e, inc, node, peri;
            if (satellite != null)
            {
                var d = satellite.Data;
                a = satellite.OrbitDisplayRadius; e = d.eccentricity;
                inc = d.inclinationDeg; node = d.ascendingNodeDeg; peri = d.argumentOfPeriapsisDeg;
            }
            else
            {
                a = data.distanceMode == DisplayDistanceMode.RadialMapped ? data.semiMajorAxisAU : settings.DisplaySemiMajorAxis(data);
                e = data.eccentricity;
                inc = data.inclinationDeg * settings.inclinationMultiplier;
                node = data.longitudeAscendingNodeDeg; peri = data.longitudePerihelionDeg - data.longitudeAscendingNodeDeg;
            }
            axisA = KeplerOrbit.PositionFromElements(a, 0.0, inc, node, peri, 0.0);
            axisB = KeplerOrbit.PositionFromElements(a * System.Math.Sqrt(1.0 - e * e), 0.0, inc, node, peri, System.Math.PI * 0.5);
        }

        private void LateUpdate()
        {
            if (clock == null || !Valid) return;
            if (meshRenderer != null && !meshRenderer.enabled) return;   // disembunyikan (satelit jauh)
            PushProperties(satellite != null ? satellite.DisplayDays : clock.DaysSinceJ2000);
        }

        private void PushProperties(double days)
        {
            if (meshRenderer == null || !Valid) return;
            block ??= new MaterialPropertyBlock();
            double E = satellite != null ? satellite.EccentricAnomalyAt(days) : KeplerOrbit.EccentricAnomalyAt(data, days);
            Vector3 body = transform.TransformPoint(PointAt(E));
            Color c = satellite != null ? satellite.Data.orbitColor : data.orbitColor;
            float radius = satellite != null ? satellite.DisplayRadius : settings.DisplayRadius(data);
            block.SetColor(ColorId, c);
            block.SetVector(PlanetPosId, body);
            block.SetFloat(PlanetRadiusId, radius);
            bool radial = data != null && data.distanceMode == DisplayDistanceMode.RadialMapped;
            float ecc = (float)(satellite != null ? satellite.Data.eccentricity : data.eccentricity);
            block.SetVector(AxisAId, axisA);
            block.SetVector(AxisBId, axisB);
            block.SetVector(AnomalyId, new Vector4((float)System.Math.Sin(E), (float)System.Math.Cos(E), ecc, radial ? 1f : 0f));
            block.SetVector(RadialId, new Vector4(settings.innerUnitsPerAU, Mathf.Max(0.01f, settings.linearLimitAU), settings.outerExponent, 0f));
            block.SetVector(StyleId, new Vector4(settings.orbitWidthPixels * Mathf.Lerp(0.75f, 1f, styleScale), settings.orbitGlowPixels * styleScale,
                settings.orbitBaseAlpha * Mathf.Lerp(0.8f, 1f, styleScale), settings.orbitGlowAlpha * styleScale));
            block.SetVector(StyleBId, new Vector4(settings.orbitTrailLength, settings.orbitPlanetFadeRadii, 1f - Fade, 0f));
            meshRenderer.SetPropertyBlock(block);
        }
    }
}
