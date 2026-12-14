using UnityEngine;

namespace Ethrakidz.Orbitarium.EditorTools
{
    /// <summary>
    /// Nilai AWAL untuk membuat aset PlanetData. Setelah aset dibuat, angka diedit di aset (bukan di sini);
    /// builder tidak menimpa aset yang sudah ada.
    /// Sumber: NASA Planetary Fact Sheet (radius, rotasi, kemiringan, periode, flattening);
    /// JPL "Approximate Positions of the Planets" Tabel 1, J2000 (a, e, I, L, Ï–, Î©);
    /// IAU WGCCRE 2015 (arah kutub). poleLonDeg = parameter arah condong yang disetel numerik agar sumbu putar (obliquity NASA + bujur ini) sedekat mungkin dengan kutub IAU (selisih ≤ 0,5°, kecuali Mars 1,3° & Pluto 2,9° karena obliquity NASA berbeda dari kutub IAU).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Unity 7 siap: statis di sini aman/di-reset sendiri (lihat README)
    internal static class PlanetCatalog
    {
        internal struct Row
        {
            public string id, name;
            public int order;
            public float radiusKm, flattening, rotationHours, tiltDeg, poleLonDeg;
            public double a, e, i, L, peri, node, periodDays;
            public Color orbit;
            public BodyKind kind;
            public string subtitle;
            public DisplayDistanceMode distanceMode;
            public Vector3 triaxial;
        }

