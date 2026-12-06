using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Ethrakidz.Orbitarium.Tests
{
    /// <summary>Uji logika murni (tanpa scene): Kepler, skala, sumbu rotasi, teks UI.</summary>
    public class OrbitMathTests
    {
        private const string DataDir = "Assets/Design/Orbitarium/PlanetData/";
        private static readonly string[] Order = { "Mercury", "Venus", "Earth", "Mars", "Jupiter", "Saturn", "Uranus", "Neptune" };

        private static SimulationSettings Settings =>
            AssetDatabase.LoadAssetAtPath<SimulationSettings>("Assets/Design/Orbitarium/SimulationSettings.asset");

        private static PlanetData Load(string id) => AssetDatabase.LoadAssetAtPath<PlanetData>(DataDir + id + ".asset");

        [Test]
        public void KeplerSolver_SatisfiesKeplerEquation([Values(0.0, 0.0167, 0.2056, 0.5, 0.9)] double e)
        {
            for (int i = 0; i < 64; i++)
            {
                double m = -Math.PI + 2 * Math.PI * i / 64.0;
                double E = KeplerOrbit.SolveEccentricAnomaly(m, e);
                Assert.That(E - e * Math.Sin(E), Is.EqualTo(Math.IEEERemainder(m, 2 * Math.PI)).Within(1e-9));
            }
        }

        [Test]
        public void PlanetData_AllEightExist()
        {
            foreach (var id in Order) Assert.IsNotNull(Load(id), id);
            Assert.IsNotNull(Settings);
        }

        [Test]
        public void DisplayRadius_OrderMatchesReality()
        {
            var s = Settings;
            string[] bigToSmall = { "Jupiter", "Saturn", "Uranus", "Neptune", "Earth", "Venus", "Mars", "Mercury" };
            var r = bigToSmall.Select(id => s.DisplayRadius(Load(id))).ToArray();
            for (int i = 1; i < r.Length; i++) Assert.Greater(r[i - 1], r[i], bigToSmall[i - 1] + " > " + bigToSmall[i]);
        }

        [Test]
        public void DisplayDistance_OrderAndNoOrbitOverlap()
        {
            var s = Settings;
            var ps = Order.Select(Load).ToArray();
            for (int i = 1; i < ps.Length; i++)
            {
                float aphPrev = s.DisplaySemiMajorAxis(ps[i - 1].semiMajorAxisAU) * (1f + (float)ps[i - 1].eccentricity);
                float periNext = s.DisplaySemiMajorAxis(ps[i].semiMajorAxisAU) * (1f - (float)ps[i].eccentricity);
                Assert.Greater(periNext, aphPrev, ps[i - 1].bodyId + " tidak boleh bersinggungan dengan " + ps[i].bodyId);
            }
            // Perihelion Merkurius di luar Matahari tampil.
            Assert.Greater(s.DisplaySemiMajorAxis(ps[0].semiMajorAxisAU) * (1 - ps[0].eccentricity), s.sunDisplayRadius + 2f);
        }

        [Test]
        public void InnerPlanets_KeepTrueDistanceProportions()
        {
            var s = Settings;
            float earth = s.DisplaySemiMajorAxis(Load("Earth").semiMajorAxisAU);
            foreach (var id in new[] { "Mercury", "Venus", "Mars" })
            {
                var p = Load(id);
                Assert.That(s.DisplaySemiMajorAxis(p.semiMajorAxisAU) / earth, Is.EqualTo(p.semiMajorAxisAU / Load("Earth").semiMajorAxisAU).Within(0.01), id);
            }
        }

        [Test]
        public void OuterGaps_LargerThanInnerGaps()
        {
            var s = Settings;
            var d = Order.Select(id => s.DisplaySemiMajorAxis(Load(id).semiMajorAxisAU)).ToArray();
            float maxInnerGap = Mathf.Max(d[1] - d[0], d[2] - d[1], d[3] - d[2]);
            for (int i = 4; i < d.Length; i++) Assert.Greater(d[i] - d[i - 1], maxInnerGap);
        }

        [Test]
        public void OrbitalPeriods_OrderedMercuryFastestNeptuneSlowest()
        {
            var ps = Order.Select(Load).ToArray();
            for (int i = 1; i < ps.Length; i++) Assert.Greater(ps[i].orbitalPeriodDays, ps[i - 1].orbitalPeriodDays);
        }

        [Test]
        public void Position_RepeatsAfterOnePeriod([Values("Mercury", "Earth", "Mars", "Jupiter")] string id)
        {
            var s = Settings; var p = Load(id);
            var a = KeplerOrbit.PositionAt(p, s, 1234.5);
            var b = KeplerOrbit.PositionAt(p, s, 1234.5 + p.orbitalPeriodDays);
            Assert.That(Vector3.Distance(a, b), Is.LessThan(1e-2f));
        }

        [Test]
        public void SpinAxis_VenusAndUranusPointSouthward()
        {
            var s = Settings;
            foreach (var id in new[] { "Venus", "Uranus" })
            {
                var p = Load(id);
                var axis = KeplerOrbit.SpinAxis(KeplerOrbit.OrbitNormal(p, s), p.axialTiltDeg, p.poleEclipticLongitudeDeg);
                Assert.Less(axis.y, 0f, id + " berputar retrograde (sumbu condong > 90°)");
            }
            var earth = Load("Earth");
            var ea = KeplerOrbit.SpinAxis(KeplerOrbit.OrbitNormal(earth, s), earth.axialTiltDeg, earth.poleEclipticLongitudeDeg);
            Assert.That(Vector3.Angle(ea, Vector3.up), Is.EqualTo(23.44f).Within(0.1f));
        }

        [Test]
        public void SpinCompression_PreservesOrder()
        {
            var s = Settings;
            double prev = double.MaxValue;
            foreach (var hours in new[] { 9.925, 10.656, 16.11, 17.24, 23.93, 24.62 })
            {
                double vis = s.VisualSpinRate(10.0 / (hours / 24.0), out _);
                Assert.Less(vis, prev);
                prev = vis;
            }
        }

        [Test]
        public void SpeedText_IsChildFriendly()
        {
            Assert.AreEqual("1 detik = 10 hari", OrbitariumUI.SpeedText(10f));
            Assert.AreEqual("1 detik = 12 jam", OrbitariumUI.SpeedText(0.5f));
            Assert.AreEqual("1 detik = 1 tahun", OrbitariumUI.SpeedText(365.25f));
        }
    }
}
