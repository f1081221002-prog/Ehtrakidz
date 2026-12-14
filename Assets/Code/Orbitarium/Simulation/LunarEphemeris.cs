using System;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Posisi geosentris Bulan (bujur/lintang ekliptika + jarak) dengan teori Bulan Meeus
    /// ("Astronomical Algorithms" edisi 2, bab 47, berdasarkan ELP-2000/82), dipangkas ke suku terbesar:
    /// galat ±0,05° bujur, ±0,02° lintang, ±100 km jarak untuk 1950–2100. Cukup untuk menampilkan
    /// gerhana Matahari/Bulan pada tanggal yang benar (galat waktu ± beberapa menit).
    /// Hasil dikonversi ke ekuinoks J2000 (kerangka yang sama dengan elemen orbit planet di Orbitarium).
    /// Elips Kepler tetap tidak cukup: simpul orbit Bulan mundur 19,3°/tahun dan perigee maju 40,7°/tahun.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Unity 7 siap: statis di sini hanya tabel konstanta (lihat README)
    public static class LunarEphemeris
    {
        /// <summary>ΔT = TT − UT (detik), ±69 s untuk 2020-an. Hari simulasi dihitung dalam UT.</summary>
        public const double DeltaTSeconds = 69.2;

        // Tabel 47.A: D, M, M', F, Σl (1e-6 °), Σr (1e-3 km)
        private static readonly int[,] LR =
        {
            { 0, 0, 1, 0, 6288774, -20905355 }, { 2, 0, -1, 0, 1274027, -3699111 }, { 2, 0, 0, 0, 658314, -2955968 },
            { 0, 0, 2, 0, 213618, -569925 },    { 0, 1, 0, 0, -185116, 48888 },     { 0, 0, 0, 2, -114332, -3149 },
            { 2, 0, -2, 0, 58793, 246158 },     { 2, -1, -1, 0, 57066, -152138 },   { 2, 0, 1, 0, 53322, -170733 },
            { 2, -1, 0, 0, 45758, -204586 },    { 0, 1, -1, 0, -40923, -129620 },   { 1, 0, 0, 0, -34720, 108743 },
            { 0, 1, 1, 0, -30383, 104755 },     { 2, 0, 0, -2, 15327, 10321 },      { 0, 0, 1, 2, -12528, 0 },
            { 0, 0, 1, -2, 10980, 79661 },      { 4, 0, -1, 0, 10675, -34782 },     { 0, 0, 3, 0, 10034, -23210 },
            { 4, 0, -2, 0, 8548, -21636 },      { 2, 1, -1, 0, -7888, 24208 },      { 2, 1, 0, 0, -6766, 30824 },
            { 1, 0, -1, 0, -5163, -8379 },      { 1, 1, 0, 0, 4987, -16675 },       { 2, -1, 1, 0, 4036, -12831 },
            { 2, 0, 2, 0, 3994, -10445 },       { 4, 0, 0, 0, 3861, -11650 },       { 2, 0, -3, 0, 3665, 14403 },
            { 0, 1, -2, 0, -2689, -7003 },      { 2, 0, -1, 2, -2602, 0 },          { 2, -1, -2, 0, 2390, 10056 },
        };

        // Tabel 47.B: D, M, M', F, Σb (1e-6 °)
        private static readonly int[,] B =
        {
            { 0, 0, 0, 1, 5128122 }, { 0, 0, 1, 1, 280602 }, { 0, 0, 1, -1, 277693 }, { 2, 0, 0, -1, 173237 },
            { 2, 0, -1, 1, 55413 },  { 2, 0, -1, -1, 46271 }, { 2, 0, 0, 1, 32573 },  { 0, 0, 2, 1, 17198 },
            { 2, 0, 1, -1, 9266 },   { 0, 0, 2, -1, 8822 },   { 2, -1, 0, -1, 8216 }, { 2, 0, -2, -1, 4324 },
            { 2, 0, 1, 1, 4200 },    { 2, 1, 0, -1, -3359 },  { 2, -1, -1, 1, 2463 }, { 2, -1, 0, 1, 2211 },
        };

        private const double D2R = Math.PI / 180.0;

        /// <summary>
        /// Bujur & lintang ekliptika J2000 (radian) dan jarak pusat-ke-pusat (km) Bulan dari Bumi.
        /// </summary>
        public static void Position(double daysSinceJ2000Ut, out double lonRad, out double latRad, out double distanceKm)
        {
            double T = (daysSinceJ2000Ut + DeltaTSeconds / 86400.0) / 36525.0;
            double Lp = 218.3164477 + 481267.88123421 * T;   // bujur rata-rata Bulan (ekuinoks tanggal)
            double D = 297.8501921 + 445267.1114034 * T;      // elongasi rata-rata
            double M = 357.5291092 + 35999.0502909 * T;       // anomali rata-rata Matahari
            double Mp = 134.9633964 + 477198.8675055 * T;     // anomali rata-rata Bulan
            double F = 93.2720950 + 483202.0175233 * T;       // argumen lintang
            double A1 = 119.75 + 131.849 * T, A2 = 53.09 + 479264.290 * T, A3 = 313.45 + 481266.484 * T;
            double E = 1.0 - 0.002516 * T - 0.0000074 * T * T; // eksentrisitas orbit Bumi (suku dengan M)

            double sl = 0, sr = 0, sb = 0;
            for (int k = 0; k < LR.GetLength(0); k++)
            {
                double arg = (LR[k, 0] * D + LR[k, 1] * M + LR[k, 2] * Mp + LR[k, 3] * F) * D2R;
                double e = Math.Abs(LR[k, 1]) == 1 ? E : Math.Abs(LR[k, 1]) == 2 ? E * E : 1.0;
                sl += LR[k, 4] * e * Math.Sin(arg);
                sr += LR[k, 5] * e * Math.Cos(arg);
            }
            for (int k = 0; k < B.GetLength(0); k++)
            {
                double arg = (B[k, 0] * D + B[k, 1] * M + B[k, 2] * Mp + B[k, 3] * F) * D2R;
                double e = Math.Abs(B[k, 1]) == 1 ? E : 1.0;
                sb += B[k, 4] * e * Math.Sin(arg);
            }
            sl += 3958 * Math.Sin(A1 * D2R) + 1962 * Math.Sin((Lp - F) * D2R) + 318 * Math.Sin(A2 * D2R);
            sb += -2235 * Math.Sin(Lp * D2R) + 382 * Math.Sin(A3 * D2R) + 175 * Math.Sin((A1 - F) * D2R)
                  + 175 * Math.Sin((A1 + F) * D2R) + 127 * Math.Sin((Lp - Mp) * D2R) - 115 * Math.Sin((Lp + Mp) * D2R);

            double lonDate = Lp + sl * 1e-6;
            // Ekuinoks tanggal → J2000: kurangi presesi umum dalam bujur (5029,0966″/abad).
            double lonJ2000 = lonDate - (1.3969713 * T + 0.0003086 * T * T);
            lonRad = Math.IEEERemainder(lonJ2000 * D2R, 2.0 * Math.PI);
            latRad = sb * 1e-6 * D2R;
            distanceKm = 385000.56 + sr * 1e-3;
        }

        /// <summary>Simpul naik (J2000, derajat) dan argumen perigee rata-rata (derajat) — untuk memutar garis orbit.</summary>
        public static void MeanNodeAndPerigee(double daysSinceJ2000Ut, out double nodeDeg, out double argPerigeeDeg, out double meanAnomalyDeg)
        {
            double T = (daysSinceJ2000Ut + DeltaTSeconds / 86400.0) / 36525.0;
            double node = 125.0445479 - 1934.1362891 * T - 1.3969713 * T;   // ekuinoks J2000
            double perigeeLon = 83.3532465 + 4069.0137287 * T - 1.3969713 * T;
            nodeDeg = node;
            argPerigeeDeg = perigeeLon - node;
            meanAnomalyDeg = 134.9633964 + 477198.8675055 * T;
        }
    }
}
