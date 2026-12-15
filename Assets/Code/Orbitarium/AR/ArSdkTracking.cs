using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    public enum ArSdkState { Starting, Running, Unavailable }

    /// <summary>
    /// Pelacak dari SDK AR milik HP (mis. ARCore). Dipisah dari SDK-nya supaya mode AR bisa diuji di laptop.
    /// Jika hasilnya Unavailable, <see cref="ArMode"/> memakai pelacak buatan sendiri (<see cref="ArPoseTracker"/>).
    /// </summary>
    public abstract class ArSdkTracking : MonoBehaviour
    {
        /// <summary>Nyalakan. Selama Running, SDK menggambar latar kamera dan mengatur proyeksi kamera ini.</summary>
        public abstract void Begin(Camera target);
        /// <summary>Matikan dan kembalikan kamera seperti sebelum Begin.</summary>
        public abstract void End();

        public ArSdkState State { get; protected set; } = ArSdkState.Unavailable;
        /// <summary>True jika posisi HP sedang dikenali.</summary>
        public abstract bool Tracking { get; }
        /// <summary>Petunjuk untuk pengguna saat posisi HP belum dikenali; null jika tidak perlu.</summary>
        public abstract string Hint { get; }
        /// <summary>Alasan kamera tidak bisa dipakai, siap ditampilkan; null jika tidak ada masalah.</summary>
        public string Problem { get; protected set; }

        /// <summary>Letak dan arah kamera HP di ruangan (meter, koordinat Unity).</summary>
        public abstract bool TryGetPose(out Vector3 position, out Quaternion rotation);
    }
}
