using System.Collections.Generic;
using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Satelit alami: orbit Kepler terhadap planet induk dalam kerangka acuan (ekuator induk atau ekliptika),
    /// rotasi sinkron (sisi yang sama menghadap induk) atau bebas, bentuk triaksial.
    /// Komponen ini ada di objek "kerangka" (anak root planet, rotasi = bidang acuan); anak "Body" yang bergerak.
    /// Renderer satelit & garis orbitnya disembunyikan bila sistem planet terlalu kecil di layar (hemat draw call,
    /// tidak ramai di tampilan penuh), dan selalu tampil bila planet induk/satelit ini sedang difokus.
    /// </summary>
    [DefaultExecutionOrder(50)]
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

        private double spinTurns, lastDays;
        private float displayRadius, orbitRadius;
        private Camera cam;
        private bool visible = true, orbitVisible = true;

        public SatelliteData Data => data;
        public PlanetBody Parent => parent;
        public float DisplayRadius => displayRadius;
        public float OrbitDisplayRadius => orbitRadius;
        public bool IsBodyVisible => visible;
        public bool IsOrbitVisible => orbitVisible;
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

        public double MeanAnomalyRad(double days) =>
            (data.meanAnomalyJ2000Deg + 360.0 / data.orbitalPeriodDays * days) * KeplerOrbit.Deg2Rad;

        public double EccentricAnomalyAt(double days) => KeplerOrbit.SolveEccentricAnomaly(MeanAnomalyRad(days), data.eccentricity);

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
            UpdatePose(days);
            if (Time.frameCount % 5 == 0) UpdateVisibility();
        }

        public void UpdatePose(double days)
        {
            if (body == null) return;
            body.localPosition = LocalPositionFromE(EccentricAnomalyAt(days));
            Vector3 up = transform.up;
            if (data.tidallyLocked)
            {
                Vector3 toParent = transform.position - body.position;    // kerangka berpusat di planet induk
                if (toParent.sqrMagnitude > 1e-8f)
                    // Sumbu lokal -X (bujur 0°, menghadap induk) diarahkan ke planet induk.
                    body.rotation = Quaternion.LookRotation(toParent.normalized, up) * Quaternion.Euler(0f, 90f, 0f);
            }
            else
            {
                float angle = (float)((spinTurns - System.Math.Floor(spinTurns)) * 360.0);
                body.rotation = transform.rotation * Quaternion.AngleAxis(-angle, Vector3.up);
            }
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
