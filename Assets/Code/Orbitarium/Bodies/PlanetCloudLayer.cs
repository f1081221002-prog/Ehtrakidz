using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Lapisan awan Bumi (sphere kedua, anak dari Body sehingga ikut berputar + kepepatan kutub).
    /// Awan bergeser perlahan ke timur relatif terhadap permukaan; bayangannya di permukaan ikut bergeser.
    /// </summary>
    public class PlanetCloudLayer : MonoBehaviour
    {
        private static readonly int CloudParamsId = Shader.PropertyToID("_OrbitariumCloudParams");

        [SerializeField] private SimulationClock clock;
        [SerializeField] private Transform cloudSphere;
        [Tooltip("Pergeseran awan relatif permukaan (derajat per detik nyata). Kosmetik.")]
        [SerializeField] private float driftDegreesPerSecond = 1.5f;
        [SerializeField] private float heightScale = 1.012f;

        private float drift;

        public void Configure(SimulationClock simulationClock, Transform clouds)
        {
            clock = simulationClock;
            cloudSphere = clouds;
            if (cloudSphere != null) cloudSphere.localScale = Vector3.one * heightScale;
        }

        private void LateUpdate()
        {
            if (cloudSphere == null) return;
            if (clock == null || !clock.IsPaused) drift = Mathf.Repeat(drift + driftDegreesPerSecond * Time.deltaTime, 360f);
            cloudSphere.localRotation = Quaternion.AngleAxis(-drift, Vector3.up);
            // Titik awan di u tampil di permukaan pada u + drift/360 → bayangan mengambil sampel u - drift/360.
            Shader.SetGlobalVector(CloudParamsId, new Vector4(-drift / 360f, 0f, 0f, 0f));
        }
    }
}
