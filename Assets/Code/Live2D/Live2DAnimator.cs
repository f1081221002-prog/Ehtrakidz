using System;
using System.Collections.Generic;
using UnityEngine;
using static Ethrakidz.Live2D.Live2DMath;
using Random = UnityEngine.Random;

namespace Ethrakidz.Live2D
{
    /// <summary>Satu kanal fisika pegas (rambut, pita, lengan...). Keluarannya sudut sway dalam derajat.</summary>
    [Serializable]
    public class SpringChannel
    {
        [Tooltip("Frekuensi alami (Hz). Makin kecil = ayunan makin lambat/berat.")]
        public float freq = 2f;
        [Tooltip("Redaman. 0.2 = melenting banyak, 1 = tidak melenting.")]
        public float zeta = 0.35f;
        [Tooltip("Derajat sway per (piksel/detik) kecepatan kepala/badan.")]
        public float velocityGain = 0.06f;
        [Tooltip("Seberapa banyak rambut 'tertinggal' saat kepala miring (0..1).")]
        public float tiltFollow = 0.25f;
        [Tooltip("Amplitudo angin halus (derajat).")]
        public float wind = 0.4f;
        public float limit = 9f;

        [NonSerialized] public float x;
        [NonSerialized] public float v;
        [NonSerialized] public float seed;

        public SpringChannel() { }
        public SpringChannel(float freq, float zeta, float velocityGain, float tiltFollow, float wind, float limit)
        {
            this.freq = freq; this.zeta = zeta; this.velocityGain = velocityGain;
            this.tiltFollow = tiltFollow; this.wind = wind; this.limit = limit;
        }

        public void Step(float dt, float target)
        {
            float w = 2f * Mathf.PI * freq;
            // semi-implicit Euler; dt sudah dipecah kecil oleh pemanggil
            float acc = w * w * (target - x) - 2f * zeta * w * v;
            v += acc * dt;
            x += v * dt;
            if (x > limit) { x = limit; if (v > 0) v = 0; }
            else if (x < -limit) { x = -limit; if (v < 0) v = 0; }
        }
    }

    /// <summary>
    /// "Sutradara" gerak: membuat karakter terus tampak hidup.
    ///  - napas, kedip (termasuk kedip ganda), gerak mata (saccade) yang diikuti kepala
    ///  - drift kepala/badan halus (noise berlapis)
    ///  - gesture acak: penasaran, melihat sekeliling, mengangguk, bergeser berat badan, senyum, berpikir, menghela napas, ...
    ///  - saat bicara: mulut (Live2DLipSync), kepala menekan, alis naik pada penekanan kata
    ///  - fisika pegas untuk rambut, aksesori, pita, lengan, tangan
    /// Hasilnya ditulis ke Live2DRig lalu rig.Apply().
    /// </summary>
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    [AddComponentMenu("Ethrakidz/Live2D/Animator")]
    public class Live2DAnimator : MonoBehaviour
    {
        public Live2DRig rig;
        public Live2DLipSync lipSync;

        [Header("Umum")]
        [Tooltip("Matikan untuk mengendalikan parameter secara manual (fisika tetap jalan).")]
        public bool autoPose = true;
        [Range(0f, 3f)] public float intensity = 1f;
        [Tooltip("Pengali tambahan semua gerak idle (badan, kepala, alis). 1 = default; naikkan bila masih kurang terlihat.")]
        public float motionScale = 1f;
        public bool useUnscaledTime = false;

        [Header("Napas")]
        public float breathPeriod = 3.9f;

        [Header("Kedip")]
        [Tooltip("Kalau true: kedip mengikuti pola interval di bawah (detik, diulang). Kedip pertama pada detik ke-4.")]
        public bool useBlinkPattern = true;
        public float[] blinkPattern = { 4f, 9f, 4f, 3f, 5f, 9f };
        public Vector2 blinkInterval = new Vector2(2.2f, 5.6f);   // dipakai bila useBlinkPattern = false
        [Range(0f, 1f)] public float doubleBlinkChance = 0.18f;   // dipakai bila useBlinkPattern = false
        int blinkIdx;

        [Header("Tatapan & kepala")]
        public Vector2 saccadeInterval = new Vector2(0.9f, 3.4f);
        [Tooltip("Seberapa jauh kepala ikut arah tatapan (derajat per 1.0 gaze).")]
        public float headFollowX = 9f, headFollowY = 6f;
        public bool followPointer = false;
        [Range(0f, 1f)] public float pointerStrength = 0.9f;
        public float pointerIdleTimeout = 3.5f;

        [Header("Gesture acak")]
        public bool gesturesEnabled = true;
        public Vector2 gestureInterval = new Vector2(3f, 7f);

        [Header("Rambut yang boleh bergerak sendiri")]
        [Tooltip("Front_Hair menyatu dengan rambut kepala: false = hanya ikut kepala (tidak bergoyang sendiri).")]
        public bool swayFrontHair = false;
        [Tooltip("Hair_Accessory tersangkut di kepala: false = hanya ikut kepala.")]
        public bool swayAccessory = false;

