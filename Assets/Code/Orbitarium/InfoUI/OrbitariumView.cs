using System;
using UnityEngine;
using UnityEngine.UI;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Mengatur dua tampilan Orbitarium dan perpindahannya:
    /// keseluruhan (Panel Seleksi) dan satu objek (Informasi panel + tombol mata + tombol Kembali).
    /// Juga penghubung dua arah antara UI 2D dan kamera 3D: klik di UI menggerakkan kamera,
    /// ketukan pada objek 3D membuka informasinya.
    /// </summary>
    public class OrbitariumView : MonoBehaviour
    {
        /// <summary>Bagian UI yang muncul/hilang sambil bergeser dan memudar.</summary>
        [Serializable]
        public class Panel
        {
            public CanvasGroup group;
            [Tooltip("Geseran dari posisi asli saat tersembunyi.")]
            public Vector2 hiddenOffset;
            /// <summary>
            /// Saat tersembunyi objeknya tetap aktif dengan alpha 0 (tidak digambar). Untuk panel berisi banyak kartu dan teks:
            /// mengaktifkannya kembali membuat Unity menyusun ulang semuanya dan layar berhenti 18-109 ms setiap kali.
            /// </summary>
            [NonSerialized] public bool keepActive;

            private RectTransform rect;
            private Vector2 rest;
            private float t;

            public bool Shown { get; private set; }
            /// <summary>0 = tersembunyi, 1 = tampil penuh (sudah dihaluskan).</summary>
            public float Amount => Mathf.SmoothStep(0f, 1f, t);
            public Vector2 CurrentOffset => hiddenOffset * (1f - Amount);
            public bool IsMoving => t != (Shown ? 1f : 0f);

            public void Init()
            {
                rect = (RectTransform)group.transform;
                rest = rect.anchoredPosition;
            }

            public void Set(bool shown)
            {
                Shown = shown;
                group.blocksRaycasts = group.interactable = shown;   // yang sedang menghilang tidak bisa diklik
            }

            public void Step(float delta) => Step(delta, delta);

            public void Step(float showDelta, float hideDelta)
            {
                t = Mathf.MoveTowards(t, Shown ? 1f : 0f, Shown ? showDelta : hideDelta);
                rect.anchoredPosition = rest + CurrentOffset;
                group.alpha = Amount;
                bool active = keepActive || t > 0f;
                if (group.gameObject.activeSelf != active) group.gameObject.SetActive(active);
            }
        }

        [SerializeField] private OrbitCameraController cameraController;
        [SerializeField] private BodyIsolation isolation;
        [SerializeField] private Canvas canvas;
        [SerializeField] private OrbitariumInfoUI info;
        [SerializeField] private BodySelectorPanel selector;

        [Header("Bagian yang muncul dan hilang")]
        [SerializeField] private Panel selectorPanel;
        [SerializeField] private Panel infoPanel;
        [SerializeField] private Panel backPanel;
        [SerializeField] private Panel eyePanel;
        [Tooltip("Lama animasi panel. Tombol Kembali tidak ikut: langsung muncul/hilang.")]
        [SerializeField] private float seconds = 0.45f;
        [Tooltip("Lama panel informasi menghilang. Lebih singkat dari gerak objek ke tengah, supaya tidak tertimpa.")]
        [SerializeField] private float infoHideSeconds = 0.18f;
        [Tooltip("Tombol mata menampilkan panel: jeda supaya objek menyingkir dulu.")]
        [SerializeField] private float infoShowDelay = 0.35f;

        [Header("Tombol")]
        [SerializeField] private Button backButton;
        [SerializeField] private Button eyeButton;
        [Tooltip("Tampil saat panel informasi tersembunyi (klik = tampilkan).")]
        [SerializeField] private GameObject eyeOpenIcon;
        [Tooltip("Tampil saat panel informasi terlihat (klik = sembunyikan).")]
        [SerializeField] private GameObject eyeClosedIcon;

        [Header("Tombol waktu")]
        [SerializeField] private RectTransform[] timeButtons;
        [Tooltip("Geseran tombol waktu ke tempat tombol mata saat tombol mata tidak ada.")]
        [SerializeField] private float timeShift = 124f;

        private Vector2[] timeRest;
        private bool syncing;
        private Action closeAr;
        private float infoDelay;

        /// <summary>True saat satu objek dipilih; false saat keseluruhan Orbitarium ditampilkan.</summary>
        public bool IsBodyOpen { get; private set; }
        /// <summary>True jika panel informasi disembunyikan lewat tombol mata.</summary>
        public bool IsInfoHidden { get; private set; }
        public bool IsMoving => selectorPanel.IsMoving || infoPanel.IsMoving || backPanel.IsMoving || eyePanel.IsMoving;
        /// <summary>True selama mode AR: hanya tombol Kembali dan tombol waktu yang tampil.</summary>
        public bool IsArOpen { get; private set; }
        public Button BackButton => backButton;
        public Button EyeButton => eyeButton;

        public void Configure(OrbitCameraController controller, BodyIsolation bodyIsolation)
        {
            cameraController = controller;
            isolation = bodyIsolation;
        }

        private void Awake()
        {
            timeRest = Array.ConvertAll(timeButtons, b => b.anchoredPosition);
            selectorPanel.keepActive = true;
            foreach (var p in new[] { selectorPanel, infoPanel, backPanel, eyePanel }) p.Init();

            selector.ItemClicked += id => info.ShowBody(id);
            info.BodySelected += id => MoveCamera(() => cameraController.FocusOnBody(id));
            info.SatelliteSelected += id => MoveCamera(() => cameraController.FocusOnSatellite(id), true);
            backButton.onClick.AddListener(() => { if (IsArOpen) closeAr(); else ShowOverview(); });
            eyeButton.onClick.AddListener(() => SetInfoHidden(!IsInfoHidden));

            Refresh();
            Step(float.MaxValue);
        }

        private void Start()
        {
            if (Loading.LoadingScreen.Active) Loading.LoadingScreen.Register(WarmUpInfo());
        }

        /// <summary>Di balik layar pemuatan: panel info disusun sekali tanpa terlihat, supaya kartu pertama langsung terbuka.</summary>
        private System.Collections.Generic.IEnumerator<float> WarmUpInfo()
        {
            infoPanel.keepActive = eyePanel.keepActive = true;
            for (int i = 1; i <= 3; i++) yield return i / 4f;
            infoPanel.keepActive = eyePanel.keepActive = false;
        }

        private void OnEnable() => cameraController.FocusChanged += OnCameraFocusChanged;
        private void OnDisable() => cameraController.FocusChanged -= OnCameraFocusChanged;

        private void Update() => Step(Time.unscaledDeltaTime);

        public void ShowOverview()
        {
            syncing = true;
            cameraController.ShowOverview();
            syncing = false;
            Close();
        }

        public void SetInfoHidden(bool hidden)
        {
            IsInfoHidden = hidden;
            infoDelay = hidden ? 0f : infoShowDelay;
            Refresh();
        }

        /// <summary>Dipanggil mode AR saat dibuka/ditutup; close = yang dilakukan tombol Kembali selama AR.</summary>
        public void SetArOpen(bool open, Action close)
        {
            IsArOpen = open;
            closeAr = close;
            infoDelay = 0f;
            Refresh();
        }

        /// <summary>UI memilih objek → kamera menuju ke sana.</summary>
        private void MoveCamera(Action focus, bool keepTab = false)
        {
            if (syncing) return;
            Open(keepTab);
            syncing = true;
            focus();
            syncing = false;
        }

        /// <summary>Objek 3D diketuk → buka informasinya.</summary>
        private void OnCameraFocusChanged(Transform target)
        {
            if (syncing) return;
            if (target == null) { Close(); return; }

            syncing = true;
            var satellite = target.GetComponentInParent<SatelliteBody>();
            var planet = target.GetComponent<PlanetBody>();
            if (satellite != null) info.ShowSatellite(satellite.Data.parentId, satellite.Data.satelliteId);
            else info.ShowBody(planet != null ? planet.Data.bodyId : "Sun");
            Open(satellite != null);
            syncing = false;
        }

        private void Open(bool keepTab = false)
        {
            bool fromOverview = !IsBodyOpen;
            IsBodyOpen = true;
            IsInfoHidden = false;
            infoDelay = 0f;
            if (fromOverview && !keepTab) info.ShowTab(OrbitariumInfoUI.Tab.Information);
            Refresh();
        }

        private void Close()
        {
            IsBodyOpen = false;
            IsInfoHidden = false;
            Refresh();
        }

        private void Refresh()
        {
            selectorPanel.Set(!IsBodyOpen);
            infoPanel.Set(IsBodyOpen && !IsInfoHidden && !IsArOpen);
            backPanel.Set(IsBodyOpen);
            eyePanel.Set(IsBodyOpen && !IsArOpen);
            if (!IsBodyOpen || IsArOpen) return;   // ikon mata tidak berganti saat sedang menghilang
            eyeOpenIcon.SetActive(IsInfoHidden);
            eyeClosedIcon.SetActive(!IsInfoHidden);
        }

        private void Step(float elapsed)
        {
            float delta = seconds > 0f ? elapsed / seconds : 1f;
            selectorPanel.Step(delta);
            infoDelay -= elapsed;
            infoPanel.Step(infoDelay > 0f ? 0f : delta, infoHideSeconds > 0f ? elapsed / infoHideSeconds : 1f);
            backPanel.Step(1f);   // tombol Kembali langsung muncul/hilang, tanpa animasi
            eyePanel.Step(delta);
            for (int i = 0; i < timeButtons.Length; i++)
                timeButtons[i].anchoredPosition = timeRest[i] + new Vector2(timeShift * (1f - eyePanel.Amount), 0f);

            // Panel informasi tampil: hanya objek yang dijelaskan yang terlihat, supaya tidak ramai.
            bool reading = IsBodyOpen && (!IsInfoHidden || IsArOpen);
            isolation.ShowOnly(reading ? cameraController.Target : null);
            cameraController.CanPick = !reading;

            if (IsArOpen) return;   // kamera dikendalikan mode AR
            if (!IsBodyOpen) cameraController.SetFrame(null);
            else if (!reading) cameraController.SetFrame(new Rect(0f, 0f, 1f, 1f));
            else cameraController.SetFrame(RestingArea());
        }

        /// <summary>Daerah objek 3D di posisi akhirnya, walaupun panel masih bergeser.</summary>
        private Rect RestingArea()
        {
            var area = info.Area3DViewport;
            var offset = infoPanel.CurrentOffset * canvas.scaleFactor;
            area.position -= new Vector2(offset.x / Screen.width, offset.y / Screen.height);
            return area;
        }
    }
}
