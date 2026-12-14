#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Ethrakidz.Orbitarium.Tests
{
    /// <summary>Perpindahan tampilan: Panel Seleksi, informasi, tombol mata, tombol Kembali, dan tombol waktu.</summary>
    public class OrbitariumViewPlayTests
    {
        private const string ScenePath = "Assets/Scenes/Orbitarium (testing).unity";
        private OrbitariumView view;
        private OrbitariumInfoUI info;
        private BodySelectorPanel selector;
        private TimeControls time;
        private SimulationClock clock;
        private OrbitCameraController controller;
        private Camera cam;
        private GameObject selectorPanel, infoPanel, eye;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            for (int i = 0; i < 5; i++) yield return null;
            view = Object.FindAnyObjectByType<OrbitariumView>();
            info = Object.FindAnyObjectByType<OrbitariumInfoUI>();
            selector = Object.FindAnyObjectByType<BodySelectorPanel>();
            time = Object.FindAnyObjectByType<TimeControls>();
            clock = Object.FindAnyObjectByType<SimulationClock>();
            controller = Object.FindAnyObjectByType<OrbitCameraController>();
            cam = controller.GetComponent<Camera>();
            selectorPanel = Named("Panel Seleksi Tata Surya");
            infoPanel = Named("Informasi panel");
            eye = view.EyeButton.gameObject;
        }

        private static GameObject Named(string name) =>
            Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include).First(t => t.name == name).gameObject;

        private static Rect ScreenRect(Component c)
        {
            var corners = new Vector3[4];
            ((RectTransform)c.transform).GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        private static bool Tap(Component target)
        {
            Canvas.ForceUpdateCanvases();
            var data = new PointerEventData(EventSystem.current) { position = ScreenRect(target).center };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            if (hits.Count == 0) return false;
            var handler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);
            return handler != null && handler.transform.IsChildOf(target.transform)
                && ExecuteEvents.Execute(handler, data, ExecuteEvents.pointerClickHandler);
        }

        private IEnumerator Settle()
        {
            yield return null;
            while (view.IsMoving || selector.IsSliding) yield return null;
            yield return null;
        }

        private BodySelectorItem Item(string id) => selector.Items.First(i => i.Body.bodyId == id);

        [UnityTest]
        public IEnumerator Start_ShowsOverviewWithSelector()
        {
            Assert.IsFalse(view.IsBodyOpen);
            Assert.IsNull(controller.Target);
            Assert.IsTrue(selectorPanel.activeInHierarchy);
            Assert.IsFalse(infoPanel.activeInHierarchy);
            Assert.IsFalse(eye.activeInHierarchy);
            Assert.IsFalse(view.BackButton.gameObject.activeInHierarchy);
            Assert.AreEqual(1, Object.FindObjectsByType<EventSystem>().Length);
            Assert.AreEqual(1, Object.FindObjectsByType<Camera>().Length, "Canvas tidak boleh membawa kamera sendiri");
            CollectionAssert.AreEqual(info.Bodies.Select(b => b.bodyId), selector.Items.Select(i => i.Body.bodyId));
            foreach (var item in selector.Items)
            {
                Assert.IsNotNull(item.Portrait.sprite, item.Body.bodyId);
                Assert.AreEqual(item.Body.title, item.NameText.text);
                item.NameText.ForceMeshUpdate();
                Assert.LessOrEqual(item.NameText.textBounds.size.x, item.NameText.rectTransform.rect.width, item.Body.title);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator EveryItem_OpensItsBody_AndBackReturns()
        {
            foreach (var body in info.Bodies)
            {
                var item = Item(body.bodyId);
                while (!Tap(item))   // belum terlihat: geser dulu dengan tombol kanan
                {
                    var right = Object.FindObjectsByType<UnityEngine.UI.Button>().First(b => b.name == "Tombol Geser Kanan");
                    Assert.IsTrue(right.interactable, body.bodyId + " tidak terjangkau");
                    Assert.IsTrue(Tap(right));
                    yield return Settle();
                }
                yield return Settle();
                Assert.AreEqual(body.bodyId, info.Current.bodyId);
                Assert.IsTrue(infoPanel.activeInHierarchy);
                Assert.IsTrue(eye.activeInHierarchy);
                Assert.IsFalse(selectorPanel.activeInHierarchy);
                Assert.AreEqual(body.bodyId == "Sun" ? "Sun" : body.bodyId,
                    controller.TargetPlanet != null ? controller.TargetPlanet.Data.bodyId : controller.Target.name);

                Assert.IsTrue(Tap(view.BackButton), "Kembali");
                yield return Settle();
                Assert.IsNull(controller.Target);
                Assert.IsTrue(selectorPanel.activeInHierarchy);
                Assert.IsFalse(infoPanel.activeInHierarchy);
            }
        }

        [UnityTest]
        public IEnumerator TimeButtons_MakeRoomForEyeButton()
        {
            var last = time.Buttons.Last();
            float eyeX = ((RectTransform)eye.transform).anchoredPosition.x;
            float overview = ScreenRect(last).center.x;
            Assert.IsTrue(Tap(Item("Earth")));
            var positions = new List<float>();
            yield return null;
            while (view.IsMoving) { positions.Add(ScreenRect(last).center.x); yield return null; }
            yield return null;
            float opened = ScreenRect(last).center.x;
            Assert.AreEqual(overview, ScreenRect(eye.transform).center.x, 1f, "di awal tombol laju menempati tempat tombol mata");
            Assert.Less(opened, overview - 10f);
            Assert.Greater(positions.Count(x => x < overview - 1f && x > opened + 1f), 2, "bergeser halus, tidak melompat");

            Assert.IsTrue(Tap(view.BackButton));
            yield return Settle();
            Assert.AreEqual(overview, ScreenRect(last).center.x, 1f);
            Assert.Greater(eyeX, 0f);
        }

        [UnityTest]
        public IEnumerator BackButton_AppearsAndDisappearsInstantly()
        {
            var back = (RectTransform)view.BackButton.transform;
            Assert.IsTrue(Tap(Item("Earth")));
            yield return null; yield return null;
            Assert.IsTrue(view.IsMoving, "panel lain masih beranimasi");
            Assert.IsTrue(back.gameObject.activeInHierarchy);
            Assert.AreEqual(1f, back.GetComponentInParent<CanvasGroup>().alpha);
            float x = ScreenRect(back).center.x;
            yield return Settle();
            Assert.AreEqual(x, ScreenRect(back).center.x, 0.01f, "tidak bergeser");

            Assert.IsTrue(Tap(view.BackButton));
            yield return null; yield return null;
            Assert.IsTrue(view.IsMoving, "panel lain masih beranimasi");
            Assert.IsFalse(back.gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator EyeButton_HidesAndShowsInfo_AndCentersBody()
        {
            Assert.IsTrue(Tap(Item("Saturn")));
            yield return new WaitForSecondsRealtime(2f);
            var saturn = controller.Target;
            var area = info.Area3DViewport;
            Vector3 vp = cam.WorldToViewportPoint(saturn.position);
            Assert.AreEqual(area.center.x, vp.x, 0.02f);
            Assert.AreEqual(area.center.y, vp.y, 0.02f);

            Assert.IsTrue(Tap(view.EyeButton));
            yield return new WaitForSecondsRealtime(2f);
            Assert.IsFalse(infoPanel.activeInHierarchy);
            Assert.IsTrue(eye.activeInHierarchy);
            Assert.AreEqual(saturn, controller.Target, "kamera tetap di objek yang sama");
            vp = cam.WorldToViewportPoint(saturn.position);
            Assert.AreEqual(0.5f, vp.x, 0.02f);
            Assert.AreEqual(0.5f, vp.y, 0.02f);

            Assert.IsTrue(Tap(view.EyeButton));
            yield return Settle();
            Assert.IsTrue(infoPanel.activeInHierarchy);
        }

        /// <summary>Objek 3D tidak boleh menimpa panel informasi, nama, dan deskripsinya selama berpindah.</summary>
        [UnityTest]
        public IEnumerator EyeButton_BodyNeverOverlapsVisibleTexts([Values("Earth", "Saturn", "Jupiter")] string id)
        {
            Assert.IsTrue(Tap(Item(id)));
            yield return new WaitForSecondsRealtime(2.5f);
            var group = infoPanel.GetComponent<CanvasGroup>();
            var texts = infoPanel.GetComponentsInChildren<TMPro.TMP_Text>().Where(t => t.isActiveAndEnabled).ToArray();
            Assert.IsTrue(texts.Any(t => t.name == "planet_title") && texts.Any(t => t.name == "planet_desc"));
            var planet = controller.TargetPlanet;

            float Covered()   // teks terdalam yang tertimpa planet (dan cincinnya), dalam piksel
            {
                Vector3 center = cam.WorldToScreenPoint(planet.transform.position);
                float radius = planet.DisplayRadius * Mathf.Max(1f, planet.BrightRingOuterRadii) / Vector3.Distance(cam.transform.position, planet.transform.position)
                    * Screen.height * 0.5f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                float worst = 0f;
                foreach (var t in texts)
                {
                    var b = t.textBounds;
                    Vector2 min = t.transform.TransformPoint(b.min), max = t.transform.TransformPoint(b.max);
                    var nearest = new Vector2(Mathf.Clamp(center.x, min.x, max.x), Mathf.Clamp(center.y, min.y, max.y));
                    worst = Mathf.Max(worst, radius - Vector2.Distance(center, nearest));
                }
                return worst;
            }

            float rest = Covered();
            foreach (bool hide in new[] { true, false })
            {
                Assert.IsTrue(Tap(view.EyeButton));
                float begin = Time.realtimeSinceStartup, gone = -1f, worst = 0f, alphaAtWorst = 0f;
                var path = new List<Vector2>();   // (waktu, x di layar) tiap frame
                while (Time.realtimeSinceStartup < begin + 1.5f)
                {
                    yield return new WaitForEndOfFrame();
                    path.Add(new Vector2(Time.unscaledTime, cam.WorldToViewportPoint(planet.transform.position).x));
                    float alpha = infoPanel.activeInHierarchy ? group.alpha : 0f;
                    if (alpha <= 0f && gone < 0f) gone = Time.realtimeSinceStartup - begin;
                    if (alpha > 0.05f && Covered() - rest > worst) { worst = Covered() - rest; alphaAtWorst = alpha; }
                }
                Debug.Log($"[Mata] {id} {(hide ? "sembunyi" : "tampil")}: tertimpa {worst:0.0} px (alpha {alphaAtWorst:0.00}), awal {rest:0.0} px, di akhir {Covered():0.0} px, hilang {gone:0.00} dtk, layar {Screen.width}x{Screen.height}");
                // Halus: berangkat dan berhenti pelan, tidak mundur, tidak melompat.
                float total = path[^1].x - path[0].x, way = path[^1].y - path[0].y, peak = 0f, first = 0f, slowest = 0f, arrived = 0f;
                for (int i = 1; i < path.Count; i++)
                {
                    float dt = path[i].x - path[i - 1].x, speed = (path[i].y - path[i - 1].y) / way / dt;
                    if (i == 2) first = speed;
                    peak = Mathf.Max(peak, speed);
                    slowest = Mathf.Max(slowest, dt);
                    Assert.Greater(speed, -0.02f, "tidak boleh mundur");
                    if (arrived == 0f && (path[i].y - path[0].y) / way > 0.95f) arrived = path[i].x - path[0].x;
                }
                Debug.Log($"[Mata] {id} gerak: laju awal {first / peak:0.00} dari puncak, 95% sampai {arrived:0.00} dtk, frame terlama {slowest * 1000f:0} md, {path.Count / total:0} fps");
                Assert.Less(first / peak, 0.25f, "berangkat pelan");
                if (hide) Assert.Less(gone, arrived, "panel sudah bersih sebelum objek sampai di tengah");
                Assert.Less(worst, Screen.height * 0.01f, hide ? "saat disembunyikan" : "saat ditampilkan");
            }
        }

        /// <summary>Nama objek yang benar-benar digambar (tanpa satelit dan bagian-bagiannya dirinci).</summary>
        private static string[] Drawn() => Object.FindObjectsByType<MeshRenderer>()
            .Where(r => r.enabled && !r.forceRenderingOff)
            .Select(r => r.GetComponentInParent<SatelliteBody>() is SatelliteBody s ? s.Data.satelliteId
                : r.GetComponentInParent<PlanetBody>() is PlanetBody p ? p.Data.bodyId
                : r.GetComponentInParent<SunBody>() != null ? "Sun" : r.name)
            .Distinct().OrderBy(n => n).ToArray();

        [UnityTest]
        public IEnumerator InfoPanel_ShowsOnlyTheSelectedBody()
        {
            int everything = Drawn().Length;
            Assert.Greater(everything, 20, "tampilan awal: semua benda dan orbit");
            foreach (var body in info.Bodies)
            {
                info.ShowBody(body.bodyId);
                yield return Settle();
                var expected = body.bodyId == "Ceres" ? new[] { "AsteroidBelt", "Ceres" } : new[] { body.bodyId };
                CollectionAssert.AreEqual(expected, Drawn(), body.bodyId);
            }
            controller.FocusOnSatellite("Titan");
            yield return Settle();
            CollectionAssert.AreEqual(new[] { "Titan" }, Drawn());
            Assert.IsFalse(controller.CanPick, "objek tersembunyi tidak boleh terpilih");

            Assert.IsTrue(Tap(view.EyeButton));
            yield return Settle();
            CollectionAssert.Contains(Drawn(), "Orbit_Saturn", "panel disembunyikan: sekitarnya tampil lagi");
            Assert.IsTrue(controller.CanPick);
            Assert.IsTrue(Tap(view.EyeButton));
            yield return Settle();
            CollectionAssert.AreEqual(new[] { "Titan" }, Drawn());

            Assert.IsTrue(Tap(view.BackButton));
            yield return new WaitForSecondsRealtime(3f);
            Assert.AreEqual(everything, Drawn().Length, "kembali: semua tampil lagi");
        }

        [UnityTest]
        public IEnumerator FocusFrom3D_OpensInfo_ForPlanetSatelliteAndSun()
        {
            controller.FocusOnBody("Mars");
            yield return Settle();
            Assert.AreEqual("Mars", info.Current.bodyId);
            Assert.AreEqual(OrbitariumInfoUI.Tab.Information, info.CurrentTab);

            controller.FocusOnSatellite("Titan");
            yield return Settle();
            Assert.AreEqual("Saturn", info.Current.bodyId);
            Assert.AreEqual(OrbitariumInfoUI.Tab.Satellites, info.CurrentTab);
            Assert.AreEqual("Titan", info.SelectedSatelliteId);
            StringAssert.Contains("Titan", controller.CurrentFocus.FocusTitle, "kamera tidak boleh ditarik ke planet induk");

            info.ShowTab(OrbitariumInfoUI.Tab.Information);
            Assert.AreEqual("Saturn", controller.TargetPlanet.Data.bodyId, "keluar dari daftar satelit: kembali ke induk");

            controller.FocusOnSun();
            yield return Settle();
            Assert.AreEqual("Sun", info.Current.bodyId);

            info.Step(1);
            Assert.AreEqual("Mercury", controller.TargetPlanet.Data.bodyId, "tombol Next menggerakkan kamera");
        }

        [UnityTest]
        public IEnumerator TimeButtons_ControlClock_AndLookSelected()
        {
            Assert.AreEqual("normal_waktu", time.Selected.name, "awal: waktu normal");
            foreach (var pressed in time.Buttons)
            {
                Assert.IsTrue(Tap(pressed), pressed.name);
                yield return null;
                Assert.AreEqual(pressed.DaysPerSecond <= 0f, clock.IsPaused, pressed.name);
                if (!clock.IsPaused) Assert.AreEqual(pressed.DaysPerSecond, clock.DaysPerSecond, 0.01f);
                foreach (var b in time.Buttons)
                {
                    var image = b.GetComponent<UnityEngine.UI.Image>();
                    Assert.AreEqual(b == pressed, b.IsSelected);
                    Assert.AreEqual(b == pressed ? 1f : 0.6f, image.color.a, 0.001f);
                    Assert.AreEqual(b != pressed, image.material.shader.name.Contains("Grayscale"), b.name + " abu-abu");
                }
            }
        }

        [UnityTest]
        public IEnumerator Selector_SlidesWithButtons_AndStopsAtEnds()
        {
            var buttons = Object.FindObjectsByType<UnityEngine.UI.Button>();
            var left = buttons.First(b => b.name == "Tombol Geser Kiri");
            var right = buttons.First(b => b.name == "Tombol Geser Kanan");
            Assert.IsFalse(left.interactable);
            Assert.AreEqual(0f, selector.Offset, 0.5f);
            Assert.IsTrue(Tap(right));
            yield return Settle();
            Assert.AreEqual(selector.MaxOffset, selector.Offset, 1f, "sekali klik: Mars sampai Komet Halley");
            Assert.IsFalse(right.interactable);
            Assert.IsTrue(Tap(left));
            yield return Settle();
            Assert.AreEqual(0f, selector.Offset, 0.5f);
        }

        [UnityTest]
        public IEnumerator Bodies_FitBetweenArrows()
        {
            foreach (var id in new[] { "Sun", "Jupiter", "Saturn" })
            {
                info.ShowBody(id);
                yield return Settle();
                controller.SnapImmediately();
                yield return null;
                float extent = id == "Sun" ? clock.Settings.sunDisplayRadius
                    : controller.TargetPlanet.DisplayRadius * Mathf.Max(1f, controller.CurrentFocus.BrightRingOuterRadii);
                float width = extent / (Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * controller.Distance) * Screen.height;
                Assert.LessOrEqual(width, info.Area3DViewport.width * Screen.width, id + " menutupi tombol");
            }
        }
    }
}
#endif