        [Header("Bicara")]
        [Tooltip("Tanpa audio: mulut langsung berbicara (prosedural) sejak scene mulai.")]
        public bool talkOnStart = true;

        [Header("Fisika")]
        public bool physicsEnabled = true;
        public SpringChannel hairBack = new SpringChannel(1.5f, 0.30f, 0.040f, 0.30f, 0.35f, 9f);
        public SpringChannel hairFront = new SpringChannel(2.1f, 0.32f, 0.050f, 0.18f, 0.45f, 9f);
        public SpringChannel hairBangs = new SpringChannel(2.5f, 0.30f, 0.060f, 0.15f, 0.55f, 10f);
        public SpringChannel hairStrands = new SpringChannel(2.2f, 0.32f, 0.055f, 0.20f, 0.50f, 9f);
        public SpringChannel hairSide = new SpringChannel(3.0f, 0.30f, 0.045f, 0.10f, 0.50f, 7f);
        public SpringChannel accessory = new SpringChannel(1.8f, 0.45f, 0.020f, 0.15f, 0.15f, 4.5f);
        public SpringChannel ribbon = new SpringChannel(1.0f, 0.22f, 0.060f, 0.10f, 1.60f, 9f);
        public SpringChannel arm = new SpringChannel(1.4f, 0.45f, 0.030f, 0.00f, 0.00f, 4.0f);
        public SpringChannel hand = new SpringChannel(2.2f, 0.28f, 0.000f, 0.00f, 0.00f, 8.0f);

        // ------------------------------------------------------------------ state
        float time;
        float seed;

        // napas
        float breathPhase;

        // kedip
        float blinkTimer;
        float blinkT = -1f;
        float blinkClose, blinkHold, blinkOpen;
        bool pendingDouble;

        // gaze
        Vector2 gaze, gazeVel, gazeTarget;
        float saccadeTimer;
        Vector2 headFollow, headFollowVel;

        // pointer
        Vector2 pointerDir;
        bool pointerActive;
        float pointerIdle;
        bool manualLook;
        Vector2 manualLookDir;

        // gesture
        class Gesture
        {
            public string name;
            public float duration;
            public float weight;
            public Action<Live2DAnimator, float> eval; // (animator, t01)
            public Action<Live2DAnimator> begin;
            public bool talkSafe; // boleh dimainkan saat sedang bicara
        }
        readonly List<Gesture> gestures = new List<Gesture>();
        Gesture current;
        float gestureT;
        float gestureTimer;
        float side = 1f;
        string lastGesture;

        // nilai additif dari gesture (di-reset tiap frame)
        float gHeadX, gHeadY, gHeadZ, gBodyX, gBodyZ, gGazeX, gGazeY;
        float gBrowL, gBrowR, gBrowAngL, gBrowAngR, gForm, gMouth, gSquint, gBreath;

        // pegas anggukan / alis / miring (dipicu beat bicara)
        // Anggukan/alis/miring saat bicara: gerak SEKALI JALAN yang halus (naik pelan, turun lebih pelan), tanpa memantul.
        float nodAmp, nodT = 99f, browAmp, browT = 99f, tiltAmp, tiltT = 99f, bodyZPrev;
        float nodX, browX, tiltX;
        public float nodDuration = 3.2f, browDuration = 2.6f, tiltDuration = 3.6f;
        [Range(0f, 1f)] public float nodChance = 0.6f;

        static float Pulse(float t, float dur)
        {
            if (t >= dur) return 0f;
            return Env(t / dur, 0.40f, 0.60f);
        }

        // fisika
        Vector2 prevHead, prevBody;
        bool havePrev;
        Vector2 headVel, bodyVel;
        float impulse;

        float Dt => useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;

        // ====================================================================== API
        public void StartTalking() { if (lipSync) lipSync.StartTalking(); }
        public void StopTalking() { if (lipSync) lipSync.StopTalking(); }
        public void Speak(AudioSource src) { if (lipSync) lipSync.Speak(src); }
        public void Speak(AudioClip clip) { if (lipSync) lipSync.Speak(clip); }
        public bool IsTalking => lipSync != null && lipSync.IsTalking;

        /// <summary>Paksa karakter menatap arah tertentu (-1..1 pada tiap sumbu). Panggil ClearLook() untuk kembali otomatis.</summary>
        public void LookAt(Vector2 dir)
        {
            manualLook = true;
            manualLookDir = Vector2.ClampMagnitude(dir, 1f);
        }
        public void ClearLook() { manualLook = false; }

        public IReadOnlyList<string> GestureNames
        {
            get
            {
                var l = new List<string>();
                foreach (var g in gestures) l.Add(g.name);
                return l;
            }
        }

