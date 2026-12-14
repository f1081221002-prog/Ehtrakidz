using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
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
        private OrbitariumView view;
        private OrbitariumInfoUI info;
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
            view = Object.FindAnyObjectByType<OrbitariumView>();
            info = Object.FindAnyObjectByType<OrbitariumInfoUI>();
            cam = controller.GetComponent<Camera>();
            Assert.IsNotNull(clock); Assert.IsNotNull(controller); Assert.IsNotNull(view); Assert.IsNotNull(info);
        }

        private static PlanetBody Planet(string id) =>
            Object.FindObjectsByType<PlanetBody>().First(p => p.Data.bodyId == id);

        /// <summary>Objek harus berada di tengah ruang kosong di samping panel informasi.</summary>
        private void AssertInInfoArea(Vector3 viewport)
        {
            var center = info.Area3DViewport.center;
            Assert.AreEqual(center.x, viewport.x, 0.02f, "x di ruang objek 3D");
            Assert.AreEqual(center.y, viewport.y, 0.02f, "y di ruang objek 3D");
            Assert.Greater(viewport.z, 0f);
        }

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

        /// <summary>Kecepatan normal: Bumi berputar sekali dalam 225 detik; tidak ada planet yang membuat mual di tombol mana pun.</summary>
        [UnityTest]
        public IEnumerator NormalSpeed_EarthTurnsOnceIn225Seconds()
        {
            var earth = Planet("Earth");
            yield return new WaitForSeconds(1f);   // lewati frame awal yang tersendat saat scene baru dimuat
            var clouds = earth.GetComponent<PlanetCloudLayer>();
            float drift = clouds.Drift;
            double turns = earth.SpinTurns, days = clock.DaysSinceJ2000;
            float start = Time.time;
            yield return new WaitForSeconds(6f);
            float seconds = Time.time - start;
            Assert.AreEqual(225.0, seconds / (earth.SpinTurns - turns), 4, "detik per putaran Bumi");
            Assert.AreEqual(225.0, seconds / (clock.DaysSinceJ2000 - days), 4, "detik per hari simulasi");
            Assert.Less(Mathf.Abs(clouds.Drift - drift) / 360f, (earth.SpinTurns - turns) * 0.1, "awan tidak boleh melaju sendiri");
            foreach (var button in Object.FindAnyObjectByType<TimeControls>().Buttons)
                foreach (var p in Object.FindObjectsByType<PlanetBody>())
                    Assert.Less(clock.Settings.VisualSpinRate(button.DaysPerSecond * 24.0 / Mathf.Abs(p.Data.siderealRotationHours), out _), 0.1,
                        p.Data.bodyId + " di " + button.name);
        }

        /// <summary>Seperti Google Earth: titik permukaan yang disentuh bergerak searah jari.</summary>
        [UnityTest]
        public IEnumerator Drag_SurfaceFollowsFinger()
        {
            clock.Pause();
            var earth = Planet("Earth");
            controller.FocusOn(earth);
            yield return null;
            foreach (var drag in new[] { new Vector2(0, 40), new Vector2(0, -40), new Vector2(40, 0), new Vector2(-40, 0) })
            {
                controller.FocusOn(earth);
                controller.SnapImmediately();
                Vector3 center = earth.transform.position;
                Vector3 touched = center + (cam.transform.position - center).normalized * earth.DisplayRadius;
                Vector2 before = cam.WorldToScreenPoint(touched);
                controller.Rotate(drag);
                controller.SnapImmediately();
                Vector2 moved = (Vector2)cam.WorldToScreenPoint(touched) - before;
                Assert.Greater(Vector2.Dot(moved, drag) / drag.sqrMagnitude, 0.6f, $"usap {drag} → permukaan bergerak {moved}");
                Assert.Less(Vector2.Angle(moved, drag), 15f, $"usap {drag} → permukaan bergerak {moved}");
            }
        }

        /// <summary>Arah kamera dilihat dari Bumi.</summary>
        private Vector3 Side(PlanetBody body) => (cam.transform.position - body.transform.position).normalized;

        [UnityTest]
        public IEnumerator Swipe_RespondsQuickly_GlidesAndStops([Values(1f, 0.45f)] float zoom)
        {
            clock.Pause();
            var earth = Planet("Earth");
            controller.FocusOn(earth);
            view.SetInfoHidden(true);
            yield return WaitSeconds(1.5f);
            controller.Zoom(zoom);
            yield return WaitSeconds(1f);

            // Editor yang tidak aktif di depan mengabaikan input perangkat; izinkan selama tes ini saja.
            var background = InputSystem.settings.backgroundBehavior;
            var editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var screen = InputSystem.AddDevice<Touchscreen>();
            try
            {
                // Usap sejauh 25% lebar layar selama 0,25 detik, lalu angkat jari.
                Vector2 from = new Vector2(Screen.width * 0.4f, Screen.height * 0.5f), pos = from;
                Vector3 start = Side(earth);
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Began, position = from });
                yield return null;
                yield return null;
                Assert.AreEqual(1, UnityEngine.InputSystem.EnhancedTouch.Touch.activeTouches.Count, "sentuhan terbaca");
                Assert.IsFalse(controller.IsOverUI(from), "titik usap tidak di atas UI");
                float begin = Time.realtimeSinceStartup, t = 0f;
                while (t < 1f)
                {
                    t = Mathf.Min(1f, (Time.realtimeSinceStartup - begin) / 0.25f);
                    Vector2 next = from + new Vector2(Screen.width * 0.25f * t, 0f);
                    InputSystem.QueueStateEvent(screen, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Moved, position = next, delta = next - pos });
                    pos = next;
                    yield return null;
                }
                float during = Vector3.Angle(start, Side(earth));
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = pos });
                yield return WaitSeconds(2.5f);
                Vector3 rest = Side(earth);
                float total = Vector3.Angle(start, rest);
                yield return WaitSeconds(0.5f);
                Debug.Log($"[Usapan] zoom {zoom}: saat diusap {during:0.0}°, setelah meluncur {total:0.0}°");
                Assert.Greater(during, zoom < 1f ? 40f : 70f, "langsung mengikuti jari");
                Assert.Greater(total, during + 10f, "meluncur setelah jari diangkat");
                Assert.Less(Vector3.Angle(rest, Side(earth)), 0.2f, "luncuran berhenti");
                Assert.AreSame(earth.transform, controller.Target);
            }
            finally
            {
                InputSystem.RemoveDevice(screen);
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
            }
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
            AssertInInfoArea(vp);
            // Sisi siang: kamera berada di belahan yang menghadap Matahari.
            Vector3 toCam = (cam.transform.position - earth.transform.position).normalized;
            Vector3 toSun = (Vector3.zero - earth.transform.position).normalized;
            Assert.Greater(Vector3.Dot(toCam, toSun), 0.5f, "fokus harus menampilkan sisi siang");
        }

        [UnityTest]
        public IEnumerator Focus_FollowsMovingPlanet_AndStaysLit()
        {
            clock.SetDaysPerSecond(60f);
            var mars = Planet("Mars");
            controller.FocusOn(mars);
            yield return WaitSeconds(3.0f);
            var vp = cam.WorldToViewportPoint(mars.transform.position);
            AssertInInfoArea(vp);
            Vector3 toCam = (cam.transform.position - mars.transform.position).normalized;
            Vector3 toLight = (Object.FindAnyObjectByType<SunBody>().LightPosition - mars.transform.position).normalized;
            Assert.Greater(Vector3.Dot(toCam, toLight), 0.5f);
        }

        /// <summary>Kamera yang dibiarkan harus diam terhadap ruang, jadi permukaan terlihat berputar; cahayanya tidak menyapu/berkedip.</summary>
        [UnityTest]
        public IEnumerator LockedCamera_StaysStill_WhileBodyRotates([Values("Earth", "Mercury", "Jupiter")] string id, [Values(10f, 365f)] float speed)
        {
            var body = Planet(id);
            var sun = Object.FindAnyObjectByType<SunBody>();
            controller.FocusOn(body);
            yield return WaitSeconds(2f);
            clock.SetDaysPerSecond(speed);
            yield return null; yield return null;
            Vector3 Light() => (sun.LightPosition - body.transform.position).normalized;
            Vector3 side = Side(body), light = Light();
            // Titik permukaan yang menghadap kamera: sudut putarnya dilihat dari kamera.
            Quaternion seen = Quaternion.Inverse(cam.transform.rotation) * body.SpinRoot.rotation;
            float begin = Time.realtimeSinceStartup, turned = 0f, worstLight = 0f, worstSide = 0f;
            while (Time.realtimeSinceStartup < begin + 3f)
            {
                yield return null;
                var now = Quaternion.Inverse(cam.transform.rotation) * body.SpinRoot.rotation;
                turned = Quaternion.Angle(seen, now);   // < 180° selama 3 detik
                worstSide = Mathf.Max(worstSide, Vector3.Angle(side, Side(body)));
                worstLight = Mathf.Max(worstLight, Vector3.Angle(light, Light()));
            }
            float perSecond = turned / (Time.realtimeSinceStartup - begin);
            double expected = 360.0 * clock.Settings.VisualSpinRate(speed * 24.0 / Mathf.Abs(body.Data.siderealRotationHours), out _);
            Debug.Log($"[Kunci] {id} {speed} hari/dtk: putaran terlihat {perSecond:0.00} derajat/dtk (seharusnya {expected:0.00}), kamera bergeser {worstSide:0.000}, cahaya {worstLight:0.0}");
            Assert.Less(worstSide, 0.1f, "kamera diam");
            Assert.AreEqual(expected, perSecond, expected * 0.1, "putaran terlihat penuh");
            Assert.Less(worstLight, 1f, "cahaya tidak menyapu");
        }

        [UnityTest]
        public IEnumerator NormalSpeed_LightComesFromRealSun()
        {
            controller.FocusOn(Planet("Earth"));
            yield return WaitSeconds(1f);
            var sun = Object.FindAnyObjectByType<SunBody>();
            Assert.Less(Vector3.Distance(sun.LightPosition, sun.transform.position), 1e-3f);
            clock.SetDaysPerSecond(365f);
            yield return WaitSeconds(0.4f);
            Assert.Greater(Vector3.Distance(sun.LightPosition, sun.transform.position), 1f, "ditahan saat waktu cepat");
            controller.ShowOverview();
            yield return null; yield return null;
            Assert.Less(Vector3.Distance(sun.LightPosition, sun.transform.position), 1e-3f, "keseluruhan: arah asli");
        }

        [UnityTest]
        public IEnumerator Overview_ShowsAllPlanetsOnScreen()
        {
            controller.FocusOn(Planet("Saturn"));
            yield return WaitSeconds(1.0f);
            view.BackButton.onClick.Invoke();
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
            var rt = (RectTransform)Object.FindAnyObjectByType<TimeControls>().Buttons[0].transform;
            Vector3 center = rt.TransformPoint(rt.rect.center);   // Canvas Screen Space Overlay: dunia = layar
            Assert.IsTrue(controller.IsOverUI(center), "tombol henti waktu harus terdeteksi sebagai UI");
            Assert.IsFalse(controller.IsOverUI(new Vector2(Screen.width * 0.5f, Screen.height * 0.55f)), "tengah layar bukan UI");
        }
    }
}
