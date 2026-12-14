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
    /// Uji Play Mode tingkat grafis (manual): Low/Medium/High menerapkan aset URP, mipmap limit, target FPS, isi scene,
    /// LOD, tekstur Bumi 4K hanya di High, jumlah asteroid per tingkat, dan menu grafis. PlayerPrefs dipulihkan sesudahnya.
    /// </summary>
    public class GraphicsTierPlayTests
    {
        private const string ScenePath = "Assets/Scenes/Orbitarium (testing).unity";

        private GraphicsTierManager manager;
        private OrbitariumPipelineSwitcher switcher;
        private TierContentApplier applier;
        private OrbitariumUI ui;
        private int savedTier; private bool hadTier;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            hadTier = PlayerPrefs.HasKey(GraphicsTierManager.PrefTier); savedTier = PlayerPrefs.GetInt(GraphicsTierManager.PrefTier);
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("Hanya di Editor");
#endif
            for (int i = 0; i < 5; i++) yield return null;
            manager = Object.FindAnyObjectByType<GraphicsTierManager>();
            switcher = Object.FindAnyObjectByType<OrbitariumPipelineSwitcher>();
            applier = Object.FindAnyObjectByType<TierContentApplier>();
            ui = Object.FindAnyObjectByType<OrbitariumUI>();
            Assert.IsNotNull(manager); Assert.IsNotNull(switcher); Assert.IsNotNull(applier); Assert.IsNotNull(ui);
        }

        [TearDown]
        public void RestorePrefs()
        {
            if (hadTier) PlayerPrefs.SetInt(GraphicsTierManager.PrefTier, savedTier); else PlayerPrefs.DeleteKey(GraphicsTierManager.PrefTier);
            PlayerPrefs.Save();
        }

        /// <summary>Cari objek HANYA di scene aktif (termasuk yang nonaktif). Path tanpa "Orbitarium/".</summary>
        private static GameObject InScene(string pathUnderRoot)
        {
            var root = SceneManager.GetActiveScene().GetRootGameObjects().First(g => g.name == "Orbitarium");
            var t = root.transform.Find(pathUnderRoot);
            Assert.IsNotNull(t, pathUnderRoot);
            return t.gameObject;
        }

        private static PlanetBody Planet(string id) => Object.FindObjectsByType<PlanetBody>().First(p => p.Data.bodyId == id);

        [UnityTest]
        public IEnumerator DefaultTier_IsHigh_WhenNothingSaved()
        {
            PlayerPrefs.DeleteKey(GraphicsTierManager.PrefTier);
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            for (int i = 0; i < 5; i++) yield return null;
            Assert.AreEqual(GraphicsTier.High, Object.FindAnyObjectByType<GraphicsTierManager>().Tier);
            Assert.AreEqual("Orbitarium_URP_High", QualitySettings.renderPipeline.name);
        }

        [UnityTest]
        public IEnumerator Low_AppliesCheapSettingsAndHidesOptionalContent()
        {
            manager.SetTier(GraphicsTier.Low);
            yield return null; yield return null;
            Assert.AreEqual("Orbitarium_URP_Low", QualitySettings.renderPipeline.name);
            Assert.AreEqual(1, QualitySettings.globalTextureMipmapLimit, "tekstur 2K dipakai sebagai 1K");
            Assert.AreEqual(30, Application.targetFrameRate);
            Assert.IsFalse(Camera.main.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing, "bloom mati");
            Assert.IsFalse(InScene("Planets/Earth/Tilt/Body/Clouds").activeInHierarchy, "awan nonaktif");
            Assert.IsFalse(InScene("Planets/Earth/Tilt/Body/Atmosphere").activeInHierarchy, "atmosfer nonaktif");
            Assert.IsFalse(InScene("Planets/Saturn/Moons/Titan/Body/Atmosphere").activeInHierarchy, "atmosfer Titan nonaktif");
            StringAssert.EndsWith("_Low", InScene("Planets/Jupiter/Tilt/Ring").GetComponent<MeshFilter>().sharedMesh.name);
            Assert.IsFalse(applier.EarthHighResLoaded);
            StringAssert.EndsWith("64x32", InScene("Planets/Earth/Tilt/Body").GetComponent<MeshFilter>().sharedMesh.name, "bola low-poly di Low");
            StringAssert.EndsWith("64x32", InScene("Sun/Tilt/Body").GetComponent<MeshFilter>().sharedMesh.name);
        }

        [UnityTest]
        public IEnumerator Medium_RestoresContent_NoHighRes()
        {
            manager.SetTier(GraphicsTier.Low);
            yield return null;
            manager.SetTier(GraphicsTier.Medium);
            var controller = Object.FindAnyObjectByType<OrbitCameraController>();
            controller.FocusOn(Planet("Earth"));
            controller.SnapImmediately();
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual("Orbitarium_URP_Medium", QualitySettings.renderPipeline.name);
            Assert.AreEqual(0, QualitySettings.globalTextureMipmapLimit);
            Assert.AreEqual(60, Application.targetFrameRate);
            Assert.IsTrue(InScene("Planets/Earth/Tilt/Body/Clouds").activeInHierarchy);
            Assert.IsTrue(InScene("Planets/Earth/Tilt/Body/Atmosphere").activeInHierarchy);
            Assert.IsFalse(applier.EarthHighResLoaded);
            StringAssert.EndsWith("128x64", InScene("Planets/Earth/Tilt/Body").GetComponent<MeshFilter>().sharedMesh.name);
            controller.FocusOn(Planet("Jupiter"));
            controller.SnapImmediately();
            for (int i = 0; i < 10; i++) yield return null;
            StringAssert.DoesNotEndWith("_Low", InScene("Planets/Jupiter/Tilt/Ring").GetComponent<MeshFilter>().sharedMesh.name);
        }

        [UnityTest]
        public IEnumerator ScreenSizeLod_FarPlanetsLowPoly_FocusedPlanetFull()
        {
            manager.SetTier(GraphicsTier.High);
            var controller = Object.FindAnyObjectByType<OrbitCameraController>();
            controller.ShowOverview(); controller.SnapImmediately();
            for (int i = 0; i < 10; i++) yield return null;
            Assert.Greater(applier.LowLodCount, 0, "tampilan penuh: benda kecil di layar memakai mesh low-poly");
            StringAssert.EndsWith("64x32", InScene("Planets/Neptune/Tilt/Body").GetComponent<MeshFilter>().sharedMesh.name);
            controller.FocusOn(Planet("Neptune"));
            controller.SnapImmediately();
            for (int i = 0; i < 10; i++) yield return null;
            StringAssert.EndsWith("128x64", InScene("Planets/Neptune/Tilt/Body").GetComponent<MeshFilter>().sharedMesh.name, "planet yang difokus memakai mesh penuh");
        }

        [UnityTest]
        public IEnumerator High_LoadsEarth4k_AndReleasesWhenLeaving()
        {
            manager.SetTier(GraphicsTier.High);
            yield return null; yield return null;
            Assert.AreEqual("Orbitarium_URP_High", QualitySettings.renderPipeline.name);
            Assert.IsTrue(applier.EarthHighResLoaded, "tekstur Bumi 4K dimuat di High");
            Assert.AreEqual(2, applier.ExtraHighResLoaded, "Jupiter & Saturnus 4K dimuat di High");
            manager.SetTier(GraphicsTier.Medium);
            yield return null;
            Assert.IsFalse(applier.EarthHighResLoaded, "tekstur 4K dilepas saat turun tingkat");
            Assert.AreEqual(0, applier.ExtraHighResLoaded, "Jupiter & Saturnus 4K dilepas saat turun tingkat");
        }

        [UnityTest]
        public IEnumerator ShapeMeshes_LowPolyOnLowAndFar_FullWhenFocused()
        {
            var phobos = Object.FindObjectsByType<SatelliteBody>().First(s => s.Data.satelliteId == "Phobos");
            var mf = phobos.GetComponentsInChildren<MeshFilter>(true).First(f => f.sharedMesh != null && f.sharedMesh.name.StartsWith("Shape_Phobos"));
            manager.SetTier(GraphicsTier.Low);
            yield return null; yield return null;
            Assert.AreEqual("Shape_Phobos_Low", mf.sharedMesh.name, "tingkat Low: bentuk tak beraturan versi ringan");

            manager.SetTier(GraphicsTier.High);
            var controller = Object.FindAnyObjectByType<OrbitCameraController>();
            controller.FocusOn(phobos);
            controller.SnapImmediately();
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual("Shape_Phobos", mf.sharedMesh.name, "Phobos yang difokus memakai mesh bentuk penuh");

            controller.ShowOverview(); controller.SnapImmediately();
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual("Shape_Phobos_Low", mf.sharedMesh.name, "tampilan penuh: Phobos kecil di layar → low-poly");
        }

        [UnityTest]
        public IEnumerator AsteroidCount_FollowsTier()
        {
            var belt = Object.FindAnyObjectByType<AsteroidBelt>();
            var s = Object.FindAnyObjectByType<SimulationClock>().Settings;
            Assert.IsNotNull(belt);
            foreach (var (tier, n) in new[] { (GraphicsTier.Low, s.asteroidCountLow), (GraphicsTier.Medium, s.asteroidCountMedium), (GraphicsTier.High, s.asteroidCountHigh) })
            {
                manager.SetTier(tier);
                yield return null;
                Assert.AreEqual(n, belt.DrawnCount, tier.ToString());
            }
        }

        [UnityTest]
        public IEnumerator GraphicsButton_CyclesLowMediumHigh_AndSaves()
        {
            manager.SetTier(GraphicsTier.High);
            yield return null;
            ui.GraphicsButton.onClick.Invoke(); yield return null;
            Assert.AreEqual(GraphicsTier.Low, manager.Tier);
            ui.GraphicsButton.onClick.Invoke(); yield return null;
            Assert.AreEqual(GraphicsTier.Medium, manager.Tier);
            ui.GraphicsButton.onClick.Invoke(); yield return null;
            Assert.AreEqual(GraphicsTier.High, manager.Tier);
            Assert.AreEqual((int)GraphicsTier.High, PlayerPrefs.GetInt(GraphicsTierManager.PrefTier, -1), "pilihan tersimpan");
        }
    }
}
