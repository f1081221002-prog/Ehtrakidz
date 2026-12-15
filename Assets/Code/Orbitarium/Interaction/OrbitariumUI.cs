using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Kontrol tambahan Orbitarium: tanggal simulasi, tingkat grafis, dan dua tombol komet Halley.
    /// Pemilihan objek, waktu, dan informasi ditangani <see cref="OrbitariumView"/> dan <see cref="TimeControls"/>.
    /// </summary>
    public class OrbitariumUI : MonoBehaviour
    {
        private static readonly string[] Months =
            { "Januari", "Februari", "Maret", "April", "Mei", "Juni", "Juli", "Agustus", "September", "Oktober", "November", "Desember" };

        [SerializeField] private SimulationClock clock;
        [SerializeField] private OrbitCameraController cameraController;
        [SerializeField] private TMP_Text dateLabel;

        [Header("Grafis")]
        [SerializeField] private GraphicsTierManager graphics;
        [SerializeField] private Button graphicsButton;
        [SerializeField] private TMP_Text graphicsLabel;

        [Header("Komet (hanya muncul saat komet dipilih)")]
        [SerializeField] private RectTransform cometRow;
        [SerializeField] private PlanetBody comet;
        [SerializeField] private Button cometJumpButton;
        [SerializeField] private Button cometNowButton;
        [Tooltip("Lompat ke sekian hari SEBELUM perihelion berikutnya (ekor sedang tumbuh).")]
        [SerializeField] private float cometDaysBeforePerihelion = 60f;
        [Tooltip("Kecepatan waktu setelah lompat (hari/detik) agar lintasan dekat Matahari bisa diamati.")]
        [SerializeField] private float cometJumpDaysPerSecond = 2f;

        private int lastDateKey = int.MinValue;

        public Button GraphicsButton => graphicsButton;
        public Button CometJumpButton => cometJumpButton;
        public Button CometNowButton => cometNowButton;

        public void Configure(SimulationClock simulationClock, OrbitCameraController controller, GraphicsTierManager manager, PlanetBody cometBody)
        {
            clock = simulationClock;
            cameraController = controller;
            graphics = manager;
            comet = cometBody;
        }

        private void Start()
        {
            double perihelion = NextPerihelionDays(comet.Data, KeplerOrbit.DaysSinceJ2000(DateTime.UtcNow));
            int year = new DateTime(2000, 1, 1, 12, 0, 0, DateTimeKind.Utc).AddDays(perihelion).Year;
            cometJumpButton.GetComponentInChildren<TMP_Text>().text = "Lompat ke " + year + " (dekat Matahari)";
            cometJumpButton.onClick.AddListener(JumpToComet);
            cometNowButton.onClick.AddListener(CometToday);
            cameraController.FocusChanged += _ => RefreshComet();
            graphicsButton.onClick.AddListener(CycleGraphics);
            graphics.Changed += RefreshGraphics;
            RefreshComet();
            RefreshGraphics();
        }

        private void Update()
        {
            // Teks hanya diperbarui saat tanggal berubah (hindari alokasi string setiap frame).
            var d = clock.CurrentDateUtc;
            int key = d.Year * 400 + d.Month * 32 + d.Day;
            if (key == lastDateKey) return;
            lastDateKey = key;
            dateLabel.text = d.Day + " " + Months[d.Month - 1] + " " + d.Year;
        }

        // ---------------- Grafis ----------------

        public static string TierName(GraphicsTier t) => t == GraphicsTier.Low ? "Rendah" : t == GraphicsTier.High ? "Tinggi" : "Sedang";

        /// <summary>Urutan menu: Rendah → Sedang → Tinggi → Rendah.</summary>
        private void CycleGraphics()
        {
            var next = graphics.Tier == GraphicsTier.Low ? GraphicsTier.Medium
                     : graphics.Tier == GraphicsTier.Medium ? GraphicsTier.High : GraphicsTier.Low;
            graphics.SetTier(next);
        }

        private void RefreshGraphics() => graphicsLabel.text = "Grafis: " + TierName(graphics.Tier);

        // ---------------- Komet ----------------

        /// <summary>Hari sejak J2000 untuk perihelion pertama SETELAH tanggal nyata hari ini.</summary>
        public static double NextPerihelionDays(PlanetData d, double afterDays)
        {
            double n = 360.0 / d.orbitalPeriodDays;
            double peri0 = (d.longitudePerihelionDeg - d.meanLongitudeJ2000Deg) / n;   // M = 0
            double k = Math.Ceiling((afterDays - peri0) / d.orbitalPeriodDays);
            return peri0 + k * d.orbitalPeriodDays;
        }

        private void JumpToComet()
        {
            double peri = NextPerihelionDays(comet.Data, KeplerOrbit.DaysSinceJ2000(DateTime.UtcNow));
            clock.SetDaysSinceJ2000(peri - cometDaysBeforePerihelion);
            clock.SetDaysPerSecond(cometJumpDaysPerSecond);
            clock.Resume();
            RefocusComet();
        }

        private void CometToday()
        {
            clock.SetDate(DateTime.UtcNow);
            clock.SetDaysPerSecond(clock.Settings.defaultDaysPerSecond);
            RefocusComet();
        }

        private void RefocusComet()
        {
            comet.UpdatePose(clock.DaysSinceJ2000);   // posisi baru dulu, lalu bingkai kamera (panjang ekor)
            cameraController.FocusOn(comet);
            cameraController.SnapImmediately();
        }

        private void RefreshComet()
        {
            var focus = cameraController.CurrentFocus;
            cometRow.gameObject.SetActive(focus != null && focus.SystemId == comet.Data.bodyId);
        }
    }
}
