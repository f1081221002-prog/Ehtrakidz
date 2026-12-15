using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ethrakidz.Orbitarium.EditorTools
{
    /// <summary>
    /// Memanggang mesh sabuk asteroid dan pita orbit ke SALINAN scene saat build dan saat masuk Play, jadi HP tinggal memuatnya
    /// dan tidak menghitung 60.000 titik ketika scene dibuka. Selalu dihitung dari setelan terbaru; berkas scene asli tidak berubah.
    /// </summary>
    internal class OrbitariumMeshBaker : IProcessSceneWithReport
    {
        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            var ribbons = new System.Collections.Generic.Dictionary<int, Mesh>();
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var belt in root.GetComponentsInChildren<AsteroidBelt>(true)) belt.Bake();
                foreach (var path in root.GetComponentsInChildren<OrbitPath>(true))
                {
                    int n = path.SegmentCount;
                    if (n <= 0) continue;
                    if (!ribbons.TryGetValue(n, out var mesh)) ribbons[n] = mesh = OrbitPath.CreateRibbon(n);   // satu mesh dipakai bersama
                    path.UseBakedRibbon(mesh);
                }
            }
        }
    }
}
