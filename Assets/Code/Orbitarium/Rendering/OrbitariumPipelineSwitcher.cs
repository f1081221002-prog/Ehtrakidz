using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ethrakidz.Orbitarium
{
    public enum GraphicsTier { Low = 0, Medium = 1, High = 2 }

    /// <summary>
    /// Memasang aset URP Orbitarium (renderer 3D), keyword shader tingkat grafis, dan target frame rate
    /// HANYA selama scene ini hidup, lalu mengembalikan semuanya saat dinonaktifkan/scene ditutup.
    /// Tidak menulis apa pun ke QualitySettings/GraphicsSettings di disk.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Unity 7 siap: statis di sini aman/di-reset sendiri (lihat README)
    public class OrbitariumPipelineSwitcher : MonoBehaviour
    {
        public const string KeywordLow = "ORBITARIUM_TIER_LOW";
        public const string KeywordHigh = "ORBITARIUM_TIER_HIGH";

        [SerializeField] private UniversalRenderPipelineAsset lowAsset;
        [SerializeField] private UniversalRenderPipelineAsset mediumAsset;
        [SerializeField] private UniversalRenderPipelineAsset highAsset;
        [SerializeField] private SimulationSettings settings;
        [SerializeField] private GraphicsTier initialTier = GraphicsTier.Medium;

        [Tooltip("Mipmap limit global per tingkat: 1 = tekstur 2K dipakai sebagai 1K (hemat memori GPU).")]
        [SerializeField] private int lowTextureMipmapLimit = 1;

        public const string EditorOriginalMipLimitKey = "Orbitarium.OriginalMipLimit";
        public const string EditorOriginalFpsKey = "Orbitarium.OriginalTargetFps";

        // Nilai asli disimpan STATIS: direkam saat switcher pertama aktif, dikembalikan saat switcher terakhir mati.
        // (Saat scene dimuat ulang, switcher baru aktif sebelum yang lama mati; nilai per-instans akan salah.)
        private static int activeInstances;
        private static RenderPipelineAsset originalQualityAsset;
        private static int originalTargetFrameRate;
        private static int originalMipmapLimit;
        private bool applied;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            activeInstances = 0;
            originalQualityAsset = null;
        }

        public GraphicsTier CurrentTier { get; private set; }
        public bool IsApplied => applied;

        public event System.Action<GraphicsTier> TierChanged;

        public void Configure(UniversalRenderPipelineAsset low, UniversalRenderPipelineAsset medium, UniversalRenderPipelineAsset high,
            SimulationSettings simulationSettings)
        {
            lowAsset = low;
            mediumAsset = medium;
            highAsset = high;
            settings = simulationSettings;
        }

        private void OnEnable() => ApplyTier(initialTier);

        private void OnDisable() => Restore();

        public UniversalRenderPipelineAsset AssetFor(GraphicsTier tier) =>
            tier == GraphicsTier.Low ? lowAsset : tier == GraphicsTier.High ? highAsset : mediumAsset;

        public void ApplyTier(GraphicsTier tier)
        {
            var asset = AssetFor(tier);
            if (asset == null) return;
            if (!applied)
            {
                if (activeInstances == 0)
                {
                    originalQualityAsset = QualitySettings.renderPipeline;
                    originalTargetFrameRate = Application.targetFrameRate;
                    originalMipmapLimit = QualitySettings.globalTextureMipmapLimit;
#if UNITY_EDITOR
                    // Jaring pengaman Editor: jika Play berhenti tidak normal, OrbitariumPipelineGuard memulihkan nilai ini.
                    UnityEditor.SessionState.SetInt(EditorOriginalMipLimitKey, originalMipmapLimit);
                    UnityEditor.SessionState.SetInt(EditorOriginalFpsKey, originalTargetFrameRate);
#endif
                }
                activeInstances++;
                applied = true;
            }
            CurrentTier = tier;
            QualitySettings.renderPipeline = asset;
            int mip = tier == GraphicsTier.Low ? lowTextureMipmapLimit : 0;
            if (QualitySettings.globalTextureMipmapLimit != mip) QualitySettings.globalTextureMipmapLimit = mip;
            SetKeyword(KeywordLow, tier == GraphicsTier.Low);
            SetKeyword(KeywordHigh, tier == GraphicsTier.High);
            if (settings != null)
                Application.targetFrameRate = tier == GraphicsTier.Low ? settings.targetFrameRateLow : settings.targetFrameRateDefault;
            // Bloom/post-processing hanya di Medium/High.
            var cam = Camera.main;
            if (cam != null) cam.GetUniversalAdditionalCameraData().renderPostProcessing = tier != GraphicsTier.Low;
            TierChanged?.Invoke(tier);
        }

        public void Restore()
        {
            if (!applied) return;
            applied = false;
            activeInstances = Mathf.Max(0, activeInstances - 1);
            if (activeInstances > 0) return;   // masih ada switcher Orbitarium lain yang aktif (scene dimuat ulang)
            QualitySettings.renderPipeline = originalQualityAsset;
            Application.targetFrameRate = originalTargetFrameRate;
            if (QualitySettings.globalTextureMipmapLimit != originalMipmapLimit) QualitySettings.globalTextureMipmapLimit = originalMipmapLimit;
            // Kunci SessionState sengaja dibiarkan: OrbitariumPipelineGuard menegaskan nilai asli setelah keluar Play.
            SetKeyword(KeywordLow, false);
            SetKeyword(KeywordHigh, false);
            originalQualityAsset = null;
        }

        private static void SetKeyword(string keyword, bool on)
        {
            if (on) Shader.EnableKeyword(keyword);
            else Shader.DisableKeyword(keyword);
        }
    }
}
