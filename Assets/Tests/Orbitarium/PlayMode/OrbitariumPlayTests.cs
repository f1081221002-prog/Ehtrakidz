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
    /// <summary>
    /// Uji Play Mode pada scene Orbitarium (testing): jeda/lanjut, kecepatan, fokus kamera (sisi siang),
    /// mengikuti planet bergerak, tampilan penuh, pemilihan planet dengan ketukan, dan sentuhan di atas UI.
    /// </summary>
    public class OrbitariumPlayTests
    {
        private const string ScenePath = "Assets/Scenes/Orbitarium (testing).unity";

        private SimulationClock clock;
        private OrbitCameraController controller;
        private OrbitariumUI ui;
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
            clock = Object.FindAnyObjectByType<SimulationClock>();
            controller = Object.FindAnyObjectByType<OrbitCameraController>();
            ui = Object.FindAnyObjectByType<OrbitariumUI>();
            cam = controller.GetComponent<Camera>();
            Assert.IsNotNull(clock); Assert.IsNotNull(controller); Assert.IsNotNull(ui);
        }

        private static PlanetBody Planet(string id) =>
            Object.FindObjectsByType<PlanetBody>().First(p => p.Data.bodyId == id);

        private static IEnumerator WaitSeconds(float s)
        {
            float end = Time.realtimeSinceStartup + s;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        [UnityTest]
        public IEnumerator Pause_StopsTimeAndPlanets_ResumeContinues()
        {
            var earth = Planet("Earth");
            clock.Pause();
            yield return null;
            double days = clock.DaysSinceJ2000; Vector3 pos = earth.transform.position;
            for (int i = 0; i < 15; i++) yield return null;
            Assert.AreEqual(days, clock.DaysSinceJ2000, "waktu tidak boleh maju saat jeda");
            Assert.That(Vector3.Distance(pos, earth.transform.position), Is.LessThan(1e-5f), "Bumi tidak boleh bergerak saat jeda");

            clock.Resume();
            yield return WaitSeconds(0.3f);
            Assert.Greater(clock.DaysSinceJ2000, days);
            Assert.Greater(Vector3.Distance(pos, earth.transform.position), 1e-3f);
        }

        [UnityTest]
        public IEnumerator PauseButton_TogglesClock()
        {
            Assert.IsFalse(clock.IsPaused);
            ui.PauseButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(clock.IsPaused);
            ui.PauseButton.onClick.Invoke();
            yield return null;
            Assert.IsFalse(clock.IsPaused);
        }

        [UnityTest]
        public IEnumerator SpeedSlider_ChangesDaysPerSecond()
        {
            ui.SpeedSlider.value = 1f;
            yield return null;
            Assert.That(clock.DaysPerSecond, Is.EqualTo(clock.Settings.maxDaysPerSecond).Within(0.5f));
            ui.SpeedSlider.value = 0f;
            yield return null;
            Assert.That(clock.DaysPerSecond, Is.EqualTo(clock.Settings.minDaysPerSecond).Within(0.01f));
        }

        [UnityTest]
        public IEnumerator FocusEarth_ShowsDaySide_CenteredAndClose()
        {
            var earth = Planet("Earth");
            controller.FocusOn(earth);
            yield return WaitSeconds(2.0f);
            Assert.AreEqual(earth.transform, controller.Target);
            float dist = Vector3.Distance(cam.transform.position, earth.transform.position);
            Assert.That(dist, Is.InRange(earth.DisplayRadius * 2f, earth.DisplayRadius * 8f), "jarak fokus");
            var vp = cam.WorldToViewportPoint(earth.transform.position);
            // y sedikit di atas tengah (bingkai menghindari panel tombol bawah).
            Assert.That(vp.x, Is.InRange(0.4f, 0.6f)); Assert.That(vp.y, Is.InRange(0.45f, 0.7f)); Assert.Greater(vp.z, 0f);
            // Sisi siang: kamera berada di belahan yang menghadap Matahari.
            Vector3 toCam = (cam.transform.position - earth.transform.position).normalized;
            Vector3 toSun = (Vector3.zero - earth.transform.position).normalized;
            Assert.Greater(Vector3.Dot(toCam, toSun), 0.5f, "fokus harus menampilkan sisi siang");
        }

        [UnityTest]
        public IEnumerator Focus_FollowsMovingPlanet_AndStaysOnDaySide()
        {
            clock.SetDaysPerSecond(60f);
            var mars = Planet("Mars");
            controller.FocusOn(mars);
            yield return WaitSeconds(3.0f);
            var vp = cam.WorldToViewportPoint(mars.transform.position);
            Assert.That(vp.x, Is.InRange(0.35f, 0.65f)); Assert.That(vp.y, Is.InRange(0.4f, 0.75f));
            Vector3 toCam = (cam.transform.position - mars.transform.position).normalized;
            Vector3 toSun = (-mars.transform.position).normalized;
            Assert.Greater(Vector3.Dot(toCam, toSun), 0.5f);
        }

        [UnityTest]
        public IEnumerator Overview_ShowsAllPlanetsOnScreen()
        {
            controller.FocusOn(Planet("Saturn"));
            yield return WaitSeconds(1.0f);
            ui.OverviewButton.onClick.Invoke();
            yield return WaitSeconds(2.5f);
            Assert.IsNull(controller.Target);
            foreach (var p in Object.FindObjectsByType<PlanetBody>())
            {
                var vp = cam.WorldToViewportPoint(p.transform.position);
                Assert.Greater(vp.z, 0f, p.Data.bodyId);
                Assert.That(vp.x, Is.InRange(-0.05f, 1.05f), p.Data.bodyId);
            }
        }

        [UnityTest]
        public IEnumerator Tap_PicksPlanetUnderFinger()
        {
            controller.ShowOverview(); controller.SnapImmediately();
            clock.Pause();
            yield return null;
            var jupiter = Planet("Jupiter");
            Vector3 sp = cam.WorldToScreenPoint(jupiter.transform.position);
            Assert.AreEqual(jupiter.transform, controller.PickAt(new Vector2(sp.x, sp.y)), "ketuk tepat di Jupiter");
            var far = controller.PickAt(new Vector2(sp.x + Screen.height * 0.25f, sp.y + Screen.height * 0.25f));
            Assert.AreNotEqual(jupiter.transform, far, "ketukan jauh dari Jupiter tidak boleh memilih Jupiter");
        }

        [UnityTest]
        public IEnumerator TouchOverUI_IsDetected_NotOverEmptySpace()
        {
            yield return null;
            var rt = (RectTransform)ui.PauseButton.transform;
            Vector3 center = rt.TransformPoint(rt.rect.center);   // Canvas Screen Space Overlay: dunia = layar
            Assert.IsTrue(controller.IsOverUI(center), "tombol jeda harus terdeteksi sebagai UI");
            Assert.IsFalse(controller.IsOverUI(new Vector2(Screen.width * 0.5f, Screen.height * 0.55f)), "tengah layar bukan UI");
        }
    }
}
