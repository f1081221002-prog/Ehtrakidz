using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Kamera orbit untuk sentuh (Input System) dan mouse:
    /// 1 jari / klik kiri = putar 360° seperti Google Earth (permukaan mengikuti arah jari), pinch / scroll = zoom,
    /// 2 jari / klik kanan = geser (hanya di tampilan penuh; objek yang dipilih terkunci di tengah supaya selalu berputar di tempat),
    /// ketuk / klik planet = fokus. Sentuhan yang dimulai di atas UI tidak menggerakkan kamera.
    /// Saat objek dipilih, kamera diarahkan ke sisi siangnya lalu DIAM terhadap ruang (hanya ikut berpindah bersama objek),
    /// sehingga putaran objek terlihat. Kamera tidak boleh ikut arah Matahari: di waktu cepat lajunya hampir sama dengan
    /// putaran Bumi yang ditampilkan, jadi Bumi tampak tidak berputar.
    /// Pindah dari satu objek ke objek lain = langsung loncat, tanpa kamera terbang (membuat pusing).
    /// Objek yang dipilih selalu diletakkan di titik nol dunia (seluruh tata surya digeser): ribuan unit dari titik nol,
    /// ketelitian angka float terlalu kasar untuk benda kecil, dan komet tampak bergetar.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(100)]
    public class OrbitCameraController : MonoBehaviour
    {
        [Header("Tampilan penuh")]
        [Tooltip("Jarak kamera = radius orbit terjauh (aphelion) × nilai ini. 2,55 → seluruh orbit tampak di atas Panel Seleksi (FOV 60°, pitch 45°).")]
        [SerializeField] private float overviewDistanceFactor = 2.55f;
        [SerializeField] private float overviewPitch = 45f;
        [SerializeField] private float overviewYaw = 0f;

        [Header("Batas")]
        [SerializeField] private float minDistance = 1.2f;
        [Tooltip("Zoom terjauh = jarak tampilan penuh × nilai ini.")]
        [SerializeField] private float maxDistanceFactor = 1.6f;

        private float overviewDistance = 600f;
        private float maxDistance = 960f;
        [SerializeField] private float minPitch = -85f;
        [SerializeField] private float maxPitch = 85f;

        [Header("Fokus")]
        [Tooltip("Jarak fokus = radius planet × nilai ini (cincin ikut diperhitungkan).")]
        [SerializeField] private float focusDistanceInRadii = 4.5f;
        [Tooltip("Sudut kamera dari arah Matahari saat fokus (derajat): 0 = tepat siang hari, 90 = terminator.")]
        [SerializeField] private float focusSunAngle = 40f;
        [SerializeField] private float focusPitch = 15f;
        [Tooltip("Sudut kamera dari arah Matahari saat fokus komet berekor (90 = tegak lurus ekor).")]
        [SerializeField] private float cometSideAngle = 95f;
        [Tooltip("Geser tampilan penuh ke atas (fraksi tinggi layar) agar tidak tertutup Panel Seleksi di bawah.")]
        [SerializeField] private float framingOffsetY = 0.115f;

        [Header("Kepekaan")]
        [SerializeField] private float rotateDegreesPerScreen = 540f;
        [Tooltip("Saat objek didekati: permukaan bergerak sekian kali gerak jari (1 = menempel di jari).")]
        [SerializeField] private float closeUpGain = 2.5f;
        [Tooltip("Kepekaan terendah saat sangat dekat, sebagai bagian dari kepekaan penuh.")]
        [SerializeField, Range(0f, 1f)] private float closeUpMinimum = 0.5f;
        [Tooltip("Kecepatan kamera menyusul jari saat diusap (makin besar makin langsung).")]
        [SerializeField] private float dragSmoothing = 30f;
        [Tooltip("Rem luncuran setelah jari diangkat (makin besar makin cepat berhenti).")]
        [SerializeField] private float glideDamping = 4.5f;
        [SerializeField] private float glideMaxDegreesPerSecond = 180f;
        [SerializeField] private float wheelZoomSpeed = 0.0015f;
        [SerializeField] private float smoothing = 10f;
        [SerializeField] private float tapMaxPixels = 14f;
        [SerializeField] private float tapMaxSeconds = 0.35f;
        [SerializeField] private float pickExtraPixels = 18f;

        [SerializeField] private SimulationSettings settings;

        private Camera cam;
        private PlanetBody[] planets = Array.Empty<PlanetBody>();
        private Transform sun;
        private Transform world;            // induk seluruh tata surya
        private SunBody sunBody;

        // Status yang diinginkan (input) dan status tampil (dihaluskan).
        private float yaw, pitch, distance;
        private float curYaw, curPitch, curDistance;
        private Vector3 pivotOffset, curPivot;
        private bool aimAtDaySide;          // fokus baru: yaw masih diukur dari arah Matahari, diubah ke arah dunia sekali
        private Transform target;
        private float targetRadius;
        private float targetExtent;         // radius termasuk cincin/ekor yang harus masuk bingkai
        private Rect? frame;                // daerah layar untuk objek fokus; null = seluruh layar
        private float baseDistance, fitScale = 1f;
        private Vector2 curShift;           // letak pivot di layar (-1..1 dari tengah)
        private float curFit;               // log pengali mundur supaya objek muat di bingkai
        [Tooltip("Lama objek bergeser ke bingkai baru (ke tengah / ke samping panel); mulai dan berhenti pelan.")]
        [SerializeField] private float frameMoveSeconds = 0.75f;
        private Vector2 shiftFrom, shiftTo;
        private float fitFrom, fitTo, frameT = 1f;
        [SerializeField] private float focusTransitionSeconds = 0.8f;
        private Vector3 transitionFrom;
        private float transitionT = 1f;     // 0..1; 1 = pivot menempel tepat di target
        private bool jump;                  // pindah antarobjek: langsung di posisi akhir

        private readonly HashSet<int> uiTouches = new HashSet<int>();
        private readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        private Vector2 mouseDownPos; private float mouseDownTime; private bool mouseDragging; private bool mouseOverUiAtDown;
        private readonly PinchZoom pinch = new PinchZoom();
        private Vector2 lastMid;
        private bool multiTouch;            // gerakan ini pernah memakai dua jari
        private bool afterPinch;            // satu jari tersisa setelah cubitan: belum memutar sampai benar-benar digeser
        private int restingId = -1;
        private Vector2 restingFrom;
        private bool held;                  // pandangan sedang dipegang jari/mouse
        private Vector2 frameTurn;          // putaran (yaw, pitch) dari usapan frame ini
        private Vector2 glide;              // kecepatan putar usapan, derajat/detik

        private SatelliteBody[] satellites = Array.Empty<SatelliteBody>();
        private AsteroidBelt belt;
        private PlanetBody beltFocus;     // Ceres: difokus saat sabuk asteroid diketuk
        private IFocusTarget currentFocus;

        public Transform Target => target;
        public IFocusTarget CurrentFocus => currentFocus;
        public PlanetBody TargetPlanet => target != null ? target.GetComponent<PlanetBody>() : null;
        public bool IsFocused => target != null;
        /// <summary>False = ketukan tidak memilih objek (mis. saat objek lain disembunyikan).</summary>
        public bool CanPick { get; set; } = true;
        public float Distance => curDistance;
        /// <summary>Radius tampil objek fokus, dan radius termasuk cincin/ekornya.</summary>
        public float TargetRadius => targetRadius;
        public float TargetExtent => targetExtent;
        public Vector3 Pivot => curPivot;
        public event Action<Transform> FocusChanged;

        public void Configure(SimulationSettings simulationSettings) => settings = simulationSettings;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            planets = FindObjectsByType<PlanetBody>(FindObjectsInactive.Exclude);
            Array.Sort(planets, (a, b) => a.Data.orderFromSun.CompareTo(b.Data.orderFromSun));
            sunBody = FindAnyObjectByType<SunBody>();
            sun = sunBody != null ? sunBody.transform : null;
            world = sun != null ? sun.parent : null;
            satellites = FindObjectsByType<SatelliteBody>(FindObjectsInactive.Exclude);
            belt = FindAnyObjectByType<AsteroidBelt>();
            foreach (var p in planets) if (p.Data.bodyId == "Ceres") beltFocus = p;

            // Jarak tampilan penuh mengikuti skala (orbit terjauh), jadi tidak perlu diubah manual.
            float maxR = 0f;
            var s = settings != null ? settings : (planets.Length > 0 ? planets[0].Clock.Settings : null);
            if (s != null)
                foreach (var p in planets)
                    maxR = Mathf.Max(maxR, s.DisplaySemiMajorAxis(p.Data) * (1f + (float)p.Data.eccentricity));
            if (maxR > 0f)
            {
                overviewDistance = maxR * overviewDistanceFactor;
                maxDistance = overviewDistance * maxDistanceFactor;
                cam.farClipPlane = Mathf.Max(cam.farClipPlane, (overviewDistance + maxR) * 2f);
            }
        }

        public float OverviewDistance => overviewDistance;

        private void OnEnable() => EnhancedTouchSupport.Enable();
        private void OnDisable() => EnhancedTouchSupport.Disable();

        private void Start()
        {
            ShowOverview();
            SnapImmediately();
        }

        // ---------------- API ----------------

        public void ShowOverview()
        {
            SetTarget(null, null);
            yaw = overviewYaw; pitch = overviewPitch; distance = overviewDistance;
            pivotOffset = Vector3.zero;
            RestartFit();
        }

        public void FocusOn(PlanetBody planet) => FocusOn((IFocusTarget)planet);

        /// <summary>Fokus ke planet, planet katai, atau satelit; kamera di sisi siang (relatif arah Matahari).</summary>
        public void FocusOn(IFocusTarget focus)
        {
            if (focus == null || focus.FocusTransform == null) { ShowOverview(); return; }
            SetTarget(focus.FocusTransform, focus);
            float r = focus.FocusRadius;
            float ring = focus.BrightRingOuterRadii;   // hanya cincin terang (Saturnus) yang harus muat penuh
            targetRadius = r;
            targetExtent = r * Mathf.Max(1f, ring);
            distance = r * (ring > 0f ? Mathf.Max(focusDistanceInRadii, ring * 2.7f) : focusDistanceInRadii);
            aimAtDaySide = true;
            yaw = focusSunAngle;    // dari arah Matahari → sisi siang
            pitch = focusPitch;
            var comet = focus.FocusTransform.GetComponent<CometTail>();
            if (comet != null)
            {
                comet.UpdateTail();
                // Komet aktif: bingkai memuat koma + ekor; dilihat dari samping (ekor menjauhi Matahari, tidak memendek).
                distance = Mathf.Max(distance, comet.FramingRadius * focusDistanceInRadii);
                targetExtent = Mathf.Max(targetExtent, comet.FramingRadius);
                if (comet.TailActivity > 0f) { yaw = cometSideAngle; pitch = 25f; }
            }
            pivotOffset = Vector3.zero;
            RestartFit();
        }

        /// <summary>Fokus menurut bodyId (Sun, Mercury, ..., Ceres, ..., Halley). False jika tidak ada.</summary>
        public bool FocusOnBody(string bodyId)
        {
            if (bodyId == "Sun") { FocusOnSun(); return sun != null; }
            foreach (var p in planets) if (p.Data.bodyId == bodyId) { FocusOn(p); return true; }
            return false;
        }

        /// <summary>Fokus menurut satelliteId. False jika tidak ada.</summary>
        public bool FocusOnSatellite(string satelliteId)
        {
            foreach (var s in satellites) if (s.Data.satelliteId == satelliteId) { FocusOn(s); return true; }
            return false;
        }

        /// <summary>
        /// Daerah layar (viewport 0..1) tempat objek fokus ditampilkan, mis. ruang kosong di samping panel informasi.
        /// Kamera mundur secukupnya jika objek tidak muat. Null = tampilan penuh.
        /// </summary>
        public void SetFrame(Rect? area)
        {
            frame = area;
            Refit();
        }

        private void RestartFit()
        {
            baseDistance = distance;
            fitScale = 1f;
            Refit();
        }

        private void Refit()
        {
            float fit = 1f;
            if (frame.HasValue && target != null && baseDistance > 0f)
            {
                const float margin = 0.92f;
                float size = Mathf.Min(frame.Value.width * cam.aspect, frame.Value.height) * margin;   // dalam tinggi layar
                fit = Mathf.Max(1f, targetExtent / (Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * size * baseDistance));
            }
            distance *= fit / fitScale;   // zoom pengguna tetap terjaga saat bingkai berubah
            fitScale = fit;
        }

        private Vector2 DesiredShift() =>
            frame.HasValue ? frame.Value.center * 2f - Vector2.one : new Vector2(0f, framingOffsetY * 2f);

        /// <summary>Sabuk asteroid → kamera dikunci ke Ceres.</summary>
        public void FocusOnAsteroidBelt()
        {
            if (beltFocus != null) FocusOn(beltFocus);
        }

        public void FocusOnSun()
        {
            if (sun == null) return;
            SetTarget(sun, null);
            targetRadius = settings != null ? settings.sunDisplayRadius : 7f;
            targetExtent = targetRadius;
            distance = targetRadius * 4f;
            pitch = 20f;
            pivotOffset = Vector3.zero;
            RestartFit();
        }

        /// <summary>Lompat langsung ke posisi yang diinginkan (tanpa transisi).</summary>
        public void SnapImmediately()
        {
            jump = false;
            KeepTargetAtOrigin();
            AimAtDaySide();
            curYaw = yaw; curPitch = pitch; curDistance = distance;
            curPivot = DesiredPivot();
            curShift = shiftTo = DesiredShift();
            curFit = fitTo = Mathf.Log(fitScale);
            frameT = 1f;
            transitionT = 1f;
            Apply();
        }

        /// <summary>Planet/Matahari terdekat dari titik layar (radius pilih = penanda atau cakram planet + toleransi).</summary>
        public Transform PickAt(Vector2 screenPos)
        {
            if (cam == null) cam = GetComponent<Camera>();
            float scale = Screen.height / 1080f;
            float markerPx = (settings != null ? settings.markerSizePixels : 28f) * scale * 0.5f;
            Transform best = null; float bestD = float.MaxValue;
            foreach (var p in planets)
            {
                if (p == null) continue;
                TryPick(p.transform, p.DisplayRadius, markerPx, scale, screenPos, ref best, ref bestD);
            }
            foreach (var s in satellites)
                if (s != null && s.IsBodyVisible) TryPick(s.FocusTransform, s.DisplayRadius, 0f, scale, screenPos, ref best, ref bestD);
            if (sun != null) TryPick(sun, settings != null ? settings.sunDisplayRadius : 7f, 0f, scale, screenPos, ref best, ref bestD);
            if (best == null && beltFocus != null && HitsAsteroidBelt(screenPos)) best = beltFocus.transform;
            return best;
        }

        /// <summary>Apakah titik layar jatuh di daerah sabuk asteroid (bidang ekliptika, antara batas dalam & luar)?</summary>
        public bool HitsAsteroidBelt(Vector2 screenPos)
        {
            if (belt == null || cam == null) return false;
            var ray = cam.ScreenPointToRay(screenPos);
            ray.origin -= WorldCenter;
            if (Mathf.Abs(ray.direction.y) < 1e-4f) return false;
            float t = -ray.origin.y / ray.direction.y;
            if (t <= 0f) return false;
            Vector3 p = ray.origin + ray.direction * t;
            float r = new Vector2(p.x, p.z).magnitude;
            return r >= belt.InnerDisplayRadius * 0.97f && r <= belt.OuterDisplayRadius * 1.03f;
        }

        /// <summary>Cari target fokus dari Transform (planet, satelit) — dipakai oleh ketukan.</summary>
        private IFocusTarget FocusTargetOf(Transform t)
        {
            if (t == null) return null;
            var pb = t.GetComponent<PlanetBody>();
            if (pb != null) return pb;
            foreach (var s in satellites) if (s != null && s.FocusTransform == t) return s;
            return null;
        }

        public bool IsOverUI(Vector2 screenPos)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            var data = new PointerEventData(es) { position = screenPos };
            uiHits.Clear();
            es.RaycastAll(data, uiHits);
            return uiHits.Count > 0;
        }

        // ---------------- Loop ----------------

        private void Update()
        {
            bool wasHeld = held;
            held = false;
            frameTurn = Vector2.zero;
            HandleTouches();
            HandleMouse();
            Glide(wasHeld);
            distance = Mathf.Clamp(distance, MinDistanceNow(), maxDistance);
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }

        private Vector3 WorldCenter => world != null ? world.position : Vector3.zero;

        /// <summary>Geser seluruh tata surya sehingga objek yang dipilih tepat di titik nol (tanpa objek: Matahari di titik nol).</summary>
        public void KeepTargetAtOrigin()
        {
            if (world == null) return;
            bool moved = false;
            for (int i = 0; i < 2; i++)   // langkah kedua menghapus sisa pembulatan langkah pertama
            {
                Vector3 shift = target != null ? -target.position : -world.position;
                if (shift == Vector3.zero) break;
                world.position += shift;
                curPivot += shift;
                transitionFrom += shift;
                moved = true;
            }
            if (moved && sunBody != null) sunBody.Republish();
        }

        private void LateUpdate()
        {
            KeepTargetAtOrigin();
            if (jump)
            {
                SnapImmediately();
                return;
            }
            float k = 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime);
            AimAtDaySide();
            // Usapan diikuti hampir langsung; perpindahan fokus tetap halus.
            float turnK = held || glide != Vector2.zero ? 1f - Mathf.Exp(-dragSmoothing * Time.unscaledDeltaTime) : k;
            curYaw = Mathf.LerpAngle(curYaw, yaw, turnK);
            curPitch = Mathf.Lerp(curPitch, pitch, turnK);
            // Zoom pengguna mengikuti jari dengan cepat; perpindahan bingkai (geser + mundur) punya kurva sendiri.
            float zoom = Mathf.Lerp(Mathf.Log(curDistance) - curFit, Mathf.Log(distance / fitScale), k);
            MoveFrame();
            curDistance = Mathf.Exp(zoom + curFit);
            // Pivot: transisi berdurasi tetap menuju posisi target SAAT INI (target boleh bergerak cepat),
            // lalu menempel tepat tanpa tertinggal.
            if (transitionT < 1f)
            {
                transitionT = Mathf.Min(1f, transitionT + Time.unscaledDeltaTime / Mathf.Max(0.05f, focusTransitionSeconds));
                float e = transitionT * transitionT * (3f - 2f * transitionT);
                curPivot = Vector3.Lerp(transitionFrom, DesiredPivot(), e);
            }
            else curPivot = DesiredPivot();
            Apply();
        }

        /// <summary>Geser objek ke bingkai baru: kecepatan dan percepatannya nol di awal dan akhir, jadi tidak terasa patah.</summary>
        private void MoveFrame()
        {
            Vector2 shift = DesiredShift();
            float fit = Mathf.Log(fitScale);
            if ((shift - shiftTo).sqrMagnitude > 1e-5f || Mathf.Abs(fit - fitTo) > 1e-3f)
            {
                shiftFrom = curShift; fitFrom = curFit;
                frameT = 0f;
            }
            shiftTo = shift; fitTo = fit;
            // Frame yang tersendat (mis. saat semua objek mulai digambar lagi) memperlambat, bukan membuat lompatan.
            if (frameT < 1f) frameT = Mathf.Min(1f, frameT + Mathf.Min(Time.unscaledDeltaTime, 1f / 30f) / Mathf.Max(0.05f, frameMoveSeconds));
            float e = frameT * frameT * frameT * (frameT * (frameT * 6f - 15f) + 10f);
            curShift = Vector2.LerpUnclamped(shiftFrom, shiftTo, e);
            curFit = Mathf.LerpUnclamped(fitFrom, fitTo, e);
        }

        // ---------------- Input ----------------

        private void HandleTouches()
        {
            var touches = Touch.activeTouches;
            if (touches.Count == 0)
            {
                uiTouches.Clear(); pinch.Reset();
                multiTouch = afterPinch = false; restingId = -1;
                return;
            }

            // Sentuhan yang DIMULAI di atas UI diabaikan sampai jari diangkat.
            int active = 0; Touch t0 = default, t1 = default;
            foreach (var t in touches)
            {
                if (t.phase == UnityEngine.InputSystem.TouchPhase.Began && IsOverUI(t.screenPosition)) uiTouches.Add(t.touchId);
                bool ended = t.phase == UnityEngine.InputSystem.TouchPhase.Ended || t.phase == UnityEngine.InputSystem.TouchPhase.Canceled;
                if (uiTouches.Contains(t.touchId)) { if (ended) uiTouches.Remove(t.touchId); continue; }
                if (ended)
                {
                    bool isTap = touches.Count == 1 && !multiTouch
                                 && (t.screenPosition - t.startScreenPosition).magnitude < tapMaxPixels * Screen.height / 1080f
                                 && (t.time - t.startTime) < tapMaxSeconds;
                    if (isTap) TapAt(t.screenPosition);
                    continue;
                }
                if (active == 0) t0 = t; else if (active == 1) t1 = t;
                active++;
            }

            if (active < 2) pinch.Reset();
            if (active == 1)
            {
                held = true;
                if (afterPinch)
                {
                    // Dua jari jarang diangkat bersamaan; jari yang tertinggal tidak boleh menyentak pandangan.
                    if (restingId != t0.touchId) { restingId = t0.touchId; restingFrom = t0.screenPosition; }
                    if ((t0.screenPosition - restingFrom).magnitude < 0.03f * Screen.height) return;
                    afterPinch = false;
                }
                Rotate(t0.delta);
            }
            else if (active >= 2)
            {
                multiTouch = afterPinch = true; restingId = -1;
                Vector2 mid = (t0.screenPosition + t1.screenPosition) * 0.5f;
                float spread = pinch.Update(t0, t1);
                if (spread != 1f) ZoomToSurface(1f / spread);
                if (pinch.Steady) Pan(mid - lastMid);
                lastMid = mid;
                glide = Vector2.zero;
            }
        }

        private void HandleMouse()
        {
            var mouse = Mouse.current;
            if (mouse == null || Touch.activeTouches.Count > 0) return;
            Vector2 pos = mouse.position.ReadValue();

            if (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame)
            {
                mouseOverUiAtDown = IsOverUI(pos);
                mouseDownPos = pos; mouseDownTime = Time.unscaledTime; mouseDragging = false;
            }
            if (mouseOverUiAtDown)
            {
                if (!mouse.leftButton.isPressed && !mouse.rightButton.isPressed && !mouse.middleButton.isPressed) mouseOverUiAtDown = false;
                return;
            }

            Vector2 delta = mouse.delta.ReadValue();
            if (mouse.leftButton.isPressed)
            {
                held = true;
                if ((pos - mouseDownPos).magnitude > tapMaxPixels) mouseDragging = true;
                if (mouseDragging) Rotate(delta);
            }
            if (mouse.rightButton.isPressed || mouse.middleButton.isPressed) Pan(delta);
            if (mouse.leftButton.wasReleasedThisFrame && !mouseDragging && Time.unscaledTime - mouseDownTime < tapMaxSeconds * 2f)
                TapAt(pos);

            float wheel = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) > 0.01f && !IsOverUI(pos)) ZoomToSurface(Mathf.Exp(-wheel * wheelZoomSpeed * (Mathf.Abs(wheel) < 10f ? 120f : 1f)));
        }

        /// <summary>
        /// Putar pandangan seperti Google Earth: usap ke atas → objek berputar ke atas, usap ke kanan → ke kanan.
        /// Saat objek didekati putarannya lebih halus, tetapi tidak pernah di bawah <see cref="closeUpMinimum"/>.
        /// </summary>
        public void Rotate(Vector2 deltaPixels)
        {
            float degPerPixel = rotateDegreesPerScreen / Mathf.Max(1, Screen.width);
            if (target != null)
            {
                float surface = Mathf.Max(curDistance - targetRadius, targetRadius * 0.1f);
                float pixelsPerRadian = targetRadius / surface * Screen.height * 0.5f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                degPerPixel = Mathf.Clamp(closeUpGain * Mathf.Rad2Deg / pixelsPerRadian, degPerPixel * closeUpMinimum, degPerPixel);
            }
            Turn(new Vector2(deltaPixels.x, -deltaPixels.y) * degPerPixel);
        }

        /// <summary>Kalikan jarak kamera (kurang dari 1 = mendekat).</summary>
        public void Zoom(float distanceFactor) => distance *= distanceFactor;

        /// <summary>Zoom jari/scroll: yang dikalikan jarak ke permukaan, bukan ke pusat, supaya tetap halus saat objek sudah sangat dekat.</summary>
        private void ZoomToSurface(float factor)
        {
            float inside = target != null ? Mathf.Min(targetRadius * 0.9f, distance * 0.9f) : 0f;
            distance = Mathf.Clamp(inside + (distance - inside) * factor, MinDistanceNow(), maxDistance);
        }

        private void Turn(Vector2 degrees)
        {
            yaw += degrees.x;
            pitch += degrees.y;
            frameTurn += degrees;
        }

        /// <summary>Setelah jari diangkat, putaran meluncur sebentar lalu berhenti. Menyentuh lagi menghentikannya.</summary>
        private void Glide(bool wasHeld)
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;
            if (held)
            {
                if (!wasHeld) glide = Vector2.zero;
                // Rata-rata singkat: jari yang diam dulu sebelum diangkat tidak meluncur.
                glide = Vector2.Lerp(glide, Vector2.ClampMagnitude(frameTurn / dt, glideMaxDegreesPerSecond), 1f - Mathf.Exp(-20f * dt));
                return;
            }
            if (glide == Vector2.zero) return;
            Turn(glide * dt);
            glide *= Mathf.Exp(-glideDamping * dt);
            if (glide.sqrMagnitude < 1f) glide = Vector2.zero;
        }

        private void Pan(Vector2 deltaPixels)
        {
            if (target != null) return;
            // Geser sebanding jarak agar terasa sama di semua zoom.
            float unitsPerPixel = 2f * curDistance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, Screen.height);
            pivotOffset -= (transform.right * deltaPixels.x + transform.up * deltaPixels.y) * unitsPerPixel;
        }

        private void TapAt(Vector2 screenPos)
        {
            if (!CanPick || IsOverUI(screenPos)) return;
            var hit = PickAt(screenPos);
            if (hit == null) return;
            var focus = FocusTargetOf(hit);
            if (focus != null) FocusOn(focus); else FocusOnSun();
        }

        // ---------------- Helpers ----------------

        private void SetTarget(Transform t, IFocusTarget focus)
        {
            currentFocus = focus;
            glide = Vector2.zero;
            aimAtDaySide = false;
            if (sunBody != null) sunBody.SetLightTarget(focus is SatelliteBody moon ? moon.Parent : focus as PlanetBody);
            SatelliteBody.FocusedTransform = t;   // satelit/planet induk yang difokus selalu tampil
            if (target == t) return;
            jump = target != null && t != null;
            target = t;
            transitionFrom = curPivot;
            transitionT = 0f;
            FocusChanged?.Invoke(t);
        }

        // Batas zoom terdekat: satelit sangat kecil (Phobos) tetap bisa didekati.
        private float MinDistanceNow() => target != null ? Mathf.Max(Mathf.Min(minDistance, targetRadius * 3f), targetRadius * 1.6f) : minDistance;

        private Vector3 DesiredPivot() => (target != null ? target.position : WorldCenter) + pivotOffset;

        /// <summary>Sekali per fokus, setelah posisi objek diperbarui: ubah yaw dari "terhadap Matahari" menjadi arah dunia.</summary>
        private void AimAtDaySide()
        {
            if (!aimAtDaySide || target == null) return;
            aimAtDaySide = false;
            Vector3 toSun = (sun != null ? sun.position : Vector3.zero) - target.position;
            yaw += Mathf.Atan2(toSun.x, toSun.z) * Mathf.Rad2Deg;
        }

        private void Apply()
        {
            if (cam == null) cam = GetComponent<Camera>();
            // Pitch positif = kamera di atas bidang orbit; arah horizontal = yaw (arah dunia).
            Quaternion rot = Quaternion.Euler(-curPitch, curYaw, 0f);
            Vector3 offset = rot * Vector3.forward * curDistance;   // dari pivot ke kamera
            transform.position = curPivot + offset;
            transform.rotation = Quaternion.LookRotation(-offset, Vector3.up);
            cam.nearClipPlane = Mathf.Clamp(curDistance * 0.01f, 0.03f, 5f);
            // Bingkai: gambar digeser lewat matriks proyeksi (lens shift), bukan dengan memutar kamera.
            // Objek tetap tepat di sumbu pandang, jadi bola tetap bulat walaupun tampil di tepi layar.
            cam.ResetProjectionMatrix();
            var projection = cam.projectionMatrix;
            projection.m02 = -curShift.x;
            projection.m12 = -curShift.y;
            cam.projectionMatrix = projection;
        }

        private void TryPick(Transform t, float radius, float markerPx, float scale, Vector2 screenPos, ref Transform best, ref float bestD)
        {
            Vector3 sp = cam.WorldToScreenPoint(t.position);
            if (sp.z <= 0f) return;
            float dist = Vector3.Distance(cam.transform.position, t.position);
            float discPx = radius / Mathf.Max(dist, 1e-3f) * (Screen.height * 0.5f) / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float pickR = Mathf.Max(markerPx, discPx) + pickExtraPixels * scale;
            float d = Vector2.Distance(screenPos, new Vector2(sp.x, sp.y));
            if (d <= pickR && d < bestD) { bestD = d; best = t; }
        }
    }
}
