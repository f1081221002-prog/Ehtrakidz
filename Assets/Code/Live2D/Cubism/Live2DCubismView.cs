using System.Collections.Generic;
using Live2D.Cubism.Rendering;
using Live2D.Cubism.Rendering.URP;
using Live2D.Cubism.Core;
using Live2D.Cubism.Framework;
using Live2D.Cubism.Framework.MouthMovement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Ethrakidz.Live2D
{
    /// <summary>
    /// Menampilkan model Cubism asli (.moc3) di dalam Canvas UI.
    ///  - Membuat "panggung" di luar scene: model Cubism + kamera ortografik khusus.
    ///  - Kamera memakai renderer URP "CubismURPRenderer" (renderer 2D game tidak disentuh) dan merender ke RenderTexture
    ///    yang ditampilkan lewat RawImage pada objek ini (ukuran RectTransform = ukuran di layar, mis. 620x1316).
    ///  - Seluruh gerak datang dari Live2DAnimator (napas, kedip pola 4-9-4-3-5-9, gaze, gesture, bicara). Hasil parameternya
    ///    diteruskan ke parameter Cubism (ParamAngleX, ParamEyeLOpen, ...). Rambut digerakkan oleh physics Cubism (physics3.json).
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Ethrakidz/Live2D/Cubism View")]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Unity 7 siap: statis di sini aman/di-reset sendiri (lihat README)
    public class Live2DCubismView : MonoBehaviour
    {
        [Header("Model")]
        public GameObject modelPrefab;
        public RawImage display;
        [Tooltip("Nama berkas Resources (tanpa .json) berisi peta peran->drawable untuk gerak sekunder.")]
        public string fxMapName = "Ethrakidz_FxMap";

        [Header("Render")]
        [Tooltip("Indeks 'CubismURPRenderer' pada daftar renderer di URP Asset.")]
        public int rendererIndex = 1;
        [Tooltip("Tinggi RenderTexture (piksel). 2x tinggi tampilan = tajam di layar 2x.")]
        public int textureHeight = 2632;
        [Tooltip("Jarak antar karakter pada sumbu X (dalam satuan model). SDK R5 menggambar model berdasarkan posisi LOKAL saja, bukan posisi dunia, " +
                 "sehingga karakter dipisahkan lewat posisi lokal model; panggung (stage) harus tetap di titik asal.")]
        public float slotSpacing = 8f;
        static int s_NextSlot;

        // Project ini mematikan Domain Reload saat Play -> static (termasuk milik SDK) bertahan antar-Play dan menunjuk objek yang sudah hancur.
        // Akibatnya Play ke-2 dst. kosong. Reset semuanya sebelum scene dimuat.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_NextSlot = 0;
            const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            typeof(CubismRenderControllerGroup).GetField("_instance", F)?.SetValue(null, null);
            typeof(CubismOffscreenRenderTextureManager).GetField("Instance", F)?.SetValue(null, null);
            typeof(CubismModel).GetField("_modelUpdateFunctions", F)?.SetValue(null, null);
            System.Type.GetType("Live2D.Cubism.Rendering.URP.CubismRenderingInterceptorsManager, Live2D.Cubism")?.GetField("_instance", F)?.SetValue(null, null);
            typeof(CubismRenderPassFeature.CubismRenderPass).GetField("_sortedRendererGroupDataArray", F)?.SetValue(null, null);
            // CommandBuffer native hasil cache dari RenderGraph tidak valid lagi pada Play berikutnya -> gambar masuk ke buffer mati.
            typeof(CubismRenderPassFeature.CubismRenderPass).GetField("_commandBuffer", F)?.SetValue(null, null);
        }
        [Tooltip("Latar RenderTexture. Default transparan; ubah hanya untuk diagnosa.")]
        public Color background = new Color(0f, 0f, 0f, 0f);

        [Header("Kelancaran")]
        [Tooltip("Batas FPS bila V-Sync mati (project ini: level kualitas awal V-Sync 0 -> Editor melaju tanpa batas, frame tidak rata & laptop panas). 0 = jangan atur.")]
        public int targetFrameRate = 60;
        [Tooltip("Pakai Time.smoothDeltaTime untuk animasi: hitch sesaat (GC/Editor) jadi sedikit melambat, bukan macet lalu meloncat.")]
        public bool smoothTime = true;

        [Header("Ketajaman tepi")]
        [Tooltip("RenderTexture memakai mipmap + trilinear agar tepi/garis tipis halus saat tampil lebih kecil dari RT.")]
        public bool smoothMinify = true;
        [Tooltip("Bias mip (0 = tajam; 0.5-1 = lebih lembut, tepi lebih mulus saat diperkecil). 0 = piksel 1:1 saat karakter tampil setengah tinggi RT (layar 1080p); 0.25 terukur lebih buram 13-17%.")]
        [Range(0f, 2f)] public float mipBias = 0f;
        [Tooltip("MSAA pada RenderTexture karakter (1 = mati, 2, 4, 8).")]
        public int rtAntiAliasing = 1;
        int RtAA() { var a = System.Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-l2dRtAA" && int.TryParse(a[i + 1], out int v)) return v; return rtAntiAliasing; }
        static float MipBiasOverride(float v) { var a = System.Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-l2dMipBias" && float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f)) return f; return v; }

        [Header("Gerak")]
        [Range(0f, 2f)] public float headGain = 1f;
        [Range(0f, 3f)] public float bodyGain = 1f;
        [Tooltip("Pengali kemiringan kepala (AngleZ) dan condong badan (BodyAngleZ). Di rig Cubism 30 = 30 derajat penuh (rig C#: 30 = 16), jadi diperkecil.")]
        [Range(0f, 1f)] public float tiltGain = 0.45f, leanGain = 0.6f;
        [Tooltip("Iris/pupil ikut arah kepala: tambahan EyeBall per 30 derajat AngleX / AngleZ / AngleY.")]
        public float eyeFollowX = 0.55f, eyeFollowZ = 1.0f, eyeFollowY = 0.4f;
        [Tooltip("Pengali bukaan mulut (kecepatan tetap lambat; hanya lebarnya).")]
        public float mouthGain = 1.45f;
        [Tooltip("Tambahan pembesaran tinggi bukaan mulut pada MouthOpenY=1 (1 = 2x).")]
        public float mouthExtra = 1.0f;

        [Header("Gerak sekunder (lengan, pita, rambut, leher)")]
        public bool secondaryMotion = true;
        [Range(0f, 2f)] public float armStrength = 1f, ribbonStrength = 1f, hairStrength = 1f;
        public bool neckLock = true;
        [Tooltip("Seberapa kuat gantungan (anting, hairpin) berayun/jiggle. 1 = bawaan, 0 = diam.")]
        [Range(0f, 3f)] public float dangleSwing = 1f;
        [Tooltip("Batas bawah putih mata (mask iris) mengikuti kelopak bawah, supaya iris tidak melewatinya.")]
        public bool lidClamp = true;

        [Tooltip("Air mata saat emosi sedih (kadar dari preset emosi). Matikan bila tidak diinginkan untuk karakter ini.")]
        public bool tearsEnabled = true;

        public Live2DCubismFx Fx { get; private set; }
        /// <summary>Lapisan air mata (dibuat saat pertama kali dibutuhkan).</summary>
        public Live2DTears Tears { get; private set; }
        Vector2 stageCenter, stageSize;   // pusat & ukuran bidang pandang kamera panggung, koordinat lokal model

        /// <summary>
        /// Untuk alat uji/batch: pilih tampilan karakter yang dimaksud argumen -l2dChar (cocok dengan awalan fxMapName, mis. "used8");
        /// tanpa argumen = yang pertama aktif. Dengan begitu beberapa karakter boleh aktif sekaligus di scene.
        /// </summary>
        public static Live2DCubismView FindTarget()
        {
            string key = null; var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-l2dChar") key = a[i + 1];
            var all = FindObjectsByType<Live2DCubismView>();
            if (key != null) foreach (var v in all) if (v.fxMapName != null && v.fxMapName.StartsWith(key, System.StringComparison.OrdinalIgnoreCase)) return v;
            return all.Length > 0 ? all[0] : null;
        }
        CubismParameter pGazeX, pGazeY, pMouth, pAngleX, pAngleY, pAngleZ, pBodyX, pBodyZ, pBrowL, pBrowR;

        public CubismModel Model { get; private set; }
        public Camera StageCamera { get; private set; }
        public RenderTexture Texture { get; private set; }

        Live2DRig rig;
        Live2DAnimator animator;
        GameObject stage;
        Texture previewTexture;   // gambar pose-diam yang tampil di Editor (mode Edit)

        struct Map { public L2D src; public CubismParameter dst; public float gain; }
        readonly List<Map> maps = new List<Map>();

        // Sisi KIRI/KANAN pada Cubism = sisi karakter, sedangkan "L" pada rig C# kita = sisi layar. Karena itu kiri<->kanan ditukar.
        static readonly (L2D src, string id, int kind)[] Table =
        {
            (L2D.AngleX, "ParamAngleX", 1), (L2D.AngleY, "ParamAngleY", 1), (L2D.AngleZ, "ParamAngleZ", 1),
            (L2D.BodyAngleX, "ParamBodyAngleX", 2), (L2D.BodyAngleZ, "ParamBodyAngleZ", 2),
            (L2D.Breath, "ParamBreath", 0),
            (L2D.EyeLOpen, "ParamEyeROpen", 0), (L2D.EyeROpen, "ParamEyeLOpen", 0),
            (L2D.EyeBallX, "ParamEyeBallX", 0), (L2D.EyeBallY, "ParamEyeBallY", 0),
            (L2D.BrowLY, "ParamBrowRY", 0), (L2D.BrowRY, "ParamBrowLY", 0),
            (L2D.MouthOpenY, "ParamMouthOpenY", 0), (L2D.MouthForm, "ParamMouthForm", 0),
        };

        void Awake()
        {
            if (display == null) display = GetComponent<RawImage>();
            rig = GetComponent<Live2DRig>();
            animator = GetComponent<Live2DAnimator>();
            if (animator != null) { animator.externalTick = true; animator.physicsEnabled = false; }
            if (targetFrameRate > 0 && QualitySettings.vSyncCount == 0) Application.targetFrameRate = targetFrameRate;
            BuildStage();
        }

        void BuildStage()
        {
            if (modelPrefab == null) { Debug.LogError("[Live2D] modelPrefab belum diisi."); return; }

            // PENTING: stage di titik asal & tanpa rotasi/skala. Pass render SDK memakai matriks identity + posisi lokal model.
            stage = new GameObject("Live2DStage (" + name + ")");
            var slotOffset = new Vector3(slotSpacing * s_NextSlot++, 0f, 0f);
            var go = Instantiate(modelPrefab, stage.transform);
            go.transform.localPosition = slotOffset;
            go.name = modelPrefab.name;

            // Gerak hanya dari Live2DAnimator: matikan pengendali bawaan model yang bisa menimpa parameter.
            var unityAnimator = go.GetComponent<Animator>(); if (unityAnimator != null) unityAnimator.enabled = false;
            var blink = go.GetComponent<CubismEyeBlinkController>(); if (blink != null) blink.enabled = false;
            var mouth = go.GetComponent<CubismMouthController>(); if (mouth != null) mouth.enabled = false;

            Model = go.GetComponent<CubismModel>();
            var canvas = Model.CanvasInformation;
            float ppu = canvas.PixelsPerUnit;
            float wUnits = canvas.CanvasWidth / ppu, hUnits = canvas.CanvasHeight / ppu;
            float cx = (canvas.CanvasWidth * 0.5f - canvas.CanvasOriginX) / ppu;
            float cy = (canvas.CanvasOriginY - canvas.CanvasHeight * 0.5f) / ppu;

            stageCenter = new Vector2(cx, cy); stageSize = new Vector2(wUnits, hUnits);

            var camGo = new GameObject("Live2DCamera");
            camGo.transform.SetParent(stage.transform, false);
            camGo.transform.localPosition = slotOffset + new Vector3(cx, cy, -10f);
            StageCamera = camGo.AddComponent<Camera>();
            StageCamera.orthographic = true;
            StageCamera.orthographicSize = hUnits * 0.5f;
            StageCamera.clearFlags = CameraClearFlags.SolidColor;
            StageCamera.backgroundColor = background;
            // Rentang depth sempit: antar-drawable hanya beda DepthOffset (1e-5); dengan 0.1..100 depth 24-bit z-fighting -> mata/bibir/alis 'hancur'.
            StageCamera.nearClipPlane = 8f; StageCamera.farClipPlane = 12f;
            StageCamera.allowHDR = false;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.SetRenderer(rendererIndex);
            data.renderPostProcessing = false;
            data.antialiasing = AntialiasingMode.None;

            int h = Mathf.Max(64, textureHeight);
            int w = Mathf.Max(64, Mathf.RoundToInt(h * wUnits / hUnits));
            Texture = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { name = "Live2D_" + name, antiAliasing = RtAA() };
            // Mipmap + trilinear: saat karakter tampil lebih kecil dari RT (layar kecil, Scale Game view < 1, HP resolusi rendah) garis tipis
            // tidak lagi "bergerigi" karena sampling melompati texel. mipBias > 0 = sedikit lebih lembut (lebih tahan aliasing).
            bool mips = smoothMinify && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-l2dNoMip") < 0;
            Texture.useMipMap = mips; Texture.autoGenerateMips = mips;
            Texture.filterMode = mips ? FilterMode.Trilinear : FilterMode.Bilinear;
            Texture.anisoLevel = mips ? 4 : 0;
            Texture.mipMapBias = MipBiasOverride(mipBias);
            Texture.Create();
            StageCamera.targetTexture = Texture;
            if (display != null) { previewTexture = display.texture; display.texture = Texture; }

            // Tulis parameter DI DALAM rantai update SDK. (Menulis di Update/LateUpdate biasa akan tertimpa pembacaan-balik CubismModel.)
            var writer = go.AddComponent<Live2DCubismParameterWriter>();
            writer.Callback = Step;
            var controller = go.GetComponent<CubismUpdateController>(); if (controller != null) controller.Refresh();

            if (secondaryMotion && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-l2dNoFx") < 0)
            {
                var ta = Resources.Load<TextAsset>(fxMapName);
                var rc = Model.GetComponent<CubismRenderController>();
                if (ta != null && rc != null)
                {
                    var fxMap = JsonUtility.FromJson<Live2DCubismFxMap>(ta.text);
                    Fx = new Live2DCubismFx(Model, fxMap);
                    if (animator != null) animator.lookAsideScale = new Vector2(fxMap.lookX, fxMap.lookY);
                    emoteMap = fxMap;
                    Fx.Install(rc);
                }
                else Debug.LogWarning("[Live2D] " + fxMapName + ".json tidak ada -> gerak sekunder mati (jalankan Tools/Live2DCubism/make_preview.py).");
            }

            foreach (var e in Table)
            {
                var p = Model.Parameters.FindById(e.id);
                if (p == null) { Debug.LogWarning("[Live2D] Parameter tidak ada di model: " + e.id); continue; }
                maps.Add(new Map { src = e.src, dst = p, gain = e.kind == 1 ? headGain : e.kind == 2 ? bodyGain : 1f });
            }
        }

        // Tool lain di project (PlayVisibleOnly) mengubah semua kamera menjadi latar hitam opak saat Play. Tegaskan lagi latar transparan.
        void LateUpdate()
        {
            if (StageCamera == null) return;
            StageCamera.clearFlags = CameraClearFlags.SolidColor;
            StageCamera.backgroundColor = background;
            UpdateTears();
        }

        /// <summary>Kotak di koordinat lokal model -> ruang uv RenderTexture (0..1).</summary>
        Rect ModelToUv(Rect m) { return new Rect((m.xMin - stageCenter.x) / stageSize.x + 0.5f, (m.yMin - stageCenter.y) / stageSize.y + 0.5f, m.width / stageSize.x, m.height / stageSize.y); }

        Live2DCubismFxMap emoteMap;

        void UpdateTears()
        {
            bool on = tearsEnabled && animator != null && animator.FaceDeform && Fx != null;
            float amount = on ? animator.Tears : 0f;
            float sweat = on ? animator.Sweat : 0f, blush = on ? animator.Blush : 0f;      // emosi kikuk: tetes keringat di pelipis + rona pipi
            if (emoteMap != null) { sweat *= emoteMap.sweatGain; blush *= emoteMap.blushGain; }
            bool any = amount > 0.01f || sweat > 0.01f || blush > 0.01f;
            if (Tears == null)
            {
                if (!any || display == null) return;
                var go = new GameObject("Tears", typeof(RectTransform));
                var rt = (RectTransform)go.transform; rt.SetParent(display.rectTransform, false);
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
                go.layer = display.gameObject.layer;
                Tears = go.AddComponent<Live2DTears>();
            }
            Rect a = default, b = default; bool ha = false, hb = false;
            if (any) { ha = Fx.TryGetEyeBox(0, out a); hb = Fx.TryGetEyeBox(1, out b); }
            Tears.sourceUv = display.uvRect;
            Tears.sweat = sweat; Tears.blush = blush;
            if (emoteMap != null) { Tears.sweatSide = emoteMap.sweatSide; Tears.sweatOffset = new Vector2(emoteMap.sweatX, emoteMap.sweatY); Tears.sweatSize = emoteMap.sweatSize; }
            Tears.Tick(Time.deltaTime, amount, ModelToUv(a), ModelToUv(b), ha, hb, stageSize.x / stageSize.y);
        }

        /// <summary>Dipanggil dari rantai update SDK (setelah CubismModel membaca balik parameter, sebelum physics).</summary>
        void Step()
        {
            if (Model == null || animator == null) return;
            float dt = smoothTime ? Mathf.Min(Time.smoothDeltaTime, 0.04f) : Time.deltaTime;
            if (dt <= 0f) dt = Time.deltaTime;
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-l2dNoTick") < 0) animator.Tick(dt);     // kedip/gaze/napas/gesture/bicara -> nilai parameter rig
            for (int i = 0; i < maps.Count; i++)
            {
                var m = maps[i];
                m.dst.Value = rig.Get(m.src) * m.gain;
            }
            if (pAngleX == null) CacheParams();
            if (pAngleZ != null) pAngleZ.Value *= tiltGain;
            if (pBodyZ != null) pBodyZ.Value *= leanGain;

            // Iris ikut arah kepala (miring/menoleh ke kiri -> mata ke kiri juga).
            float ax = pAngleX != null ? pAngleX.Value : 0f, ay = pAngleY != null ? pAngleY.Value : 0f, az = pAngleZ != null ? pAngleZ.Value : 0f;
            float gx = Mathf.Clamp((pGazeX != null ? pGazeX.Value : 0f) + ax / 30f * eyeFollowX + az / 30f * eyeFollowZ, -1f, 1f);
            float gy = Mathf.Clamp((pGazeY != null ? pGazeY.Value : 0f) + ay / 30f * eyeFollowY, -1f, 1f);
            if (pGazeX != null) pGazeX.Value = gx;
            if (pGazeY != null) pGazeY.Value = gy;
            if (pMouth != null) pMouth.Value = Mathf.Clamp01(pMouth.Value * mouthGain);
            if (Fx != null && (animator.FaceDeform || Fx.BrowGain == 0f) && (Fx.BrowGain != 1f || Fx.BrowUpGain != 1f || Fx.BrowDownGain != 1f)) { if (pBrowL != null) pBrowL.Value *= pBrowL.Value > 0f ? Fx.BrowUpGain : Fx.BrowDownGain; if (pBrowR != null) pBrowR.Value *= pBrowR.Value > 0f ? Fx.BrowUpGain : Fx.BrowDownGain; }

            if (Fx != null && Fx.FxBlink) HoldEyesAndJelly(dt);
            if (Fx != null)
            {
                Fx.armStrength = armStrength; Fx.ribbonStrength = ribbonStrength; Fx.hairStrength = hairStrength; Fx.mouthExtra = mouthExtra; Fx.neckLock = neckLock; Fx.dangleSwing = dangleSwing; Fx.lidClamp = lidClamp;
                Fx.Tick(dt, new Live2DCubismFx.Input
                {
                    angleX = ax, angleY = ay, angleZ = az,
                    bodyX = pBodyX != null ? pBodyX.Value : 0f, bodyZ = pBodyZ != null ? pBodyZ.Value : 0f,
                    gazeX = gx, gazeY = gy, mouth = pMouth != null ? pMouth.Value : 0f,
                    animate = animator.autoPose,
                    eyeOpenR = rig.Get(L2D.EyeLOpen), eyeOpenL = rig.Get(L2D.EyeROpen),
                    mouthForm = animator.FaceDeform ? rig.Get(L2D.MouthForm) : 0f,
                    irisScale = animator.FaceDeform ? animator.IrisScale : 1f, mouthWide = animator.FaceDeform ? animator.MouthWide : 1f,
                    irisCenter = animator.FaceDeform ? animator.IrisCenter : 0f, mouthNarrow = animator.FaceDeform ? animator.MouthNarrow : 0f, lookAmt = animator.LookAmt,
                    browYL = animator.FaceDeform ? rig.Get(L2D.BrowRY) : 0f, browYR = animator.FaceDeform ? rig.Get(L2D.BrowLY) : 0f,
                    browAngL = animator.FaceDeform ? rig.Get(L2D.BrowRAngle) : 0f, browAngR = animator.FaceDeform ? rig.Get(L2D.BrowLAngle) : 0f,   // sisi ditukar seperti BrowLY -> ParamBrowRY
                });
            }
        }

        // ---- kedip dihitung di Fx: model dipegang 'mata terbuka' agar bentuk kedip PSD2Live tidak ikut menggeser lapisan.
        // Efek 'Eye Jelly' (ParamEyeBallForm) yang user suka = fisika PSD2Live yang membaca EyeOpen; karena EyeOpen dipegang 1, ditiru di sini (pegas teredam).
        float jellyF, jellyV, prevOpen = 1f;
        void HoldEyesAndJelly(float dt)
        {
            var pl = Model.Parameters.FindById("ParamEyeLOpen"); var pr = Model.Parameters.FindById("ParamEyeROpen"); var pf = Model.Parameters.FindById("ParamEyeBallForm");
            float open = 0.5f * (rig.Get(L2D.EyeLOpen) + rig.Get(L2D.EyeROpen));
            if (dt > 0f)
            {
                float dOpen = open - prevOpen; prevOpen = open;
                const float w = 6.2831853f * 3.6f, z = 0.13f;
                jellyV += -dOpen * w * 1.1f;
                float acc = -w * w * jellyF - 2f * z * w * jellyV;
                jellyV += acc * dt; jellyF = Mathf.Clamp(jellyF + jellyV * dt, -1f, 1f);
            }
            if (pf != null) pf.Value = jellyF;
            if (pl != null) pl.Value = 1f; if (pr != null) pr.Value = 1f;
        }

        void CacheParams()
        {
            pAngleX = Model.Parameters.FindById("ParamAngleX"); pAngleY = Model.Parameters.FindById("ParamAngleY"); pAngleZ = Model.Parameters.FindById("ParamAngleZ");
            pBodyX = Model.Parameters.FindById("ParamBodyAngleX"); pBodyZ = Model.Parameters.FindById("ParamBodyAngleZ");
            pGazeX = Model.Parameters.FindById("ParamEyeBallX"); pGazeY = Model.Parameters.FindById("ParamEyeBallY"); pMouth = Model.Parameters.FindById("ParamMouthOpenY");
            pBrowL = Model.Parameters.FindById("ParamBrowLY"); pBrowR = Model.Parameters.FindById("ParamBrowRY");
        }

        // Panggung (model + kamera) berada di luar hierarki karakter. Ikut dimatikan saat karakter dinonaktifkan,
        // supaya karakter yang tidak tampil tidak ikut dirender/dihitung (beban berlipat bila banyak karakter).
        void OnEnable() { if (stage != null) stage.SetActive(true); }
        void OnDisable() { if (stage != null) stage.SetActive(false); }

        void OnDestroy()
        {
            if (display != null) display.texture = previewTexture;   // jangan biarkan RawImage menunjuk RenderTexture yang sudah dihancurkan
            if (Texture != null) { Texture.Release(); Destroy(Texture); }
            if (stage != null) Destroy(stage);
            if (Tears != null) Destroy(Tears.gameObject);
        }
    }
}

namespace Ethrakidz.Live2D
{
    /// <summary>Komponen kecil di GameObject model: menjalankan callback pada rantai CubismUpdateController (urutan 120).</summary>
    public class Live2DCubismParameterWriter : MonoBehaviour, ICubismUpdatable
    {
        public System.Action Callback;

        // 100 FadeController < 120 < 150 ParameterStore.Save < 400 EyeBlink < 500 Mouth < 800 Physics
        public int ExecutionOrder { get { return 120; } }
        public bool NeedsUpdateOnEditing { get { return false; } }
        public bool HasUpdateController { get; set; }

        void Start() { HasUpdateController = GetComponent<CubismUpdateController>() != null; }
        public void OnLateUpdate() { if (Callback != null) Callback(); }
        void LateUpdate() { if (!HasUpdateController) OnLateUpdate(); }
    }
}
