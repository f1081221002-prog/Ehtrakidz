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
        private OrbitariumInfoUI info;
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
            info = Object.FindAnyObjectByType<OrbitariumInfoUI>();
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
            var area = info.Area3DViewport;
            Assert.AreEqual(area.center.x, vp.x, 0.02f); Assert.AreEqual(area.center.y, vp.y, 0.02f);
            Vector3 toCam = (cam.transform.position - p).normalized, toSun = (-p).normalized;
            Assert.Greater(Vector3.Dot(toCam, toSun), 0.5f, "sisi siang Bulan");
            Vector3 toEarth = (Planet("Earth").transform.position - p).normalized;
            // Sumbu lokal +X = tengah peta (u = 0,5) = bujur 0° = SISI DEKAT (maria). Dulu −X (sisi jauh) — keliru.
            Assert.Greater(Vector3.Dot(moon.FocusTransform.right, toEarth), 0.99f, "sisi dekat (bujur 0°) selalu menghadap Bumi");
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

        /// <summary>Di waktu cepat satelit berputar senyaman planet; kembali ke Normal, posisinya tepat lagi menurut tanggal.</summary>
        [UnityTest]
        public IEnumerator FastTime_SatellitesTurnGently_ThenReturnToTruePosition([Values(10f, 365f)] float speed)
        {
            clock.SetDaysPerSecond(speed);
            yield return WaitSeconds(0.5f);
            var all = Object.FindObjectsByType<SatelliteBody>();
            var before = all.Select(s => s.FocusTransform.rotation).ToArray();
            float start = Time.time;
            yield return WaitSeconds(1f);
            float elapsed = Time.time - start;
            for (int i = 0; i < all.Length; i++)
            {
                float rate = Quaternion.Angle(before[i], all[i].FocusTransform.rotation) / elapsed;
                Debug.Log($"[Satelit] {all[i].Data.satelliteId} {speed} hari/dtk: {360f / rate:0} dtk per putaran");
                Assert.Less(rate, 45f, all[i].Data.satelliteId);
            }

            var moon = Moon("Moon");
            Vector3 toEarth = (moon.Parent.transform.position - moon.FocusTransform.position).normalized;
            Assert.Greater(Vector3.Dot(moon.FocusTransform.right, toEarth), 0.99f, "sisi dekat tetap menghadap Bumi");
            clock.SetDaysPerSecond(clock.Settings.defaultDaysPerSecond);
            yield return WaitSeconds(2f);
            Assert.AreEqual(clock.DaysSinceJ2000, moon.DisplayDays, 1e-9);
            Vector3 shown = moon.FocusTransform.localPosition;
            moon.UpdatePose(clock.DaysSinceJ2000);
            Assert.Less(Vector3.Distance(shown, moon.FocusTransform.localPosition), moon.OrbitDisplayRadius * 1e-3f);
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
