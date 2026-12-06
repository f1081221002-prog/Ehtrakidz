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

        readonly Dictionary<string, Live2DPart> parts = new Dictionary<string, Live2DPart>();
        float[] lastValues = new float[(int)L2D.Count];
        bool initialized;
        bool firstApply = true;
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

        public bool TryGetPart(string partName, out Live2DPart part) { return parts.TryGetValue(partName, out part); }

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

            parts.Clear();
            rigRect = rigRoot.rect;
            foreach (var p in rigRoot.GetComponentsInChildren<Live2DPart>(true))
            {
                parts[p.gameObject.name] = p;
                Vector3 local = rigRoot.InverseTransformPoint(p.transform.position);
                p.centerChar = new Vector2(local.x - rigRect.xMin, rigRect.yMax - local.y);
            }

            WireAll();
            foreach (var p in parts.Values) p.bound = true;
            initialized = true;
            firstApply = true;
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

            ulong changed = 0;
            if (force || firstApply) changed = ~0UL;
            else
            {
                for (int i = 0; i < values.Length; i++)
                    if (Mathf.Abs(values[i] - lastValues[i]) > 1e-4f) changed |= 1UL << i;
            }
            Array.Copy(values, lastValues, values.Length);
            firstApply = false;

            UpdateAlphas();

            if (changed != 0)
            {
                foreach (var p in parts.Values)
                    if ((p.depMask & changed) != 0) p.MarkDirty();
            }
        }

        // Nama part disusun sekali (bukan tiap frame) agar tidak membuat sampah memori.
        static readonly string[][] EyeNames =
        {
            new[] { "Eye_White_L", "Iris_L", "Pupil_L", "Eye_Highlight_L", "Eyelid_Upper_L", "Eyelid_Lower_L", "Eye_Closed_L" },
            new[] { "Eye_White_R", "Iris_R", "Pupil_R", "Eye_Highlight_R", "Eyelid_Upper_R", "Eyelid_Lower_R", "Eye_Closed_R" },
        };

        void UpdateAlphas()
        {
            // --- mata ---
            for (int s = 0; s < 2; s++)
            {
                float open = s == 0 ? openL : openR;
                float ballA = SmoothStep(0.0f, 0.10f, open);
                float lidA = SmoothStep(0.02f, 0.22f, open);
                float closedA = 1f - SmoothStep(0.05f, 0.35f, open);
                var n = EyeNames[s];
                Alpha(n[0], ballA); Alpha(n[1], ballA); Alpha(n[2], ballA); Alpha(n[3], ballA);
                Alpha(n[4], lidA); Alpha(n[5], lidA);
                Alpha(n[6], closedA);
            }

            // --- mulut: Mouth_Open (di bawah) muncul, lalu Mouth_Original (di atas) memudar ---
            Alpha("Mouth_Open", 0f);   // plat 'terbuka' digantikan rongga dinamis + rahang turun
            Alpha("Mouth_Original", 1f);
            Alpha("Mouth_Inner_Open", SmoothStep(0.0f, 0.08f, mouth));
            // Cadangan (tidak dipakai di rig dasar; sudah tergambar di plat mulut)
            Alpha("Mouth_Inner", 0f);
            Alpha("Upper_Lip", 0f);
            Alpha("Lower_Lip", 0f);
        }

        void Alpha(string partName, float a)
        {
            if (parts.TryGetValue(partName, out var p)) p.SetAlpha(a);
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

        // =====================================================================
        //  WIRING
        // =====================================================================

        static ulong Bits(params L2D[] ps)
        {
            ulong m = 0;
            foreach (var p in ps) m |= 1UL << (int)p;
            return m;
        }

        static readonly ulong HeadBits = Bits(L2D.AngleX, L2D.AngleY, L2D.AngleZ);
        static readonly ulong BodyBits = Bits(L2D.BodyAngleX, L2D.BodyAngleZ, L2D.Breath);

        void Wire(string partName, Func<Vector2, Vector2> f, ulong deps)
        {
            if (!parts.TryGetValue(partName, out var part)) return;
            part.deform = f;
            part.depMask = deps | BodyBits;
        }

        void WireAll()
        {
            var t = tuning;

            // ---------------- badan ----------------
            Wire("Clothes", p => Body(UpperFollow(p)), HeadBits);
            Wire("Collar", p => Body(UpperFollow(p)), HeadBits);
            Wire("Collar_Front", p => Body(UpperFollow(p)), HeadBits);   // harus IDENTIK dengan Collar
            Wire("Ribbon", p => Body(Bend(p, t.ribbonRoot, t.ribbonLen, values[(int)L2D.Ribbon], 1.5f)), Bits(L2D.Ribbon));
            Wire("Neck", NeckChain, HeadBits | Bits(L2D.MouthOpenY));

            // ---------------- lengan ----------------
            WireArm("L", t.shoulderL, t.wristL, L2D.ArmL, L2D.HandL);
            WireArm("R", t.shoulderR, t.wristR, L2D.ArmR, L2D.HandR);

            // ---------------- kepala ----------------
            Wire("Head_Fill", p => Body(HeadTilt(FaceWarp(p), 1f)), HeadBits);
            Wire("Ear_L", p => Body(HeadTilt(FaceWarp(p), 1f)), HeadBits);
            Wire("Ear_R", p => Body(HeadTilt(FaceWarp(p), 1f)), HeadBits);
            Wire("Face", p => Body(HeadTilt(FaceWarp(p), 1f)), HeadBits | Bits(L2D.MouthOpenY));

            // ---------------- rambut depan ----------------
            Wire("Front_Hair", p => Body(HeadTilt(FaceWarp(Bend(p, t.frontHairRoot, t.frontHairLen, values[(int)L2D.HairFront], 1.6f)), 1f)), HeadBits | Bits(L2D.HairFront));
            Wire("Bangs", p => Body(HeadTilt(FaceWarp(Bend(p, t.bangsRoot, t.bangsLen, values[(int)L2D.HairBangs], 1.6f)), 1f)), HeadBits | Bits(L2D.HairBangs));
            Wire("Hair_Strands", p => Body(HeadTilt(FaceWarp(Bend(p, t.strandsRoot, t.strandsLen, values[(int)L2D.HairStrands], 1.6f)), 1f)), HeadBits | Bits(L2D.HairStrands));
            Wire("Side_Hair_L", p => NeckChain(Bend(p, t.sideLRoot, t.sideLLen, values[(int)L2D.HairSideL], 1.2f)), HeadBits | Bits(L2D.HairSideL, L2D.MouthOpenY));
            Wire("Side_Hair_R", p => NeckChain(Bend(p, t.sideRRoot, t.sideRLen, values[(int)L2D.HairSideR], 1.2f)), HeadBits | Bits(L2D.HairSideR, L2D.MouthOpenY));
            Wire("Hair_Accessory", p => Body(HeadTilt(FaceWarp(Bend(p, t.accessoryRoot, t.accessoryLen, values[(int)L2D.HairAccessory], 1.0f)), 1f)), HeadBits | Bits(L2D.HairAccessory));

            // ---------------- alis ----------------
            Wire("Eyebrow_L", p => Body(HeadTilt(FaceWarp(BrowLocal(p, t.browLCenter, L2D.BrowLY, L2D.BrowLAngle, -1f)), 1f)), HeadBits | Bits(L2D.BrowLY, L2D.BrowLAngle));
            Wire("Eyebrow_R", p => Body(HeadTilt(FaceWarp(BrowLocal(p, t.browRCenter, L2D.BrowRY, L2D.BrowRAngle, +1f)), 1f)), HeadBits | Bits(L2D.BrowRY, L2D.BrowRAngle));

            // ---------------- mata ----------------
            WireEye("L", 0);
            WireEye("R", 1);

            // ---------------- mulut ----------------
            ulong mouthDeps = HeadBits | Bits(L2D.MouthOpenY, L2D.MouthForm);
            Wire("Mouth_Original", p => Body(HeadTilt(FaceWarp(MouthFormWarp(p)), 1f)), HeadBits | Bits(L2D.MouthForm, L2D.MouthOpenY));
            Wire("Mouth_Open", p => Body(HeadTilt(FaceWarp(MouthFormWarp(p)), 1f)), HeadBits | Bits(L2D.MouthForm, L2D.MouthOpenY));
            Wire("Mouth_Inner_Open", p => Body(HeadTilt(FaceWarp(MouthFormWarp(MouthInnerScale(p))), 1f)), mouthDeps);
            Wire("Mouth_Inner", p => Body(HeadTilt(FaceWarp(p), 1f)), HeadBits | Bits(L2D.MouthOpenY));
            Wire("Upper_Lip", p => Body(HeadTilt(FaceWarp(p), 1f)), HeadBits | Bits(L2D.MouthOpenY));
            Wire("Lower_Lip", p => Body(HeadTilt(FaceWarp(p), 1f)), HeadBits | Bits(L2D.MouthOpenY));
        }

        void WireArm(string side, Vector2 shoulder, Vector2 wrist, L2D armParam, L2D handParam)
        {
            // deg positif = tangan bergerak ke kanan layar (lawan jarum jam untuk lengan yang menggantung)
            Func<Vector2, Vector2> shoulderRot = p => UpperFollow(RotateCW(p, shoulder, -values[(int)armParam]));
            ulong d = Bits(armParam, handParam) | HeadBits;
            Wire("Sleeve_" + side, p => Body(shoulderRot(p)), d);
            Wire("Arm_" + side, p => Body(shoulderRot(p)), d);
            Wire("Hand_" + side, p => Body(shoulderRot(RotateCW(p, wrist, -values[(int)handParam]))), d);
        }

        Vector2 BrowLocal(Vector2 p, Vector2 center, L2D yParam, L2D angParam, float innerSign)
        {
            float by = values[(int)yParam];
            float ang = values[(int)angParam];
            if (ang != 0f)
            {
                // ang>0 (sedih): ujung dalam naik. Alis kiri-layar: ujung dalam = kanan => berlawanan jarum jam.
                p = RotateCW(p, center, innerSign * ang * tuning.browAngleDeg);
            }
            p.y -= by * tuning.browRise;
            return p;
        }

        void WireEye(string k, int s)
        {
            var t = tuning;
            bool L = s == 0;
            float closedY = L ? t.eyeLClosedY : t.eyeRClosedY;
            float upperDrop = L ? t.eyeLUpperDrop : t.eyeRUpperDrop;
            float lowerRise = L ? t.eyeLLowerRise : t.eyeRLowerRise;
            L2D openParam = L ? L2D.EyeLOpen : L2D.EyeROpen;
            ulong d = HeadBits | Bits(openParam, L2D.EyeBallX, L2D.EyeBallY);

            Func<Vector2, Vector2> face = p => Body(HeadTilt(FaceWarp(p), 1f));
            Func<float> open = () => Mathf.Clamp01(values[(int)openParam]);

            // Jendela mata (juga berfungsi sebagai mask): menyusut ke garis mata tertutup.
            Wire("Eye_White_" + k, p =>
            {
                p.y = closedY + (p.y - closedY) * open();
                return face(p);
            }, d);

            // Iris/pupil/highlight bergerak mengikuti gaze di dalam mask. Tidak ikut menyusut: kelopaklah yang menutup.
            Func<float, Func<Vector2, Vector2>> ball = k2 => p =>
            {
                p.x += values[(int)L2D.EyeBallX] * t.gazeX * k2;
                p.y -= values[(int)L2D.EyeBallY] * t.gazeY * k2;
                p.y += (1f - open()) * t.irisDropOnClose * k2;
                return face(p);
            };
            Wire("Iris_" + k, ball(1f), d);
            Wire("Pupil_" + k, ball(1.12f), d);
            Wire("Eye_Highlight_" + k, ball(0.55f), d);

            Wire("Eyelid_Upper_" + k, p =>
            {
                float o = open();
                p.y += upperDrop * (1f - o);
                p.y -= values[(int)L2D.EyeBallY] * t.gazeY * 0.3f * o; // kelopak ikut menatap atas/bawah
                return face(p);
            }, d);

            Wire("Eyelid_Lower_" + k, p =>
            {
                p.y += lowerRise * (1f - open());
                return face(p);
            }, d);

            Wire("Eye_Closed_" + k, face, HeadBits);
        }

        Vector2 MouthFormWarp(Vector2 p)
        {
            if (form == 0f) return p;
            var t = tuning;
            float u = (p.x - t.mouthCenter.x) / t.mouthHalfSize.x;
            float v = (p.y - t.mouthCenter.y) / t.mouthHalfSize.y;
            // Bobot jatuh ke 0 di tepi plat sehingga sambungan dengan Face tidak bergeser.
            float w = SmoothStep(0f, 0.3f, 1f - Mathf.Abs(u)) * SmoothStep(0f, 0.3f, 1f - Mathf.Abs(v));
            if (w <= 0f) return p;
            p.y -= form * t.mouthCornerLift * u * u * w;
            p.x = t.mouthCenter.x + (p.x - t.mouthCenter.x) * (1f + form * t.mouthWiden * w);
            return p;
        }

        Vector2 MouthInnerScale(Vector2 p)
        {
            float m = Mathf.Clamp01(mouth);
            float e = Smooth01(m / 0.9f);
            float sy = Mathf.Lerp(0.12f, tuning.mouthInnerMaxScaleY, e);
            float sx = Mathf.Lerp(1f, tuning.mouthInnerMaxScaleX, e);
            float pivot = tuning.mouthInnerPivotY;
            float cx = tuning.mouthCenter.x;
            p.y = pivot + (p.y - pivot) * sy;
            p.x = cx + (p.x - cx) * sx;
            p.y += m * 4f;   // bibir bawah ikut rahang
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
