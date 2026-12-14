using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static Ethrakidz.Live2D.Live2DMath;

namespace Ethrakidz.Live2D
{
    /// <summary>
    /// Semua angka rig (landmark & kekuatan deformasi). Satuan: piksel gambar asli 2170x4606, Y ke bawah.
    /// Dapat di-tweak lewat Inspector tanpa mengubah kode.
    /// </summary>
    [Serializable]
    public class Live2DTuning
    {
        [Header("Kepala - pseudo 3D (nilai pada AngleX/Y = 30)")]
        public float headCenterX = 1041f;
        public float faceHalfW = 345f;
        public float faceCenterY = 650f;
        public float faceHalfH = 430f;
        public float turnFeature = 115f;     // mata/hidung/mulut bergeser paling jauh
        public float turnOutline = 28f;     // kontur wajah bergeser lebih sedikit
        public float pitchFeature = 62f;
        public float pitchOutline = 48f;
        public float hairTurnFeature = 112f;
        public float hairTurnOutline = 28f;
        public float hairHalfW = 470f;
        public float hairPitchFeature = 74f;
        public float hairPitchOutline = 20f;
        public float hairCenterY = 400f;
        public float hairHalfH = 560f;
        public float backHairTurn = 12f;    // rambut belakang bergeser berlawanan = ada kedalaman
        public float backHairPitch = 10f;
        public float earTurn = 11f;
        public float earPitch = 14f;
        public float neckTurn = 60f;
        public float neckPitch = 46f;
        public float headTiltMaxDeg = 16f;  // AngleZ=30 -> miring 12 derajat
        public Vector2 neckPivot = new Vector2(1010f, 1120f);
        public float neckFaceY = 900f;      // di atas ini Neck (panel besi di rahang) bergerak IDENTIK dengan wajah
        public float neckFreeY = 1010f;     // di bawah ini Neck TERKUNCI ke badan (sama persis dengan Collar/Clothes)
        [Tooltip("Kelengkungan peralihan wajah->badan. >1 = leher lebih cepat terkunci (bagian di dalam kerah nyaris tidak bergeser).")]
        public float neckLockPower = 2.2f;
        public float neckTopY = 760f;       // di atas ini leher ikut kepala penuh
        public float neckBottomY = 1300f;   // di bawah ini leher diam (ikut badan)

        [Header("Kepala-badan satu kesatuan")]
        [Tooltip("Seberapa kuat kerah/dada atas ikut miring bersama kepala (0..1).")]
        public float upperFollowTilt = 0.32f;
        public float upperFollowTopY = 880f;    // bobot penuh pada y ini (leher)
        public float upperFollowBottomY = 1700f; // bobot 0 pada y ini (dada)
        [Tooltip("Dagu/rahang bergeser lebih sedikit daripada mata saat menoleh (0 = sama, 1 = diam).")]
        public float chinTurnDamp = 0.55f;

        [Header("Badan & napas")]
        public float torsoCx = 1085f;
        public float torsoHalfW = 900f;
        public Vector2 hipPivot = new Vector2(1085f, 3050f);
        public float torsoFixY = 3050f;     // di bawah ini (celana) tidak ikut condong
        public float torsoFreeY = 1500f;    // di atas ini ikut penuh
        public float leanMaxDeg = 5f;       // BodyAngleZ=10
        public float turnCenter = 90f;      // BodyAngleX=10
        public float turnEdge = 26f;
        public float breathRise = 24f;
        public float breathExpand = 0.032f;
        public float breathFixY = 2900f;
        public float breathFullY = 1700f;
        public float chestY = 1900f;
        public float chestHalfH = 700f;

        [Header("Mata")]
        public float gazeX = 22f;
        public float gazeY = 9f;
        public float eyeLClosedY = 591.3f, eyeRClosedY = 586.6f;
        public float eyeLUpperDrop = 27.1f, eyeRUpperDrop = 27.0f;
        public float eyeLLowerRise = 3.5f, eyeRLowerRise = 3.6f;
        public float irisDropOnClose = 5f;

        [Header("Alis")]
        public Vector2 browLCenter = new Vector2(891f, 534.5f);
        public Vector2 browRCenter = new Vector2(1171f, 529.5f);
        public float browRise = 24f;
        public float browAngleDeg = 11f;

        [Header("Mulut")]
        public Vector2 mouthCenter = new Vector2(1045f, 847f);
        public Vector2 mouthHalfSize = new Vector2(110f, 52f);
        public float mouthInnerPivotY = 832f;
        public float mouthCornerLift = 14f;
        public float jawDrop = 30f;          // rahang turun saat MouthOpenY = 1
        public float jawTopY = 760f;         // di atas ini (hidung/mata) tidak ikut turun
        public float jawBottomY = 930f;      // di bawah ini (dagu) turun penuh
        public float mouthInnerMaxScaleY = 1.45f;
        public float mouthInnerMaxScaleX = 1.12f;
        public float mouthWiden = 0.08f;

