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
    /// <summary>Uji Play Mode komet Halley: tanpa ekor hari ini, tombol lompat 2061, arah ekor, 3 tingkat grafis.</summary>
    public class CometPlayTests
    {
        private const string ScenePath = "Assets/Scenes/Orbitarium (testing).unity";
        private OrbitCameraController controller;
        private OrbitariumUI ui;
        private SimulationClock clock;
        private Camera cam;
        private PlanetBody halley;
        private CometTail tail;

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
            halley = Object.FindObjectsByType<PlanetBody>().First(p => p.Data.bodyId == "Halley");
            tail = halley.GetComponent<CometTail>();
        }

        private static IEnumerator WaitSeconds(float s)
        {
            float end = Time.realtimeSinceStartup + s;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        [UnityTest]
        public IEnumerator Today_NoTail_ButtonsShown()
        {
            Assert.IsNotNull(tail, "komponen ekor terpasang");
            clock.SetDate(System.DateTime.UtcNow);
            controller.FocusOn(halley);
            yield return WaitSeconds(1.2f);
            Assert.Greater(tail.DistanceAU, 30.0, "Halley sekarang jauh (±35 SA)");
            Assert.IsFalse(tail.IsVisible, "jauh dari Matahari → tidak ada koma/ekor");
            Assert.IsTrue(ui.CometJumpButton.gameObject.activeInHierarchy, "tombol komet muncul saat komet difokus");
            var vp = cam.WorldToViewportPoint(halley.transform.position);
            var area = Object.FindAnyObjectByType<OrbitariumInfoUI>().Area3DViewport;
            Assert.AreEqual(area.center.x, vp.x, 0.02f, "di ruang objek 3D"); Assert.That(vp.z, Is.GreaterThan(0f));

            controller.FocusOn(Object.FindObjectsByType<PlanetBody>().First(p => p.Data.bodyId == "Earth"));
            yield return null;
            Assert.IsFalse(ui.CometJumpButton.gameObject.activeInHierarchy, "tombol komet hilang saat fokus planet lain");
        }

        [UnityTest]
        public IEnumerator JumpTo2061_TailVisible_PointsAwayFromSun_DustLags()
        {
            controller.FocusOn(halley);
            yield return null;
            ui.CometJumpButton.onClick.Invoke();
            clock.Pause();
            yield return WaitSeconds(1.5f);
            Assert.AreEqual(2061, clock.CurrentDateUtc.Year);
            Assert.Less(tail.DistanceAU, 1.5, "dekat Matahari");
            Assert.IsTrue(tail.IsVisible);
            Assert.Greater(tail.TailActivity, 0.9f);

            Vector3 pos = halley.transform.position;
            Vector3 fromSun = pos.normalized;   // Matahari di titik asal
            Assert.Greater(Vector3.Dot(tail.IonDirection, fromSun), 0.98f, "ekor ion lurus menjauhi Matahari");
            Vector3 dust = (tail.DustTipWorld - pos).normalized;
            Assert.Greater(Vector3.Dot(dust, fromSun), 0.8f, "ekor debu juga menjauhi Matahari");
            Assert.Less(Vector3.Dot(dust, tail.VelocityDirection), Vector3.Dot(fromSun, tail.VelocityDirection) - 0.05f,
                "ekor debu melengkung tertinggal dari arah gerak");

            // Ekor terlihat di layar: ujungnya masuk layar dan panjangnya jelas.
            Vector3 head = cam.WorldToScreenPoint(pos);
            Vector3 tip = cam.WorldToScreenPoint(pos + tail.IonDirection * tail.IonLength);
            Assert.Greater(tip.z, 0f);
            float px = Vector2.Distance(head, tip) * 1080f / Screen.height;
            Debug.Log($"[Test] Ekor ion {tail.IonLength:F1} unit = {px:F0} px (1080p), r = {tail.DistanceAU:F2} SA");
            Assert.Greater(px, 150f, "ekor mudah terlihat saat komet difokus");
        }

        [UnityTest]
        public IEnumerator Outbound_TailLeadsTheComet()
        {
            controller.FocusOn(halley);
            yield return null;
            ui.CometJumpButton.onClick.Invoke();
            double peri = OrbitariumUI.NextPerihelionDays(halley.Data, KeplerOrbit.DaysSinceJ2000(System.DateTime.UtcNow));
            clock.SetDaysSinceJ2000(peri + 45);   // menjauhi Matahari
            clock.Pause();
            yield return WaitSeconds(0.5f);
            Assert.Greater(Vector3.Dot(tail.IonDirection, tail.VelocityDirection), 0.3f, "saat menjauh, ekor berada DI DEPAN komet");
        }

        [UnityTest]
        public IEnumerator TodayButton_ReturnsAndHidesTail()
        {
            controller.FocusOn(halley);
            yield return null;
            ui.CometJumpButton.onClick.Invoke();
            yield return WaitSeconds(0.5f);
            Assert.IsTrue(tail.IsVisible);
            ui.CometNowButton.onClick.Invoke();
            yield return WaitSeconds(0.5f);
            Assert.AreEqual(System.DateTime.UtcNow.Year, clock.CurrentDateUtc.Year);
            Assert.IsFalse(tail.IsVisible);
        }

        [UnityTest]
        public IEnumerator Tail_RendersInAllGraphicsTiers()
        {
            var gm = Object.FindAnyObjectByType<GraphicsTierManager>();
            var before = gm.Tier;
            controller.FocusOn(halley);
            yield return null;
            ui.CometJumpButton.onClick.Invoke();
            clock.Pause();
            var renderers = halley.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.Contains("Tail") || r.name == "Coma").ToArray();
            Assert.AreEqual(3, renderers.Length, "ekor ion + ekor debu + koma");
            foreach (var t in new[] { GraphicsTier.Low, GraphicsTier.Medium, GraphicsTier.High })
            {
                gm.SetTier(t);
                yield return WaitSeconds(0.3f);
                foreach (var r in renderers)
                {
                    Assert.IsTrue(r.enabled, r.name + " aktif di " + t);
                    Assert.IsTrue(r.sharedMaterial.shader.isSupported, r.name + " shader didukung");
                }
            }
            gm.SetTier(before);
            PlayerPrefs.DeleteKey("Orbitarium.GraphicsTier");
        }
    }
}
