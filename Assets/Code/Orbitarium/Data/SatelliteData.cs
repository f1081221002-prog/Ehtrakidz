using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    public enum OrbitReferencePlane
    {
        [Tooltip("Bidang ekuator planet induk (sebagian besar satelit).")]
        ParentEquator = 0,
        [Tooltip("Bidang ekliptika (Bulan: inklinasi 5,145° terhadap ekliptika).")]
        Ecliptic = 1,
    }

    /// <summary>
    /// Data satu satelit alami. Semua angka bisa diganti dari Inspector (mis. dengan data jurnal) tanpa mengubah kode.
    /// Sumber awal: dokumen "profil planet" (Archinal dkk. 2018; Jacobson; Lainey; Brozović), NASA/JPL SSD Satellite Elements.
    /// </summary>
    [CreateAssetMenu(menuName = "Ethrakidz/Orbitarium/Satellite Data", fileName = "SatelliteData")]
    public class SatelliteData : ScriptableObject
    {
        [Header("Identitas")]
        public string satelliteId = "Moon";
        public string displayName = "Bulan";
        [Tooltip("bodyId planet induk (Earth, Mars, Jupiter, Saturn, Uranus, Neptune, Pluto).")]
        public string parentId = "Earth";
        [Tooltip("Urutan dari planet induk (untuk tombol).")]
        public int order = 1;

        [Header("Fisik")]
        [Tooltip("Radius rata-rata (km).")]
        public float meanRadiusKm = 1737.4f;
        [Tooltip("Sumbu bentuk (km): a menunjuk ke planet induk (satelit sinkron), b searah gerak, c sumbu putar. 0 = bola.")]
        public Vector3 triaxialRadiiKm = Vector3.zero;
        [Tooltip("Rotasi sinkron: sisi yang sama selalu menghadap planet induk.")]
        public bool tidallyLocked = true;
        [Tooltip("Periode rotasi (jam) jika tidak sinkron.")]
        public float rotationHours = 0f;

        [Header("Orbit (terhadap planet induk)")]
        [Tooltip("Sumbu semi-mayor (km).")]
        public double semiMajorAxisKm = 384400;
        public double eccentricity = 0.0549;
        [Tooltip("Inklinasi (derajat) terhadap bidang acuan. > 90° = orbit retrograd (mis. Triton).")]
        public double inclinationDeg = 5.145;
        public double ascendingNodeDeg = 125.08;
        public double argumentOfPeriapsisDeg = 318.15;
        [Tooltip("Anomali rata-rata saat J2000 (derajat). Hanya Bulan yang sesuai tanggal sebenarnya; satelit lain fase ilustrasi.")]
        public double meanAnomalyJ2000Deg = 135.27;
        [Tooltip("Periode revolusi sideris (hari).")]
        public double orbitalPeriodDays = 27.3217;
        public OrbitReferencePlane referencePlane = OrbitReferencePlane.Ecliptic;
        [Tooltip("Khusus Bulan: posisi dari teori Bulan Meeus (simpul mundur, perigee maju, gangguan Matahari) " +
                 "agar gerhana Matahari/Bulan terjadi pada tanggal yang benar. Elemen di atas tetap dipakai untuk bentuk garis orbit.")]
        public bool lunarEphemeris = false;

        [Header("Tampilan")]
        public Material surfaceMaterial;
        public Material atmosphereMaterial;
        public float atmosphereScale = 1.06f;
        public Color orbitColor = new Color(0.8f, 0.8f, 0.85f, 1f);

        [Header("Sumber")]
        [TextArea(2, 6)] public string sourceNotes = "";

        public bool IsRetrograde => inclinationDeg > 90.0;
    }
}