        public bool PlayGesture(string gestureName)
        {
            foreach (var g in gestures)
                if (string.Equals(g.name, gestureName, StringComparison.OrdinalIgnoreCase))
                {
                    BeginGesture(g);
                    return true;
                }
            return false;
        }

        public void AddImpulse(float strength) { impulse += strength; }

        // ====================================================================== unity
        void Reset()
        {
            rig = GetComponent<Live2DRig>();
            lipSync = GetComponent<Live2DLipSync>();
        }

        bool inited;

        void Awake()
        {
            EnsureInit();
        }

        void EnsureInit()
        {
            if (inited) return;
            inited = true;
            if (rig == null) rig = GetComponent<Live2DRig>();
            if (lipSync == null) lipSync = GetComponent<Live2DLipSync>();
            seed = Random.Range(0f, 1000f);
            blinkIdx = 0;
            blinkTimer = (useBlinkPattern && blinkPattern != null && blinkPattern.Length > 0)
                ? blinkPattern[blinkIdx++ % blinkPattern.Length]
                : Random.Range(blinkInterval.x, blinkInterval.y);
            saccadeTimer = Random.Range(saccadeInterval.x, saccadeInterval.y);
            gestureTimer = Random.Range(2.5f, 5f);
            hairBack.seed = 1.3f; hairFront.seed = 7.1f; hairBangs.seed = 11.9f; hairStrands.seed = 17.3f;
            hairSide.seed = 23.7f; accessory.seed = 31.1f; ribbon.seed = 41.9f; arm.seed = 53.3f; hand.seed = 61.7f;
            BuildGestures();
            if (talkOnStart && lipSync != null) lipSync.StartTalking();
        }

        /// <summary>true = jangan jalan sendiri di LateUpdate; ada komponen lain (mis. Live2DCubismView) yang memanggil Tick().</summary>
        [HideInInspector] public bool externalTick;

        void LateUpdate()
        {
            if (externalTick) return;
            Tick(Dt);
        }

        /// <summary>Satu langkah simulasi. Dipanggil otomatis tiap frame; boleh dipanggil manual (mis. untuk uji di Editor).</summary>
        public void Tick(float deltaTime)
        {
            if (rig == null) return;
            if (!rig.IsInitialized) rig.Initialize();
            EnsureInit();

            float dt = Mathf.Min(deltaTime, 0.05f);
            if (dt <= 0f) return;
            time += dt;

            if (lipSync != null) lipSync.Step(dt);

            if (autoPose) StepPose(dt);
            if (physicsEnabled) StepPhysics(dt);

            rig.Apply();
        }

        // ====================================================================== pose
        float Noise(float t, float seedOffset)
        {
            return (Mathf.PerlinNoise(t, seed + seedOffset) - 0.5f) * 2f;
        }