        [Header("Rambut (root & panjang helai)")]
        public Vector2 backHairRoot = new Vector2(1045f, 130f);   public float backHairLen = 720f;
        public Vector2 frontHairRoot = new Vector2(1041f, 150f);  public float frontHairLen = 540f;
        public Vector2 bangsRoot = new Vector2(1010f, 100f);      public float bangsLen = 480f;
        public Vector2 strandsRoot = new Vector2(1250f, 150f);    public float strandsLen = 540f;
        public Vector2 sideLRoot = new Vector2(829f, 746f);       public float sideLLen = 134f;
        public Vector2 sideRRoot = new Vector2(1265f, 738f);      public float sideRLen = 143f;
        public Vector2 accessoryRoot = new Vector2(1330f, 170f);  public float accessoryLen = 720f;
        public Vector2 ribbonRoot = new Vector2(1450f, 2660f);    public float ribbonLen = 1640f;

        [Header("Lengan")]
        public Vector2 shoulderL = new Vector2(400f, 1320f);
        public Vector2 shoulderR = new Vector2(1770f, 1320f);
        public Vector2 wristL = new Vector2(200f, 3350f);
        public Vector2 wristR = new Vector2(1935f, 3350f);
    }

    /// <summary>
    /// "Model" Live2D: menyimpan nilai parameter dan menerjemahkannya menjadi deformasi mesh tiap layer.
    /// Tidak punya logika gerak sendiri - gerak (idle, kedip, bicara, fisika) dikirim oleh Live2DAnimator.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Ethrakidz/Live2D/Rig")]
    public class Live2DRig : MonoBehaviour
    {
        public RectTransform rigRoot;
        public Live2DTuning tuning = new Live2DTuning();

        [SerializeField] float[] values = new float[(int)L2D.Count];
        [SerializeField, HideInInspector] bool defaultsApplied;

        float[] lastValues = new float[(int)L2D.Count];
        bool initialized;
        Rect rigRect;

        // ---- cache per frame ----
        float ax, ay, tiltDeg, leanDeg, turn, breath;
        float openL, openR, gx, gy, mouth, form;

        public bool IsInitialized => initialized;

        public float this[L2D p]
        {
            get { return values[(int)p]; }
            set { values[(int)p] = value; }
        }

        public float Get(L2D p) { return values[(int)p]; }
        public void Set(L2D p, float v) { values[(int)p] = v; }

        public void ResetToDefaults()
        {
            if (values == null || values.Length != (int)L2D.Count) values = new float[(int)L2D.Count];
            defaultsApplied = true;
            for (int i = 0; i < (int)L2D.Count; i++)
            {
                L2DInfo.Range((L2D)i, out _, out _, out float def);
                values[i] = def;
            }
        }


        void Reset()
        {
            ResetToDefaults();
        }

        void Awake()
        {
            if (values == null || values.Length != (int)L2D.Count) values = new float[(int)L2D.Count];
            Initialize();
        }

        // =====================================================================
        //  INIT
        // =====================================================================

        public void Initialize()
        {
            if (rigRoot == null)
            {
                var t = transform.Find("Rig");
                rigRoot = t != null ? (RectTransform)t : (RectTransform)transform;
            }
            if (values == null || values.Length != (int)L2D.Count || !defaultsApplied) ResetToDefaults();
            if (lastValues == null || lastValues.Length != values.Length) lastValues = new float[values.Length];

            rigRect = rigRoot.rect;
            initialized = true;
        }

        // =====================================================================
        //  APPLY
        // =====================================================================

        /// <summary>Hitung ulang deformasi & visibilitas dari nilai parameter saat ini.</summary>
        public void Apply(bool force = false)
        {
            if (!initialized) Initialize();

            ax = values[(int)L2D.AngleX] / 30f;
            ay = values[(int)L2D.AngleY] / 30f;
            tiltDeg = values[(int)L2D.AngleZ] / 30f * tuning.headTiltMaxDeg;
            leanDeg = values[(int)L2D.BodyAngleZ] / 10f * tuning.leanMaxDeg;
            turn = values[(int)L2D.BodyAngleX] / 10f;
            breath = values[(int)L2D.Breath];
            openL = Mathf.Clamp01(values[(int)L2D.EyeLOpen]);
            openR = Mathf.Clamp01(values[(int)L2D.EyeROpen]);
            gx = values[(int)L2D.EyeBallX];
            gy = values[(int)L2D.EyeBallY];
            mouth = Mathf.Clamp01(values[(int)L2D.MouthOpenY]);
            form = values[(int)L2D.MouthForm];
        }
        // =====================================================================
        //  DEFORMER BUILDING BLOCKS
        // =====================================================================