        internal static readonly Row[] Planets =
        {
            new Row { id = "Mercury", name = "Merkurius", order = 1, radiusKm = 2439.7f, flattening = 0.0009f, rotationHours = 1407.6f, tiltDeg = 0.034f, poleLonDeg = 318.24f,
                a = 0.38709927, e = 0.20563593, i = 7.00497902, L = 252.25032350, peri = 77.45779628, node = 48.33076593, periodDays = 87.969, orbit = new Color(0.80f, 0.80f, 0.80f) },
            new Row { id = "Venus", name = "Venus", order = 2, radiusKm = 6051.8f, flattening = 0f, rotationHours = -5832.5f, tiltDeg = 177.36f, poleLonDeg = 327.59f,
                a = 0.72333566, e = 0.00677672, i = 3.39467605, L = 181.97909950, peri = 131.60246718, node = 76.67984255, periodDays = 224.701, orbit = new Color(1.00f, 0.85f, 0.45f) },
            new Row { id = "Earth", name = "Bumi", order = 3, radiusKm = 6371.0f, flattening = 0.00335f, rotationHours = 23.9345f, tiltDeg = 23.44f, poleLonDeg = 90f,
                a = 1.00000261, e = 0.01671123, i = -0.00001531, L = 100.46457166, peri = 102.93768193, node = 0.0, periodDays = 365.256, orbit = new Color(0.30f, 0.70f, 1.00f) },
            new Row { id = "Mars", name = "Mars", order = 4, radiusKm = 3389.5f, flattening = 0.00589f, rotationHours = 24.6229f, tiltDeg = 25.19f, poleLonDeg = 357.24f,
                a = 1.52371034, e = 0.09339410, i = 1.84969142, L = -4.55343205, peri = -23.94362959, node = 49.55953891, periodDays = 686.980, orbit = new Color(1.00f, 0.45f, 0.30f) },
            new Row { id = "Jupiter", name = "Jupiter", order = 5, radiusKm = 69911f, flattening = 0.06487f, rotationHours = 9.9250f, tiltDeg = 3.13f, poleLonDeg = 226.86f,
                a = 5.20288700, e = 0.04838624, i = 1.30439695, L = 34.39644051, peri = 14.72847983, node = 100.47390909, periodDays = 4332.589, orbit = new Color(1.00f, 0.70f, 0.45f) },
            new Row { id = "Saturn", name = "Saturnus", order = 6, radiusKm = 58232f, flattening = 0.09796f, rotationHours = 10.656f, tiltDeg = 26.73f, poleLonDeg = 83.55f,
                a = 9.53667594, e = 0.05386179, i = 2.48599187, L = 49.95424423, peri = 92.59887831, node = 113.66242448, periodDays = 10759.22, orbit = new Color(0.95f, 0.85f, 0.55f) },
            new Row { id = "Uranus", name = "Uranus", order = 7, radiusKm = 25362f, flattening = 0.02293f, rotationHours = -17.24f, tiltDeg = 97.77f, poleLonDeg = 77.55f,
                a = 19.18916464, e = 0.04725744, i = 0.77263783, L = 313.23810451, peri = 170.95427630, node = 74.01692503, periodDays = 30685.4, orbit = new Color(0.55f, 0.95f, 0.95f) },
            new Row { id = "Neptune", name = "Neptunus", order = 8, radiusKm = 24622f, flattening = 0.01708f, rotationHours = 16.11f, tiltDeg = 28.32f, poleLonDeg = 315.90f,
                a = 30.06992276, e = 0.00859048, i = 1.77004347, L = -55.12002969, peri = 44.96476227, node = 131.78422574, periodDays = 60189.0, orbit = new Color(0.45f, 0.60f, 1.00f) },

            // Ceres (planet katai, sabuk asteroid): JPL Small-Body Database (osculating, epoch JD 2461200.5),
            // L dipropagasi ke J2000. Kutub IAU 2015 (291,42Â°/66,76Â°) â†’ bujur ekliptika 11,21Â°, obliquity Â±4Â°.
            new Row { id = "Ceres", name = "Ceres", order = 5, radiusKm = 469.7f, flattening = 0.075f, rotationHours = 9.07417f, tiltDeg = 4.0f, poleLonDeg = 122.25f,
                a = 2.765552595, e = 0.0796922951, i = 10.5880278, L = 158.745564, peri = 153.5428414, node = 80.2486268, periodDays = 1679.853,
                orbit = new Color(0.75f, 0.72f, 0.68f), kind = BodyKind.DwarfPlanet, subtitle = "Sabuk Asteroid" },
            // Pluto: JPL Approximate Positions Tabel 1 (J2000). Rotasi 153,29 jam; obliquity 122,53Â° (berputar terbalik);
            // kutub positif IAU 2015 (132,993Â°/âˆ’6,163Â°) â†’ bujur ekliptika 137,35Â°. Jarak berjangkar di perihelion.
            new Row { id = "Pluto", name = "Pluto", order = 10, radiusKm = 1188.3f, flattening = 0f, rotationHours = -153.2928f, tiltDeg = 122.53f, poleLonDeg = 130.35f,
                a = 39.48211675, e = 0.24882730, i = 17.14001206, L = 238.92903833, peri = 224.06891629, node = 110.30393684, periodDays = 90560.0,
                orbit = new Color(0.86f, 0.74f, 0.60f), kind = BodyKind.DwarfPlanet, subtitle = "planet katai", distanceMode = DisplayDistanceMode.PerihelionAnchored },
            // Komet 1P/Halley: JPL Small-Body Database (a, e, i, Ω, ω osculating; tp = JD 2446469.97 = 9 Feb 1986).
            // Periode = rata-rata antara perihelion nyata 9 Feb 1986 dan 28 Jul 2061 (27.563,5 hari = 75,47 tahun) agar
            // tanggal perihelion berikutnya tepat; L J2000 = ϖ + n·(J2000 − tp). Inti 15×8 km (R rata-rata ±5,5 km), rotasi ±52,8 jam;
            // bentuk lonjong 16 × 8 × 7,5 km (Giotto/Vega, Keller dkk. 1986).
            // Orbit retrograde (i = 162,19°). Jarak: RadialMapped (q 0,575 SA di antara Merkurius–Venus, Q 35,3 SA di luar Neptunus).
            new Row { id = "Halley", name = "Komet Halley", order = 11, radiusKm = 5.5f, flattening = 0f, rotationHours = 52.8f, tiltDeg = 30f, poleLonDeg = 0f,
                a = 17.92863504856923, e = 0.9679359956953211, i = 162.1905300439129, L = 237.623969, peri = 171.34037866990076,
                node = 59.09894720612437, periodDays = 27563.526,
                orbit = new Color(0.55f, 0.90f, 1.00f), kind = BodyKind.Comet, subtitle = "", triaxial = new Vector3(8f, 4f, 3.75f), distanceMode = DisplayDistanceMode.RadialMapped },
        };
    }
}


