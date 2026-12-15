using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Sensor gerak HP untuk membantu pelacak AR; semuanya opsional.
    /// - Kemiringan (akselerometer): arah bawah. Ada di hampir semua HP.
    /// - Giroskop: putaran HP. Tidak ada di HP seperti Oppo A17. Baru dipakai setelah terbukti cocok dengan gambar kamera,
    ///   karena arah sumbunya bisa berbeda di HP tertentu.
    /// Hasil dalam koordinat pelacak: x kanan, y bawah, z depan (ke arah yang dilihat kamera belakang).
    /// </summary>
    public sealed class ArMotionSensors
    {
        private const int TrustNeeded = 12;

        private Sensor gravity, accelerometer, gyroscope;
        private float3 down;
        private bool hasDown;
        private float3x3 turn = float3x3.identity;
        private int trust;

        public bool HasGyroscope => gyroscope != null;
        public bool GyroscopeTrusted => trust >= TrustNeeded;
        /// <summary>Arah bawah di koordinat kamera, atau null jika HP tidak punya sensornya.</summary>
        public float3? Down => hasDown ? math.normalize(down) : (float3?)null;

        public void Enable()
        {
            gravity = Activate(GravitySensor.current);
            accelerometer = gravity == null ? Activate(Accelerometer.current) : null;
            gyroscope = Activate(UnityEngine.InputSystem.Gyroscope.current);
            hasDown = false; trust = 0; turn = float3x3.identity;
        }

        public void Disable()
        {
            foreach (var s in new[] { gravity, accelerometer, gyroscope })
                if (s != null && s.added) InputSystem.DisableDevice(s);
            gravity = accelerometer = gyroscope = null;
        }

        private static Sensor Activate(Sensor sensor)
        {
            if (sensor != null) InputSystem.EnableDevice(sensor);
            return sensor;
        }

        /// <summary>Panggil tiap frame.</summary>
        public void Update(float deltaTime)
        {
            Vector3 g = gravity is GravitySensor gs ? gs.gravity.ReadValue() : accelerometer is Accelerometer acc ? acc.acceleration.ReadValue() : Vector3.zero;
            if (g.sqrMagnitude > 0.25f)
            {
                float3 now = math.normalize(new float3(g.x, -g.y, -g.z));
                // Akselerometer ikut membaca guncangan tangan, jadi diratakan; sensor gravitasi sudah halus.
                down = hasDown ? math.lerp(down, now, 1f - math.exp(-(gravity != null ? 30f : 6f) * deltaTime)) : now;
                hasDown = math.lengthsq(down) > 0.01f;
            }
            if (gyroscope is UnityEngine.InputSystem.Gyroscope gyro)
            {
                Vector3 w = gyro.angularVelocity.ReadValue();
                turn = math.mul(turn, ArPoseTracker.Exp(new float3(w.x, -w.y, -w.z) * deltaTime));
            }
        }

        /// <summary>Putaran giroskop sejak panggilan terakhir.</summary>
        public float3x3 TakeTurn()
        {
            var t = ArPoseTracker.Orthonormal(turn);
            turn = float3x3.identity;
            return t;
        }

        /// <summary>Bandingkan putaran giroskop dengan yang terlihat kamera; giroskop dipercaya setelah berkali-kali cocok.</summary>
        public void Verify(float3x3 gyroTurn, float3x3 seenTurn)
        {
            if (gyroscope == null) return;
            float seen = ArPoseTracker.AngleDeg(seenTurn, float3x3.identity), gap = ArPoseTracker.AngleDeg(seenTurn, gyroTurn);
            if (seen < 0.5f) return;   // hampir diam: tidak membuktikan apa-apa
            trust = math.clamp(trust + (gap < 0.5f * seen ? 1 : -2), -40, 40);
        }
    }
}
