using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Pengendali UI 2D Orbitarium: judul objek, tombol berikutnya/sebelumnya, dan tiga header
    /// (informasi, satelit, trivia). Tidak bergantung pada scene 3D: <see cref="OrbitariumView"/>
    /// mendengarkan <see cref="BodySelected"/> dan <see cref="SatelliteSelected"/> lalu menggerakkan kamera.
    /// </summary>
    public class OrbitariumInfoUI : MonoBehaviour
    {
        public enum Tab { Information, Satellites, Trivia }

        [Tooltip("Urut dari yang paling dekat ke Matahari.")]
        [SerializeField] private List<BodyInfo> bodies = new List<BodyInfo>();

        [Header("Judul objek")]
        [SerializeField] private TMP_Text titleText;
        [Tooltip("Efek cahaya di belakang judul; lebarnya mengikuti panjang nama.")]
        [SerializeField] private TitleGlow titleGlow;
        [SerializeField] private TMP_Text shortDescriptionText;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button backButton;
        [Tooltip("Daerah kosong di antara tombol Back dan Next untuk objek 3D.")]
        [SerializeField] private RectTransform area3D;

        [Header("Tombol header")]
        [SerializeField] private HeaderTab informationTab;
        [SerializeField] private HeaderTab satellitesTab;
        [SerializeField] private HeaderTab triviaTab;
        [SerializeField] private HeaderHighlight headerHighlight;
        [SerializeField] private GameObject informationContent;
        [SerializeField] private GameObject satellitesContent;
        [SerializeField] private GameObject triviaContent;

        [Header("Header 1")]
        [SerializeField] private InfoCard diameterCard;
        [SerializeField] private InfoCard revolutionCard;
        [SerializeField] private InfoCard temperatureCard;
        [SerializeField] private InfoCard rotationCard;
        [SerializeField] private InfoCard sunDistanceCard;
        [SerializeField] private InfoCard moonCountCard;

        [Header("Header 2")]
        [SerializeField] private TMP_Text moonsTitleText;
        [SerializeField] private TMP_Text moonsDescriptionText;
        [SerializeField] private TMP_Text moonsCountText;
        [SerializeField] private RectTransform satelliteArea;
        [SerializeField] private SatelliteButton satelliteButtonPrefab;
        [SerializeField] private float satelliteSpacing = 48f;
        [SerializeField] private SatellitePanel satellitePanel;

        [Header("Header 3")]
        [SerializeField] private TMP_Text triviaText;
        [SerializeField] private Button refreshButton;

        private readonly List<SatelliteButton> satelliteButtons = new List<SatelliteButton>();
        private readonly List<int> triviaBag = new List<int>();
        private readonly Vector3[] areaCorners = new Vector3[4];
        private int bodyIndex = -1;
        private int lastTrivia = -1;
        private bool satelliteFocused;

        /// <summary>bodyId objek yang harus dilihat kamera (Sun, Mercury, ..., Ceres, ..., Halley).</summary>
        public event Action<string> BodySelected;
        /// <summary>satelliteId satelit yang harus dilihat kamera.</summary>
        public event Action<string> SatelliteSelected;

        public IReadOnlyList<BodyInfo> Bodies => bodies;
        public BodyInfo Current => bodyIndex >= 0 ? bodies[bodyIndex] : null;
        public Tab CurrentTab { get; private set; }
        /// <summary>Null selama belum ada satelit yang dipilih.</summary>
        public string SelectedSatelliteId { get; private set; }
        public string CurrentTrivia => triviaText.text;

        /// <summary>Daerah objek 3D dalam koordinat viewport (0..1), untuk menempatkan objek di antara Back dan Next.</summary>
        public Rect Area3DViewport
        {
            get
            {
                var c = areaCorners;
                area3D.GetWorldCorners(c);   // canvas Overlay: koordinat dunia = piksel layar
                return Rect.MinMaxRect(c[0].x / Screen.width, c[0].y / Screen.height, c[2].x / Screen.width, c[2].y / Screen.height);
            }
        }

        private void Awake()
        {
            nextButton.onClick.AddListener(() => Step(1));
            backButton.onClick.AddListener(() => Step(-1));
            informationTab.Button.onClick.AddListener(() => ShowTab(Tab.Information));
            satellitesTab.Button.onClick.AddListener(() => ShowTab(Tab.Satellites));
            triviaTab.Button.onClick.AddListener(() => ShowTab(Tab.Trivia));
            refreshButton.onClick.AddListener(ShowRandomTrivia);
        }

        /// <summary>Pindah ke objek berikutnya (+1) atau sebelumnya (-1); setelah yang terakhir kembali ke awal.</summary>
        public void Step(int direction) => ShowBody((bodyIndex + direction + bodies.Count) % bodies.Count);

        /// <summary>Tampilkan objek menurut bodyId (mis. saat planet 3D diketuk). False jika tidak ada.</summary>
        public bool ShowBody(string bodyId)
        {
            int i = bodies.FindIndex(b => b.bodyId == bodyId);
            if (i < 0) return false;
            ShowBody(i);
            return true;
        }

        public void ShowBody(int index)
        {
            Fill(index);
            BodySelected?.Invoke(Current.bodyId);
        }

        /// <summary>Tampilkan satelit di header 2 objek induknya (mis. saat satelit 3D diketuk).</summary>
        public bool ShowSatellite(string bodyId, string satelliteId)
        {
            int i = bodies.FindIndex(b => b.bodyId == bodyId);
            int slot = i < 0 ? -1 : bodies[i].satellites.FindIndex(s => s.satelliteId == satelliteId);
            if (slot < 0) return false;
            Fill(i);
            ApplyTab(Tab.Satellites);
            SelectSatellite(slot);
            return true;
        }

        private void Fill(int index)
        {
            bodyIndex = index;
            lastTrivia = -1;
            triviaBag.Clear();
            satelliteFocused = false;
            var body = Current;

            ShowTitle(body.title, body.shortDescription);

            diameterCard.SetValue(body.diameter);
            revolutionCard.SetValue(body.revolution);
            temperatureCard.SetLabel(body.temperatureLabel);
            temperatureCard.SetValue(body.temperature);
            rotationCard.SetValue(body.rotation);
            sunDistanceCard.SetValue(body.sunDistance);
            moonCountCard.SetValue(body.MoonCountText);

            RefreshSatellites(body);
            ShowRandomTrivia();
            ApplyTab(CurrentTab == Tab.Satellites && !body.HasSatellites ? Tab.Information : CurrentTab);
        }

        /// <summary>Judul selalu menyebut objek yang sedang terlihat: planet, atau satelit yang dipilih.</summary>
        private void ShowTitle(string title, string description)
        {
            titleText.text = title;
            titleGlow.Fit(titleText);
            shortDescriptionText.text = description;
        }

        public void ShowTab(Tab tab)
        {
            if (tab == Tab.Satellites && !Current.HasSatellites) return;
            ApplyTab(tab);
            // Keluar dari daftar satelit: kamera dan judul kembali ke objek induknya, karena informasi dan trivia hanya tentang induk.
            if (tab != Tab.Satellites && satelliteFocused)
            {
                satelliteFocused = false;
                ClearSatellite();
                ShowTitle(Current.title, Current.shortDescription);
                BodySelected?.Invoke(Current.bodyId);
            }
        }

        private void ApplyTab(Tab tab)
        {
            CurrentTab = tab;
            informationTab.SetState(tab == Tab.Information, true);
            satellitesTab.SetState(tab == Tab.Satellites, Current.HasSatellites);
            triviaTab.SetState(tab == Tab.Trivia, true);
            headerHighlight.MoveTo(tab == Tab.Information ? informationTab : tab == Tab.Satellites ? satellitesTab : triviaTab);
            informationContent.SetActive(tab == Tab.Information);
            satellitesContent.SetActive(tab == Tab.Satellites);
            triviaContent.SetActive(tab == Tab.Trivia);
        }

        private void RefreshSatellites(BodyInfo body)
        {
            SelectedSatelliteId = null;
            int count = body.satellites.Count;
            while (satelliteButtons.Count < count)
            {
                var created = Instantiate(satelliteButtonPrefab, satelliteArea, false);
                int slot = satelliteButtons.Count;
                created.Button.onClick.AddListener(() => SelectSatellite(slot));
                satelliteButtons.Add(created);
            }
            for (int i = 0; i < satelliteButtons.Count; i++) satelliteButtons[i].gameObject.SetActive(i < count);
            if (count == 0) return;

            moonsTitleText.text = "Satelit " + body.title;
            moonsDescriptionText.text = body.moonsDescription;
            moonsCountText.text = body.MoonCountText;

            // Berjajar dari titik tengah area; diperkecil bersama-sama hanya jika tidak muat.
            Vector2 size = satelliteButtons[0].Rect.sizeDelta;
            float total = count * size.x + (count - 1) * satelliteSpacing;
            float scale = Mathf.Min(1f, satelliteArea.rect.width / total, satelliteArea.rect.height / size.y);
            for (int i = 0; i < count; i++)
            {
                var rect = satelliteButtons[i].Rect;
                rect.localScale = Vector3.one * scale;
                rect.anchoredPosition = new Vector2((i - (count - 1) * 0.5f) * (size.x + satelliteSpacing) * scale, 0f);
                satelliteButtons[i].Show(body.satellites[i]);
            }
            ClearSatellite();
        }

        /// <summary>Belum ada satelit yang dipilih: tidak ada tombol yang bercahaya dan panel bawah kosong.</summary>
        private void ClearSatellite()
        {
            SelectedSatelliteId = null;
            foreach (var b in satelliteButtons) b.SetSelected(false, false);
            satellitePanel.Clear();
        }

        private void HighlightSatellite(int slot)
        {
            var satellite = Current.satellites[slot];
            SelectedSatelliteId = satellite.satelliteId;
            for (int i = 0; i < satelliteButtons.Count; i++) satelliteButtons[i].SetSelected(i == slot, i != slot);
            satellitePanel.Show(satellite);
            ShowTitle(satellite.displayName, satellite.shortDescription);
        }

        private void SelectSatellite(int slot)
        {
            HighlightSatellite(slot);
            satelliteFocused = true;
            SatelliteSelected?.Invoke(SelectedSatelliteId);
        }

        /// <summary>Trivia acak tanpa pengulangan sampai semua trivia objek ini pernah muncul.</summary>
        public void ShowRandomTrivia()
        {
            var list = Current.trivia;
            if (list.Count == 0) { triviaText.text = ""; return; }
            if (triviaBag.Count == 0)
                for (int i = 0; i < list.Count; i++) if (i != lastTrivia || list.Count == 1) triviaBag.Add(i);
            int pick = UnityEngine.Random.Range(0, triviaBag.Count);
            lastTrivia = triviaBag[pick];
            triviaBag.RemoveAt(pick);
            triviaText.text = list[lastTrivia].text;
        }
    }
}