        void StepPose(float dt)
        {
            float k = intensity;
            float talk = lipSync != null ? lipSync.TalkBlend : 0f;

            ResetGestureOutputs();
            StepGestures(dt);

            // ----- napas -----
            float period = breathPeriod * (1f + 0.08f * Noise(time * 0.1f, 3f));
            breathPhase += dt / Mathf.Max(0.5f, period);
            if (breathPhase > 1f) breathPhase -= 1f;
            float b = 0.5f - 0.5f * Mathf.Cos(breathPhase * Mathf.PI * 2f);
            float breathAmp = Mathf.Clamp(0.78f + 0.14f * Noise(time * 0.07f, 5f) + gBreath, 0f, 1f);
            float breathVal = Mathf.Pow(b, 1.15f) * breathAmp * (1f + 0.15f * talk);

            // ----- kedip -----
            float blink = StepBlink(dt, talk);

            // ----- tatapan -----
            StepGaze(dt, talk);

            // ----- kepala -----
            // Sinus berperiode berbeda (selalu terlihat) + noise (supaya tidak berulang).
            float t = time;
            const float TAU = 6.2831853f;
            float ms = motionScale * k;
            float s1 = Mathf.Sin(t * TAU / 6.7f), s2 = Mathf.Sin(t * TAU / 4.3f + 1.3f), s3 = Mathf.Sin(t * TAU / 9.1f + 2.1f);
            float nx = s3 * 4.0f + Noise(t * 0.25f, 10f) * 3.5f + Noise(t * 0.62f, 20f) * 1.2f;
            float ny = s2 * 3.2f + Noise(t * 0.22f, 30f) * 3.0f + Noise(t * 0.55f, 40f) * 1.0f;
            float nz = s1 * 3.0f + Noise(t * 0.20f, 50f) * 3.0f + Noise(t * 0.48f, 60f) * 1.0f;

            float env = lipSync != null ? lipSync.Envelope : 0f;
            float emph = lipSync != null ? lipSync.Emphasis : 0f;

            // anggukan per penekanan kata (pegas): kepala turun lalu kembali, alis naik, miring sedikit
            if (lipSync != null && lipSync.Beat)
            {
                if (Random.value < nodChance)
                {
                    nodAmp = -Random.Range(3.5f, 6.0f); nodT = 0f;
                    browAmp = Random.Range(0.25f, 0.45f); browT = 0f;
                    tiltAmp = (Random.value < 0.5f ? -1f : 1f) * Random.Range(2.0f, 4.0f); tiltT = 0f;
                }
            }
            nodT += dt; browT += dt; tiltT += dt;
            nodX = nodAmp * Pulse(nodT, nodDuration);
            browX = browAmp * Pulse(browT, browDuration);
            tiltX = tiltAmp * Pulse(tiltT, tiltDuration);

            float talkX = (Noise(t * 1.1f, 70f) * 5.5f + Mathf.Sin(t * TAU / 2.3f) * 2.5f) * talk;
            float talkZ = (Noise(t * 0.9f, 80f) * 4.5f + tiltX) * talk;
            float talkY = (Noise(t * 1.5f, 90f) * 1.5f - 5.0f * env - 2.0f * emph + nodX) * talk;

            float headX = (nx * ms) + headFollow.x * headFollowX + gHeadX + talkX * ms;
            float headY = (ny * ms) + headFollow.y * headFollowY + gHeadY + talkY * ms;
            float headZ = (nz * ms) + gHeadZ + talkZ * ms + bodyZPrev * 0.45f;   // kepala miring SEARAH condongnya badan

            // ----- badan: ayunan berat badan + napas + ikut gerak kepala -----
            float bodyZ = (Mathf.Sin(t * TAU / 5.3f) * 3.2f + Noise(t * 0.18f, 100f) * 2.0f) * ms + breathVal * 0.6f + gBodyZ + talk * Noise(t * 0.8f, 105f) * 1.2f;
            float bodyX = (Mathf.Sin(t * TAU / 7.7f + 0.7f) * 2.8f + Noise(t * 0.15f, 110f) * 1.5f) * ms + headX * 0.25f + gBodyX;
            bodyZPrev = Mathf.Lerp(bodyZPrev, bodyZ, 1f - Mathf.Exp(-3f * dt));

            // ----- alis -----
            float browN = (Noise(t * 0.35f, 120f) * 0.28f + Mathf.Sin(t * TAU / 5.1f + 0.4f) * 0.12f) * ms;
            float browTalk = (Mathf.Clamp01(emph * 4f) * 0.7f + browX) * talk;
            float browBlink = -0.10f * blink;
            float browL = browN + browTalk + browBlink + gBrowL;
            float browR = browN * 0.6f + browTalk * 0.9f + browBlink + gBrowR;
            float browAngN = Noise(t * 0.3f, 125f) * 0.25f * ms;

            // ----- mulut -----
            float mouth = (lipSync != null ? lipSync.Mouth : 0f) + gMouth;
            float form = (lipSync != null ? lipSync.Form * 0.8f : 0f) + gForm;

            // ----- tulis ke rig -----
            float open = Mathf.Clamp01(1f - gSquint);
            rig[L2D.AngleX] = Mathf.Clamp(headX, -18f, 18f);   // batas aman: tanpa celah di tepi wajah
            rig[L2D.AngleY] = Mathf.Clamp(headY, -18f, 18f);
            rig[L2D.AngleZ] = Mathf.Clamp(headZ, -22f, 22f);
            rig[L2D.BodyAngleX] = Mathf.Clamp(bodyX, -10f, 10f);
            rig[L2D.BodyAngleZ] = Mathf.Clamp(bodyZ, -10f, 10f);
            rig[L2D.Breath] = breathVal;
            rig[L2D.EyeLOpen] = open * (1f - blink);
            rig[L2D.EyeROpen] = open * (1f - Mathf.Clamp01(blink * 1.04f - 0.02f)); // sedikit asimetris = lebih alami
            rig[L2D.EyeBallX] = Mathf.Clamp(gaze.x, -1f, 1f);
            rig[L2D.EyeBallY] = Mathf.Clamp(gaze.y, -1f, 1f);
            rig[L2D.BrowLY] = Mathf.Clamp(browL, -1f, 1f);
            rig[L2D.BrowRY] = Mathf.Clamp(browR, -1f, 1f);
            rig[L2D.BrowLAngle] = Mathf.Clamp(gBrowAngL + browAngN, -1f, 1f);
            rig[L2D.BrowRAngle] = Mathf.Clamp(gBrowAngR - browAngN, -1f, 1f);
            rig[L2D.MouthOpenY] = Mathf.Clamp01(mouth);
            rig[L2D.MouthForm] = Mathf.Clamp(form, -1f, 1f);
        }

