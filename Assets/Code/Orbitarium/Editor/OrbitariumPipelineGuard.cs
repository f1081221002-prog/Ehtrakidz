using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ethrakidz.Orbitarium.EditorTools
{
    /// <summary>
    /// Jaring pengaman Editor setelah keluar Play Mode:
    /// - aset URP Orbitarium yang masih terpasang dikembalikan ke UniversalRP.asset proyek;
    /// - mipmap limit tekstur dan targetFrameRate dikembalikan ke nilai sebelum Orbitarium berjalan.
    /// Dijalankan lewat delayCall agar berlaku SETELAH semua pemulihan lain saat keluar Play
    /// (mis. paket Pipeline yang ikut memulihkan state Play Mode).
    /// </summary>
    [InitializeOnLoad]
    internal static class OrbitariumPipelineGuard
    {
        private const string ProjectPipelinePath = "Assets/Settings/UniversalRP.asset";

        static OrbitariumPipelineGuard()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.delayCall += RestoreIfNeeded;
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredEditMode)
            {
                RestoreIfNeeded();
                EditorApplication.delayCall += RestoreIfNeeded;
            }
        }

        private static void RestoreIfNeeded()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            int origMip = SessionState.GetInt(OrbitariumPipelineSwitcher.EditorOriginalMipLimitKey, int.MinValue);
            if (origMip != int.MinValue && QualitySettings.globalTextureMipmapLimit != origMip)
            {
                QualitySettings.globalTextureMipmapLimit = origMip;
                Debug.Log("[Orbitarium] Mipmap limit tekstur dikembalikan ke " + origMip);
            }

            int origFps = SessionState.GetInt(OrbitariumPipelineSwitcher.EditorOriginalFpsKey, int.MinValue);
            if (origFps != int.MinValue && Application.targetFrameRate != origFps)
                Application.targetFrameRate = origFps;

            var current = QualitySettings.renderPipeline;
            if (current != null && current.name.StartsWith("Orbitarium_"))
            {
                QualitySettings.renderPipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(ProjectPipelinePath);
                Debug.Log("[Orbitarium] Aset URP proyek dikembalikan ke " + ProjectPipelinePath);
            }
        }
    }
}
