using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Menjaga latar kamera Orbitarium tetap Skybox (Bima Sakti).
    /// Tool Editor proyek "PlayVisibleOnly" mengubah semua kamera menjadi latar hitam polos saat Play;
    /// komponen ini menegaskan kembali Skybox hanya untuk kamera scene ini. Tidak berpengaruh pada scene lain.
    /// </summary>
    public class OrbitariumBackground : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;

        public void Configure(Camera cam) => targetCamera = cam;

        private void LateUpdate()
        {
            var cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam != null && cam.clearFlags != CameraClearFlags.Skybox) cam.clearFlags = CameraClearFlags.Skybox;
        }
    }
}
