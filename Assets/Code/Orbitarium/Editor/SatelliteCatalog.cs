using UnityEngine;

namespace Ethrakidz.Orbitarium.EditorTools
{
    /// <summary>
    /// Nilai AWAL untuk membuat aset SatelliteData (setelah dibuat, edit di aset; builder tidak menimpa).
    /// Daftar satelit = dokumen "profil planet" (Bumi 1, Mars 2, Jupiter/Saturnus/Uranus/Neptunus 3, Pluto 1).
    /// Ukuran & periode: dokumen tersebut (Archinal dkk. 2018; Jacobson & Lainey 2014; Lainey dkk. 2004; Jacobson dkk. 2006;
    /// Jacobson 2009, 2014; Brozović dkk. 2015; Kiss dkk. 2016). Elemen orbit rata-rata (a, e, i): JPL SSD
    /// "Planetary Satellite Mean Elements". Bulan: elemen rata-rata J2000 (Meeus) → fase sesuai tanggal;
    /// satelit lain: fase awal ilustrasi.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Unity 7 siap: statis di sini aman/di-reset sendiri (lihat README)
    internal static class SatelliteCatalog
    {
        internal struct Row
        {
            public string id, name, parent, texture, normal;
            public int order;
            public float radiusKm; public Vector3 triaxial;
            public bool locked; public float rotationHours;
            public double aKm, e, i, node, argPeri, m0, periodDays;
            public OrbitReferencePlane plane;
            public Color orbit;
            public Color atmo; public float atmoStrength;
        }

        private static readonly Color Grey = new Color(0.78f, 0.80f, 0.86f);