        /// <summary>Warp "permukaan wajah": fitur (mata, hidung, mulut) bergeser lebih jauh dari kontur => ilusi menoleh 3D.</summary>
        Vector2 FaceWarp(Vector2 p)
        {
            var t = tuning;
            if (ax != 0f)
            {
                float u = (p.x - t.headCenterX) / t.faceHalfW;
                float chin = 1f - t.chinTurnDamp * SmoothStep(780f, 960f, p.y);   // rahang ikut leher
                p.x += ax * (t.turnOutline + (t.turnFeature - t.turnOutline) * Bell(u) * chin);
            }
            if (ay != 0f)
            {
                float v = (p.y - t.faceCenterY) / t.faceHalfH;
                p.y -= ay * (t.pitchOutline + (t.pitchFeature - t.pitchOutline) * Bell(v));
            }
            if (mouth > 0f)
            {
                // rahang turun: hanya bagian bawah hidung. Seluruh layer wajah memakai fungsi yang sama => sambungan tidak bergeser.
                p.y += mouth * t.jawDrop * SmoothStep(t.jawTopY, t.jawBottomY, p.y);
            }
            return p;
        }

        // CATATAN: seluruh bagian kepala (wajah, telinga, Head_Fill, rambut, aksesori, alis, mata, mulut) memakai SATU fungsi FaceWarp
        // yang sama, sehingga tidak ada bagian yang bergeser relatif terhadap bagian lain (tidak ada rambut 'lepas' dari telinga).

        float NeckWeight(float y)
        {
            return SmoothStep(tuning.neckBottomY, tuning.neckTopY, y);
        }

        Vector2 NeckWarp(Vector2 p)
        {
            float w = NeckWeight(p.y);
            p.x += ax * tuning.neckTurn * w;
            p.y -= ay * tuning.neckPitch * w;
            return p;
        }

        /// <summary>Rantai deformasi leher. Dipakai juga oleh Side_Hair_L/R yang keluar dari balik panel rahang,
        /// sehingga ujung atas helai (yang terpotong) selalu tersembunyi di belakang panel & kepala.</summary>
        Vector2 NeckChain(Vector2 p)
        {
            // Bagian atas Neck = panel besi yang menempel di wajah => gerak persis sama dengan Face (tidak boleh bergeser relatif).
            // Bagian bawah = tabung leher yang menyatu ke badan. Di antaranya diinterpolasi sehingga mesh tetap utuh.
            float wFace = Mathf.Pow(SmoothStep(tuning.neckFreeY, tuning.neckFaceY, p.y), tuning.neckLockPower);
            Vector2 a = HeadTilt(FaceWarp(p), 1f);
            Vector2 b = UpperFollow(p);   // fungsi yang SAMA dengan Collar & Clothes => pangkal leher tidak bergeser terhadap kerah
            return Body(Vector2.Lerp(b, a, wFace));
        }

        Vector2 HeadTilt(Vector2 p, float w)
        {
            if (tiltDeg == 0f || w <= 0f) return p;
            return RotateCW(p, tuning.neckPivot, tiltDeg * w);
        }

        /// <summary>Kerah, dada atas, dan bahu ikut miring bersama kepala (dengan bobot menurun ke bawah) => kepala menyatu dengan badan.</summary>
        Vector2 UpperFollow(Vector2 p)
        {
            if (tiltDeg == 0f) return p;
            float w = tuning.upperFollowTilt * SmoothStep(tuning.upperFollowBottomY, tuning.upperFollowTopY, p.y);
            return w <= 0f ? p : RotateCW(p, tuning.neckPivot, tiltDeg * w);
        }

        /// <summary>Badan: condong, menoleh, dan napas. Dipakai oleh SEMUA layer sebagai deformer terluar.</summary>
        Vector2 Body(Vector2 p)
        {
            var t = tuning;
            float wU = SmoothStep(t.torsoFixY, t.torsoFreeY, p.y);

            if (leanDeg != 0f) p = RotateCW(p, t.hipPivot, leanDeg * wU);

            if (turn != 0f)
            {
                float u = (p.x - t.torsoCx) / t.torsoHalfW;
                p.x += turn * (t.turnEdge + (t.turnCenter - t.turnEdge) * Bell(u)) * wU;
            }

            if (breath != 0f)
            {
                float wS = SmoothStep(t.breathFixY, t.breathFullY, p.y);
                p.y -= breath * t.breathRise * wS;
                float chest = Bell((p.y - t.chestY) / t.chestHalfH);
                p.x = t.torsoCx + (p.x - t.torsoCx) * (1f + breath * t.breathExpand * chest);
            }
            return p;
        }

        /// <summary>Posisi titik (character space) setelah melewati deformasi wajah+badan. Dipakai untuk mengukur kecepatan kepala (fisika).</summary>
        public Vector2 TransformHeadPoint(Vector2 restPoint)
        {
            return Body(HeadTilt(FaceWarp(restPoint), 1f));
        }

        /// <summary>Sama seperti TransformHeadPoint tetapi hanya deformasi badan (untuk titik di sabuk, dll).</summary>
        public Vector2 TransformBodyPoint(Vector2 restPoint)
        {
            return Body(restPoint);
        }
    }
}
