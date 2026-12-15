using System;
using System.Globalization;
using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Jam simulasi: menyimpan waktu dalam "hari sejak J2000" (double) sehingga posisi planet deterministik.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public class SimulationClock : MonoBehaviour
    {
        [SerializeField] private SimulationSettings settings;
        [SerializeField] private bool startPaused;

        public SimulationSettings Settings => settings;
        public double DaysSinceJ2000 { get; private set; }
        public float DaysPerSecond { get; private set; }
        public bool IsPaused { get; private set; }
        /// <summary>
        /// Kecepatan yang dipakai memajukan jam di frame ini. Tombol kecepatan ditekan SETELAH jam maju, jadi putaran harus
        /// memakai nilai ini, bukan DaysPerSecond; kalau tidak, satu frame tercampur dua kecepatan dan benda meloncat.
        /// </summary>
        public float StepRate { get; private set; }
        /// <summary>Hari simulasi yang ditambahkan jam di frame ini (0 saat berhenti).</summary>
        public double StepDays { get; private set; }

        private const float LongestStep = 0.1f;   // frame tersendat tidak membuat planet melompat jauh

        public event Action<bool> PauseChanged;

        private void Awake()
        {
            StepRate = DaysPerSecond = settings != null ? settings.defaultDaysPerSecond : 10f;
            DaysSinceJ2000 = InitialDays(settings);
            IsPaused = startPaused;
        }

        private void Update()
        {
            StepRate = DaysPerSecond;
            StepDays = IsPaused ? 0.0 : (double)Mathf.Min(Time.deltaTime, LongestStep) * DaysPerSecond;
            DaysSinceJ2000 += StepDays;
        }

        public void Pause() => SetPaused(true);
        public void Resume() => SetPaused(false);
        public void TogglePause() => SetPaused(!IsPaused);

        public void SetPaused(bool paused)
        {
            if (IsPaused == paused) return;
            IsPaused = paused;
            PauseChanged?.Invoke(paused);
        }

        public void SetDaysPerSecond(float value)
        {
            if (settings != null) value = Mathf.Clamp(value, settings.minDaysPerSecond, settings.maxDaysPerSecond);
            DaysPerSecond = value;
        }

        public void SetDate(DateTime utc) => DaysSinceJ2000 = KeplerOrbit.DaysSinceJ2000(utc);
        public void SetDaysSinceJ2000(double days) => DaysSinceJ2000 = days;

        public DateTime CurrentDateUtc =>
            new DateTime(2000, 1, 1, 12, 0, 0, DateTimeKind.Utc).AddDays(Math.Max(-3.0e6, Math.Min(3.0e6, DaysSinceJ2000)));

        public static double InitialDays(SimulationSettings s)
        {
            if (s == null || s.startAtCurrentDate) return KeplerOrbit.DaysSinceJ2000(DateTime.UtcNow);
            if (DateTime.TryParseExact(s.startDateUtc, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d))
                return KeplerOrbit.DaysSinceJ2000(d);
            return 0.0;
        }
    }
}
