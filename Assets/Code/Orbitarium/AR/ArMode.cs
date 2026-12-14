using TMPro;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UI;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Mode AR: objek yang sedang dibuka tampil di atas gambar kamera HP.
    /// - Melayang: objek di depan pengguna, tetap di tempatnya saat HP menoleh.
    /// - Di lantai: pengguna mengetuk lantai/meja; objek bisa didekati dan dikelilingi.
    /// Objeknya adalah objek Orbitarium yang sama (bukan salinan). Yang digerakkan adalah kamera utama, menurut <see cref="ArPoseTracker"/>.
    /// </summary>
    [DefaultExecutionOrder(110)]   // setelah planet, satelit, dan kamera orbit
    public class ArMode : MonoBehaviour
    {
        private const string HintScan = "Arahkan HP ke lantai atau meja, lalu ketuk layar.";
        private const string HintPlain = "Tempat ini terlalu polos. Arahkan ke tempat yang ada bendanya.";
        private const string HintLost = "Gerakkan HP pelan-pelan ke tempat tadi.";
        private const string HintTilt = "Tundukkan HP ke lantai atau meja yang bermotif, lalu ketuk lagi.";

        private readonly Color activeText = new Color(0.08f, 0.07f, 0.12f);

        [SerializeField] private OrbitCameraController cameraController;
        [SerializeField] private OrbitariumView view;
        [SerializeField] private ArCameraSource source;
        [Tooltip("Penjaga latar Bima Sakti; dimatikan selama AR karena latarnya gambar kamera.")]
        [SerializeField] private OrbitariumBackground skyBackground;
        [Tooltip("Material shader ArCameraBackground.")]
        [SerializeField] private Material backgroundMaterial;

        [Header("UI")]
        [SerializeField] private Button openButton;
        [SerializeField] private GameObject panel;
        [SerializeField] private Button floatingButton;
        [SerializeField] private Button surfaceButton;
        [SerializeField] private Button resetButton;
        [SerializeField] private Image floatingGlow;
        [SerializeField] private Image surfaceGlow;
        [SerializeField] private GameObject hintBox;
        [SerializeField] private TMP_Text hintText;
        [Tooltip("Disembunyikan selama mode AR (tanggal, grafis).")]
        [SerializeField] private GameObject[] hideInAr;

        [Header("Ukuran (tinggi HP dari lantai = 1)")]
        [SerializeField] private float floatingDistance = 1.3f;
        [SerializeField] private float floatingRadius = 0.3f;
        [SerializeField] private float surfaceRadius = 0.24f;
        [SerializeField] private Vector2 radiusLimits = new Vector2(0.04f, 1.2f);
        [SerializeField] private float rotateDegreesPerScreen = 360f;

        private readonly ArMotionSensors sensors = new ArMotionSensors();
        private ArPoseTracker tracker;
        private Camera cam;
        private MeshRenderer background;
        private Mesh quad;
        private Material material;

        private bool waitingForTap, floatingPlaced;
        private float radius;                         // radius objek (termasuk cincin) di dunia AR
        private float3 basePoint;                     // Melayang: pusat objek; Di lantai: titik lantai di bawah objek
        private float3x3 shownR = float3x3.identity;  // pose yang ditampilkan (dihaluskan)
        private float3 shownC;
        private float baseYaw, userYaw, userPitch, viewTan = 0.5f;
        private Vector3 pitchAxis = Vector3.right;
        private float restoreFov, lastPinch;
        private CameraClearFlags restoreClear;
        private Color restoreColor;
        private int restoreSleep;
        private bool pressOverUi, dragged;
        private Vector2 pressPosition;

        public bool IsOpen { get; private set; }
        public ArAnchorMode Mode => tracker != null ? tracker.Mode : ArAnchorMode.Floating;
        public bool IsWaitingForTap => waitingForTap;
        public bool IsTracking => tracker != null && tracker.HasAnchor && tracker.LostFrames == 0;
        public float Radius => radius;
        public string Hint => hintBox.activeSelf ? hintText.text : "";
        public Button OpenButton => openButton;
        public Button FloatingButton => floatingButton;
        public Button SurfaceButton => surfaceButton;
        public Button ResetButton => resetButton;
        public ArCameraSource Source { get => source; set => source = value; }

        private void Awake()
        {
            cam = cameraController.GetComponent<Camera>();
            openButton.onClick.AddListener(Open);
            floatingButton.onClick.AddListener(PlaceFloating);
            surfaceButton.onClick.AddListener(AskForSurface);
            resetButton.onClick.AddListener(() => { if (Mode == ArAnchorMode.Surface) AskForSurface(); else PlaceFloating(); });
            panel.SetActive(false);
        }

        private void OnDisable()
        {
            // Scene ditutup saat AR terbuka: cukup matikan kamera HP dan sensor, objek lain mungkin sudah dibuang.
            if (IsOpen) StopDevices();
        }

        private void StopDevices()
        {
            IsOpen = false;
            source.Close();
            sensors.Disable();
            EnhancedTouchSupport.Disable();
            Screen.sleepTimeout = restoreSleep;
        }

        private void OnDestroy()
        {
            if (quad != null) Destroy(quad);
            if (material != null) Destroy(material);
        }

        // ---------------- Buka & tutup ----------------

        public void Open()
        {
            if (IsOpen || cameraController.Target == null) return;
            IsOpen = true;
            restoreFov = cam.fieldOfView; restoreClear = cam.clearFlags; restoreColor = cam.backgroundColor; restoreSleep = Screen.sleepTimeout;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            skyBackground.enabled = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cameraController.enabled = false;
            EnhancedTouchSupport.Enable();
            view.SetArOpen(true, Close);
            foreach (var g in hideInAr) g.SetActive(false);
            panel.SetActive(true);

            tracker = null;
            userYaw = userPitch = 0f;
            radius = floatingRadius;
            floatingPlaced = false; waitingForTap = false; lastPinch = 0f;
            shownR = float3x3.identity; shownC = 0f;
            basePoint = new float3(0, 0, floatingDistance);
            FaceDaySide();
            sensors.Enable();
            source.Open();
            RefreshButtons();
            SetHint(null);
        }

        public void Close()
        {
            if (!IsOpen) return;
            StopDevices();
            if (background != null) background.enabled = false;
            panel.SetActive(false);
            foreach (var g in hideInAr) if (g != null) g.SetActive(true);
            cam.fieldOfView = restoreFov; cam.clearFlags = restoreClear; cam.backgroundColor = restoreColor;
            skyBackground.enabled = true;
            cameraController.enabled = true;
            view.SetArOpen(false, null);
        }

        // ---------------- Menaruh objek ----------------

        public void PlaceFloating()
        {
            waitingForTap = false;
            floatingPlaced = false;
            radius = floatingRadius;
            if (tracker != null) tracker.Clear();
            SetHint(null);
            RefreshButtons();
        }

        private void AskForSurface()
        {
            waitingForTap = true;
            SetHint(HintScan);
            RefreshButtons();
        }

        private bool TryPlaceFloating()
        {
            bool tracked = tracker.Place(source.Gray, ArAnchorMode.Floating, sensors.Down ?? new float3(0, 1, 0));
            basePoint = math.mul(tracker.Rotation, new float3(0, 0, floatingDistance));
            SnapPose();
            floatingPlaced = tracked;
            SetHint(tracked ? null : HintPlain);   // tempat polos: objek tetap di tengah layar, dicoba lagi di gambar berikutnya
            RefreshButtons();
            return tracked;
        }

        /// <summary>Taruh objek di permukaan yang diketuk (posisi layar dalam piksel).</summary>
        public bool PlaceOnSurface(Vector2 screenPosition)
        {
            if (tracker == null) return false;
            // Tanpa sensor kemiringan (laptop) dianggap menunduk 35 derajat.
            float3 down = sensors.Down ?? new float3(0f, math.cos(math.radians(35f)), math.sin(math.radians(35f)));
            float2 p = new float2(screenPosition.x / Screen.width * 2f - 1f, 1f - screenPosition.y / Screen.height * 2f);
            var ray = new float3(p.x * viewTan * Screen.width / Screen.height, p.y * viewTan, 1f);
            if (!tracker.Place(source.Gray, ArAnchorMode.Surface, down) || !tracker.TryHitSurface(ray, out var point) || math.length(point) > 4f)
            {
                TryPlaceFloating();
                waitingForTap = true;
                SetHint(HintTilt);
                RefreshButtons();
                return false;
            }
            basePoint = point;
            radius = surfaceRadius;
            waitingForTap = false;
            SnapPose();
            SetHint(null);
            RefreshButtons();
            return true;
        }

        private void SnapPose()
        {
            shownR = tracker.Rotation; shownC = tracker.Position;
            FaceDaySide();
        }

        /// <summary>Pertahankan sisi objek yang sedang dilihat saat objek ditaruh di tempat baru.</summary>
        private void FaceDaySide()
        {
            Vector3 toCamera = ToUnity(shownC - Center());
            Vector3 current = cam.transform.position - cameraController.Target.position;
            baseYaw = Vector3.SignedAngle(Flat(toCamera), Flat(current), Vector3.up);
            userYaw = userPitch = 0f;
            pitchAxis = Vector3.Cross(Vector3.up, Flat(-toCamera)).normalized;
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        }

        private static Vector3 ToUnity(float3 v) => new Vector3(v.x, -v.y, v.z);   // pelacak: y ke bawah

        /// <summary>Radius bola objek saja di dunia AR (tanpa cincin/ekor).</summary>
        private float BodyRadius => radius * cameraController.TargetRadius / cameraController.TargetExtent;

        private float3 Center()
        {
            if (tracker == null || tracker.Mode == ArAnchorMode.Floating) return basePoint;
            return basePoint - new float3(0, math.max(BodyRadius * 1.15f, radius * 0.6f), 0);   // melayang sedikit di atas lantai
        }

        // ---------------- Tiap frame ----------------

        private void Update()
        {
            if (!IsOpen) return;
            sensors.Update(Time.unscaledDeltaTime);
            if (source.Problem != null) { SetHint(source.Problem); return; }
            if (source.TryGetFrame()) OnFrame();
            if (tracker != null) HandleInput();
        }

        private void OnFrame()
        {
            if (tracker == null || tracker.Width != source.Width || tracker.Height != source.Height)
            {
                bool rotated = tracker != null;   // HP diputar tegak/mendatar: gambar berubah bentuk, taruh ulang
                tracker = new ArPoseTracker(source.Width, source.Height, source.Focal);
                floatingPlaced = false;
                if (rotated) SetHint(null);
            }
            var turn = sensors.TakeTurn();
            if (!tracker.HasAnchor || tracker.Mode == ArAnchorMode.Floating && !floatingPlaced)
            {
                TryPlaceFloating();
                if (waitingForTap) SetHint(HintScan);
                return;
            }
            var before = tracker.Rotation;
            bool seen = tracker.Track(source.Gray, sensors.Down, sensors.GyroscopeTrusted ? turn : (float3x3?)null);
            if (seen) sensors.Verify(turn, math.mul(math.transpose(before), tracker.Rotation));
            if (waitingForTap) return;
            if (seen) SetHint(null);
            else if (tracker.LostFrames > 20) SetHint(HintLost);
        }

        private void LateUpdate()
        {
            if (!IsOpen) return;
            var target = cameraController.Target;
            if (target == null) { Close(); return; }
            ShowBackground();

            if (tracker != null)
            {
                // Haluskan getaran kecil tanpa menunda gerakan besar.
                float gap = ArPoseTracker.AngleDeg(shownR, tracker.Rotation) + 60f * math.length(tracker.Position - shownC);
                float k = 1f - Mathf.Exp(-(14f + 45f * gap) * Time.unscaledDeltaTime);
                shownC = math.lerp(shownC, tracker.Position, k);
                shownR = ArPoseTracker.Orthonormal(new float3x3(
                    math.lerp(shownR.c0, tracker.Rotation.c0, k), math.lerp(shownR.c1, tracker.Rotation.c1, k), math.lerp(shownR.c2, tracker.Rotation.c2, k)));
            }

            float scale = cameraController.TargetExtent / radius;   // satuan AR → satuan Orbitarium
            Quaternion turn = Quaternion.AngleAxis(baseYaw + userYaw, Vector3.up) * Quaternion.AngleAxis(userPitch, pitchAxis);
            Vector3 offset = turn * ToUnity(shownC - Center()) * scale;
            cam.transform.SetPositionAndRotation(target.position + offset, turn * Quaternion.LookRotation(ToUnity(shownR.c2), ToUnity(-shownR.c1)));
            cam.ResetProjectionMatrix();   // kamera orbit memakai proyeksi geser
            cam.fieldOfView = 2f * Mathf.Atan(viewTan) * Mathf.Rad2Deg;
            cam.nearClipPlane = Mathf.Clamp(offset.magnitude * 0.01f, 0.01f, 5f);
        }

        private void ShowBackground()
        {
            if (background == null) CreateBackground();
            bool ready = source.Texture != null && source.Focal > 0f;
            background.enabled = ready;
            if (!ready) return;

            float screen = Screen.width / (float)Screen.height, image = source.UprightAspect;
            // Gambar memenuhi layar; bagian yang lebih dipotong rata di kedua sisi.
            Vector2 crop = screen > image ? new Vector2(1f, image / screen) : new Vector2(screen / image, 1f);
            float height = image >= 1f ? ArCameraSource.AnalysisSize / image : ArCameraSource.AnalysisSize;
            viewTan = height * 0.5f * crop.y / source.Focal;
            float a = source.TextureRotation * Mathf.Deg2Rad;
            material.mainTexture = source.Texture;
            material.SetVector("_Crop", crop);
            material.SetVector("_Turn", new Vector4(Mathf.Cos(a), Mathf.Sin(a), source.TextureMirrored ? -1f : 1f, 0f));
        }

        private void CreateBackground()
        {
            quad = new Mesh { name = "Latar kamera AR", hideFlags = HideFlags.DontSave };
            quad.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) };
            quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            quad.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f);   // selalu digambar
            material = new Material(backgroundMaterial) { hideFlags = HideFlags.DontSave };
            var go = new GameObject("Latar kamera AR");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = quad;
            background = go.AddComponent<MeshRenderer>();
            background.sharedMaterial = material;
            background.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            background.receiveShadows = false;
        }

        // ---------------- Sentuhan ----------------

        private void HandleInput()
        {
            var touches = Touch.activeTouches;
            if (touches.Count >= 2)
            {
                float pinch = (touches[0].screenPosition - touches[1].screenPosition).magnitude;
                if (lastPinch > 0f && pinch > 1f) Zoom(pinch / lastPinch);
                lastPinch = pinch;
                dragged = true;
                return;
            }
            lastPinch = 0f;
            if (touches.Count == 1)
            {
                var t = touches[0];
                Pointer(t.screenPosition, t.delta, t.phase == TouchPhase.Began, t.phase == TouchPhase.Ended);
                return;
            }
            var mouse = Mouse.current;
            if (mouse == null) return;
            if (mouse.leftButton.isPressed || mouse.leftButton.wasReleasedThisFrame)
                Pointer(mouse.position.ReadValue(), mouse.delta.ReadValue(), mouse.leftButton.wasPressedThisFrame, mouse.leftButton.wasReleasedThisFrame);
            float wheel = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) > 0.01f) Zoom(wheel > 0f ? 1.1f : 1f / 1.1f);
        }

        private void Pointer(Vector2 position, Vector2 delta, bool began, bool ended)
        {
            if (began) { pressOverUi = cameraController.IsOverUI(position); pressPosition = position; dragged = false; }
            if (pressOverUi) return;
            if ((position - pressPosition).magnitude > 18f * Screen.height / 1080f) dragged = true;
            if (dragged) Rotate(delta);
            if (ended && !dragged && waitingForTap) PlaceOnSurface(position);
        }

        /// <summary>Putar objek dengan usapan, arahnya sama dengan di Orbitarium.</summary>
        public void Rotate(Vector2 deltaPixels)
        {
            float degrees = rotateDegreesPerScreen / Mathf.Max(1, Screen.width);
            userYaw += deltaPixels.x * degrees;
            userPitch = Mathf.Clamp(userPitch - deltaPixels.y * degrees, -80f, 80f);
        }

        public void Zoom(float factor) => radius = Mathf.Clamp(radius * factor, radiusLimits.x, radiusLimits.y);

        // ---------------- UI ----------------

        private void SetHint(string text)
        {
            bool show = !string.IsNullOrEmpty(text);
            if (hintBox.activeSelf != show) hintBox.SetActive(show);
            if (show && hintText.text != text) hintText.text = text;
        }

        private void RefreshButtons()
        {
            bool surface = waitingForTap || Mode == ArAnchorMode.Surface && tracker != null && tracker.HasAnchor;
            Mark(floatingGlow, !surface);
            Mark(surfaceGlow, surface);
        }

        private void Mark(Image glow, bool active)
        {
            glow.enabled = active;
            glow.transform.parent.GetComponentInChildren<TMP_Text>().color = active ? activeText : Color.white;
        }
    }
}
