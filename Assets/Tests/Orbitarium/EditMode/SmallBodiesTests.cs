using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Ethrakidz.Orbitarium.Tests
{
    /// <summary>Uji Pluto (perpotongan & pemisahan dengan Neptunus), satelit, dan sabuk asteroid.</summary>
    public class SmallBodiesTests
    {
        private static SimulationSettings S => AssetDatabase.LoadAssetAtPath<SimulationSettings>("Assets/Design/Orbitarium/SimulationSettings.asset");
        private static PlanetData P(string id) => AssetDatabase.LoadAssetAtPath<PlanetData>("Assets/Design/Orbitarium/PlanetData/" + id + ".asset");
        private static SatelliteData Sat(string id) => AssetDatabase.LoadAssetAtPath<SatelliteData>("Assets/Design/Orbitarium/SatelliteData/" + id + ".asset");

        private static readonly string[] MoonIds =
            { "Moon", "Phobos", "Deimos", "Io", "Europa", "Ganymede", "Mimas", "Enceladus", "Titan", "Miranda", "Titania", "Oberon", "Proteus", "Triton", "Nereid", "Charon" };

        [Test]
        public void Pluto_PerihelionInsideNeptunesOrbit_LikeReality()
        {
            var s = S; var pl = P("Pluto"); var ne = P("Neptune");
            float plutoQ = s.DisplaySemiMajorAxis(pl) * (1f - (float)pl.eccentricity);
            float nepA = s.DisplaySemiMajorAxis(ne);
            // Nyata: perihelion Pluto 29,66 SA < jari-jari orbit Neptunus 30,07 SA (selisih ±1,4%).
            // (Perihelion Neptunus memakai mode "skala pada a, bentuk tetap" sehingga bergeser ±1 unit;
            //  pembanding yang lazim diajarkan adalah jari-jari orbit Neptunus.)
            Assert.Less(plutoQ, nepA, "perihelion Pluto masuk ke dalam orbit Neptunus");
            Assert.Greater(plutoQ, nepA * 0.95f, "hanya sedikit masuk (tidak dilebih-lebihkan)");
            Assert.AreEqual(0.2488, pl.eccentricity, 1e-3, "eksentrisitas asli");
        }

        [Test]
        public void Pluto_NeverCollidesWithNeptune_Over600Years()
        {
            var s = S; var pl = P("Pluto"); var ne = P("Neptune");
            float min = float.MaxValue; double atDay = 0;
            for (double d = 0; d < 600 * 365.25; d += 10)
            {
                float dist = Vector3.Distance(KeplerOrbit.PositionAt(pl, s, d), KeplerOrbit.PositionAt(ne, s, d));
                if (dist < min) { min = dist; atDay = d; }
            }
            float nepA = s.DisplaySemiMajorAxis(ne);
            Debug.Log($"[Test] Jarak terdekat Pluto–Neptunus dalam 600 tahun: {min:F1} unit ({min / nepA:F2} × jari-jari orbit Neptunus) pada hari ke-{atDay:F0}");
            // Nyata: tidak pernah lebih dekat dari ±17 SA (±0,57 × orbit Neptunus) karena resonansi 3:2 + inklinasi 17°.
            Assert.Greater(min, nepA * 0.3f);
        }

        [Test]
        public void Pluto_AtPerihelion_WellAboveEcliptic()
        {
            var s = S; var pl = P("Pluto");
            Vector3 q = KeplerOrbit.PositionFromEccentricAnomaly(pl, s, 0.0);   // E = 0 → perihelion
            Assert.Greater(q.y / q.magnitude, 0.2f, "inklinasi 17° + ω 114° → perihelion jauh di atas bidang ekliptika");
        }

        [Test]
        public void Pluto_SpinAxis_MatchesIauPole()
        {
            var s = S; var pl = P("Pluto");
            var axis = KeplerOrbit.SpinAxis(KeplerOrbit.OrbitNormal(pl, s), pl.axialTiltDeg, pl.poleEclipticLongitudeDeg);
            // Kutub positif IAU 2015 di ekliptika: bujur 137,35°, lintang −22,82°.
            float lon = 137.35f * Mathf.Deg2Rad, lat = -22.82f * Mathf.Deg2Rad;
            var iau = new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));
            // Sisa ±2,9°: obliquity NASA (122,53°) vs sudut kutub IAU–normal orbit (119,6°) — beda sumber data.
            Assert.Less(Vector3.Angle(axis, iau), 3.5f);
        }

        [Test]
        public void Ceres_InsideAsteroidBelt()
        {
            var s = S; var ce = P("Ceres");
            Assert.That(ce.semiMajorAxisAU, Is.InRange((double)s.beltInnerAU, (double)s.beltOuterAU));
            Assert.Less(s.DisplaySemiMajorAxis(P("Mars")) * 1.1f, s.DisplaySemiMajorAxis(ce));
            Assert.Less(s.DisplaySemiMajorAxis(ce), s.DisplaySemiMajorAxis(P("Jupiter")) * 0.9f);
        }

        [Test]
        public void Satellites_AllPresent_WithValidParents()
        {
            foreach (var id in MoonIds)
            {
                var d = Sat(id);
                Assert.IsNotNull(d, id);
                Assert.IsNotNull(P(d.parentId), id + " induk " + d.parentId);
                Assert.IsNotNull(d.surfaceMaterial, id + " material");
            }
            Assert.IsTrue(Sat("Triton").IsRetrograde, "Triton mengorbit berlawanan arah");
            Assert.IsFalse(Sat("Nereid").tidallyLocked, "Nereid tidak sinkron");
        }

        [Test]
        public void Satellites_OrbitsStayWithinPlanetNeighbourhood_AndOutsideRings()
        {
            var s = S;
            string[] order = { "Mercury", "Venus", "Earth", "Mars", "Jupiter", "Saturn", "Uranus", "Neptune" };
            foreach (var id in MoonIds)
            {
                var d = Sat(id); var parent = P(d.parentId);
                float parentR = s.DisplayRadius(parent);
                float a = s.MoonDisplayDistance(d.semiMajorAxisKm, parent.meanRadiusKm, parentR);
                float apo = a * (1f + (float)d.eccentricity), peri = a * (1f - (float)d.eccentricity);
                Assert.Greater(peri, parentR * 1.3f, id + " di luar permukaan induk");
                if (parent.hasRing && parent.ringLayers <= 1 && parent.ringOuterRadius < 2.5f)
                    Assert.Greater(peri, parentR * parent.ringOuterRadius, id + " di luar cincin terang");
                int k = Array.IndexOf(order, d.parentId);
                if (k < 0) continue;   // Pluto
                float here = s.DisplaySemiMajorAxis(parent);
                float gap = float.MaxValue;
                if (k > 0) gap = Mathf.Min(gap, here - s.DisplaySemiMajorAxis(P(order[k - 1])));
                if (k < order.Length - 1) gap = Mathf.Min(gap, s.DisplaySemiMajorAxis(P(order[k + 1])) - here);
                Assert.Less(apo, gap * 0.45f, id + " tidak mendekati orbit planet tetangga");
            }
        }

        [Test]
        public void Satellites_DistanceOrderPreservedPerSystem()
        {
            var s = S;
            foreach (var g in MoonIds.Select(Sat).GroupBy(d => d.parentId))
            {
                var parent = P(g.Key); float r = s.DisplayRadius(parent);
                var real = g.OrderBy(d => d.semiMajorAxisKm).ToArray();
                for (int i = 1; i < real.Length; i++)
                    Assert.Less(s.MoonDisplayDistance(real[i - 1].semiMajorAxisKm, parent.meanRadiusKm, r),
                        s.MoonDisplayDistance(real[i].semiMajorAxisKm, parent.meanRadiusKm, r), g.Key);
            }
        }

        [Test]
        public void AsteroidBelt_SpansMainBelt_WithKirkwoodGaps()
        {
            var s = S;
            var go = new GameObject("TEMP_Belt", typeof(MeshFilter), typeof(MeshRenderer));
            try
            {
                var belt = go.AddComponent<AsteroidBelt>();
                belt.Configure(s, null, null);
                belt.Build();
                var mesh = go.GetComponent<MeshFilter>().sharedMesh;
                var uv = new System.Collections.Generic.List<Vector4>();
                mesh.GetUVs(0, uv);
                float lo = s.DisplaySemiMajorAxis(s.beltInnerAU), hi = s.DisplaySemiMajorAxis(s.beltOuterAU);
                int gap = 0, beside = 0;
                float g0 = s.DisplaySemiMajorAxis(2.485), g1 = s.DisplaySemiMajorAxis(2.519);   // celah 3:1 (2,50 SA)
                float b0 = s.DisplaySemiMajorAxis(2.40), b1 = s.DisplaySemiMajorAxis(2.434);   // pita sebelahnya (lebar sama)
                for (int i = 0; i < uv.Count; i += 12)
                {
                    float a = uv[i].x;
                    Assert.That(a, Is.InRange(lo - 0.01f, hi + 0.01f));
                    if (a >= g0 && a < g1) gap++;
                    if (a >= b0 && a < b1) beside++;
                }
                Debug.Log($"[Test] Sabuk asteroid: {uv.Count / 12} asteroid, celah 3:1 = {gap}, pita sebelah = {beside}");
                Assert.Less(gap * 3, beside, "celah Kirkwood 3:1 jauh lebih jarang");
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }
    }
}