        // ---------------------------------------------------------------- kedip
        float StepBlink(float dt, float talk)
        {
            if (blinkT < 0f)
            {
                blinkTimer -= dt;
                if (blinkTimer <= 0f)
                {
                    blinkT = 0f;
                    blinkClose = Random.Range(0.085f, 0.115f);
                    blinkHold = Random.Range(0.030f, 0.060f);
                    blinkOpen = Random.Range(0.140f, 0.190f);
                    pendingDouble = !useBlinkPattern && Random.value < doubleBlinkChance;
                }
                return 0f;
            }

            blinkT += dt;
            float v;
            if (blinkT < blinkClose) v = Smooth01(blinkT / blinkClose);
            else if (blinkT < blinkClose + blinkHold) v = 1f;
            else v = 1f - Smooth01((blinkT - blinkClose - blinkHold) / blinkOpen);

            if (blinkT >= blinkClose + blinkHold + blinkOpen)
            {
                float blinkDur = blinkClose + blinkHold + blinkOpen;
                blinkT = -1f;
                if (useBlinkPattern && blinkPattern != null && blinkPattern.Length > 0)
                    blinkTimer = Mathf.Max(0.3f, blinkPattern[blinkIdx++ % blinkPattern.Length] - blinkDur); // interval dihitung dari awal kedip ke awal kedip berikutnya
                else
                    blinkTimer = pendingDouble ? Random.Range(0.10f, 0.22f)
                                               : Random.Range(blinkInterval.x, blinkInterval.y) * (1f - 0.2f * talk);
                pendingDouble = false;
                v = 0f;
            }
            return v;
        }

        // ---------------------------------------------------------------- gaze
        /// <summary>Arah tatap diberikan menurut layar; bila tampilan karakter dicerminkan (uvRect lebar negatif), sumbu x dibalik.</summary>
        Vector2 ToModelSide(Vector2 dir)
        {
            if (TryGetComponent(out UnityEngine.UI.RawImage shown) && shown.uvRect.width < 0f) dir.x = -dir.x;
            return dir;
        }

        void StepGaze(float dt, float talk)
        {
            bool havePointer = false;
            if (followPointer && TryGetPointerDir(out pointerDir))
            {
                if (pointerActive == false || Vector2.Distance(pointerDir, lastPointerDir) > 0.01f) pointerIdle = 0f;
                lastPointerDir = pointerDir;
                pointerActive = true;
                pointerIdle += dt;
                havePointer = pointerIdle < pointerIdleTimeout;
            }

            saccadeTimer -= dt;
            if (saccadeTimer <= 0f)
            {
                float r = Random.value;
                Vector2 t;
                if (r < 0.55f) t = new Vector2(Random.Range(-0.12f, 0.12f), Random.Range(-0.08f, 0.10f));
                else if (r < 0.85f) t = new Vector2(Random.Range(0.25f, 0.5f) * (Random.value < 0.5f ? -1 : 1), Random.Range(-0.2f, 0.25f));
                else t = new Vector2(Random.Range(0.55f, 0.85f) * (Random.value < 0.5f ? -1 : 1), Random.Range(-0.3f, 0.35f));
                gazeTarget = t * (1f - 0.5f * talk);
                saccadeTimer = Random.Range(saccadeInterval.x, saccadeInterval.y) * (1f + 0.5f * talk);
            }

            Vector2 target = gazeTarget;
            if (manualLook) target = ToModelSide(manualLookDir);
            else if (havePointer) target = ToModelSide(pointerDir * pointerStrength);
            target += new Vector2(gGazeX, gGazeY);

            // mikro-saccade
            target.x += Noise(time * 3.1f, 130f) * 0.025f;
            target.y += Noise(time * 2.7f, 140f) * 0.020f;

            gaze = Vector2.SmoothDamp(gaze, target, ref gazeVel, 0.055f, Mathf.Infinity, dt);
            gaze = Vector2.ClampMagnitude(gaze, 1.15f);

            // kepala mengikuti mata, lebih lambat
            Vector2 headT = new Vector2(gaze.x, gaze.y);
            headFollow = Vector2.SmoothDamp(headFollow, headT, ref headFollowVel, 0.38f, Mathf.Infinity, dt);
        }

        Vector2 lastPointerDir;

        bool TryGetPointerDir(out Vector2 dir)
        {
            dir = Vector2.zero;
            Vector2 pos;
#if ENABLE_INPUT_SYSTEM
            var p = UnityEngine.InputSystem.Pointer.current;
            if (p == null) return false;
            pos = p.position.ReadValue();
#elif ENABLE_LEGACY_INPUT_MANAGER
            pos = Input.mousePosition;
#else
            return false;
#endif
            if (rig == null || rig.rigRoot == null) return false;
            var t = rig.tuning;
            Rect r = rig.rigRoot.rect;
            Vector3 world = rig.rigRoot.TransformPoint(new Vector3(r.xMin + t.headCenterX, r.yMax - t.faceCenterY, 0f));
            var canvas = rig.GetComponentInParent<Canvas>();
            Camera cam = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay) ? canvas.worldCamera : null;
            Vector2 face = RectTransformUtility.WorldToScreenPoint(cam, world);
            Vector2 d = (pos - face) / (Screen.height * 0.30f);
            dir = Vector2.ClampMagnitude(d, 1f);
            return true;
        }

