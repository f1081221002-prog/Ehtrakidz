using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Matahari di pusat: ukuran tampil, rotasi lambat (±25 hari), Point Light,
    /// dan posisi global untuk shader planet (_OrbitariumSunPosition).
    /// </summary>
    public class SunBody : MonoBehaviour
    {
        private static readonly int SunPositionId = Shader.PropertyToID("_OrbitariumSunPosition");

        [SerializeField] private SimulationClock clock;
        [SerializeField] private Transform tiltPivot;
        [SerializeField] private Transform spinRoot;
        [SerializeField] private Light sunLight;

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

        private void PublishPosition()
        {
            Vector3 p = transform.position;
            Shader.SetGlobalVector(SunPositionId, new Vector4(p.x, p.y, p.z, 1f));
        }

        private void LateUpdate()
        {
            PublishPosition();
            if (clock == null || spinRoot == null) return;
            var s = clock.Settings;
            double d = clock.DaysSinceJ2000 - lastDays;
            lastDays = clock.DaysSinceJ2000;
            double trueRate = clock.DaysPerSecond / s.sunRotationPeriodDays;
            double vis = s.VisualSpinRate(trueRate, out _);
            spinTurns += d / s.sunRotationPeriodDays * (trueRate != 0 ? vis / trueRate : 1.0);
            spinRoot.localRotation = Quaternion.AngleAxis(-(float)((spinTurns - System.Math.Floor(spinTurns)) * 360.0), Vector3.up);
        }
    }
}
