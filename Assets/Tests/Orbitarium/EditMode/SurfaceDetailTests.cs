using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Ethrakidz.Orbitarium.Tests
{
    /// <summary>
    /// Uji peningkatan permukaan: bentuk tak beraturan benda kecil, kekuatan cahaya pantulan planet (earthshine),
    /// setelan impor peta relief NASA (LOLA/MOLA) dan aturan bayangan relief (hanya bila ada peta ketinggian).
    /// </summary>
    public class SurfaceDetailTests
    {
        private const string MeshDir = "Assets/Design/Orbitarium/Meshes";
        private const string TexDir = "Assets/Design/Orbitarium/Textures";
        private const string MatDir = "Assets/Design/Orbitarium/Materials";

        [TestCase("Phobos")]
        [TestCase("Deimos")]
        [TestCase("Proteus")]
        [TestCase("Nereid")]
        [TestCase("Halley")]
        public void ShapeMesh_IrregularButNormalized(string id)
        {
            var full = AssetDatabase.LoadAssetAtPath<Mesh>($"{MeshDir}/Shape_{id}.asset");
            var low = AssetDatabase.LoadAssetAtPath<Mesh>($"{MeshDir}/Shape_{id}_Low.asset");
            Assert.IsNotNull(full, id);
            Assert.IsNotNull(low, id + " (low)");
            Assert.Less(low.vertexCount * 2, full.vertexCount, "versi low-poly jauh lebih ringan");

            var v = full.vertices; var n = full.normals; var t = full.tangents;
            double sum = 0;
            float rMin = float.MaxValue, rMax = 0f;
            for (int i = 0; i < v.Length; i++)
            {
                float r = v[i].magnitude; sum += r;
                rMin = Mathf.Min(rMin, r); rMax = Mathf.Max(rMax, r);
                Assert.AreEqual(1f, n[i].magnitude, 1e-3f, $"{id}: normal satuan (#{i})");
                Assert.Greater(Vector3.Dot(n[i], v[i].normalized), 0f, $"{id}: normal menghadap keluar (#{i})");
                Assert.Less(Mathf.Abs(Vector3.Dot(n[i], (Vector3)t[i])), 0.02f, $"{id}: tangen tegak lurus normal (#{i})");
            }
            double mean = sum / v.Length;
            Assert.AreEqual(0.5, mean, 0.005, $"{id}: rata-rata jari-jari dinormalkan ke 0,5 (ukuran dari skala transform)");
            // Kelonjongan triaksial diterapkan lewat skala transform; mesh menyimpan benjolan & kawah (bola = 0).
            Assert.Greater((rMax - rMin) / mean, 0.04, $"{id}: permukaan benjol/berkawah, bukan bola");
        }

        [Test]
        public void Planetshine_EarthshineSubtle_JupiterShineStronger_Clamped()
        {
            float earth = EclipseShadowSystem.PlanetshineStrength(0.434f, 6371.0, 384400.0);   // Bumi → Bulan
            float jup = EclipseShadowSystem.PlanetshineStrength(0.538f, 69911.0, 421700.0);    // Jupiter → Io
            Debug.Log($"[Test] Kekuatan earthshine Bulan = {earth:F3}, Jupiter-shine Io = {jup:F3}");
            Assert.That(earth, Is.InRange(0.03f, 0.08f), "earthshine samar (sisi malam tetap jauh lebih gelap dari siang)");
            Assert.Greater(jup, earth * 1.5f, "Jupiter besar & dekat → pantulannya lebih kuat");
            Assert.Greater(EclipseShadowSystem.PlanetshineStrength(0.434f, 6371.0, 300000.0), earth, "lebih dekat → lebih terang");
            Assert.LessOrEqual(EclipseShadowSystem.PlanetshineStrength(0.9f, 70000.0, 70000.0), 0.2f + 1e-6f, "dibatasi atas");
            Assert.GreaterOrEqual(EclipseShadowSystem.PlanetshineStrength(0.05f, 100.0, 1e9), 0f, "tidak negatif");
        }

        [Test]
        public void ReliefMaps_ImportedLinear_HeightSingleChannel_DetailRepeats()
        {
            foreach (var p in new[] { TexDir + "/Moons/Moon_Height_2k.png", TexDir + "/Mars/Mars_Height_2k.png" })
            {
                var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                Assert.IsNotNull(ti, p);
                Assert.AreEqual(TextureImporterType.SingleChannel, ti.textureType, p);
                Assert.IsFalse(ti.sRGBTexture, p + ": data ketinggian harus linear");
            }
            foreach (var p in new[] { TexDir + "/Moons/Moon_Normal_2k.png", TexDir + "/Mars/Mars_Normal_2k.png" })
            {
                var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                Assert.IsNotNull(ti, p);
                Assert.AreEqual(TextureImporterType.NormalMap, ti.textureType, p);
            }
            var det = AssetImporter.GetAtPath(TexDir + "/Detail/Rock_Detail_1k.png") as TextureImporter;
            Assert.IsNotNull(det, "tekstur detail");
            Assert.IsFalse(det.sRGBTexture, "detail berisi data (normal + albedo), linear");
            Assert.AreEqual(TextureWrapMode.Repeat, det.wrapModeV, "detail diulang di kedua arah");
        }

        [Test]
        public void TerrainShadow_OnlyOnMaterialsWithHeightMap_MoonAndMars()
        {
            int shadowed = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { MatDir }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (m == null || m.shader == null || m.shader.name != "Ethrakidz/Orbitarium/PlanetSurface") continue;
                if (m.IsKeywordEnabled("_DETAIL"))
                    Assert.IsTrue(m.IsKeywordEnabled("_NORMALMAP"), m.name + ": detail hanya bekerja bersama normal map");
                if (!m.IsKeywordEnabled("_TERRAINSHADOW")) continue;
                shadowed++;
                Assert.IsNotNull(m.GetTexture("_HeightMap"), m.name + ": bayangan relief butuh peta ketinggian");
                Assert.IsTrue(m.IsKeywordEnabled("_NORMALMAP"), m.name);
                Assert.Greater(m.GetFloat("_HeightScale"), 0f, m.name);
            }
            var moon = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Moons/Moon.mat");
            var mars = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Mars.mat");
            Assert.IsTrue(moon.IsKeywordEnabled("_TERRAINSHADOW"), "Bulan (LRO LOLA)");
            Assert.IsTrue(mars.IsKeywordEnabled("_TERRAINSHADOW"), "Mars (MGS MOLA)");
            Assert.AreEqual(2, shadowed, "hanya Bulan & Mars yang punya data ketinggian asli");
        }
    }
}
