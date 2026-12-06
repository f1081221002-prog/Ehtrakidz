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
    /// 1 jari / klik kiri = putar 360°, pinch / scroll = zoom, 2 jari / klik kanan = geser (pan),
    /// ketuk / klik planet = fokus. Sentuhan yang dimulai di atas UI tidak menggerakkan kamera.
    /// Saat fokus, arah kamera disimpan RELATIF terhadap arah Matahari sehingga sisi siang planet
    /// tetap terlihat walaupun planet terus beredar.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(100)]
    public class OrbitCameraController : MonoBehaviour
    {
        [Header("Tampilan penuh")]
        [Tooltip("Jarak kamera = radius orbit terjauh (aphelion) × nilai ini. 2,1 → seluruh orbit masuk FOV 60° pada pitch 45°, layar 16:9.")]
        [SerializeField] private float overviewDistanceFactor = 2.1f;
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
        [Tooltip("Geser objek ke atas (fraksi tinggi layar) agar tidak tertutup panel tombol di bawah.")]
        [SerializeField] private float framingOffsetY = 0.08f;

        [Header("Kepekaan")]
        [SerializeField] private float rotateDegreesPerScreen = 360f;
        [SerializeField] private float wheelZoomSpeed = 0.0015f;
        [SerializeField] private float smoothing = 10f;
        [SerializeField] private float tapMaxPixels = 14f;
        [SerializeField] private float tapMaxSeconds = 0.35f;
        [SerializeField] private float pickExtraPixels = 18f;

        [SerializeField] private SimulationSettings settings;

        private Camera cam;
        private PlanetBody[] planets = Array.Empty<PlanetBody>();
        private Transform sun;

        // Status yang diinginkan (input) dan status tampil (dihaluskan).
        private float yaw, pitch, distance;
        private float curYaw, curPitch, curDistance;
        private Vector3 pivotOffset, curPivot;
        private bool sunRelative;           // yaw = azimut Matahari + yaw (saat fokus)
        private Transform target;
        private float targetRadius;
        [SerializeField] private float focusTransitionSeconds = 0.8f;
        private Vector3 transitionFrom;
        private float transitionT = 1f;     // 0..1; 1 = pivot menempel tepat di target

        private readonly HashSet<int> uiTouches = new HashSet<int>();
        private readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        private Vector2 mouseDownPos; private float mouseDownTime; private bool mouseDragging; private bool mouseOverUiAtDown;
        private float lastPinch;
        private Vector2 lastMid;

        private SatelliteBody[] satellites = Array.Empty<SatelliteBody>();
        private AsteroidBelt belt;
        private PlanetBody beltFocus;     // Ceres: difokus saat sabuk asteroid diketuk
        private IFocusTarget currentFocus;

        public Transform Target => target;
        public IFocusTarget CurrentFocus => currentFocus;
        public PlanetBody TargetPlanet => target != null ? target.GetComponent<PlanetBody>() : null;
        public bool IsFocused => target != null;
        public float Distance => curDistance;
        public Vector3 Pivot => curPivot;
        public event Action<Transform> FocusChanged;

        public void Configure(SimulationSettings simulationSettings) => settings = simulationSettings;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            planets = FindObjectsByType<PlanetBody>(FindObjectsInactive.Exclude);
            Array.Sort(planets, (a, b) => a.Data.orderFromSun.CompareTo(b.Data.orderFromSun));
            var sunBody = FindAnyObjectByType<SunBody>();
            sun = sunBody != null ? sunBody.transform : null;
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
            sunRelative = false;
            yaw = overviewYaw; pitch = overviewPitch; distance = overviewDistance;
            pivotOffset = Vector3.zero;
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
            distance = r * (ring > 0f ? Mathf.Max(focusDistanceInRadii, ring * 2.7f) : focusDistanceInRadii);
            sunRelative = true;
            yaw = focusSunAngle;    // relatif terhadap arah Matahari → sisi siang
            pitch = focusPitch;
            var comet = focus.FocusTransform.GetComponent<CometTail>();
            if (comet != null)
            {
                comet.UpdateTail();
                // Komet aktif: bingkai memuat koma + ekor; dilihat dari samping (ekor menjauhi Matahari, tidak memendek).
                distance = Mathf.Max(distance, comet.FramingRadius * focusDistanceInRadii);
                if (comet.TailActivity > 0f) { yaw = cometSideAngle; pitch = 25f; }
            }
            pivotOffset = Vector3.zero;
        }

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
            distance = targetRadius * 4f;
            sunRelative = false;
            pitch = 20f;
            pivotOffset = Vector3.zero;
        }

        /// <summary>Lompat langsung ke posisi yang diinginkan (tanpa transisi).</summary>
        public void SnapImmediately()
        {
            curYaw = EffectiveYaw(); curPitch = pitch; curDistance = distance;
            curPivot = DesiredPivot();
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
            HandleTouches();
            HandleMouse();
            distance = Mathf.Clamp(distance, MinDistanceNow(), maxDistance);
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }

        private void LateUpdate()
        {
            float k = 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime);
            float desiredYaw = EffectiveYaw();
            curYaw = Mathf.LerpAngle(curYaw, desiredYaw, k);
            curPitch = Mathf.Lerp(curPitch, pitch, k);
            curDistance = Mathf.Exp(Mathf.Lerp(Mathf.Log(curDistance), Mathf.Log(distance), k));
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

        // ---------------- Input ----------------

        private void HandleTouches()
        {
            var touches = Touch.activeTouches;
            if (touches.Count == 0) { uiTouches.Clear(); return; }

            // Sentuhan yang DIMULAI di atas UI diabaikan sampai jari diangkat.
            int active = 0; Touch t0 = default, t1 = default;
            foreach (var t in touches)
            {
                if (t.phase == UnityEngine.InputSystem.TouchPhase.Began && IsOverUI(t.screenPosition)) uiTouches.Add(t.touchId);
                bool ended = t.phase == UnityEngine.InputSystem.TouchPhase.Ended || t.phase == UnityEngine.InputSystem.TouchPhase.Canceled;
                if (uiTouches.Contains(t.touchId)) { if (ended) uiTouches.Remove(t.touchId); continue; }
                if (active == 0) t0 = t; else if (active == 1) t1 = t;
                active++;

                if (ended && active == 1 && touches.Count == 1)
                {
                    bool isTap = (t.screenPosition - t.startScreenPosition).magnitude < tapMaxPixels * Screen.height / 1080f
                                 && (t.time - t.startTime) < tapMaxSeconds;
                    if (isTap) TapAt(t.screenPosition);
                }
            }

            if (active == 1)
            {
                Rotate(t0.delta);
                lastPinch = 0f;
            }
            else if (active >= 2)
            {
                float pinch = (t0.screenPosition - t1.screenPosition).magnitude;
                Vector2 mid = (t0.screenPosition + t1.screenPosition) * 0.5f;
                if (lastPinch > 0f && pinch > 1f)
                {
                    distance *= lastPinch / pinch;
                    Pan(mid - lastMid);
                }
                lastPinch = pinch; lastMid = mid;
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
                if ((pos - mouseDownPos).magnitude > tapMaxPixels) mouseDragging = true;
                if (mouseDragging) Rotate(delta);
            }
            if (mouse.rightButton.isPressed || mouse.middleButton.isPressed) Pan(delta);
            if (mouse.leftButton.wasReleasedThisFrame && !mouseDragging && Time.unscaledTime - mouseDownTime < tapMaxSeconds * 2f)
                TapAt(pos);

            float wheel = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) > 0.01f && !IsOverUI(pos)) distance *= Mathf.Exp(-wheel * wheelZoomSpeed * (Mathf.Abs(wheel) < 10f ? 120f : 1f));
        }

        private void Rotate(Vector2 deltaPixels)
        {
            float degPerPixel = rotateDegreesPerScreen / Mathf.Max(1, Screen.width);
            yaw += deltaPixels.x * degPerPixel;
            pitch += deltaPixels.y * degPerPixel;
        }

        private void Pan(Vector2 deltaPixels)
        {
            // Geser sebanding jarak agar terasa sama di semua zoom.
            float unitsPerPixel = 2f * curDistance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, Screen.height);
            pivotOffset -= (transform.right * deltaPixels.x + transform.up * deltaPixels.y) * unitsPerPixel;
        }

        private void TapAt(Vector2 screenPos)
        {
            if (IsOverUI(screenPos)) return;
            var hit = PickAt(screenPos);
            if (hit == null) return;
            var focus = FocusTargetOf(hit);
            if (focus != null) FocusOn(focus); else FocusOnSun();
        }

        // ---------------- Helpers ----------------

        private void SetTarget(Transform t, IFocusTarget focus)
        {
            currentFocus = focus;
            SatelliteBody.FocusedTransform = t;   // satelit/planet induk yang difokus selalu tampil
            if (target == t) return;
            target = t;
            transitionFrom = curPivot;
            transitionT = 0f;
            FocusChanged?.Invoke(t);
        }

        // Batas zoom terdekat: satelit sangat kecil (Phobos) tetap bisa didekati.
        private float MinDistanceNow() => target != null ? Mathf.Max(Mathf.Min(minDistance, targetRadius * 3f), targetRadius * 1.6f) : minDistance;

        private Vector3 DesiredPivot() => (target != null ? target.position : Vector3.zero) + pivotOffset;

        /// <summary>Yaw dunia. Saat fokus planet, yaw diukur dari arah planet→Matahari.</summary>
        private float EffectiveYaw()
        {
            if (!sunRelative || target == null) return yaw;
            Vector3 toSun = (sun != null ? sun.position : Vector3.zero) - target.position;
            float sunAz = Mathf.Atan2(toSun.x, toSun.z) * Mathf.Rad2Deg;
            return sunAz + yaw;
        }

        private void Apply()
        {
            if (cam == null) cam = GetComponent<Camera>();
            // Pitch positif = kamera di atas bidang orbit; arah horizontal = yaw (saat fokus: ke arah Matahari ± sudut).
            Quaternion rot = Quaternion.Euler(-curPitch, curYaw, 0f);
            Vector3 offset = rot * Vector3.forward * curDistance;   // dari pivot ke kamera
            transform.position = curPivot + offset;
            transform.rotation = Quaternion.LookRotation(-offset, Vector3.up);
            // Bingkai: arahkan pandangan sedikit di bawah pivot → objek tampil di atas tengah layar.
            float h = 2f * curDistance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * framingOffsetY;
            transform.rotation = Quaternion.LookRotation(curPivot - transform.up * h - transform.position, Vector3.up);
            cam.nearClipPlane = Mathf.Clamp(curDistance * 0.01f, 0.03f, 5f);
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
