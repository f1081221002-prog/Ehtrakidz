using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Lapisan awan Bumi (sphere kedua, anak dari Body sehingga ikut berputar + kepepatan kutub).
    /// Pergeserannya mengikuti putaran Bumi, jadi ikut melambat, cepat, dan berhenti bersama waktu simulasi.
    /// Awan bergeser perlahan ke timur relatif terhadap permukaan; bayangannya di permukaan ikut bergeser.
    /// </summary>
    public class PlanetCloudLayer : MonoBehaviour
    {
        private static readonly int CloudParamsId = Shader.PropertyToID("_OrbitariumCloudParams");

        [SerializeField] private Transform cloudSphere;
        [Tooltip("Pergeseran awan terhadap permukaan (derajat per satu putaran Bumi). Aslinya beberapa derajat per hari.")]
        [SerializeField] private float driftDegreesPerTurn = 8f;
        [SerializeField] private float heightScale = 1.012f;

        private float drift;
        private PlanetBody planet;
        private double lastTurns;

        /// <summary>Pergeseran awan terhadap permukaan sekarang, dalam derajat.</summary>
        public float Drift => drift;

        public void Configure(Transform clouds)
        {
            cloudSphere = clouds;
            if (cloudSphere != null) cloudSphere.localScale = Vector3.one * heightScale;
        }

        private void Start()
        {
            planet = GetComponent<PlanetBody>();
            lastTurns = planet.SpinTurns;
        }

        private void LateUpdate()
        {
            if (cloudSphere == null) return;
            drift = Mathf.Repeat(drift + (float)((planet.SpinTurns - lastTurns) * driftDegreesPerTurn), 360f);
            lastTurns = planet.SpinTurns;
            cloudSphere.localRotation = Quaternion.AngleAxis(-drift, Vector3.up);
            // Titik awan di u tampil di permukaan pada u + drift/360 → bayangan mengambil sampel u - drift/360.
            Shader.SetGlobalVector(CloudParamsId, new Vector4(-drift / 360f, 0f, 0f, 0f));
        }
    }
}
