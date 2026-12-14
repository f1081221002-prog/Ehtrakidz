using System.Collections.Generic;
using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Bayangan gerhana & transit satelit (dihitung analitis di shader, lihat OrbitariumEclipse.hlsl).
    /// - Planet ber-satelit menerima bayangan satelitnya (transit: titik hitam di Jupiter/Saturnus, dst.).
    /// - Satelit menerima bayangan planet induknya (mis. Io masuk bayangan Jupiter).
    /// - Bumi–Bulan memakai ukuran & jarak ASLI (km), bukan ukuran tampil, sehingga gerhana Matahari
    ///   (bayangan Bulan di Bumi) dan gerhana Bulan (Bulan masuk umbra Bumi, merah tembaga) hanya terjadi
    ///   pada tanggal yang benar dan dengan ukuran umbra/penumbra yang benar.
    /// Satelit lain memakai ukuran tampil (ilustrasi; fasenya juga ilustrasi).
    /// Juga cahaya pantulan planet induk di sisi malam satelit (earthshine, dijelaskan Leonardo da Vinci):
    /// arah ke planet + fraksi piringan planet yang terang dilihat dari satelit (paling kuat saat Bulan sabit tipis
    /// = "Bumi purnama" dilihat dari Bulan, nol saat Bulan purnama). Kekuatannya dari rasio fisik albedo × (R/d)²,
    /// dikompres logaritmik agar tetap terlihat: Bulan samar, Io (Jupiter besar di langitnya) lebih jelas.
    /// Data dikirim lewat MaterialPropertyBlock (blok yang sudah ada, mis. peta Bumi 4K, dipertahankan).
    /// </summary>
    [DefaultExecutionOrder(100)]   // setelah PlanetBody (0) & SatelliteBody (50) memperbarui posisi
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Unity 7 siap: statis di sini hanya ID shader/konstanta (lihat README)
    public class EclipseShadowSystem : MonoBehaviour
    {
        private static readonly int CastersId = Shader.PropertyToID("_EclCasters");
        private static readonly int SunId = Shader.PropertyToID("_EclSun");
        private static readonly int ParamsId = Shader.PropertyToID("_EclParams");
        private static readonly int ShineDirId = Shader.PropertyToID("_ShineDir");
        private static readonly int ShineColorId = Shader.PropertyToID("_ShineColor");

        // Albedo geometrik (NASA Planetary Fact Sheet; Pluto ±0,5) dan warna cahaya pantul planet induk.
        private static readonly Dictionary<string, (float albedo, Color tint)> PlanetLight = new Dictionary<string, (float, Color)>
        {
            ["Earth"] = (0.434f, new Color(0.72f, 0.84f, 1.0f)),
            ["Mars"] = (0.170f, new Color(1.0f, 0.72f, 0.52f)),
            ["Jupiter"] = (0.538f, new Color(1.0f, 0.92f, 0.78f)),
            ["Saturn"] = (0.499f, new Color(1.0f, 0.93f, 0.76f)),
            ["Uranus"] = (0.488f, new Color(0.72f, 0.92f, 1.0f)),
            ["Neptune"] = (0.442f, new Color(0.62f, 0.76f, 1.0f)),
            ["Pluto"] = (0.52f, new Color(1.0f, 0.9f, 0.8f)),
        };

        private const double SunRadiusKm = 695700.0;
        private const double KmPerAU = 149597870.7;
        [Tooltip("Pembesaran umbra Bumi oleh atmosfer (aturan Danjon ±2%).")]
        [SerializeField] private float earthShadowEnlargement = 1.02f;
        [Tooltip("Kekuatan cahaya merah di umbra saat gerhana Bulan total.")]
        [SerializeField] private float lunarEclipseRed = 1f;
        [Tooltip("Pengali cahaya pantulan planet induk di sisi malam satelit (earthshine). 0 = mati.")]
        [SerializeField] private float planetshineScale = 1f;

        private enum Mode { Display, EarthReal, MoonReal }

        private class Receiver
        {
            public Renderer[] renderers;
            public Transform center;
            public PlanetBody planet;          // penerima planet, atau induk satelit
            public SatelliteBody satellite;    // penerima satelit (null jika planet)
            public readonly List<SatelliteBody> casters = new List<SatelliteBody>();
            public Mode mode;
            public float shineStrength;        // satelit: kekuatan earthshine saat planet "purnama"
            public Color shineColor;
        }

        /// <summary>Kekuatan earthshine/planetshine tampil (0–0,2) dari rasio fisik albedo × (R_planet / jarak)².</summary>
        public static float PlanetshineStrength(float albedo, double planetRadiusKm, double distanceKm)
        {
            if (albedo <= 0f || distanceKm <= 0.0) return 0f;
            double ratio = albedo * (planetRadiusKm / distanceKm) * (planetRadiusKm / distanceKm);
            return Mathf.Clamp(0.05f + 0.035f * (float)System.Math.Log10(ratio / 1e-4), 0f, 0.2f);
        }

        private readonly List<Receiver> receivers = new List<Receiver>();
        private readonly Vector4[] casterBuf = new Vector4[4];
        private MaterialPropertyBlock block;
        private SunBody sun;
        private SimulationClock clock;

        private void Start() => Collect();

        /// <summary>Kumpulkan semua planet ber-satelit dan satelit di scene (sekali; panggil ulang jika scene dibangun ulang).</summary>
        public void Collect()
        {
            receivers.Clear();
            sun = FindAnyObjectByType<SunBody>();
            clock = FindAnyObjectByType<SimulationClock>();
            var sats = FindObjectsByType<SatelliteBody>();
            var planets = new Dictionary<PlanetBody, Receiver>();
            foreach (var s in sats)
            {
                if (s.Parent == null || s.FocusTransform == null) continue;
                if (!planets.TryGetValue(s.Parent, out var pr))
                {
                    pr = new Receiver { planet = s.Parent, center = s.Parent.SpinRoot, mode = Mode.Display };
                    pr.renderers = PlanetRenderers(s.Parent);
                    planets[s.Parent] = pr;
                    receivers.Add(pr);
                }
                pr.casters.Add(s);
                if (s.Data.lunarEphemeris) pr.mode = Mode.EarthReal;

                var mr = s.FocusTransform.GetComponent<Renderer>();
                if (mr == null) continue;
                var sr = new Receiver
                {
                    satellite = s, planet = s.Parent, center = s.FocusTransform,
                    renderers = new[] { mr }, mode = s.Data.lunarEphemeris ? Mode.MoonReal : Mode.Display,
                };
                if (PlanetLight.TryGetValue(s.Parent.Data.bodyId, out var pl))
                {
                    sr.shineStrength = PlanetshineStrength(pl.albedo, s.Parent.Data.meanRadiusKm, s.Data.semiMajorAxisKm);
                    sr.shineColor = pl.tint;
                }
                receivers.Add(sr);
            }
        }

        private static Renderer[] PlanetRenderers(PlanetBody p)
        {
            var list = new List<Renderer>();
            if (p.SpinRoot == null) return list.ToArray();
            var r = p.SpinRoot.GetComponent<Renderer>();
            if (r != null) list.Add(r);
            var clouds = p.SpinRoot.Find("Clouds");   // awan Bumi ikut gelap di bayangan Bulan
            if (clouds != null && clouds.TryGetComponent<Renderer>(out var cr)) list.Add(cr);
            return list.ToArray();
        }

        private void LateUpdate()
        {
            if (sun == null || clock == null) return;
            block ??= new MaterialPropertyBlock();
            double days = clock.DaysSinceJ2000;
            foreach (var rc in receivers) UpdateReceiver(rc, days);
        }

        private void UpdateReceiver(Receiver rc, double days)
        {
            if (rc.center == null || rc.planet == null) return;
            bool anyVisible = false;
            foreach (var r in rc.renderers) if (r != null && r.enabled && r.isVisible) { anyVisible = true; break; }
            if (!anyVisible) return;

            Vector3 c = rc.center.position;
            Vector3 sunDir = (sun.LightPosition - c).normalized;
            double distKm = KeplerOrbit.TrueDistanceAU(rc.planet.Data, days) * KmPerAU;
            float sunAng = (float)System.Math.Asin(SunRadiusKm / distKm);
            int n = 0;
            float red = 0f;
            Vector4 shine = Vector4.zero;

            if (rc.satellite == null)
            {
                float R = Mathf.Max(1e-5f, rc.planet.DisplayRadius);
                foreach (var s in rc.casters)
                {
                    if (n >= casterBuf.Length) break;
                    if (s.HiddenByIsolation) continue;   // tanpa satelitnya, titik bayangan akan membingungkan
                    Vector3 rel = s.FocusTransform.position - c;
                    if (rc.mode == Mode.EarthReal && s.Data.lunarEphemeris)
                    {
                        // Gerhana Matahari: Bulan di jarak & ukuran asli, satuan radius Bumi.
                        double re = rc.planet.Data.meanRadiusKm;
                        Vector3 dir = rel.normalized * (float)(s.TrueDistanceKm / re);
                        casterBuf[n++] = new Vector4(dir.x, dir.y, dir.z, (float)(s.Data.meanRadiusKm / re));
                    }
                    else
                    {
                        rel /= R;
                        casterBuf[n++] = new Vector4(rel.x, rel.y, rel.z, s.DisplayRadius / R);
                    }
                }
            }
            else
            {
                var s = rc.satellite;
                Vector3 rel = rc.planet.SpinRoot.position - c;
                if (rc.mode == Mode.MoonReal)
                {
                    // Gerhana Bulan: Bumi di jarak & ukuran asli (umbra diperbesar atmosfer), satuan radius Bulan.
                    double rm = s.Data.meanRadiusKm;
                    Vector3 dir = rel.normalized * (float)(s.TrueDistanceKm / rm);
                    casterBuf[n++] = new Vector4(dir.x, dir.y, dir.z, (float)(rc.planet.Data.meanRadiusKm * earthShadowEnlargement / rm));
                    red = lunarEclipseRed;
                }
                else
                {
                    float R = Mathf.Max(1e-5f, s.DisplayRadius);
                    rel /= R;
                    casterBuf[n++] = new Vector4(rel.x, rel.y, rel.z, rc.planet.DisplayRadius / R);
                }

                // Earthshine: fraksi terang piringan planet dilihat dari satelit = (1 + cos ψ) / 2,
                // ψ = sudut di planet antara arah Matahari dan arah satelit (1 saat Bulan baru, 0 saat purnama).
                if (rc.shineStrength > 0f && planetshineScale > 0f)
                {
                    Vector3 planetPos = rc.planet.SpinRoot.position;
                    Vector3 toPlanet = (planetPos - c).normalized;
                    float lit = 0.5f * (1f + Vector3.Dot((sun.LightPosition - planetPos).normalized, -toPlanet));
                    shine = new Vector4(toPlanet.x, toPlanet.y, toPlanet.z, rc.shineStrength * planetshineScale * lit);
                }
            }
            for (int k = n; k < casterBuf.Length; k++) casterBuf[k] = Vector4.zero;

            foreach (var r in rc.renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetVectorArray(CastersId, casterBuf);
                block.SetVector(SunId, new Vector4(sunDir.x, sunDir.y, sunDir.z, sunAng));
                block.SetVector(ParamsId, new Vector4(n, red, 0f, 0f));
                block.SetVector(ShineDirId, shine);
                block.SetColor(ShineColorId, rc.shineColor);
                r.SetPropertyBlock(block);
            }
        }
    }
}