        internal static readonly Row[] Moons =
        {
            new Row { id = "Moon", name = "Bulan", parent = "Earth", order = 1, texture = "Moon_Color_2k.jpg", radiusKm = 1737.4f, locked = true,
                aKm = 384400, e = 0.0549, i = 5.145, node = 125.0445, argPeri = 318.3087, m0 = 134.9633, periodDays = 27.321661,
                plane = OrbitReferencePlane.Ecliptic, orbit = new Color(0.85f, 0.88f, 0.95f) },

            new Row { id = "Phobos", name = "Phobos", parent = "Mars", order = 1, texture = "Phobos_Color_1k.jpg", radiusKm = 11.08f, triaxial = new Vector3(13.0f, 11.4f, 9.1f), locked = true,
                aKm = 9376, e = 0.0151, i = 1.075, node = 0, argPeri = 150.0, m0 = 20, periodDays = 0.31891023, plane = OrbitReferencePlane.ParentEquator, orbit = new Color(1.0f, 0.75f, 0.62f) },
            new Row { id = "Deimos", name = "Deimos", parent = "Mars", order = 2, texture = "Deimos_Color_1k.jpg", radiusKm = 6.2f, triaxial = new Vector3(7.8f, 6.0f, 5.1f), locked = true,
                aKm = 23458, e = 0.0002, i = 1.788, node = 0, argPeri = 260.7, m0 = 200, periodDays = 1.263, plane = OrbitReferencePlane.ParentEquator, orbit = new Color(1.0f, 0.82f, 0.70f) },

            new Row { id = "Io", name = "Io", parent = "Jupiter", order = 1, texture = "Io_Color_1k.jpg", radiusKm = 1821.5f, locked = true,
                aKm = 421800, e = 0.004, i = 0.036, node = 0, argPeri = 84.1, m0 = 0, periodDays = 1.769138, plane = OrbitReferencePlane.ParentEquator, orbit = new Color(1.0f, 0.88f, 0.55f) },
            new Row { id = "Europa", name = "Europa", parent = "Jupiter", order = 2, texture = "Europa_Color_1k.jpg", radiusKm = 1560.8f, locked = true,
                aKm = 671100, e = 0.009, i = 0.466, node = 0, argPeri = 88.97, m0 = 120, periodDays = 3.551181, plane = OrbitReferencePlane.ParentEquator, orbit = new Color(0.95f, 0.90f, 0.80f) },
            new Row { id = "Ganymede", name = "Ganimede", parent = "Jupiter", order = 3, texture = "Ganymede_Color_1k.jpg", radiusKm = 2631.2f, locked = true,
                aKm = 1070400, e = 0.0013, i = 0.177, node = 0, argPeri = 192.4, m0 = 240, periodDays = 7.154553, plane = OrbitReferencePlane.ParentEquator, orbit = new Color(0.85f, 0.82f, 0.76f) },

            new Row { id = "Mimas", name = "Mimas", parent = "Saturn", order = 1, texture = "Mimas_Color_1k.jpg", radiusKm = 198.2f, locked = true,
                aKm = 185539, e = 0.0196, i = 1.574, node = 0, argPeri = 332.5, m0 = 30, periodDays = 0.942422, plane = OrbitReferencePlane.ParentEquator, orbit = Grey },
            new Row { id = "Enceladus", name = "Enceladus", parent = "Saturn", order = 2, texture = "Enceladus_Color_1k.jpg", radiusKm = 252.1f, locked = true,
                aKm = 237948, e = 0.0047, i = 0.009, node = 0, argPeri = 211.9, m0 = 150, periodDays = 1.370218, plane = OrbitReferencePlane.ParentEquator, orbit = new Color(0.85f, 0.92f, 1.0f) },
            new Row { id = "Titan", name = "Titan", parent = "Saturn", order = 3, texture = "Titan_Color_1k.jpg", radiusKm = 2575f, locked = true,
                aKm = 1221870, e = 0.0288, i = 0.28, node = 0, argPeri = 180.5, m0 = 270, periodDays = 15.945, plane = OrbitReferencePlane.ParentEquator,
                orbit = new Color(1.0f, 0.80f, 0.50f), atmo = new Color(1.0f, 0.62f, 0.25f), atmoStrength = 1.2f },

            new Row { id = "Miranda", name = "Miranda", parent = "Uranus", order = 1, texture = "Miranda_Color_1k.jpg", radiusKm = 235.8f, locked = true,
                aKm = 129900, e = 0.0013, i = 4.338, node = 0, argPeri = 68.3, m0 = 60, periodDays = 1.413479, plane = OrbitReferencePlane.ParentEquator, orbit = Grey },
            new Row { id = "Titania", name = "Titania", parent = "Uranus", order = 2, texture = "Titania_Color_1k.jpg", radiusKm = 788.9f, locked = true,
                aKm = 436300, e = 0.0011, i = 0.079, node = 0, argPeri = 284.4, m0 = 180, periodDays = 8.705872, plane = OrbitReferencePlane.ParentEquator, orbit = new Color(0.80f, 0.92f, 0.95f) },
            new Row { id = "Oberon", name = "Oberon", parent = "Uranus", order = 3, texture = "Oberon_Color_1k.jpg", radiusKm = 761.4f, locked = true,
                aKm = 583500, e = 0.0014, i = 0.068, node = 0, argPeri = 104.4, m0 = 300, periodDays = 13.463239, plane = OrbitReferencePlane.ParentEquator, orbit = new Color(0.75f, 0.85f, 0.90f) },

            new Row { id = "Proteus", name = "Proteus", parent = "Neptune", order = 1, texture = "Proteus_Color_1k.jpg", normal = "Proteus_Normal_1k.png", radiusKm = 210f,
                triaxial = new Vector3(218f, 208f, 201f), locked = true,
                aKm = 117647, e = 0.0005, i = 0.075, node = 0, argPeri = 0, m0 = 90, periodDays = 1.122315, plane = OrbitReferencePlane.ParentEquator, orbit = Grey },
            new Row { id = "Triton", name = "Triton", parent = "Neptune", order = 2, texture = "Triton_Color_1k.jpg", radiusKm = 1352.6f, locked = true,
                aKm = 354759, e = 0.000016, i = 156.865, node = 0, argPeri = 0, m0 = 210, periodDays = 5.876854, plane = OrbitReferencePlane.ParentEquator,
                orbit = new Color(0.90f, 0.82f, 0.85f) },
            new Row { id = "Nereid", name = "Nereid", parent = "Neptune", order = 3, texture = "Nereid_Color_1k.jpg", normal = "Nereid_Normal_1k.png", radiusKm = 170f,
                locked = false, rotationHours = 11.594f,
                aKm = 5513818, e = 0.7507, i = 7.090, node = 319.5, argPeri = 281.1, m0 = 330, periodDays = 360.1362, plane = OrbitReferencePlane.Ecliptic,
                orbit = new Color(0.70f, 0.78f, 1.0f) },

            new Row { id = "Charon", name = "Charon", parent = "Pluto", order = 1, texture = "Charon_Color_1k.jpg", radiusKm = 606f, locked = true,
                aKm = 19591, e = 0.0002, i = 0.08, node = 0, argPeri = 0, m0 = 45, periodDays = 6.3872304, plane = OrbitReferencePlane.ParentEquator,
                orbit = new Color(0.90f, 0.85f, 0.80f) },
        };
    }
}
