using System.Collections.Generic;
using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Menyembunyikan semua isi Orbitarium kecuali satu objek, supaya layar tidak ramai saat informasinya dibaca:
    /// garis orbit, penanda, Matahari, planet lain, satelit, dan sabuk asteroid. Hanya gambarnya yang dimatikan;
    /// pergerakan dan cahaya Matahari tetap berjalan, dan aturan tampil milik komponen lain tidak terganggu.
    /// Khusus Ceres, sabuk asteroid tetap tampil karena itulah yang sedang dijelaskan.
    /// </summary>
    public class BodyIsolation : MonoBehaviour
    {
        [Tooltip("Lama garis orbit muncul perlahan saat semua objek ditampilkan lagi (detik).")]
        [SerializeField] private float orbitFadeSeconds = 0.7f;

        private Renderer[] all;
        private OrbitPath[] orbits;
        private float orbitFade = 1f;
        private SatelliteBody[] satellites;
        private Renderer belt;
        private readonly HashSet<Renderer> keep = new HashSet<Renderer>();

        /// <summary>Objek yang sedang ditampilkan sendirian; null = semua tampil.</summary>
        public Transform Current { get; private set; }

        private void Collect()
        {
            all = GetComponentsInChildren<Renderer>(true);
            satellites = GetComponentsInChildren<SatelliteBody>(true);
            orbits = GetComponentsInChildren<OrbitPath>(true);
            var beltBody = GetComponentInChildren<AsteroidBelt>(true);
            belt = beltBody != null ? beltBody.GetComponent<Renderer>() : null;
        }

        private void Update()
        {
            if (orbitFade < 1f) SetOrbitFade(orbitFadeSeconds > 0f ? orbitFade + Time.unscaledDeltaTime / orbitFadeSeconds : 1f);
        }

        private void SetOrbitFade(float value)
        {
            orbitFade = Mathf.Clamp01(value);
            foreach (var orbit in orbits) orbit.Fade = Mathf.SmoothStep(0f, 1f, orbitFade);
        }

        /// <summary>Tampilkan hanya target (planet, satelit, atau Matahari). Null = tampilkan semua lagi.</summary>
        public void ShowOnly(Transform target)
        {
            if (target == Current) return;
            if (all == null) Collect();
            Current = target;

            keep.Clear();
            if (target != null)
            {
                bool isSatellite = target.GetComponentInParent<SatelliteBody>() != null;
                foreach (var r in target.GetComponentsInChildren<Renderer>(true))
                    if (isSatellite || r.GetComponentInParent<SatelliteBody>(true) == null) keep.Add(r);
                var planet = target.GetComponent<PlanetBody>();
                if (belt != null && planet != null && planet.Data.bodyId == "Ceres") keep.Add(belt);
            }
            SetOrbitFade(target == null ? 0f : 1f);
            foreach (var r in all) r.forceRenderingOff = target != null && !keep.Contains(r);
            foreach (var s in satellites) s.HiddenByIsolation = target != null && s.FocusTransform != target;
        }
    }
}
