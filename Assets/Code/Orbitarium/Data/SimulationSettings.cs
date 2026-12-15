using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Setelan global Orbitarium: rumus skala tampil, waktu simulasi, garis orbit, dan penanda planet.
    /// Rumus dan alasannya dijelaskan di Assets/Design/Orbitarium/SKALA.md.
    /// </summary>
    [CreateAssetMenu(menuName = "Ethrakidz/Orbitarium/Simulation Settings", fileName = "SimulationSettings")]
    public class SimulationSettings : ScriptableObject
    {
        [Header("Skala radius planet: R_tampil = base × (R / R_Bumi)^exp")]
        public float earthRadiusKm = 6371f;
        public float planetRadiusBase = 0.8f;
        public float planetRadiusExponent = 0.5f;

        [Header("Skala jarak: linear sampai Mars, dikompres di luarnya")]
        [Tooltip("Unit per SA untuk planet dalam (proporsi jarak asli, tanpa kompresi).")]
        public float innerUnitsPerAU = 315f;
        [Tooltip("Batas zona linear (SA). Default = orbit Mars (1,524 SA).")]
        public float linearLimitAU = 1.524f;
        [Tooltip("Pangkat kompresi di luar batas linear: d = d_batas × (a / a_batas)^pangkat.")]
        [Range(0.2f, 1f)] public float outerExponent = 0.75f;

        [Header("Matahari (TIDAK sesuai skala)")]
        public float sunDisplayRadius = 7f;
        public float sunRotationPeriodDays = 25.38f;
        public float sunAxialTiltDeg = 7.25f;
        public float sunPoleEclipticLongitudeDeg = 345.77f;
        public float sunLightIntensity = 600f;
        public float sunLightRange = 400f;

        [Header("Waktu simulasi")]
        [Tooltip("Mulai dari tanggal hari ini (posisi planet sesuai kenyataan).")]
        public bool startAtCurrentDate = true;
        [Tooltip("Dipakai jika startAtCurrentDate = false. Format yyyy-MM-dd (UTC).")]
        public string startDateUtc = "2026-01-01";
        [Tooltip("Hari simulasi per detik nyata. 1/225 = satu hari (satu putaran Bumi) dalam 225 detik.")]
        public float defaultDaysPerSecond = 1f / 225f;
        public float minDaysPerSecond = 0.001f;
        public float maxDaysPerSecond = 365f;
        [Tooltip("1 = rasio rotasi:revolusi asli. <1 memperlambat putaran sumbu agar mudah diamati.")]
        public float rotationSpeedMultiplier = 1f;
        [Tooltip("Batas putaran sumbu yang masih bisa diikuti mata (putaran/detik nyata). Di atas batas ini " +
                 "kecepatan dikompres (pangkat spinCompressionExponent) agar tidak berkedip/stroboskop, " +
                 "namun urutan planet tercepat-terlambat tetap benar. 0 = tanpa batas.")]
        public float maxVisualSpinTurnsPerSecond = 1f / 225f;
        [Range(0.05f, 1f)] public float spinCompressionExponent = 0.235f;

        [Header("Frame rate")]
        public int targetFrameRateLow = 30;
        public int targetFrameRateDefault = 60;

        [Header("Orbit (garis pita, ketebalan konstan di layar)")]
        [Tooltip("1 = inklinasi asli. >1 melebih-lebihkan kemiringan orbit untuk peragaan.")]
        public float inclinationMultiplier = 1f;
        [Range(32, 1024)] public int orbitSegments = 256;
        [Tooltip("Tebal inti garis (piksel pada layar 1080p).")]
        public float orbitWidthPixels = 2.4f;
        [Tooltip("Lebar pendar di sekitar garis (piksel pada layar 1080p).")]
        public float orbitGlowPixels = 9f;
        [Range(0f, 1f)] public float orbitBaseAlpha = 0.55f;
        [Range(0f, 1f)] public float orbitGlowAlpha = 0.35f;
        [Tooltip("Panjang ekor terang di belakang planet (fraksi satu putaran orbit).")]
        [Range(0.02f, 1f)] public float orbitTrailLength = 0.3f;
        [Tooltip("Garis memudar di dekat planet (dalam kelipatan radius planet) agar tidak 'menusuk' planet.")]
        public float orbitPlanetFadeRadii = 3f;

        [Header("Penanda planet (lingkaran saat kamera jauh)")]
        public float markerSizePixels = 28f;
        [Tooltip("Penanda mulai memudar saat radius planet di layar melewati nilai ini (piksel 1080p)...")]
        public float markerFadeStartPixels = 5f;
        [Tooltip("...dan hilang total di nilai ini.")]
        public float markerFadeEndPixels = 16f;

        [HideInInspector, Tooltip("Dipakai builder: versi tata letak terakhir yang diterapkan (agar editan Anda tidak ditimpa).")]
        public int layoutVersion;

        public float DisplayRadius(PlanetData p)
        {
            if (p.displayRadiusOverride > 0f) return p.displayRadiusOverride;
            return planetRadiusBase * Mathf.Pow(p.meanRadiusKm / earthRadiusKm, planetRadiusExponent);
        }

        /// <summary>
        /// Kecepatan putar yang ditampilkan (putaran/detik nyata) dari kecepatan sebenarnya.
        /// Monoton naik, jadi urutan tetap terjaga.
        /// </summary>
        public double VisualSpinRate(double trueTurnsPerSecond, out bool compressed)
        {
            double r = trueTurnsPerSecond * rotationSpeedMultiplier;
            double cap = maxVisualSpinTurnsPerSecond;
            compressed = cap > 0 && System.Math.Abs(r) > cap;
            if (!compressed) return r;
            return System.Math.Sign(r) * cap * System.Math.Pow(System.Math.Abs(r) / cap, spinCompressionExponent);
        }

        /// <summary>
        /// Jarak tampil dari sumbu semi-mayor (SA). Monoton naik dan kontinu:
        /// a ≤ batas → k·a (proporsi asli); a > batas → k·batas·(a/batas)^pangkat.
        /// </summary>
        /// <summary>Sumbu semi-mayor tampil sebuah benda (memperhitungkan mode jarak, mis. Pluto).</summary>
        public float DisplaySemiMajorAxis(PlanetData p)
        {
            if (p.distanceMode == DisplayDistanceMode.PerihelionAnchored)
            {
                double q = p.semiMajorAxisAU * (1.0 - p.eccentricity);
                return DisplaySemiMajorAxis(q) / (float)(1.0 - p.eccentricity);
            }
            if (p.distanceMode == DisplayDistanceMode.RadialMapped)
            {
                // Nilai setara: a_tampil × (1 + e) = jarak aphelion tampil (dipakai untuk batas kamera & uji).
                double Q = p.semiMajorAxisAU * (1.0 + p.eccentricity);
                return DisplayDistanceSmooth(Q) / (float)(1.0 + p.eccentricity);
            }
            return DisplaySemiMajorAxis(p.semiMajorAxisAU);
        }

        [Header("Satelit: d_tampil = R_planet_tampil × (base + mult × (a / R_planet)^exp)")]
        public float moonDistanceBase = 1.5f;
        public float moonDistanceMultiplier = 1.2f;
        public float moonDistanceExponent = 0.6f;

        /// <summary>Jarak orbit satelit tampil dari jarak asli (km) dan radius planet induk (km & tampil).</summary>
        public float MoonDisplayDistance(double aKm, float parentRadiusKm, float parentDisplayRadius)
        {
            float x = (float)(aKm / parentRadiusKm);
            return parentDisplayRadius * (moonDistanceBase + moonDistanceMultiplier * Mathf.Pow(x, moonDistanceExponent));
        }

        public float DisplayRadiusKm(float radiusKm) => planetRadiusBase * Mathf.Pow(radiusKm / earthRadiusKm, planetRadiusExponent);

        [Header("Sabuk asteroid (jumlah per tingkat grafis)")]
        public int asteroidCountLow = 1500;
        public int asteroidCountMedium = 3000;
        public int asteroidCountHigh = 5000;
        [Tooltip("Batas dalam & luar sabuk utama (SA), DeMeo & Carry (2014).")]
        public float beltInnerAU = 2.1f;
        public float beltOuterAU = 3.3f;
        [Tooltip("Ukuran minimum asteroid di layar (piksel 1080p) agar sabuk tetap terlihat dari jauh.")]
        public float asteroidMinPixels = 1.3f;

        /// <summary>
        /// Versi HALUS (tanpa sudut) dari rumus jarak untuk benda yang melintasi batas linear (komet, mode RadialMapped):
        /// di sekitar batas linear (0,75–1,5 × batas) kedua rumus disambung kurva Hermite kubik (nilai & kemiringan sama,
        /// tetap monoton naik). Di luar rentang itu hasilnya identik dengan <see cref="DisplaySemiMajorAxis(double)"/>.
        /// </summary>
        public float DisplayDistanceSmooth(double au)
        {
            float a = (float)au;
            float limit = Mathf.Max(0.01f, linearLimitAU);
            float a0 = limit * 0.75f, a1 = limit * 1.5f;
            if (a <= a0 || a >= a1) return DisplaySemiMajorAxis(au);
            float y0 = innerUnitsPerAU * a0, m0 = innerUnitsPerAU;
            float y1 = DisplaySemiMajorAxis(a1);
            float m1 = innerUnitsPerAU * outerExponent * Mathf.Pow(a1 / limit, outerExponent - 1f);
            float h = a1 - a0, t = (a - a0) / h, t2 = t * t, t3 = t2 * t;
            return (2f * t3 - 3f * t2 + 1f) * y0 + (t3 - 2f * t2 + t) * h * m0 + (-2f * t3 + 3f * t2) * y1 + (t3 - t2) * h * m1;
        }

        public float DisplaySemiMajorAxis(double au)
        {
            float a = (float)au;
            float limit = Mathf.Max(0.01f, linearLimitAU);
            if (a <= limit) return innerUnitsPerAU * a;
            return innerUnitsPerAU * limit * Mathf.Pow(a / limit, outerExponent);
        }
    }
}
