using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Lingkaran penanda di sekitar planet saat kamera jauh (planet hanya beberapa piksel).
    /// Ukurannya konstan di layar dan memudar otomatis ketika planet sudah cukup besar (fokus/dekat).
    /// Objek ini anak dari root planet (ikut posisi, tidak ikut rotasi).
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    public class PlanetMarker : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_MarkerColor");
        private static readonly int RadiusId = Shader.PropertyToID("_PlanetRadius");
        private static readonly int StyleId = Shader.PropertyToID("_MarkerStyle");

        [SerializeField] private PlanetData data;
        [SerializeField] private SimulationSettings settings;

        public void Configure(PlanetData planetData, SimulationSettings simulationSettings)
        {
            data = planetData;
            settings = simulationSettings;
            Apply();
        }

        private void Start() => Apply();

        public void Apply()
        {
            if (data == null || settings == null) return;
            var r = GetComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            var block = new MaterialPropertyBlock();
            block.SetColor(ColorId, data.orbitColor);
            block.SetFloat(RadiusId, settings.DisplayRadius(data));
            block.SetVector(StyleId, new Vector4(settings.markerSizePixels, settings.markerFadeStartPixels, settings.markerFadeEndPixels, 0f));
            r.SetPropertyBlock(block);
        }
    }
}
