using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ethrakidz.Orbitarium.EditorTools
{
    /// <summary>
    /// Menyambungkan UI 2D yang sudah ada di scene ke jam, kamera, dan tingkat grafis Orbitarium.
    /// UI-nya sendiri (objek "Canvas") disusun langsung di scene dan tidak pernah dibuat ulang dari sini.
    /// </summary>
    public static class OrbitariumUIBuilder
    {
        public static void Connect(SimulationClock clock, OrbitCameraController controller, IList<PlanetBody> planets,
            GraphicsTierManager graphics, BodyIsolation isolation, System.Text.StringBuilder log)
        {
            var view = Object.FindAnyObjectByType<OrbitariumView>(FindObjectsInactive.Include);
            var time = Object.FindAnyObjectByType<TimeControls>(FindObjectsInactive.Include);
            var extra = Object.FindAnyObjectByType<OrbitariumUI>(FindObjectsInactive.Include);
            if (view == null || time == null || extra == null)
            {
                log.AppendLine("PERINGATAN: UI 2D (objek Canvas) tidak lengkap di scene ini, tidak disambungkan");
                return;
            }

            PlanetBody comet = null;
            foreach (var p in planets) if (p.Data.kind == BodyKind.Comet) comet = p;
            view.Configure(controller, isolation);
            time.Configure(clock);
            extra.Configure(clock, controller, graphics, comet);
            EditorUtility.SetDirty(view);
            EditorUtility.SetDirty(time);
            EditorUtility.SetDirty(extra);
            log.AppendLine("UI 2D disambungkan ke jam, kamera, dan grafis");
        }
    }
}
