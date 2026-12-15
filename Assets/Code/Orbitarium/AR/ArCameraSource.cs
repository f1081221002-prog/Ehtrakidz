using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>Sumber gambar untuk mode AR. Dipisah dari kamera HP supaya mode AR bisa diuji dengan gambar buatan.</summary>
    public abstract class ArCameraSource : MonoBehaviour
    {
        /// <summary>Sisi panjang gambar yang dianalisis pelacak (piksel).</summary>
        public const int AnalysisSize = 160;

        public abstract void Open();
        public abstract void Close();

        /// <summary>Alasan kamera tidak bisa dipakai, siap ditampilkan; null jika tidak ada masalah.</summary>
        public abstract string Problem { get; }

        /// <summary>True sekali untuk setiap gambar baru; Gray, Width, Height, dan Focal lalu berisi gambar itu (tegak, baris 0 = atas).</summary>
        public abstract bool TryGetFrame();

        /// <summary>Tekstur untuk latar layar.</summary>
        public abstract Texture Texture { get; }
        /// <summary>Putaran searah jarum jam (0/90/180/270) supaya tekstur tegak.</summary>
        public virtual int TextureRotation => 0;
        public virtual bool TextureMirrored => false;

        public float[] Gray { get; protected set; }
        public int Width { get; protected set; }
        public int Height { get; protected set; }
        /// <summary>Panjang fokus dalam piksel gambar analisis.</summary>
        public float Focal { get; protected set; }
        /// <summary>Lebar : tinggi tekstur setelah tegak.</summary>
        public float UprightAspect { get; protected set; } = 4f / 3f;
    }
}
