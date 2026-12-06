using System;
using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Perhitungan posisi orbit deterministik (persamaan Kepler), bukan physics.
    /// Bentuk elips memakai eksentrisitas asli; hanya sumbu semi-mayor yang dikompres.
    /// Koordinat ekliptika (x, y, z) dipetakan ke Unity (x, z, y): +Y Unity = kutub utara ekliptika.
    /// </summary>
    public static class KeplerOrbit
    {
        public const double Deg2Rad = Math.PI / 180.0;

        /// <summary>Selesaikan M = E - e sin E (Newton-Raphson).</summary>
        public static double SolveEccentricAnomaly(double meanAnomalyRad, double e)
        {
            double m = Math.IEEERemainder(meanAnomalyRad, 2.0 * Math.PI);   // -π..π
            // Tebakan awal ikut tanda m (e besar); langkah Newton dibatasi agar selalu konvergen.
            double E = e < 0.8 ? m + e * Math.Sin(m) : (m < 0 ? -Math.PI : Math.PI);
            for (int i = 0; i < 50; i++)
            {
                double f = E - e * Math.Sin(E) - m;
                double d = f / (1.0 - e * Math.Cos(E));
                d = Math.Max(-0.5, Math.Min(0.5, d));
                E -= d;
                if (Math.Abs(d) < 1e-13) break;
            }
            return E;
        }

        public static double MeanAnomalyRad(PlanetData p, double daysSinceJ2000)
        {
            double n = 360.0 / p.orbitalPeriodDays;
            double L = p.meanLongitudeJ2000Deg + n * daysSinceJ2000;
            return (L - p.longitudePerihelionDeg) * Deg2Rad;
        }

        public static double EccentricAnomalyAt(PlanetData p, double daysSinceJ2000)
        {
            return SolveEccentricAnomaly(MeanAnomalyRad(p, daysSinceJ2000), p.eccentricity);
        }

        public static Vector3 PositionAt(PlanetData p, SimulationSettings s, double daysSinceJ2000)
        {
            return PositionFromEccentricAnomaly(p, s, SolveEccentricAnomaly(MeanAnomalyRad(p, daysSinceJ2000), p.eccentricity));
        }

        public static Vector3 PositionFromEccentricAnomaly(PlanetData p, SimulationSettings s, double E)
        {
            if (p.distanceMode == DisplayDistanceMode.RadialMapped)
            {
                // Elips asli dalam SA → jarak di tiap titik dipetakan dengan rumus skala (arah tetap).
                Vector3 au = PositionFromElements(p.semiMajorAxisAU, p.eccentricity, p.inclinationDeg * s.inclinationMultiplier,
                    p.longitudeAscendingNodeDeg, p.longitudePerihelionDeg - p.longitudeAscendingNodeDeg, E);
                float r = au.magnitude;
                return r > 1e-6f ? au / r * s.DisplayDistanceSmooth(r) : Vector3.zero;
            }
            double a = s.DisplaySemiMajorAxis(p);
            return PositionFromElements(a, p.eccentricity, p.inclinationDeg * s.inclinationMultiplier,
                p.longitudeAscendingNodeDeg, p.longitudePerihelionDeg - p.longitudeAscendingNodeDeg, E);
        }

        /// <summary>Jarak heliosentris ASLI (SA) pada hari tertentu — dipakai aktivitas komet.</summary>
        public static double TrueDistanceAU(PlanetData p, double daysSinceJ2000)
        {
            double E = EccentricAnomalyAt(p, daysSinceJ2000);
            return p.semiMajorAxisAU * (1.0 - p.eccentricity * Math.Cos(E));
        }

        /// <summary>
        /// Posisi pada elips (fokus di titik asal) dari elemen orbit: a (unit tampil), e, i, Ω, ω (derajat), anomali eksentrik E.
        /// Kerangka acuan: X,Y bidang referensi, Z normal (dipetakan ke Unity +Y). Dipakai planet & satelit.
        /// </summary>
        public static Vector3 PositionFromElements(double a, double e, double inclinationDeg, double nodeDeg, double argPeriDeg, double E)
        {
            double xp = a * (Math.Cos(E) - e);
            double yp = a * Math.Sqrt(1.0 - e * e) * Math.Sin(E);
            return PlaneToUnity(inclinationDeg, nodeDeg, argPeriDeg, xp, yp);
        }

        public static Vector3 OrbitalPlaneToUnity(PlanetData p, SimulationSettings s, double xp, double yp) =>
            PlaneToUnity(p.inclinationDeg * s.inclinationMultiplier, p.longitudeAscendingNodeDeg,
                p.longitudePerihelionDeg - p.longitudeAscendingNodeDeg, xp, yp);

        private static Vector3 PlaneToUnity(double inclinationDeg, double nodeDeg, double argPeriDeg, double xp, double yp)
        {
            double inc = inclinationDeg * Deg2Rad;
            double node = nodeDeg * Deg2Rad;
            double argPeri = argPeriDeg * Deg2Rad;

            double cw = Math.Cos(argPeri), sw = Math.Sin(argPeri);
            double cO = Math.Cos(node), sO = Math.Sin(node);
            double ci = Math.Cos(inc), si = Math.Sin(inc);

            double x = (cw * cO - sw * sO * ci) * xp + (-sw * cO - cw * sO * ci) * yp;
            double y = (cw * sO + sw * cO * ci) * xp + (-sw * sO + cw * cO * ci) * yp;
            double z = (sw * si) * xp + (cw * si) * yp;
            return new Vector3((float)x, (float)z, (float)y);
        }

        /// <summary>Normal bidang orbit (arah momentum sudut) dalam koordinat Unity.</summary>
        public static Vector3 OrbitNormal(PlanetData p, SimulationSettings s)
        {
            double inc = p.inclinationDeg * s.inclinationMultiplier * Deg2Rad;
            double node = p.longitudeAscendingNodeDeg * Deg2Rad;
            double x = Math.Sin(node) * Math.Sin(inc);
            double y = -Math.Cos(node) * Math.Sin(inc);
            double z = Math.Cos(inc);
            return new Vector3((float)x, (float)z, (float)y).normalized;
        }

        /// <summary>
        /// Sumbu rotasi: dimiringkan axialTilt dari normal orbit, ke arah bujur ekliptika kutub.
        /// Untuk kemiringan >90° (Venus, Uranus) sumbu menunjuk ke belahan selatan → rotasi retrograde.
        /// </summary>
        public static Vector3 SpinAxis(Vector3 orbitNormal, float axialTiltDeg, float poleLongitudeDeg)
        {
            float lon = poleLongitudeDeg * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(lon), 0f, Mathf.Sin(lon));
            dir = Vector3.ProjectOnPlane(dir, orbitNormal).normalized;
            float t = axialTiltDeg * Mathf.Deg2Rad;
            return (orbitNormal * Mathf.Cos(t) + dir * Mathf.Sin(t)).normalized;
        }

        public static double DaysSinceJ2000(DateTime utc)
        {
            return (utc.ToUniversalTime() - new DateTime(2000, 1, 1, 12, 0, 0, DateTimeKind.Utc)).TotalDays;
        }
    }
}
