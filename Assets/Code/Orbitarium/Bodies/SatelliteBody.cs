using System.Collections.Generic;
using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Satelit alami: orbit Kepler terhadap planet induk dalam kerangka acuan (ekuator induk atau ekliptika),
    /// rotasi sinkron (sisi yang sama menghadap induk) atau bebas, bentuk triaksial.
    /// Saat waktu dipercepat, laju edarnya dikompres dengan rumus yang sama seperti putaran planet (satelit sinkron berputar
    /// sekali tiap edar, jadi tanpa ini Bulan berputar 13 kali/detik di 365 hari/detik). Begitu lajunya kembali asli,
    /// satelit meluncur ke posisi yang benar menurut tanggal, sehingga fase Bulan dan gerhana tetap tepat.
    /// Komponen ini ada di objek "kerangka" (anak root planet, rotasi = bidang acuan); anak "Body" yang bergerak.
    /// Renderer satelit & garis orbitnya disembunyikan bila sistem planet terlalu kecil di layar (hemat draw call,
    /// tidak ramai di tampilan penuh), dan selalu tampil bila planet induk/satelit ini sedang difokus.
    /// </summary>
    [DefaultExecutionOrder(50)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Unity 7 siap: statis di sini aman/di-reset sendiri (lihat README)
    public class SatelliteBody : MonoBehaviour, IFocusTarget
    {
        [SerializeField] private SatelliteData data;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private PlanetBody parent;
        [SerializeField] private Transform body;
        [SerializeField] private List<Renderer> renderers = new List<Renderer>();
        [SerializeField] private Renderer orbitRenderer;
        [Tooltip("Tampilkan satelit bila radius orbitnya di layar > nilai ini (piksel 1080p).")]
        [SerializeField] private float showBodyAbovePixels = 10f;
        [SerializeField] private float showOrbitAbovePixels = 22f;

        private const float ReturnSeconds = 1.2f;

        private double spinTurns, lastDays;
        private double lagDays;              // selisih hari tampil dari tanggal simulasi akibat kompresi
        private Vector3 returnFrom;          // posisi lokal saat mulai kembali ke posisi asli
        private float returnT = 1f;
        private float displayRadius, orbitRadius;
        private Camera cam;
        private bool visible = true, orbitVisible = true;

        public SatelliteData Data => data;
        public PlanetBody Parent => parent;
        public float DisplayRadius => displayRadius;
        public float OrbitDisplayRadius => orbitRadius;
        /// <summary>Hari simulasi untuk posisi yang ditampilkan (tertinggal dari tanggal saat waktu dipercepat).</summary>
        public double DisplayDays => clock.DaysSinceJ2000 + lagDays;
        public bool IsBodyVisible => visible;
        public bool IsOrbitVisible => orbitVisible;
        /// <summary>Disembunyikan karena objek lain sedang ditampilkan sendirian (<see cref="BodyIsolation"/>).</summary>
        public bool HiddenByIsolation { get; set; }
        /// <summary>Satelit/planet induk yang sedang difokus (diisi kamera) → selalu tampil.</summary>
        public static Transform FocusedTransform;

        // IFocusTarget
        public Transform FocusTransform => body;
        public float FocusRadius => displayRadius;
        public float BrightRingOuterRadii => 0f;
        public string FocusTitle => data.displayName + "  (satelit " + (parent != null ? parent.Data.displayName : "") + ")";
        public string SystemId => data.parentId;
        public bool IsFocusable => visible;

        public void Configure(SatelliteData satelliteData, SimulationClock simulationClock, PlanetBody parentBody, Transform bodyTransform,
            List<Renderer> bodyRenderers, Renderer orbit)
        {
            data = satelliteData; clock = simulationClock; parent = parentBody; body = bodyTransform;
            renderers = bodyRenderers; orbitRenderer = orbit;
        }

        private void Start()
        {
            ApplyStatic();
            lastDays = clock.DaysSinceJ2000;
            spinTurns = data.tidallyLocked || data.rotationHours <= 0 ? 0 : lastDays / (data.rotationHours / 24.0);
            UpdatePose(clock.DaysSinceJ2000);
        }

        /// <summary>Ukuran, jarak orbit tampil, dan kerangka acuan (dari data; panggil ulang bila data berubah).</summary>
        public void ApplyStatic()
        {
            if (data == null || clock == null || parent == null) return;
            var s = clock.Settings;
            displayRadius = s.DisplayRadiusKm(data.meanRadiusKm);
            float parentR = s.DisplayRadius(parent.Data);
            orbitRadius = s.MoonDisplayDistance(data.semiMajorAxisKm, parent.Data.meanRadiusKm, parentR);

            // Kerangka acuan: ekuator induk (rotasi Tilt induk) atau ekliptika (identitas).
            var tilt = parent.TiltPivot;
            transform.rotation = data.referencePlane == OrbitReferencePlane.ParentEquator && tilt != null ? tilt.rotation : Quaternion.identity;

            if (body != null)
            {
                Vector3 r = data.triaxialRadiiKm;
                float m = Mathf.Max(1e-3f, data.meanRadiusKm);
                Vector3 shape = r.x > 0 ? new Vector3(r.x / m, r.z / m, r.y / m) : Vector3.one;   // X ke induk, Y sumbu putar
                body.localScale = shape * (displayRadius * 2f);
            }
        }

        public double MeanAnomalyRad(double days)
        {
            if (data.lunarEphemeris)
            {
                LunarEphemeris.MeanNodeAndPerigee(days, out _, out _, out double m);   // bulan anomalistik
                return m * KeplerOrbit.Deg2Rad;
            }
            return (data.meanAnomalyJ2000Deg + 360.0 / data.orbitalPeriodDays * days) * KeplerOrbit.Deg2Rad;
        }

        public double EccentricAnomalyAt(double days) => KeplerOrbit.SolveEccentricAnomaly(MeanAnomalyRad(days), data.eccentricity);

        /// <summary>Jarak pusat satelit–pusat induk yang ASLI (km), untuk perhitungan gerhana.</summary>
        public double TrueDistanceKm { get; private set; }

        /// <summary>Posisi lokal (kerangka acuan) pada anomali eksentrik E.</summary>
        public Vector3 LocalPositionFromE(double E) =>
            KeplerOrbit.PositionFromElements(orbitRadius, data.eccentricity, data.inclinationDeg, data.ascendingNodeDeg, data.argumentOfPeriapsisDeg, E);

        private void LateUpdate()
        {
            if (data == null || clock == null) return;
            double days = clock.DaysSinceJ2000;
            if (!data.tidallyLocked && data.rotationHours > 0)
            {
                double period = data.rotationHours / 24.0;
                double trueRate = clock.DaysPerSecond / period;
                double vis = clock.Settings.VisualSpinRate(trueRate, out _);
                spinTurns += (days - lastDays) / period * (trueRate != 0 ? vis / trueRate : 1.0);
            }
            lastDays = days;
            UpdateLag();
            UpdatePose(DisplayDays);
            if (Time.frameCount % 5 == 0) UpdateVisibility();
        }

        /// <summary>Perlambat laju edar tampil saat waktu cepat; kembalikan ke posisi asli saat lajunya normal lagi.</summary>
        private void UpdateLag()
        {
            if (returnT < 1f) returnT = Mathf.Min(1f, returnT + Time.unscaledDeltaTime / ReturnSeconds);
            if (clock.IsPaused) return;
            double trueRate = clock.DaysPerSecond / data.orbitalPeriodDays;
            double shown = clock.Settings.VisualSpinRate(trueRate, out bool compressed);
            if (compressed) lagDays -= clock.DaysPerSecond * Time.deltaTime * (1.0 - shown / trueRate);
            else if (lagDays != 0.0)
            {
                lagDays = 0.0;
                returnFrom = body.localPosition;
                returnT = 0f;
            }
        }

        public void UpdatePose(double days)
        {
            if (body == null) return;
            if (data.lunarEphemeris)
            {
                // Bulan: posisi dari teori Bulan (kerangka ekliptika J2000), jarak diskalakan seperti sumbu semi-mayor.
                LunarEphemeris.Position(days, out double lon, out double lat, out double distKm);
                TrueDistanceKm = distKm;
                double r = orbitRadius * distKm / data.semiMajorAxisKm;
                double cb = System.Math.Cos(lat);
                body.localPosition = new Vector3((float)(r * cb * System.Math.Cos(lon)), (float)(r * System.Math.Sin(lat)),
                    (float)(r * cb * System.Math.Sin(lon)));   // ekliptika (x, y, z) → Unity (x, z, y)
                AlignOrbitLine(days);
            }
            else
            {
                double E = EccentricAnomalyAt(days);
                TrueDistanceKm = data.semiMajorAxisKm * (1.0 - data.eccentricity * System.Math.Cos(E));
                body.localPosition = LocalPositionFromE(E);
            }
            if (returnT < 1f) body.localPosition = Vector3.Slerp(returnFrom, body.localPosition, Mathf.SmoothStep(0f, 1f, returnT));
            Vector3 up = transform.up;
            if (data.tidallyLocked)
            {
                Vector3 toParent = transform.position - body.position;    // kerangka berpusat di planet induk
                if (toParent.sqrMagnitude > 1e-8f)
                    // Peta equirectangular berpusat di bujur 0° (u = 0,5 → sumbu lokal +X). Menurut IAU, bujur 0° satelit
                    // sinkron = titik yang menghadap induk (Bulan: sisi dekat dengan maria), jadi +X diarahkan ke planet induk.
                    body.rotation = Quaternion.LookRotation(toParent.normalized, up) * Quaternion.Euler(0f, -90f, 0f);
            }
            else
            {
                float angle = (float)((spinTurns - System.Math.Floor(spinTurns)) * 360.0);
                body.rotation = transform.rotation * Quaternion.AngleAxis(-angle, Vector3.up);
            }
        }

        /// <summary>
        /// Garis orbit Bulan dibangun dari elemen J2000; putar sesuai simpul & perigee saat ini
        /// (simpul mundur penuh tiap 18,6 tahun, perigee maju tiap 8,85 tahun) agar Bulan tetap di garisnya.
        /// </summary>
        private void AlignOrbitLine(double days)
        {
            if (orbitRenderer == null) return;
            LunarEphemeris.MeanNodeAndPerigee(days, out double node, out double argPeri, out _);
            Quaternion now = OrbitFrame(data.inclinationDeg, node, argPeri);
            Quaternion j2000 = OrbitFrame(data.inclinationDeg, data.ascendingNodeDeg, data.argumentOfPeriapsisDeg);
            orbitRenderer.transform.localRotation = now * Quaternion.Inverse(j2000);
        }

        private static Quaternion OrbitFrame(double inc, double node, double argPeri)
        {
            Vector3 p = KeplerOrbit.PositionFromElements(1, 0, inc, node, argPeri, 0);                 // arah periapsis
            Vector3 q = KeplerOrbit.PositionFromElements(1, 0, inc, node, argPeri, System.Math.PI / 2); // 90° searah gerak
            return Quaternion.LookRotation(p, q);
        }

        /// <summary>Tampilkan satelit hanya bila sistemnya cukup besar di layar (atau sedang difokus).</summary>
        public void UpdateVisibility()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            bool focused = FocusedTransform != null && (FocusedTransform == body || FocusedTransform == parent.transform);
            float dist = Mathf.Max(0.01f, Vector3.Distance(cam.transform.position, transform.position));
            float px = orbitRadius / dist * (Screen.height * 0.5f) / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1080f / Mathf.Max(1, Screen.height);
            bool showBody = focused || px > showBodyAbovePixels;
            bool showOrbit = focused || px > showOrbitAbovePixels;
            if (showBody != visible) { visible = showBody; foreach (var r in renderers) if (r != null) r.enabled = showBody; }
            if (showOrbit != orbitVisible) { orbitVisible = showOrbit; if (orbitRenderer != null) orbitRenderer.enabled = showOrbit; }
        }
    }
}
