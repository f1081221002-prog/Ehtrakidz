using System;
using Ethrakidz.Loading;
using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Tingkat grafis (Rendah/Sedang/Tinggi). Pilihan pengguna di menu disimpan di PlayerPrefs dan selalu menang.
    /// Selama belum memilih, tingkat awal mengikuti GPU dan RAM HP (<see cref="DeviceTier"/>); laptop dan Editor: Tinggi.
    /// Juga mendaftarkan pemanasan 3D ke layar pemuatan, setelah tingkatnya pasti.
    /// </summary>
    [DefaultExecutionOrder(-900)]
    public class GraphicsTierManager : MonoBehaviour
    {
        public const string PrefTier = "Orbitarium.GraphicsTier";

        [SerializeField] private OrbitariumPipelineSwitcher switcher;

        public GraphicsTier Tier => switcher != null ? switcher.CurrentTier : GraphicsTier.High;

        public event Action Changed;

        public void Configure(OrbitariumPipelineSwitcher pipelineSwitcher) => switcher = pipelineSwitcher;

        private void Start()
        {
            var tier = PlayerPrefs.HasKey(PrefTier) ? (GraphicsTier)PlayerPrefs.GetInt(PrefTier)
                : DeviceTier.Choose(Application.isMobilePlatform, SystemInfo.graphicsDeviceName, SystemInfo.systemMemorySize);
            Apply(tier, false);
            if (LoadingScreen.Active) LoadingScreen.Register(SceneWarmup.Run(FindAnyObjectByType<TierContentApplier>()));
        }

        /// <summary>Pilih tingkat dari menu & simpan.</summary>
        public void SetTier(GraphicsTier tier) => Apply(tier, true);

        private void Apply(GraphicsTier tier, bool save)
        {
            if (switcher == null) return;
            switcher.ApplyTier(tier);
            if (save) { PlayerPrefs.SetInt(PrefTier, (int)tier); PlayerPrefs.Save(); }
            Changed?.Invoke();
        }
    }
}
