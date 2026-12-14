using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Menggerakkan satu planet: revolusi (Kepler, deterministik) pada transform ini,
    /// kemiringan sumbu pada <see cref="tiltPivot"/>, rotasi pada <see cref="spinRoot"/>.
    /// Hierarki: Planet (posisi) → Tilt (arah sumbu; cincin di sini) → Body (mesh berputar).
    /// </summary>
    public class PlanetBody : MonoBehaviour, IFocusTarget
    {
        [SerializeField] private PlanetData data;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private Transform tiltPivot;
        [SerializeField] private Transform spinRoot;
        [Tooltip("Opsional: cincin (anak dari Tilt, tidak ikut berputar). Skala = radius tampil planet.")]
        [SerializeField] private Transform ringRoot;

        private double spinTurns;
        private double lastDays;

        public PlanetData Data => data;
        public SimulationClock Clock => clock;
        public Transform TiltPivot => tiltPivot;
        /// <summary>Objek bola planet yang berputar (renderer permukaan ada di sini).</summary>
        public Transform SpinRoot => spinRoot;

        // IFocusTarget
        public Transform FocusTransform => transform;
        public float FocusRadius => DisplayRadius > 0 ? DisplayRadius : (clock != null ? clock.Settings.DisplayRadius(data) : 1f);
        public float BrightRingOuterRadii =>
            data.hasRing && data.ringLayers <= 1 && data.ringOuterRadius < 2.5f ? data.ringOuterRadius : 0f;   // hanya cincin terang (Saturnus)
        public string FocusTitle => string.IsNullOrEmpty(data.subtitle) ? data.displayName : data.displayName + "  (" + data.subtitle + ")";
        public string SystemId => data.bodyId;
        public bool IsFocusable => true;
        public float DisplayRadius { get; private set; }
        /// <summary>True jika putaran sumbu sedang ditampilkan lebih lambat dari rasio asli.</summary>
        public bool SpinCompressed { get; private set; }
        public double SpinTurns => spinTurns;

        public void Configure(PlanetData planetData, SimulationClock simulationClock, Transform tilt, Transform spin, Transform ring = null)
        {
            data = planetData;
            clock = simulationClock;
            tiltPivot = tilt;
            spinRoot = spin;
            ringRoot = ring;
            ApplyStatic();
            if (clock != null)
            {
                double d = SimulationClock.InitialDays(clock.Settings);
                ResetSpin(d);
                UpdatePose(d);
            }
        }

        private void Start()
        {
            ApplyStatic();
            ResetSpin(clock.DaysSinceJ2000);
            UpdatePose(clock.DaysSinceJ2000);
        }

        private void LateUpdate()
        {
            if (clock == null || data == null) return;
            AdvanceSpin(clock.DaysSinceJ2000, clock.DaysPerSecond);
            UpdatePose(clock.DaysSinceJ2000);
        }

        /// <summary>Skala (dengan kepepatan kutub) dan arah sumbu; hanya berubah jika data berubah.</summary>
        public void ApplyStatic()
        {
            if (data == null || clock == null || clock.Settings == null) return;
            var s = clock.Settings;
            DisplayRadius = s.DisplayRadius(data);
            float d = DisplayRadius * 2f;
            var tri = data.triaxialRadiiKm;
            if (spinRoot != null && tri.x > 0f && tri.y > 0f && tri.z > 0f)
            {
                float mean = Mathf.Pow(tri.x * tri.y * tri.z, 1f / 3f);   // volume sama dengan bola radius tampil
                spinRoot.localScale = new Vector3(d * tri.x / mean, d * tri.z / mean, d * tri.y / mean);   // sumbu-Y Unity = kutub
            }
            else if (spinRoot != null) spinRoot.localScale = new Vector3(d, d * (1f - data.flattening), d);
            if (ringRoot != null) ringRoot.localScale = Vector3.one * DisplayRadius;

            if (tiltPivot != null)
            {
                Vector3 axis = KeplerOrbit.SpinAxis(KeplerOrbit.OrbitNormal(data, s), data.axialTiltDeg, data.poleEclipticLongitudeDeg);
                tiltPivot.rotation = Quaternion.FromToRotation(Vector3.up, axis);
            }
        }

        private double PeriodDays => System.Math.Max(1e-6, System.Math.Abs(data.siderealRotationHours) / 24.0);

        public void ResetSpin(double days)
        {
            spinTurns = days / PeriodDays;
            lastDays = days;
        }

        private void AdvanceSpin(double days, float daysPerSecond)
        {
            double dDays = days - lastDays;
            lastDays = days;
            if (dDays == 0.0) return;
            double trueRate = daysPerSecond / PeriodDays; // putaran per detik nyata
            double visRate = clock.Settings.VisualSpinRate(trueRate, out bool compressed);
            SpinCompressed = compressed;
            double scale = trueRate != 0.0 ? visRate / trueRate : 1.0;
            spinTurns += dDays / PeriodDays * scale;
        }

        public void UpdatePose(double days)
        {
            transform.localPosition = KeplerOrbit.PositionAt(data, clock.Settings, days);
            if (spinRoot != null)
            {
                float angle = (float)((spinTurns - System.Math.Floor(spinTurns)) * 360.0) + data.primeMeridianAtJ2000Deg;
                // Unity tangan-kiri: sudut negatif di sumbu +Y = berlawanan jarum jam dilihat dari utara (prograde).
                spinRoot.localRotation = Quaternion.AngleAxis(-angle, Vector3.up);
            }
        }
    }
}
