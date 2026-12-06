using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Ethrakidz.Orbitarium.Tests
{
    /// <summary>Uji komet Halley: orbit (data JPL), posisi relatif planet, tanggal perihelion, dan aktivitas ekor.</summary>
    public class CometTests
    {
        private static SimulationSettings S => AssetDatabase.LoadAssetAtPath<SimulationSettings>("Assets/Design/Orbitarium/SimulationSettings.asset");
        private static PlanetData P(string id) => AssetDatabase.LoadAssetAtPath<PlanetData>("Assets/Design/Orbitarium/PlanetData/" + id + ".asset");
        private static readonly DateTime J2000 = new DateTime(2000, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        private static double Q(PlanetData p) => p.semiMajorAxisAU * (1 - p.eccentricity);

        [Test]
        public void Halley_OrbitElements_FromJplAndRetrograde()
        {
            var h = P("Halley");
            Assert.AreEqual(BodyKind.Comet, h.kind);
            Assert.AreEqual(0.9679, h.eccentricity, 1e-3);
            Assert.AreEqual(162.19, h.inclinationDeg, 0.05);
            Assert.AreEqual(0.5749, Q(h), 1e-3, "perihelion 0,575 SA");
            Assert.Less(KeplerOrbit.OrbitNormal(h, S).y, -0.9f, "i > 90° → beredar berlawanan arah planet (retrograde)");
        }

        [Test]
        public void Halley_Perihelion_BetweenMercuryAndVenus_Aphelion_BeyondNeptune()
        {
            var s = S; var h = P("Halley");
            float q = KeplerOrbit.PositionFromEccentricAnomaly(h, s, 0.0).magnitude;
            float Qd = KeplerOrbit.PositionFromEccentricAnomaly(h, s, Math.PI).magnitude;
            var me = P("Mercury"); var ve = P("Venus"); var ne = P("Neptune"); var pl = P("Pluto");
            Assert.Greater(q, s.DisplaySemiMajorAxis(me) * (1f + (float)me.eccentricity), "q di luar aphelion Merkurius (nyata 0,575 > 0,467 SA)");
            Assert.Less(q, s.DisplaySemiMajorAxis(ve) * (1f - (float)ve.eccentricity), "q di dalam orbit Venus (nyata 0,575 < 0,718 SA)");
            Assert.Greater(Qd, s.DisplaySemiMajorAxis(ne) * (1f + (float)ne.eccentricity), "Q di luar Neptunus (nyata 35,3 > 30,3 SA)");
            Assert.Less(Qd, s.DisplaySemiMajorAxis(pl) * (1f + (float)pl.eccentricity), "Q di dalam aphelion Pluto (nyata 35,3 < 49,3 SA)");
            Assert.AreEqual(s.DisplaySemiMajorAxis(0.5749), q, 0.5f, "perihelion tepat di skala linear");
        }

        [Test]
        public void Halley_Perihelia_1986_And_2061()
        {
            var h = P("Halley");
            double next = OrbitariumUI.NextPerihelionDays(h, KeplerOrbit.DaysSinceJ2000(new DateTime(2026, 12, 4, 0, 0, 0, DateTimeKind.Utc)));
            var d2061 = J2000.AddDays(next);
            var d1986 = J2000.AddDays(next - h.orbitalPeriodDays);
            Assert.LessOrEqual(Math.Abs((d2061 - new DateTime(2061, 7, 28, 0, 0, 0, DateTimeKind.Utc)).TotalDays), 0.5, "perihelion 28 Juli 2061");
            Assert.LessOrEqual(Math.Abs((d1986 - new DateTime(1986, 2, 9, 0, 0, 0, DateTimeKind.Utc)).TotalDays), 1.0, "perihelion 9 Februari 1986");
            Assert.AreEqual(0.5749, KeplerOrbit.TrueDistanceAU(h, next), 1e-3);
        }

        [Test]
        public void Halley_Today_FarAndWithoutTail()
        {
            var h = P("Halley");
            double r = KeplerOrbit.TrueDistanceAU(h, KeplerOrbit.DaysSinceJ2000(new DateTime(2026, 12, 4, 0, 0, 0, DateTimeKind.Utc)));
            Assert.Greater(r, 33.0, "Desember 2026: dekat aphelion (±35 SA)");
            CometTail.Activity(r, Q(h), 6f, 2f, 3f, 1.2f, out float coma, out float tail, out _);
            Assert.AreEqual(0f, coma); Assert.AreEqual(0f, tail);
        }

        [Test]
        public void Activity_GrowsTowardSun()
        {
            float lastComa = -1f, lastTail = -1f, lastSize = -1f;
            foreach (double r in new[] { 10.0, 6.0, 4.0, 3.0, 2.0, 1.2, 0.8, 0.575 })
            {
                CometTail.Activity(r, 0.575, 6f, 2f, 3f, 1.2f, out float c, out float t, out float s);
                Assert.GreaterOrEqual(c, lastComa); Assert.GreaterOrEqual(t, lastTail); Assert.GreaterOrEqual(s, lastSize);
                lastComa = c; lastTail = t; lastSize = s;
            }
            CometTail.Activity(4.0, 0.575, 6f, 2f, 3f, 1.2f, out float c4, out float t4, out _);
            Assert.Greater(c4, 0f, "koma tipis mulai di 4 SA"); Assert.AreEqual(0f, t4, "belum ada ekor di 4 SA");
            Assert.AreEqual(1f, lastComa); Assert.AreEqual(1f, lastTail); Assert.AreEqual(1f, lastSize, 1e-4);
        }

        [Test]
        public void SmoothDistance_NoCorner_Monotone()
        {
            var s = S;
            float prevSlope = -1f, prev = s.DisplayDistanceSmooth(0.5);
            float maxSlopeJump = 0f;
            for (double a = 0.51; a < 4.0; a += 0.01)
            {
                float v = s.DisplayDistanceSmooth(a);
                float slope = (v - prev) / 0.01f;
                Assert.Greater(slope, 0f, "monoton naik");
                if (prevSlope > 0f) maxSlopeJump = Mathf.Max(maxSlopeJump, Mathf.Abs(slope - prevSlope));
                prev = v; prevSlope = slope;
            }
            Assert.Less(maxSlopeJump, 2f, "kemiringan berubah halus (tanpa sudut di batas linear)");
            Assert.AreEqual(s.DisplaySemiMajorAxis(0.575), s.DisplayDistanceSmooth(0.575), 1e-4, "planet dalam tidak terpengaruh");
            Assert.AreEqual(s.DisplaySemiMajorAxis(35.3), s.DisplayDistanceSmooth(35.3), 1e-2);
        }
    }
}