        // ====================================================================== fisika
        void StepPhysics(float dt)
        {
            var t = rig.tuning;
            Vector2 headNow = rig.TransformHeadPoint(new Vector2(t.headCenterX, t.faceCenterY));
            Vector2 bodyNow = rig.TransformBodyPoint(new Vector2(t.torsoCx, 2600f)); // titik di sabuk (ikut badan)

            if (!havePrev) { prevHead = headNow; prevBody = bodyNow; havePrev = true; }
            Vector2 hv = (headNow - prevHead) / dt;
            Vector2 bv = (bodyNow - prevBody) / dt;
            prevHead = headNow; prevBody = bodyNow;
            // low-pass supaya tidak patah-patah
            headVel = Vector2.Lerp(headVel, hv, 1f - Mathf.Exp(-18f * dt));
            bodyVel = Vector2.Lerp(bodyVel, bv, 1f - Mathf.Exp(-18f * dt));

            float tilt = rig[L2D.AngleZ] / 30f * t.headTiltMaxDeg;
            float lean = rig[L2D.BodyAngleZ] / 10f * t.leanMaxDeg;
            float windT = time;

            int steps = Mathf.Max(1, Mathf.CeilToInt(dt / (1f / 120f)));
            float sdt = dt / steps;

            float imp = impulse; impulse = 0f;
            if (imp != 0f)
            {
                hairBack.v += imp * 0.6f; hairFront.v += imp; hairBangs.v += imp * 1.2f; hairStrands.v += imp;
                hairSide.v += imp * 1.6f; accessory.v += imp * 0.3f; ribbon.v += imp * 0.5f;
            }

            Drive(hairBack, steps, sdt, -headVel.x, tilt + lean, windT, 0f);
            Drive(hairFront, steps, sdt, -headVel.x, tilt + lean, windT, 0f);
            Drive(hairBangs, steps, sdt, -headVel.x, tilt + lean, windT, 0f);
            Drive(hairStrands, steps, sdt, -headVel.x, tilt + lean, windT, 0f);
            Drive(hairSide, steps, sdt, -headVel.x, tilt + lean, windT, 0f);
            Drive(accessory, steps, sdt, -headVel.x, tilt + lean, windT, 0f);
            Drive(ribbon, steps, sdt, -bodyVel.x, lean, windT, 0f);

            // lengan: mengembang saat tarik napas, tertinggal dari condongnya badan (inersia), + melayang pelan sendiri
            float br = rig[L2D.Breath];
            float aIdleL = Noise(time * 0.38f + 11f, 311f) * 1.6f + Mathf.Sin(time * 2.1f + 0.5f) * 0.35f;
            float aIdleR = Noise(time * 0.36f + 23f, 331f) * 1.6f + Mathf.Sin(time * 1.9f + 2.2f) * 0.35f;
            float tL = -1.3f * br - lean * 0.55f + aIdleL;
            float tR = +1.3f * br - lean * 0.55f + aIdleR;
            Drive(arm, steps, sdt, -bodyVel.x, 0f, windT, 0f, tL * intensity, tR * intensity, out float aL, out float aR);
            rig[L2D.ArmL] = aL;
            rig[L2D.ArmR] = aR;
            // tangan tertinggal dari lengan + ayunan pergelangan sendiri = gerak sekunder
            float hIdleL = Noise(time * 0.55f + 41f, 411f) * 2.4f;
            float hIdleR = Noise(time * 0.52f + 57f, 431f) * 2.4f;
            Drive(hand, steps, sdt, -bodyVel.x, 0f, windT, 0f, (aL * 1.7f + hIdleL) * intensity, (aR * 1.7f + hIdleR) * intensity, out float hL, out float hR);
            rig[L2D.HandL] = hL;
            rig[L2D.HandR] = hR;

            rig[L2D.HairBack] = hairBack.x;
            rig[L2D.HairFront] = swayFrontHair ? hairFront.x : 0f;
            rig[L2D.HairBangs] = hairBangs.x;
            rig[L2D.HairStrands] = hairStrands.x;
            rig[L2D.HairSideL] = hairSide.x;
            rig[L2D.HairSideR] = hairSide.x * 0.9f + 0.4f * Mathf.Sin(time * 2.3f + 1.7f) * hairSide.wind;
            rig[L2D.HairAccessory] = swayAccessory ? accessory.x : 0f;
            rig[L2D.Ribbon] = ribbon.x;
        }

        void Drive(SpringChannel c, int steps, float sdt, float velDrive, float tilt, float windT, float extra)
        {
            float wind = c.wind * Noise(windT * 0.55f + c.seed, 200f + c.seed) * intensity;
            float target = Mathf.Clamp(velDrive * c.velocityGain, -c.limit, c.limit) - tilt * c.tiltFollow + wind + extra;
            for (int i = 0; i < steps; i++) c.Step(sdt, target);
        }

