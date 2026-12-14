using System.Collections.Generic;
using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Garis orbit elips 3D sebagai pita (ribbon) dengan ketebalan konstan di layar.
    /// Mesh berisi ±256 titik yang disebar rata pada anomali eksentrik E (eksentrisitas & inklinasi asli);
    /// shader OrbitLine mengekstrusi pita di ruang layar, memberi pendar, ekor terang di belakang benda,
    /// dan memudarkan garis di sekitar benda.
    /// Sumber orbit: planet/planet katai (PlanetData, heliosentris) ATAU satelit (SatelliteBody, kerangka planet induk).
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class OrbitPath : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_OrbitColor");
        private static readonly int PlanetPosId = Shader.PropertyToID("_PlanetPos");
        private static readonly int PlanetRadiusId = Shader.PropertyToID("_PlanetRadius");
        private static readonly int PlanetUId = Shader.PropertyToID("_PlanetU");
        private static readonly int StyleId = Shader.PropertyToID("_OrbitStyle");
        private static readonly int StyleBId = Shader.PropertyToID("_OrbitStyleB");

        [SerializeField] private PlanetData data;
        [SerializeField] private SatelliteBody satellite;
        [SerializeField] private SimulationSettings settings;
        [SerializeField] private SimulationClock clock;
        [Tooltip("Pengali tebal & kepekatan (satelit: lebih tipis & redup).")]
        [SerializeField] private float styleScale = 1f;

        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock block;
        private Mesh mesh;

        public PlanetData Data => data;
        public SatelliteBody Satellite => satellite;
        public Mesh RibbonMesh => mesh;
        public float CurrentU { get; private set; }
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

        /// <summary>Bangun ulang mesh pita (panggil jika eksentrisitas/inklinasi/skala berubah).</summary>
        public void Rebuild()
        {
            if (!Valid) return;
            if (satellite != null) satellite.ApplyStatic();
            // Orbit sangat lonjong (komet) perlu titik lebih rapat agar tikungan perihelion tetap mulus.
            int n = Mathf.Max(32, satellite != null ? 128 : data.eccentricity > 0.5 ? 1024 : settings.orbitSegments);
            var pos = new List<Vector3>((n + 1) * 2);
            var next = new List<Vector3>((n + 1) * 2);
            var uv = new List<Vector2>((n + 1) * 2);
            for (int i = 0; i <= n; i++)
            {
                Vector3 p = PointAt(2.0 * System.Math.PI * i / n);
                Vector3 q = PointAt(2.0 * System.Math.PI * (i + 1) / n);
                for (int side = -1; side <= 1; side += 2)
                {
                    pos.Add(p);
                    next.Add(q);
                    uv.Add(new Vector2((float)i / n, side));
                }
            }
            var tris = new int[n * 6];
            for (int i = 0, k = 0; i < n; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                tris[k++] = a; tris[k++] = c; tris[k++] = b;
                tris[k++] = b; tris[k++] = c; tris[k++] = d;
            }

            string id = satellite != null ? satellite.Data.satelliteId : data.bodyId;
            if (mesh == null) mesh = new Mesh { name = "OrbitRibbon_" + id, hideFlags = HideFlags.DontSave };
            mesh.Clear();
            mesh.SetVertices(pos);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, next);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            var bounds = mesh.bounds;
            bounds.Expand(2f);
            mesh.bounds = bounds;
            GetComponent<MeshFilter>().sharedMesh = mesh;
            meshRenderer = GetComponent<MeshRenderer>();
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            meshRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            PushProperties(clock != null ? clock.DaysSinceJ2000 : SimulationClock.InitialDays(settings));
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
            double u = E / (2.0 * System.Math.PI);
            CurrentU = (float)(u - System.Math.Floor(u));
            Vector3 body = transform.TransformPoint(PointAt(E));
            Color c = satellite != null ? satellite.Data.orbitColor : data.orbitColor;
            float radius = satellite != null ? satellite.DisplayRadius : settings.DisplayRadius(data);
            block.SetColor(ColorId, c);
            block.SetVector(PlanetPosId, body);
            block.SetFloat(PlanetRadiusId, radius);
            block.SetFloat(PlanetUId, CurrentU);
            block.SetVector(StyleId, new Vector4(settings.orbitWidthPixels * Mathf.Lerp(0.75f, 1f, styleScale), settings.orbitGlowPixels * styleScale,
                settings.orbitBaseAlpha * Mathf.Lerp(0.8f, 1f, styleScale), settings.orbitGlowAlpha * styleScale));
            block.SetVector(StyleBId, new Vector4(settings.orbitTrailLength, settings.orbitPlanetFadeRadii, 1f - Fade, 0f));
            meshRenderer.SetPropertyBlock(block);
        }
    }
}
