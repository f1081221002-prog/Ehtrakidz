using UnityEngine;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Cubitan dua jari → pengali zoom per frame, tanpa lompatan:
    /// - dihitung hanya antara dua jari yang SAMA dengan frame sebelumnya (jari diangkat, ditambah, atau tertukar = mulai baru);
    /// - baru berlaku setelah jarak jari berubah sedikit, jadi dua jari yang baru menempel tidak mengubah apa pun;
    /// - jari yang sangat rapat dianggap berjarak minimum, karena di sana geseran kecil berarti perubahan rasio yang besar.
    /// </summary>
    public sealed class PinchZoom
    {
        private const float DeadZone = 0.012f, MinSpread = 0.14f, MaxStep = 1.2f;   // bagian dari tinggi layar; pengali per frame

        private int idA, idB;
        private float start, last;
        private bool paired, zooming;

        /// <summary>True jika kedua jari sama dengan frame sebelumnya.</summary>
        public bool Steady { get; private set; }

        public void Reset() => paired = zooming = Steady = false;

        /// <summary>Pengali untuk frame ini (lebih dari 1 = jari merenggang). 1 jika tidak ada perubahan.</summary>
        public float Update(Touch a, Touch b) => Update(a.touchId, a.screenPosition, b.touchId, b.screenPosition, Screen.height);

        public float Update(int firstId, Vector2 first, int secondId, Vector2 second, float screenHeight)
        {
            int low = Mathf.Min(firstId, secondId), high = Mathf.Max(firstId, secondId);
            float spread = Mathf.Max((first - second).magnitude, MinSpread * screenHeight);
            if (!paired || low != idA || high != idB)
            {
                idA = low; idB = high;
                start = last = spread;
                paired = true; zooming = Steady = false;
                return 1f;
            }
            Steady = true;
            if (!zooming)
            {
                if (Mathf.Abs(spread - start) < DeadZone * screenHeight) return 1f;
                zooming = true;
                last = spread;   // mulai dari sini, jarak yang sudah lewat tidak dikejar sekaligus
                return 1f;
            }
            float factor = Mathf.Clamp(spread / last, 1f / MaxStep, MaxStep);
            last = spread;
            return factor;
        }
    }
}