        // Varian dua sisi (kiri/kanan) yang berbagi satu kanal pegas simetris.
        float armLx, armLv, armRx, armRv;
        float handLx, handLv, handRx, handRv;

        void Drive(SpringChannel c, int steps, float sdt, float velDrive, float tilt, float windT, float extra,
                   float targetL, float targetR, out float outL, out float outR)
        {
            bool isHand = ReferenceEquals(c, hand);
            float drive = Mathf.Clamp(velDrive * c.velocityGain, -c.limit, c.limit);
            float tl = targetL + drive;
            float tr = targetR + drive;

            ref float xl = ref (isHand ? ref handLx : ref armLx);
            ref float vl = ref (isHand ? ref handLv : ref armLv);
            ref float xr = ref (isHand ? ref handRx : ref armRx);
            ref float vr = ref (isHand ? ref handRv : ref armRv);

            float w = 2f * Mathf.PI * c.freq;
            for (int i = 0; i < steps; i++)
            {
                vl += (w * w * (tl - xl) - 2f * c.zeta * w * vl) * sdt; xl += vl * sdt;
                vr += (w * w * (tr - xr) - 2f * c.zeta * w * vr) * sdt; xr += vr * sdt;
            }
            xl = Mathf.Clamp(xl, -c.limit, c.limit);
            xr = Mathf.Clamp(xr, -c.limit, c.limit);
            outL = xl;
            outR = xr;
        }

        // ====================================================================== gesture
        void ResetGestureOutputs()
        {
            gHeadX = gHeadY = gHeadZ = gBodyX = gBodyZ = gGazeX = gGazeY = 0f;
            gBrowL = gBrowR = gBrowAngL = gBrowAngR = gForm = gMouth = gSquint = gBreath = 0f;
        }

        void StepGestures(float dt)
        {
            if (current != null)
            {
                gestureT += dt;
                float t01 = Mathf.Clamp01(gestureT / current.duration);
                current.eval(this, t01);
                if (gestureT >= current.duration)
                {
                    current = null;
                    gestureTimer = Random.Range(gestureInterval.x, gestureInterval.y);
                }
                return;
            }

            if (!gesturesEnabled || !autoPose) return;
            gestureTimer -= dt;
            if (gestureTimer <= 0f) BeginGesture(PickGesture());
        }

        bool Eligible(Gesture g, bool talking)
        {
            return g.name != lastGesture && (!talking || g.talkSafe);
        }

        Gesture PickGesture()
        {
            bool talking = lipSync != null && lipSync.IsTalking;
            float total = 0f;
            foreach (var g in gestures) if (Eligible(g, talking)) total += g.weight;
            float r = Random.value * total;
            foreach (var g in gestures)
            {
                if (!Eligible(g, talking)) continue;
                r -= g.weight;
                if (r <= 0f) return g;
            }
            return gestures[0];
        }

        void BeginGesture(Gesture g)
        {
            current = g;
            gestureT = 0f;
            lastGesture = g.name;
            side = Random.value < 0.5f ? -1f : 1f;
            g.begin?.Invoke(this);
        }

        /// <summary>Selubung naik-turun halus: 0 -> 1 dalam 'a', tahan, lalu 1 -> 0 dalam 'b' (a, b = fraksi durasi).</summary>
        static float Env(float t, float a, float b)
        {
            return Smooth01(t / Mathf.Max(0.0001f, a)) * Smooth01((1f - t) / Mathf.Max(0.0001f, b));
        }

        /// <summary>Interpolasi halus antar keyframe (waktu 0..1 naik).</summary>
        static float Key(float t, params float[] tv)
        {
            int n = tv.Length / 2;
            if (t <= tv[0]) return tv[1];
            for (int i = 1; i < n; i++)
            {
                float t0 = tv[(i - 1) * 2], v0 = tv[(i - 1) * 2 + 1];
                float t1 = tv[i * 2], v1 = tv[i * 2 + 1];
                if (t <= t1) return Mathf.Lerp(v0, v1, Smooth01((t - t0) / Mathf.Max(0.0001f, t1 - t0)));
            }
            return tv[tv.Length - 1];
        }

