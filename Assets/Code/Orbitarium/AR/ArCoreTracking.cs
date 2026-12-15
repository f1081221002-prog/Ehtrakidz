using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Management;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Google ARCore lewat AR Foundation, untuk HP yang mendukung. Baru dinyalakan saat mode AR dibuka, jadi bagian lain gim tidak terbebani.
    /// Letak HP ikut dilacak (6 arah), sehingga objek bisa dikelilingi. HP lain dan Editor: langsung Unavailable.
    /// </summary>
    public class ArCoreTracking : ArSdkTracking
    {
        private const string AskedKey = "Orbitarium.ArCoreDitawarkan";
        private const float CheckTimeout = 5f, FirstFrameTimeout = 8f, HintDelay = 1.5f;

        private readonly List<InputDevice> devices = new List<InputDevice>();
        private InputDevice phone;
        private Camera cam;
        private GameObject session;
        private ARCameraManager cameraManager;
        private ARCameraBackground cameraBackground;
        private Coroutine starting;
        private bool loaded, gaveUp, gotFrame;
        private float lostSince;

        public override bool Tracking => State == ArSdkState.Running && ARSession.state == ARSessionState.SessionTracking;

        public override string Hint
        {
            get
            {
                if (State != ArSdkState.Running || Tracking) { lostSince = Time.unscaledTime; return null; }
                if (Time.unscaledTime - lostSince < HintDelay) return null;
                switch (ARSession.notTrackingReason)
                {
                    case NotTrackingReason.InsufficientLight: return "Tempat ini terlalu gelap. Cari tempat yang lebih terang.";
                    case NotTrackingReason.InsufficientFeatures: return "Tempat ini terlalu polos. Arahkan ke tempat yang ada bendanya.";
                    case NotTrackingReason.ExcessiveMotion: return "Gerakkan HP lebih pelan, ya.";
                    case NotTrackingReason.CameraUnavailable: return "Kamera sedang dipakai aplikasi lain.";
                    default: return "Gerakkan HP pelan-pelan ke kiri dan kanan.";
                }
            }
        }

        public override void Begin(Camera target)
        {
            End();
            cam = target;
            Problem = null;
            State = ArSdkState.Starting;
            starting = StartCoroutine(StartUp());
        }

        private IEnumerator StartUp()
        {
            if (Application.platform != RuntimePlatform.Android || gaveUp || ARSession.state == ARSessionState.Unsupported)
            {
                State = ArSdkState.Unavailable;
                yield break;
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                bool answered = false;
                var callbacks = new PermissionCallbacks();
                callbacks.PermissionGranted += _ => answered = true;
                callbacks.PermissionDenied += _ => answered = true;
                Permission.RequestUserPermission(Permission.Camera, callbacks);
                while (!answered) yield return null;
                if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
                {
                    Problem = "Kamera belum diizinkan. Izinkan kamera di pengaturan HP, ya.";
                    yield break;
                }
            }
#endif
            var manager = Manager;
            if (manager != null && manager.activeLoader == null)
            {
                manager.InitializeLoaderSync();
                loaded = manager.activeLoader != null;
            }
            if (manager == null || manager.activeLoader == null) { GiveUp("ARCore tidak bisa dimuat"); yield break; }

            // Coroutine pemeriksaan berjalan sendiri supaya tetap selesai walau mode AR keburu ditutup.
#pragma warning disable CS0618   // cara yang didokumentasikan Google; cara baru AR Foundation 6.7 tidak membedakan "tidak didukung"
            if (ARSession.state == ARSessionState.None) StartCoroutine(ARSession.CheckAvailability());
            float limit = Time.unscaledTime + CheckTimeout;
            while (ARSession.state == ARSessionState.None || ARSession.state == ARSessionState.CheckingAvailability)
            {
                if (Time.unscaledTime > limit) { State = ArSdkState.Unavailable; yield break; }   // dicoba lagi saat AR dibuka berikutnya
                yield return null;
            }
            // HP mendukung tetapi "Layanan Google Play untuk AR" belum ada: tawarkan sekali saja, jangan mengganggu tiap kali.
            if (ARSession.state == ARSessionState.NeedsInstall && PlayerPrefs.GetInt(AskedKey, 0) == 0)
            {
                PlayerPrefs.SetInt(AskedKey, 1);
                PlayerPrefs.Save();
                StartCoroutine(ARSession.Install());
            }
            while (ARSession.state == ARSessionState.Installing) yield return null;
#pragma warning restore CS0618
            if (ARSession.state < ARSessionState.Ready) { State = ArSdkState.Unavailable; yield break; }

            gotFrame = false;
            session = new GameObject("Sesi ARCore");
            session.transform.SetParent(transform, false);
            session.AddComponent<ARSession>();
            session.AddComponent<ARInputManager>();
            cameraManager = cam.gameObject.AddComponent<ARCameraManager>();
            cameraManager.requestedBackgroundRenderingMode = CameraBackgroundRenderingMode.BeforeOpaques;
            cameraBackground = cam.gameObject.AddComponent<ARCameraBackground>();
            cameraManager.frameReceived += OnFrame;

            limit = Time.unscaledTime + FirstFrameTimeout;
            while (!gotFrame)
            {
                if (Time.unscaledTime > limit)
                {
                    StopSession();
                    yield return new WaitForSecondsRealtime(0.5f);   // beri waktu kamera dilepas sebelum dipakai pelacak sendiri
                    GiveUp("ARCore tidak mengirim gambar kamera");
                    yield break;
                }
                yield return null;
            }
            lostSince = Time.unscaledTime;
            State = ArSdkState.Running;
        }

        private static XRManagerSettings Manager => XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;

        private void OnFrame(ARCameraFrameEventArgs args) => gotFrame |= args.textures.Count > 0;

        private void GiveUp(string reason)
        {
            Debug.LogWarning("[AR] " + reason + "; memakai pelacak sendiri.");
            gaveUp = true;
            State = ArSdkState.Unavailable;
        }

        public override void End()
        {
            if (starting != null) StopCoroutine(starting);
            starting = null;
            StopSession();
            State = ArSdkState.Unavailable;
        }

        private void StopSession()
        {
            // Dimatikan dulu (langsung berlaku), baru dibuang: kamera harus pulih sebelum ArMode mengembalikan setelannya.
            if (cameraManager != null) cameraManager.frameReceived -= OnFrame;
            if (cameraBackground != null) { cameraBackground.enabled = false; Destroy(cameraBackground); }
            if (cameraManager != null) { cameraManager.enabled = false; Destroy(cameraManager); }
            if (session != null) { session.SetActive(false); Destroy(session); }
            cameraBackground = null; cameraManager = null; session = null;
        }

        private void OnDestroy()
        {
            End();
            if (loaded && Manager != null) Manager.DeinitializeLoader();
        }

        public override bool TryGetPose(out Vector3 position, out Quaternion rotation)
        {
            if (Read(phone, out position, out rotation)) return true;
            InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.TrackedDevice, devices);
            foreach (var d in devices)
                if (Read(d, out position, out rotation)) { phone = d; return true; }
            return false;
        }

        private static bool Read(InputDevice d, out Vector3 position, out Quaternion rotation)
        {
            position = default; rotation = Quaternion.identity;
            if (!d.isValid) return false;
            return (d.TryGetFeatureValue(CommonUsages.centerEyePosition, out position) || d.TryGetFeatureValue(CommonUsages.colorCameraPosition, out position))
                && (d.TryGetFeatureValue(CommonUsages.centerEyeRotation, out rotation) || d.TryGetFeatureValue(CommonUsages.colorCameraRotation, out rotation));
        }
    }
}
