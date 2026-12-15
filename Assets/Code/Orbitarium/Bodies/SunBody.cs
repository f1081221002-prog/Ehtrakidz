using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Matahari di pusat: ukuran tampil, rotasi lambat (±25 hari), Point Light,
    /// dan posisi global untuk shader planet (_OrbitariumSunPosition).
    /// </summary>
    [DefaultExecutionOrder(60)]   // setelah PlanetBody (0) & SatelliteBody (50), sebelum kamera & gerhana (100)
    public class SunBody : MonoBehaviour
    {
        private static readonly int SunPositionId = Shader.PropertyToID("_OrbitariumSunPosition");
        // Rotasi dunia → ruang Matahari yang berputar: korona/prominensa ikut berputar bersama permukaan.
        private static readonly int SunWorldToSpinId = Shader.PropertyToID("_OrbitariumSunWorldToSpin");

        [SerializeField] private SimulationClock clock;
        [SerializeField] private Transform tiltPivot;
        [SerializeField] private Transform spinRoot;
        [SerializeField] private Light sunLight;

        [Tooltip("Saat satu objek difokus dan waktu dipercepat, arah cahaya menyapu objek itu. Di atas laju ini (derajat/detik) " +
                 "arah cahaya ditahan supaya siang-malam tidak berkedip dan putaran objek terlihat jelas.")]
        [SerializeField] private float maxLightSweepDegreesPerSecond = 0.1f;

        private PlanetBody lightTarget;
        private bool lightAimed;
        private Vector3 lightDirection;                        // arah cahaya tampil, dari objek
        private Quaternion lightOffset = Quaternion.identity;  // arah Matahari asli → arah cahaya tampil

        /// <summary>Asal cahaya untuk shader dan bayangan: posisi Matahari, kecuali arah cahaya sedang ditahan.</summary>
        public Vector3 LightPosition { get; private set; }

        private double spinTurns;
        private double lastDays;

        public void Configure(SimulationClock simulationClock, Transform tilt, Transform spin, Light light)
        {
            clock = simulationClock;
            tiltPivot = tilt;
            spinRoot = spin;
            sunLight = light;
            ApplyStatic();
        }

        private void OnEnable() => PublishPosition();

        private void Start()
        {
            ApplyStatic();
            lastDays = clock.DaysSinceJ2000;
            spinTurns = lastDays / clock.Settings.sunRotationPeriodDays;
        }

        public void ApplyStatic()
        {
            PublishPosition();
            if (clock == null || clock.Settings == null) return;
            var s = clock.Settings;
            if (spinRoot != null) spinRoot.localScale = Vector3.one * (s.sunDisplayRadius * 2f);
            if (tiltPivot != null)
                tiltPivot.rotation = Quaternion.FromToRotation(Vector3.up,
                    KeplerOrbit.SpinAxis(Vector3.up, s.sunAxialTiltDeg, s.sunPoleEclipticLongitudeDeg));
            if (sunLight != null)
            {
                sunLight.type = LightType.Point;
                sunLight.intensity = s.sunLightIntensity;
                sunLight.range = s.sunLightRange;
                sunLight.shadows = LightShadows.None;
            }
        }

        /// <summary>Kirim ulang posisi ke shader setelah seluruh tata surya digeser (<see cref="OrbitCameraController"/>).</summary>
        public void Republish() => PublishPosition();

        private void PublishPosition()
        {
            Vector3 p = LightPosition = CurrentLightPosition();
            Shader.SetGlobalVector(SunPositionId, new Vector4(p.x, p.y, p.z, 1f));
            PublishSpin();
        }

        /// <summary>Planet yang difokus (untuk satelit: planet induknya); null = tampilan keseluruhan. Cahaya kembali ke arah asli.</summary>
        public void SetLightTarget(PlanetBody planet)
        {
            // Komet tidak ditahan: ekornya harus selalu menjauhi Matahari.
            lightTarget = planet != null && planet.GetComponent<CometTail>() == null ? planet : null;
            lightAimed = false;
            lightOffset = Quaternion.identity;
        }

        private Vector3 CurrentLightPosition()
        {
            Vector3 p = transform.position;
            if (lightTarget == null || clock == null) return p;
            Vector3 anchor = lightTarget.transform.position, toSun = p - anchor;
            double sweep = 360.0 / lightTarget.Data.orbitalPeriodDays * clock.DaysPerSecond;
            if (lightAimed && sweep > maxLightSweepDegreesPerSecond) lightOffset = Quaternion.FromToRotation(toSun, lightDirection);
            lightDirection = lightOffset * toSun;
            lightAimed = true;
            return lightOffset == Quaternion.identity ? p : anchor + lightDirection;
        }

        private void PublishSpin()
        {
            Quaternion q = spinRoot != null ? spinRoot.rotation : transform.rotation;
            Shader.SetGlobalMatrix(SunWorldToSpinId, Matrix4x4.Rotate(Quaternion.Inverse(q)));
        }

        private void LateUpdate()
        {
            PublishPosition();
            if (clock == null || spinRoot == null) return;
            var s = clock.Settings;
            double d = clock.DaysSinceJ2000 - lastDays;
            lastDays = clock.DaysSinceJ2000;
            double trueRate = clock.StepRate / s.sunRotationPeriodDays;
            double vis = s.VisualSpinRate(trueRate, out _);
            spinTurns += d / s.sunRotationPeriodDays * (trueRate != 0 ? vis / trueRate : 1.0);
            spinRoot.localRotation = Quaternion.AngleAxis(-(float)((spinTurns - System.Math.Floor(spinTurns)) * 360.0), Vector3.up);
            PublishSpin();
        }
    }
}