        void BuildGestures()
        {
            gestures.Clear();

            gestures.Add(new Gesture
            {
                name = "Curious", duration = 3.4f, weight = 1.0f, talkSafe = true,
                eval = (a, t) =>
                {
                    float e = Env(t, 0.25f, 0.30f);
                    a.gHeadZ = a.side * 12f * e; a.gHeadY = 4.5f * e; a.gHeadX = -a.side * 4.0f * e; a.gBodyZ = a.side * 1.5f * e;
                    if (a.side > 0) { a.gBrowR = 0.55f * e; a.gBrowL = 0.25f * e; } else { a.gBrowL = 0.55f * e; a.gBrowR = 0.25f * e; }
                    a.gGazeY = 0.10f * e;
                }
            });

            gestures.Add(new Gesture
            {
                name = "LookAround", duration = 5.4f, weight = 0.9f,
                eval = (a, t) =>
                {
                    a.gGazeX = a.side * Key(t, 0f, 0f, 0.16f, -0.78f, 0.40f, -0.78f, 0.62f, 0.80f, 0.82f, 0.80f, 1f, 0f);
                    a.gGazeY = Key(t, 0f, 0f, 0.2f, 0.08f, 0.6f, -0.05f, 1f, 0f);
                }
            });

            gestures.Add(new Gesture
            {
                name = "Nod", duration = 3.6f, weight = 1.1f, talkSafe = true,
                eval = (a, t) =>
                {
                    a.gHeadY = -7f * Key(t, 0f, 0f, 0.25f, 1f, 0.50f, 0.15f, 0.70f, 0.65f, 1f, 0f);
                    a.gBrowL = a.gBrowR = 0.18f * Env(t, 0.3f, 0.5f);
                }
            });

            gestures.Add(new Gesture
            {
                name = "WeightShift", duration = 3.4f, weight = 0.8f, talkSafe = true,
                eval = (a, t) =>
                {
                    float e = Env(t, 0.35f, 0.35f);
                    a.gBodyZ = a.side * 4.2f * e; a.gHeadZ = a.side * 1.5f * e; a.gBodyX = a.side * 1.8f * e;
                }
            });

            gestures.Add(new Gesture
            {
                name = "Smile", duration = 3.8f, weight = 1.0f, talkSafe = true,
                eval = (a, t) =>
                {
                    float e = Env(t, 0.25f, 0.35f);
                    a.gForm = 0.75f * e; a.gSquint = 0.20f * e; a.gBrowL = a.gBrowR = 0.22f * e; a.gHeadZ = a.side * 4f * e;
                    a.gBrowAngL = a.gBrowAngR = 0.15f * e;
                }
            });

            gestures.Add(new Gesture
            {
                name = "Think", duration = 3.8f, weight = 0.7f,
                eval = (a, t) =>
                {
                    float e = Env(t, 0.22f, 0.30f);
                    a.gGazeX = -a.side * 0.55f * e; a.gGazeY = 0.50f * e;
                    a.gHeadZ = a.side * 8f * e; a.gHeadX = -a.side * 7f * e; a.gHeadY = 3.5f * e;
                    if (a.side > 0) a.gBrowL = 0.5f * e; else a.gBrowR = 0.5f * e;
                    a.gForm = -0.25f * e;
                }
            });

            gestures.Add(new Gesture
            {
                name = "Sigh", duration = 4.4f, weight = 0.55f,
                eval = (a, t) =>
                {
                    a.gBreath = 0.22f * Key(t, 0f, 0f, 0.28f, 1f, 0.5f, 1f, 1f, 0f);
                    a.gHeadY = Key(t, 0f, 0f, 0.28f, 5f, 0.50f, 5f, 0.68f, -8f, 1f, 0f);
                    a.gMouth = 0.22f * Key(t, 0f, 0f, 0.5f, 0f, 0.62f, 1f, 0.80f, 0f, 1f, 0f);
                    a.gSquint = 0.32f * Key(t, 0f, 0f, 0.55f, 0f, 0.70f, 1f, 0.92f, 0f, 1f, 0f);
                    a.gBrowAngL = a.gBrowAngR = 0.25f * Env(t, 0.5f, 0.3f);
                }
            });

            gestures.Add(new Gesture
            {
                name = "QuickGlance", duration = 1.4f, weight = 1.0f, talkSafe = true,
                eval = (a, t) =>
                {
                    a.gGazeX = a.side * 0.72f * Key(t, 0f, 0f, 0.18f, 1f, 0.62f, 1f, 0.92f, 0f);
                    a.gGazeY = -0.18f * Key(t, 0f, 0f, 0.18f, 1f, 0.62f, 1f, 0.92f, 0f);
                }
            });

            gestures.Add(new Gesture
            {
                name = "Perk", duration = 2.4f, weight = 0.7f, talkSafe = true,
                eval = (a, t) =>
                {
                    float e = Env(t, 0.18f, 0.40f);
                    a.gBrowL = a.gBrowR = 0.85f * e; a.gHeadY = 7f * e; a.gForm = 0.25f * e; a.gBreath = 0.08f * e;
                }
            });

            gestures.Add(new Gesture
            {
                name = "HairFlick", duration = 0.4f, weight = 0.6f, talkSafe = true,
                begin = a => a.AddImpulse(a.side * Random.Range(55f, 95f)),
                eval = (a, t) => { a.gHeadX = a.side * 2.5f * Key(t, 0f, 0f, 0.4f, 1f, 1f, 0f); }
            });
        }
    }
}
