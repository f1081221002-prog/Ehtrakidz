using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace Ethrakidz.Orbitarium.Tests
{
    /// <summary>Uji Play Mode: sabuk asteroid → Ceres, fokus satelit (sisi siang, sinkron), visibilitas satelit, tombol satelit.</summary>
    public class SmallBodiesPlayTests
    {
        private const string ScenePath = "Assets/Scenes/Orbitarium (testing).unity";
        private OrbitCameraController controller;
        private OrbitariumUI ui;
        private SimulationClock clock;
        private Camera cam;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("Hanya di Editor");
#endif
            for (int i = 0; i < 5; i++) yield return null;
            controller = Object.FindAnyObjectByType<OrbitCameraController>();
            ui = Object.FindAnyObjectByType<OrbitariumUI>();
            clock = Object.FindAnyObjectByType<SimulationClock>();
            cam = controller.GetComponent<Camera>();
        }

        private static IEnumerator WaitSeconds(float s)
        {
            float end = Time.realtimeSinceStartup + s;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        private static PlanetBody Planet(string id) => Object.FindObjectsByType<PlanetBody>().First(p => p.Data.bodyId == id);
        private static SatelliteBody Moon(string id) => Object.FindObjectsByType<SatelliteBody>().First(s => s.Data.satelliteId == id);

        [UnityTest]
        public IEnumerator TapOnAsteroidBelt_FocusesCeres()
        {
            clock.Pause();
            controller.ShowOverview(); controller.SnapImmediately();
            yield return null;
            var ceres = Planet("Ceres");
            var belt = Object.FindAnyObjectByType<AsteroidBelt>();
            // Titik di tengah sabuk, di sisi berlawanan dari Ceres (bukan mengetuk Ceres langsung).
            Vector3 dir = -new Vector3(ceres.transform.position.x, 0, ceres.transform.position.z).normalized;
            Vector3 world = dir * (belt.InnerDisplayRadius + belt.OuterDisplayRadius) * 0.5f;
            Vector3 sp = cam.WorldToScreenPoint(world);
            Assert.IsTrue(controller.HitsAsteroidBelt(sp), "titik berada di sabuk asteroid");
            Assert.AreEqual(ceres.transform, controller.PickAt(sp), "mengetuk sabuk asteroid memilih Ceres");
            controller.FocusOnAsteroidBelt();
            yield return WaitSeconds(1.2f);
            StringAssert.Contains("Ceres", controller.CurrentFocus.FocusTitle);
        }

        [UnityTest]
        public IEnumerator FocusMoon_DaySide_TidallyLockedFacingEarth()
        {
            var moon = Moon("Moon");
            controller.FocusOn(moon);
            yield return WaitSeconds(2f);
            var p = moon.FocusTransform.position;
            var vp = cam.WorldToViewportPoint(p);
            Assert.That(vp.x, Is.InRange(0.35f, 0.65f)); Assert.That(vp.y, Is.InRange(0.4f, 0.75f));
            Vector3 toCam = (cam.transform.position - p).normalized, toSun = (-p).normalized;
            Assert.Greater(Vector3.Dot(toCam, toSun), 0.5f, "sisi siang Bulan");
            Vector3 toEarth = (Planet("Earth").transform.position - p).normalized;
            Assert.Greater(Vector3.Dot(-moon.FocusTransform.right, toEarth), 0.99f, "sisi yang sama selalu menghadap Bumi");
            Assert.IsTrue(moon.IsBodyVisible);
        }

        [UnityTest]
        public IEnumerator Satellites_HiddenInOverview_ShownWhenParentFocused()
        {
            controller.ShowOverview(); controller.SnapImmediately();
            yield return WaitSeconds(0.3f);
            Assert.IsFalse(Moon("Io").IsBodyVisible, "tampilan penuh: satelit disembunyikan (tidak ramai, hemat)");
            Assert.IsFalse(Moon("Io").IsOrbitVisible);
            controller.FocusOn(Planet("Jupiter"));
            yield return WaitSeconds(1.5f);
            foreach (var id in new[] { "Io", "Europa", "Ganymede" })
            {
                Assert.IsTrue(Moon(id).IsBodyVisible, id);
                Assert.IsTrue(Moon(id).IsOrbitVisible, id + " orbit");
            }
        }

        [UnityTest]
        public IEnumerator MoonButtons_ShowOnlyFocusedSystem()
        {
            controller.FocusOn(Planet("Saturn"));
            yield return null;
            var shown = ui.MoonButtons.Where(b => b.button.gameObject.activeInHierarchy).Select(b => b.satellite.Data.satelliteId).OrderBy(x => x).ToArray();
            CollectionAssert.AreEqual(new[] { "Enceladus", "Mimas", "Titan" }, shown);
            ui.MoonButtons.First(b => b.satellite.Data.satelliteId == "Titan").button.onClick.Invoke();
            yield return null;
            StringAssert.Contains("Titan", controller.CurrentFocus.FocusTitle);
            Assert.AreEqual(3, ui.MoonButtons.Count(b => b.button.gameObject.activeInHierarchy), "saat satelit difokus, tombol saudaranya tetap tampil");
            controller.ShowOverview();
            yield return null;
            Assert.AreEqual(0, ui.MoonButtons.Count(b => b.button.gameObject.activeInHierarchy));
        }

        [UnityTest]
        public IEnumerator Triton_OrbitsRetrograde()
        {
            var tr = Moon("Triton");
            clock.Pause();
            yield return null;
            double d0 = clock.DaysSinceJ2000;
            Vector3 a = tr.FocusTransform.localPosition;
            clock.SetDaysSinceJ2000(d0 + 0.2);
            yield return null;
            Vector3 b = tr.FocusTransform.localPosition;
            // Unity tangan-kiri: gerak prograde (berlawanan jarum jam dilihat dari kutub utara, +Y lokal) → Cross(a,b).y < 0.
            float angMom = Vector3.Cross(a, b).y;
            Assert.Greater(angMom, 0f, "Triton bergerak berlawanan arah rotasi Neptunus (retrograd)");
            var io = Moon("Io");
            Vector3 c = io.FocusTransform.localPosition; clock.SetDaysSinceJ2000(d0 + 0.4); yield return null;
            Assert.Less(Vector3.Cross(c, io.FocusTransform.localPosition).y, 0f, "Io prograde (pembanding)");
        }
    }
}
