using System;
using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Tingkat grafis MANUAL (Rendah/Sedang/Tinggi) lewat menu. Bawaan: Tinggi.
    /// Pilihan disimpan di PlayerPrefs. Deteksi otomatis kondisi perangkat sengaja tidak ada di scene ini
    /// (akan dibuat terpisah untuk semua scene 3D).
    /// </summary>
    [DefaultExecutionOrder(-900)]
    public class GraphicsTierManager : MonoBehaviour
    {
        public const string PrefTier = "Orbitarium.GraphicsTier";

        [SerializeField] private OrbitariumPipelineSwitcher switcher;
        [SerializeField] private GraphicsTier defaultTier = GraphicsTier.High;

        public GraphicsTier Tier => switcher != null ? switcher.CurrentTier : defaultTier;

        public event Action Changed;

        public void Configure(OrbitariumPipelineSwitcher pipelineSwitcher) => switcher = pipelineSwitcher;

        private void Start()
        {
            var tier = PlayerPrefs.HasKey(PrefTier) ? (GraphicsTier)PlayerPrefs.GetInt(PrefTier) : defaultTier;
            Apply(tier, false);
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
