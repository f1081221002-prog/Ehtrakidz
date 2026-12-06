using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// UI Orbitarium untuk anak: jeda/mainkan, slider kecepatan waktu, tanggal simulasi,
    /// tombol fokus Matahari & planet, tombol "Lihat Semua", dan nama benda yang sedang difokus.
    /// Semua referensi diisi oleh builder (OrbitariumUIBuilder).
    /// </summary>
    public class OrbitariumUI : MonoBehaviour
    {
        private static readonly string[] Months =
            { "Januari", "Februari", "Maret", "April", "Mei", "Juni", "Juli", "Agustus", "September", "Oktober", "November", "Desember" };

        [Serializable]
        public class FocusButton
        {
            public Button button;
            public PlanetBody planet;   // null = Matahari
        }

        [Serializable]
        public class MoonButton
        {
            public Button button;
            public SatelliteBody satellite;
        }

        [SerializeField] private RectTransform moonRow;
        [SerializeField] private List<MoonButton> moonButtons = new List<MoonButton>();

        public IReadOnlyList<MoonButton> MoonButtons => moonButtons;

        public void ConfigureMoons(RectTransform row, List<MoonButton> buttons)
        {
            moonRow = row; moonButtons = buttons;
        }

        /// <summary>Tampilkan tombol satelit milik sistem planet yang sedang difokus.</summary>
        private void RefreshMoons()
        {
            if (moonRow == null) return;
            var focus = cameraController.CurrentFocus;
            string system = focus != null ? focus.SystemId : null;
            int shown = 0;
            foreach (var mb in moonButtons)
            {
                bool show = system != null && mb.satellite != null && mb.satellite.Data.parentId == system;
                if (mb.button.gameObject.activeSelf != show) mb.button.gameObject.SetActive(show);
                if (show) shown++;
            }
            moonRow.gameObject.SetActive(shown > 0);
        }

        [Header("Komet (kontekstual)")]
        [SerializeField] private RectTransform cometRow;
        [SerializeField] private PlanetBody comet;
        [SerializeField] private Button cometJumpButton;
        [SerializeField] private Button cometNowButton;
        [Tooltip("Lompat ke sekian hari SEBELUM perihelion berikutnya (ekor sedang tumbuh).")]
        [SerializeField] private float cometDaysBeforePerihelion = 60f;
        [Tooltip("Kecepatan waktu setelah lompat (hari/detik) agar lintasan dekat Matahari bisa diamati.")]
        [SerializeField] private float cometJumpDaysPerSecond = 2f;

        public Button CometJumpButton => cometJumpButton;
        public Button CometNowButton => cometNowButton;

        public void ConfigureComet(RectTransform row, PlanetBody cometBody, Button jump, Button now)
        {
            cometRow = row; comet = cometBody; cometJumpButton = jump; cometNowButton = now;
        }

        /// <summary>Hari sejak J2000 untuk perihelion pertama SETELAH tanggal nyata hari ini.</summary>
        public static double NextPerihelionDays(PlanetData d, double afterDays)
        {
            double n = 360.0 / d.orbitalPeriodDays;
            double peri0 = (d.longitudePerihelionDeg - d.meanLongitudeJ2000Deg) / n;   // M = 0
            double k = System.Math.Ceiling((afterDays - peri0) / d.orbitalPeriodDays);
            return peri0 + k * d.orbitalPeriodDays;
        }

        private void JumpToComet()
        {
            double peri = NextPerihelionDays(comet.Data, KeplerOrbit.DaysSinceJ2000(DateTime.UtcNow));
            clock.SetDaysSinceJ2000(peri - cometDaysBeforePerihelion);
            clock.SetDaysPerSecond(cometJumpDaysPerSecond);
            speedSlider.SetValueWithoutNotify(SliderFromSpeed(clock.DaysPerSecond));
            clock.Resume();
            RefocusComet();
        }

        private void CometToday()
        {
            clock.SetDate(DateTime.UtcNow);
            clock.SetDaysPerSecond(clock.Settings.defaultDaysPerSecond);
            speedSlider.SetValueWithoutNotify(SliderFromSpeed(clock.DaysPerSecond));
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
            if (cometRow == null) return;
            var focus = cameraController.CurrentFocus;
            bool show = comet != null && focus != null && focus.SystemId == comet.Data.bodyId;
            if (cometRow.gameObject.activeSelf != show) cometRow.gameObject.SetActive(show);
        }

        [SerializeField] private SimulationClock clock;
        [SerializeField] private OrbitCameraController cameraController;
        [SerializeField] private Button pauseButton;
        [SerializeField] private TMP_Text pauseLabel;
        [SerializeField] private Slider speedSlider;
        [SerializeField] private TMP_Text speedLabel;
        [SerializeField] private TMP_Text dateLabel;
        [SerializeField] private TMP_Text focusTitle;
        [SerializeField] private Button overviewButton;
        [SerializeField] private List<FocusButton> focusButtons = new List<FocusButton>();
        [SerializeField] private GraphicsTierManager graphics;
        [SerializeField] private Button graphicsButton;
        [SerializeField] private TMP_Text graphicsLabel;

        public Button PauseButton => pauseButton;
        public Button GraphicsButton => graphicsButton;

        public void ConfigureGraphics(GraphicsTierManager manager, Button button, TMP_Text label)
        {
            graphics = manager; graphicsButton = button; graphicsLabel = label;
        }

        public static string TierName(GraphicsTier t) => t == GraphicsTier.Low ? "Rendah" : t == GraphicsTier.High ? "Tinggi" : "Sedang";

        /// <summary>Urutan menu: Rendah → Sedang → Tinggi → Rendah.</summary>
        private void CycleGraphics()
        {
            var next = graphics.Tier == GraphicsTier.Low ? GraphicsTier.Medium
                     : graphics.Tier == GraphicsTier.Medium ? GraphicsTier.High : GraphicsTier.Low;
            graphics.SetTier(next);
        }

        private void RefreshGraphics()
        {
            if (graphics == null || graphicsLabel == null) return;
            graphicsLabel.text = "Grafis: " + TierName(graphics.Tier);
        }
        public Slider SpeedSlider => speedSlider;
        public Button OverviewButton => overviewButton;
        public IReadOnlyList<FocusButton> FocusButtons => focusButtons;

        public void Configure(SimulationClock simulationClock, OrbitCameraController controller, Button pause, TMP_Text pauseText,
            Slider speed, TMP_Text speedText, TMP_Text dateText, TMP_Text title, Button overview, List<FocusButton> buttons)
        {
            clock = simulationClock; cameraController = controller; pauseButton = pause; pauseLabel = pauseText;
            speedSlider = speed; speedLabel = speedText; dateLabel = dateText; focusTitle = title; overviewButton = overview;
            focusButtons = buttons;
        }

        private void Start()
        {
            pauseButton.onClick.AddListener(() => clock.TogglePause());
            speedSlider.minValue = 0f; speedSlider.maxValue = 1f;
            speedSlider.SetValueWithoutNotify(SliderFromSpeed(clock.DaysPerSecond));
            speedSlider.onValueChanged.AddListener(v => clock.SetDaysPerSecond(SpeedFromSlider(v)));
            overviewButton.onClick.AddListener(() => cameraController.ShowOverview());
            foreach (var fb in focusButtons)
            {
                var planet = fb.planet;
                fb.button.onClick.AddListener(() =>
                {
                    if (planet != null) cameraController.FocusOn(planet); else cameraController.FocusOnSun();
                });
            }
            foreach (var mb in moonButtons)
            {
                var sat = mb.satellite;
                mb.button.onClick.AddListener(() => cameraController.FocusOn(sat));
            }
            if (comet != null && cometJumpButton != null)
            {
                double peri = NextPerihelionDays(comet.Data, KeplerOrbit.DaysSinceJ2000(DateTime.UtcNow));
                var label = cometJumpButton.GetComponentInChildren<TMP_Text>();
                if (label != null) label.text = "Lompat ke " + new DateTime(2000, 1, 1, 12, 0, 0, DateTimeKind.Utc).AddDays(peri).Year + " (dekat Matahari)";
                cometJumpButton.onClick.AddListener(JumpToComet);
            }
            if (comet != null && cometNowButton != null) cometNowButton.onClick.AddListener(CometToday);
            clock.PauseChanged += _ => Refresh();
            cameraController.FocusChanged += _ => Refresh();
            if (graphics != null && graphicsButton != null)
            {
                graphicsButton.onClick.AddListener(CycleGraphics);
                graphics.Changed += RefreshGraphics;
            }
            Refresh();
            RefreshGraphics();
        }

        private int lastDateKey = int.MinValue;
        private float lastSpeed = float.NaN;

        private void Update()
        {
            // Teks hanya diperbarui saat nilainya berubah (hindari alokasi string/GC setiap frame).
            var d = clock.CurrentDateUtc;
            int key = d.Year * 400 + d.Month * 32 + d.Day;
            if (key != lastDateKey)
            {
                lastDateKey = key;
                dateLabel.text = d.Day + " " + Months[d.Month - 1] + " " + d.Year;
            }
            float dps = clock.DaysPerSecond;
            if (!Mathf.Approximately(dps, lastSpeed))
            {
                lastSpeed = dps;
                speedLabel.text = SpeedText(dps);
            }
        }

        private void Refresh()
        {
            pauseLabel.text = clock.IsPaused ? "MAINKAN" : "JEDA";
            var t = cameraController.Target;
            var focus = cameraController.CurrentFocus;
            focusTitle.text = t == null ? "Tata Surya" : focus != null ? focus.FocusTitle : "Matahari";
            overviewButton.gameObject.SetActive(t != null);
            RefreshMoons();
            RefreshComet();
        }

        // Slider logaritmik: 0 → min, 1 → max hari/detik.
        private float SpeedFromSlider(float v)
        {
            var s = clock.Settings;
            return Mathf.Exp(Mathf.Lerp(Mathf.Log(s.minDaysPerSecond), Mathf.Log(s.maxDaysPerSecond), v));
        }

        private float SliderFromSpeed(float dps)
        {
            var s = clock.Settings;
            return Mathf.InverseLerp(Mathf.Log(s.minDaysPerSecond), Mathf.Log(s.maxDaysPerSecond), Mathf.Log(Mathf.Max(dps, 1e-4f)));
        }

        public static string SpeedText(float daysPerSecond)
        {
            if (daysPerSecond < 1f) return "1 detik = " + Mathf.RoundToInt(daysPerSecond * 24f) + " jam";
            if (daysPerSecond < 60f) return "1 detik = " + Mathf.RoundToInt(daysPerSecond) + " hari";
            if (daysPerSecond < 300f) return "1 detik = " + Mathf.RoundToInt(daysPerSecond / 30.44f) + " bulan";
            return "1 detik = " + (daysPerSecond / 365.25f).ToString("0.#") + " tahun";
        }
    }
}
