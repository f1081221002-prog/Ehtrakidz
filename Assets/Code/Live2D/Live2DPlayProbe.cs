#if UNITY_EDITOR
using System.Collections;
using UnityEngine;

namespace Ethrakidz.Live2D
{
    /// <summary>
    /// Probe uji Play Mode otomatis (hanya aktif bila Unity dijalankan dengan argumen -l2dPlayProbe).
    /// Menjalankan scene beberapa detik, menghitung error/exception, lalu keluar. Tidak berpengaruh pada penggunaan normal.
    /// </summary>
    public class Live2DPlayProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            foreach (var a in System.Environment.GetCommandLineArgs())
                if (a == "-l2dPlayProbe")
                {
                    var go = new GameObject("Live2DPlayProbe");
                    DontDestroyOnLoad(go);
                    go.AddComponent<Live2DPlayProbe>();
                    return;
                }
        }

        int errors;

        void OnEnable() { Application.logMessageReceived += OnLog; }
        void OnDisable() { Application.logMessageReceived -= OnLog; }

        void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                if (msg.StartsWith("[L2DProbe]")) return;
                errors++;
                Debug.Log("[L2DProbe] ERROR tertangkap: " + msg);
            }
        }

        IEnumerator Start()
        {
            var anim = FindFirstObjectByType<Live2DAnimator>();
            if (anim == null) { Debug.Log("[L2DProbe] FAIL: Live2DAnimator tidak ada di scene"); UnityEditor.EditorApplication.Exit(2); yield break; }
            var rig = anim.rig;
            Debug.Log("[L2DProbe] mulai. rig.initialized=" + rig.IsInitialized + " canvasPixelRect=" + anim.GetComponentInParent<Canvas>().pixelRect);

            // TANPA memanggil StartTalking(): mulut harus sudah berbicara sendiri (talkOnStart)
            float minX = 99, maxX = -99, minBreath = 99, maxBreath = -99, maxMouth = 0, maxHairFront = 0, maxAcc = 0;
            float t0 = Time.time;
            while (Time.time - t0 < 12f)
            {
                minX = Mathf.Min(minX, rig.Get(L2D.AngleX)); maxX = Mathf.Max(maxX, rig.Get(L2D.AngleX));
                minBreath = Mathf.Min(minBreath, rig.Get(L2D.Breath)); maxBreath = Mathf.Max(maxBreath, rig.Get(L2D.Breath));
                maxMouth = Mathf.Max(maxMouth, rig.Get(L2D.MouthOpenY));
                maxHairFront = Mathf.Max(maxHairFront, Mathf.Abs(rig.Get(L2D.HairFront)));
                maxAcc = Mathf.Max(maxAcc, Mathf.Abs(rig.Get(L2D.HairAccessory)));
                yield return null;
            }
            Debug.Log("[L2DProbe] 12s tanpa perintah: AngleX " + minX.ToString("0.00") + ".." + maxX.ToString("0.00") + " Breath " + minBreath.ToString("0.00") + ".." + maxBreath.ToString("0.00")
                + " | mouth max=" + maxMouth.ToString("0.00") + " | |HairFront|max=" + maxHairFront.ToString("0.00") + " |Accessory|max=" + maxAcc.ToString("0.00"));

            foreach (var g in anim.GestureNames) { if (!anim.PlayGesture(g)) errors++; yield return new WaitForSeconds(0.2f); }

            bool ok = errors == 0 && maxX - minX > 0.5f && maxBreath > 0.5f && maxMouth > 0.3f && maxHairFront < 0.001f && maxAcc < 0.001f;
            Debug.Log("[L2DProbe] " + (ok ? "PASS" : "FAIL") + " errors=" + errors);
            UnityEditor.EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
#endif
