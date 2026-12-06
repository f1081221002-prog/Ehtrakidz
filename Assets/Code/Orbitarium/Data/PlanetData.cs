using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Data fisik + orbit satu planet. Semua angka bisa diganti dari Inspector
    /// (misalnya dengan data jurnal Scopus) tanpa mengubah kode.
    /// </summary>
    public enum BodyKind { Planet = 0, DwarfPlanet = 1, Comet = 2 }

    public enum DisplayDistanceMode
    {
        [Tooltip("Rumus skala diterapkan pada sumbu semi-mayor; bentuk elips (e) asli.")]
        SemiMajorAxis = 0,
        [Tooltip("Rumus skala diterapkan pada PERIHELION, lalu a = q/(1−e); e tetap asli. Dipakai Pluto agar " +
                 "perpotongan orbitnya dengan Neptunus sesuai kenyataan.")]
        PerihelionAnchored = 1,
        [Tooltip("Posisi dihitung pada elips ASLI (SA), lalu jarak ke Matahari di tiap titik dipetakan dengan rumus skala. " +
                 "Perihelion & aphelion sama-sama benar relatif terhadap planet (komet Halley: q di antara Merkurius–Venus, " +
                 "Q di antara Neptunus–Pluto); bentuk elips tampil sedikit kurang lonjong. Memakai versi halus rumus jarak " +
                 "(tanpa sudut di batas linear).")]
        RadialMapped = 2,
    }

    [CreateAssetMenu(menuName = "Ethrakidz/Orbitarium/Planet Data", fileName = "PlanetData")]
    public class PlanetData : ScriptableObject
    {
        [Header("Identitas")]
        public string bodyId = "Earth";
        public string displayName = "Bumi";
        public BodyKind kind = BodyKind.Planet;
        [Tooltip("Keterangan singkat di judul saat difokus (mis. 'planet katai').")]
        public string subtitle = "";
        [Tooltip("Urutan dari Matahari (1 = Merkurius).")]
        public int orderFromSun = 3;

        [Header("Fisik (NASA Planetary Fact Sheet)")]
        [Tooltip("Radius rata-rata (km).")]
        public float meanRadiusKm = 6371f;
        [Tooltip("Kepepatan kutub (flattening) 0..1. Saturnus ±0,098.")]
        [Range(0f, 0.2f)] public float flattening = 0.00335f;
        [Tooltip("Opsional: setengah sumbu benda tak bulat (km), mis. inti komet Halley 8 × 4 × 3,75. (0,0,0) = pakai radius + flattening.")]
        public Vector3 triaxialRadiiKm = Vector3.zero;
        [Tooltip("Periode rotasi sideris (jam). Besarnya saja yang dipakai; arah ditentukan Kemiringan Sumbu (>90° = berlawanan/retrograde).")]
        public float siderealRotationHours = 23.9345f;
        [Tooltip("Kemiringan sumbu terhadap bidang orbit (derajat). Venus 177,4; Uranus 97,8.")]
        public float axialTiltDeg = 23.44f;
        [Tooltip("Bujur ekliptika arah condong kutub rotasi (derajat), dari data kutub IAU.")]
        public float poleEclipticLongitudeDeg = 90f;
        [Tooltip("Sudut meridian utama saat J2000 (derajat). Hanya kosmetik.")]
        public float primeMeridianAtJ2000Deg = 0f;

        [Header("Orbit (elemen Kepler J2000, JPL/Standish)")]
        [Tooltip("Sumbu semi-mayor (SA).")]
        public double semiMajorAxisAU = 1.00000261;
        [Tooltip("Eksentrisitas 0..1.")]
        public double eccentricity = 0.01671123;
        [Tooltip("Inklinasi orbit terhadap ekliptika (derajat).")]
        public double inclinationDeg = -0.00001531;
        [Tooltip("Bujur simpul naik Ω (derajat).")]
        public double longitudeAscendingNodeDeg = 0.0;
        [Tooltip("Bujur perihelion ϖ = Ω + ω (derajat).")]
        public double longitudePerihelionDeg = 102.93768193;
        [Tooltip("Bujur rata-rata L saat J2000 (derajat).")]
        public double meanLongitudeJ2000Deg = 100.46457166;
        [Tooltip("Periode revolusi sideris (hari).")]
        public double orbitalPeriodDays = 365.256;
        public DisplayDistanceMode distanceMode = DisplayDistanceMode.SemiMajorAxis;

        [Header("Tampilan")]
        [Tooltip("0 = pakai rumus skala di SimulationSettings.")]
        public float displayRadiusOverride = 0f;
        public Color orbitColor = new Color(0.35f, 0.75f, 1f, 1f);
        public Material surfaceMaterial;

        [Header("Cincin (opsional)")]
        public bool hasRing;
        [Tooltip("Radius dalam cincin (kelipatan radius ekuator planet). Saturnus 1,24.")]
        public float ringInnerRadius = 1.24f;
        [Tooltip("Radius luar cincin (kelipatan radius ekuator planet). Saturnus 2,27.")]
        public float ringOuterRadius = 2.27f;
        [Tooltip("Tekstur cincin (u = radial dalam→luar, v = sudut keliling) dan kepekatan diatur di material ini.")]
        public Material ringMaterial;
        [Tooltip("Jumlah lapisan untuk cincin yang tebal secara vertikal (halo/gossamer Jupiter). 1 = datar.")]
        [Range(1, 12)] public int ringLayers = 1;
        [Tooltip("Ketebalan vertikal penuh (kelipatan radius planet) sebagai fungsi radius (kelipatan radius planet).")]
        public AnimationCurve ringThickness = AnimationCurve.Constant(0f, 10f, 0f);

        [Header("Atmosfer (opsional)")]
        public Material atmosphereMaterial;
        [Tooltip("Skala cangkang atmosfer relatif ukuran planet.")]
        public float atmosphereScale = 1.05f;

        [Header("Sumber")]
        [TextArea(2, 6)] public string sourceNotes =
            "NASA Planetary Fact Sheet (nssdc.gsfc.nasa.gov/planetary/factsheet); " +
            "JPL Approximate Positions of the Planets (ssd.jpl.nasa.gov/planets/approx_pos.html); " +
            "Kutub: IAU WGCCRE 2015.";

        public bool IsRetrograde => axialTiltDeg > 90f;
    }
}
