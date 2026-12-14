using System;
using System.Collections.Generic;
using Live2D.Cubism.Core;
using Live2D.Cubism.Rendering;
using UnityEngine;

namespace Ethrakidz.Live2D
{
    /// <summary>Daftar ID drawable (ArtMesh...) per peran. Dihasilkan otomatis oleh pipeline (Resources/Ethrakidz_FxMap.json) dari psd2live.json.</summary>
    [Serializable]
    public class Live2DCubismFxMap
    {
        public string[] armR, armL;   // pangkal sleeve -> bracer -> tangan (sisi KARAKTER; sisi layar ditentukan dari posisi)
        public string[] ribbon;       // pita/tali sash
        public string[] hair;         // poni & helai rambut depan (ikut wajah, bergoyang)
        public string[] mouth;        // mulut terbuka (inner + garis bibir)
        public string[] iris;
        public string[] eyeWhite, lid;   // pasangan [kanan-karakter, kiri-karakter]: putih mata (mask iris) & kelopak bawah
        public string face;           // untuk membaca gerak kepala
        public string neck;           // armor leher atas (ikut wajah)
        public string neckTail;       // ekor-V leher (terkunci ke badan)
        // ---- tambahan (karakter lain; 0/kosong = nilai bawaan Ethrakidz)
        public string[] hairUp;       // helai yang akarnya di BAWAH (mis. ahoge)
        public string[] mouthFollow;  // bagian wajah yang ikut turun saat mulut terbuka (mis. bayangan bibir bawah)
        public string neckPin;        // drawable badan yang menjadi acuan leher bawah (menggantikan neckTail)
        public float neckFaceRow, neckFreeRow;   // baris kanvas model (px) batas leher ikut-wajah / terkunci; 0 = rumus Ethrakidz
        public float armElbow, armWrist, armFinger;   // posisi sendi sbg pecahan panjang lengan; 0 = bawaan (0.385/0.73/0.86)
        public float mouthExtra = -1f;               // >= 0: menggantikan pembesaran bukaan mulut dari Live2DCubismView (seni mulut acuan sudah lebar)
        public bool noGestureR, noGestureL;
        // ---- kedip, mulut & gantungan yang dikerjakan seluruhnya di sini (bukan oleh bentuk PSD2Live)
        public bool closeHide;                     // true: saat mata terpejam penuh (gambar mata tertutup tampil) putih mata, iris & cincin tinta diciutkan ke satu titik - tanpa ini sisa 1 px-nya tampak sebagai bintik putih/merah di bawah garis mata
        public bool fxBlink;                       // true: kelopak dihitung di sini; ParamEyeOpen model dipegang 1 (view)
        public string[] eyeLash;                   // cincin tinta mata [kanan-karakter, kiri-karakter]
        public string[] mouthCavity, mouthLower, mouthChin;
        public string mouthRef;                    // drawable garis bibir atas (statis): dipakai membaca kemiringan/skala mulut sebenarnya
        public bool mouthCurve;                    // true: rongga menutup ke LENGKUNG garis bibir (mulut tersenyum), bukan ke garis datar
        public string[] neckExtra;                 // drawable lain yang bagian bawahnya ikut dikunci seperti leher (mis. perpanjangan leher pada Face)
        public string ornament;                    // hiasan kepala satu lapis: pita menggantung berayun + bulu bergoyang
        public float[] ornP;                       // [pivotX,pivotY, akarBuluX,akarBuluY, garisBagiX,garisBagiY,kemiringan, pitaMulai,pitaPenuh] (pecahan layer)
        public float mouthDropK;                   // 0 = 0.96 (bawaan); pecahan tinggi rongga yang ditempuh bibir bawah
        public float mouthUpper;                   // 0 = garis bibir atas diam; > 0 (perlu mouthCurve) = tengah bibir atas naik sebesar pecahan tinggi rongga ini
        public float mouthLowerK;                  // > 0 = bibir bawah PENUH dilengkungkan (sudut diam, tengah turun sebesar pecahan tinggi rongga ini, dagu sedikit); 0 = turun utuh
        public float mouthDepth;                   // > 0: pengali kedalaman bukaan (rongga & bibir bawah penuh); 0 = 1
        public float[] mouthTeethAt;               // bukaan [mulai, penuh] saat gigi tersingkap; kosong = 0.02, 0.22
        public float[] mouthGate;                  // [bawah, atas]: bukaan kecil dirapatkan (< bawah = tertutup, > atas = apa adanya) agar tak ada tahap samar
        public string[] mouthTeeth;                // gigi rata terpisah dari rongga (tak mengikuti lekuk bibir): tersimpan di balik bibir atas, turun saat mulut mulai terbuka
        public string[] neckBend;                  // leher satu lapis (ikut badan) yang melentur: atas mengikuti sebagian gerak dagu
        public float[] neckBendRows;               // baris kanvas model (px): mengikuti penuh (porsi neckFollow), diam menempel badan
        public float neckFollow;                   // porsi gerak dagu di bagian atas leher (0 = bawaan 0.5)
        public string[] blinkR, blinkL;            // kedip bergambar: tahap kelopak (kulit penutup + bulu mata) urut dari agak tertutup s.d. tertutup, mata kanan/kiri KARAKTER
        public float[] blinkAt;                    // kadar tutup (0..1) tiap tahap; putih mata & iris TIDAK diubah bentuknya
        public string[] glow, glowDim;             // lapis "menyala terang" & "redup" (mis. lampu visor) yang bergantian; diam = keduanya tak tampak
        public float gazeK;                        // > 0: jangkauan lirikan iris terhadap putih mata dikalikan sebesar ini (mata sempit / 3-4)
        public float browGain;                     // > 0: pengali gerak alis ekspresi (alis yang dekat poni: kecilkan agar tidak melayang ke dahi)
        public float browUpGain;                   // > 0: pengali khusus alis NAIK (terkejut/bahagia); 0 = sama dengan browGain. Naik tidak menimpa mata, jadi boleh lebih besar
        public float browDownGain;                 // > 0: pengali khusus alis TURUN (marah); 0 = sama dengan browGain. Alis yang sudah dekat mata: kecilkan agar tak menimpa kelopak
        public bool browLock;                      // alis karakter ini tersembunyi di balik hiasan kepala -> tidak digerakkan sama sekali (kalau turun, menimpa kelopak mata)
        public string[] browCrease;                // lapis lipatan kelopak: memudar saat alis di atasnya turun (kalau tidak, garisnya tertimpa/menyembul dari alis)
        public bool mouthTopPin;                   // true (perlu mouthCurve): tepi atas rongga tetap menempel di garis bibir saat bukaan > 1
        public float mouthNarrowGain = 1f;         // pengali mulut "O" (mouthNarrow) per karakter. 0 = mati: mulut yang miring (wajah 3/4) tampak lonjong condong bila disempitkan
        public float lookX = 1f, lookY = 1f;               // pengali lirikan tetap emosi (Kikuk: atas-samping) per karakter; bentuk mata tiap karakter berbeda
        public float sweatGain = 1f, blushGain = 1f;       // kadar tetes keringat / rona pipi emosi kikuk per karakter (0 = mati; mis. wajah tertutup visor)
        public float sweatSide, sweatX, sweatY, sweatSize = 1f;   // sisi tetes (-1 kiri layar, +1 kanan, 0 otomatis), geseran (satuan lebar mata), pengali ukuran
        public float lookGazeMul = 1f;                     // > 1: saat lirikan tetap aktif, gazeK dikalikan sebesar ini (mata 3/4 yang gazeK-nya kecil tetap terlihat melirik)
        public float irisCenterX = 1f, irisCenterY = 1f;   // kadar pemusatan iris mendatar/tegak per karakter. X = 0: tidak digeser ke samping (mencegah juling), Y saja = iris turun dari balik kelopak atas
        public bool irisCenterOff;                 // true: iris hanya mengecil saat terkejut, tidak dipusatkan (putih mata tak simetris -> tampak juling)
        public float mouthLowerSmooth;             // > 0: saat terbuka, lekuk 'busur cupid' pada tepi bibir bawah (warisan garis bibir tertutup) diratakan jadi lengkung mulus
        public float mouthLineFit;                 // > 0: saat mulut terbuka, ujung garis bibir yang menjulur melewati sudut rongga dirapatkan ke sudut (0..1)
        public float mouthWideMax;                 // > 1: batas pengali bukaan 'tertawa lebar' (mouthWide) untuk karakter ini; 0 = tanpa batas khusus. Mulut kecil yang diregang 1,6x tampak tertarik
        public float mouthSmallGain;               // > 1: bukaan mulut KECIL diperbesar sebesar ini (bukaan besar tak berubah) - gigi tak sekadar mengintip
        public float frownGain, frownLimit;        // > 0: pengali & batas cemberut (mouthForm negatif). Gambar mulut realistis: lengkung besar tampak kartun
        public float hairRootRow;                  // > 0: baris kanvas (px); rambut di atas baris ini diam (menyatu dengan rambut atas yang tak bergoyang)
        public float exprGain;                     // > 0: pengali senyum untuk karakter bermulut kecil (0 = 1). Bukaan tawa tidak ikut: peregangan >1,6x membuat mulut runcing (TERUJI di MCM1)
        public float lidStick;                     // > 0: bagian putih mata sampai sekian px kanvas di atas garis kelopak bawah tak boleh terangkat darinya
        public string glowBase;                    // lapis asli di bawahnya: lapis cahaya mengikuti mesh ini persis (kalau tidak, tampak bergeser saat berganti)
        public float glowPeriod, glowMax, glowDimMax; // detik per denyut (0 = 1.5), opasitas tertinggi lapis terang & redup (0 = 1 dan 0.9)
        public float armShoulderDeg, armWristDeg;  // gestur lengan bersendi: derajat bahu & pergelangan (0 = 4 dan 14)
        public float[] armJointR, armJointL;       // lengan bersendi (pose tangan tidak lurus ke bawah): x,y bahu, siku, pergelangan, ujung jari (px kanvas model)
        public string[] braid; public string braidAnchor;   // kepang/rambut panjang: pangkal ikut kepala (dibaca dari braidAnchor), bawah ikut badan, ujung berayun
        public float[] braidRows;                  // baris kanvas model (px): penuh ikut kepala, penuh ikut badan, ujung
        public float braidSway;                    // amplitudo ayunan ujung (unit model); 0 = bawaan
        public string[] eyeClosed;                 // gambar mata tertutup [kanan-karakter, kiri-karakter]; muncul di akhir kedip (skala geometri)
        public string[] dangle; public float[] dangleP;   // gantungan: id + pasangan (x,y) titik gantung (pecahan dari kiri/atas layer)           // lengan yang tak boleh diangkat (mis. berada di belakang badan)
    }

    /// <summary>
    /// Gerak sekunder yang tidak ada di rig PSD2Live, dikerjakan dengan memodifikasi vertex setelah deformer Cubism:
    ///  - Lengan (sleeve + bracer + tangan) ditekuk SATU medan kontinu -> tiga bagian tidak pernah terpisah.
    ///  - Pita sash berayun seperti tertiup angin.  - Poni/helai depan bergoyang (angin + kelembaman kepala).
    ///  - Leher: bawahnya dikunci ke badan, atas (rahang besi) ikut wajah.  - Mulut dibuka lebih lebar.  - Iris bergeser lebih terlihat.
    /// Semua dihitung dalam satuan model (1 unit = lebar kanvas), sumbu y ke atas.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Unity 7 siap: statis di sini aman/di-reset sendiri (lihat README)
    public class Live2DCubismFx : ICubismVertexModifier
    {
        public struct Input
        {
            public float angleX, angleY, angleZ, bodyX, bodyZ;
            public float gazeX, gazeY;    // nilai parameter EyeBall (setelah ditambah kopling kepala)
            public float mouth;           // nilai parameter MouthOpenY akhir
            public bool animate;          // false = diam total (pose uji)
            public float eyeOpenR, eyeOpenL;   // buka mata (0..1) mata kanan/kiri KARAKTER (hanya dipakai bila fxBlink)
            public float mouthForm;            // -1 = cemberut (sudut turun) .. +1 = senyum (sudut naik). ParamMouthForm model tidak berefek -> dikerjakan di sini
            public float mouthWide;            // >1 = bukaan mulut melebihi batas MouthOpenY=1 (tertawa lepas); 0/1 = normal
            public float irisScale;            // 1 = normal, <1 = iris/pupil mengecil (melotot/terkejut); 0 = tidak dipakai
            public float irisCenter;           // 0..1: saat iris mengecil, geser ke TENGAH putih mata (tatapan lurus ke depan, putih terlihat di sekeliling = kaget)
            public float lookAmt;              // 0..1: lirikan tetap emosi aktif (Kikuk)
            public float mouthNarrow;          // 0..1: mulut disempitkan mendatar (bentuk "O" saat menganga)
            public float browYL, browYR;       // naik/turun alis tambahan (param model hanya menggeser sedikit)
            public float browAngL, browAngR;   // kemiringan alis ArtMeshEyebrowL/R: +1 = ujung dalam naik (sedih/cemas), -1 = ujung dalam turun (marah)
        }

        // ---- penyetelan
        public float armStrength = 1f, ribbonStrength = 1f, hairStrength = 1f;
        public float mouthExtra = 1.0f;          // pembesaran tinggi bukaan mulut pada MouthOpenY=1 (1.0 = 2x)
        public float irisBoost = 0.0075f;        // tambahan geser iris per 1.0 EyeBall (unit model)
        public bool neckLock = true;
        public bool lidClamp = true;             // batas bawah putih mata (= mask iris) tidak boleh melewati garis kelopak bawah
        public float neckFaceRow = 900f, neckFreeRow = 1010f, neckLockPower = 2.2f;   // baris di PSD asli 2170x4606 (sama dengan rig C#)
        public bool mouthFormFallback = false;     // model tanpa mouthRef (Used8, Ethrakidz)
        public float browLift = 0.018f;           // geser alis tambahan pada browY=±1 (unit model)
        public float mouthFormK = 0.30f;         // naik/turun sudut mulut pada MouthForm=±1 (pecahan setengah lebar mulut)
        public float browMaxDeg = 13f;           // kemiringan alis pada browAng=±1 (derajat); poros di ujung luar
        public float debugArm = -1f;             // >=0: paksa kedua lengan ke nilai ini (uji)
        public bool seamPin = true;              // tepi dalam lengan atas (garis sambungan lengan-badan) tetap menempel ke badan saat lengan bergerak
        public float seamBand = 0.45f;           // lebar pita semat, pecahan lebar lengan dari tepi dalam (bebas penuh di luar pita)
        public float seamReach = 0.9f;           // semat memudar dari 55% ke (seamReach x) jarak bahu-siku
        public float debugGlow = -1f;            // >=0: paksa kadar denyut cahaya (0 = paling redup, 0.5 = gambar asli, 1 = paling terang) (uji)
        CubismRenderer[] glowRenderers = new CubismRenderer[0], dimRenderers = new CubismRenderer[0]; float glowT;
        CubismRenderer[] creaseRenderers = new CubismRenderer[0]; int[] creaseGroup = new int[0];
        int glowBaseIdx = -1; Vector3[] glowBaseNow;
        readonly Vector2[] gazeRest = new Vector2[2], gazeWhite = new Vector2[2]; bool gazeInit;
        readonly Vector2[] eyeMid = new Vector2[2], irisMid = new Vector2[2]; readonly bool[] irisMidOk = new bool[2]; float cavMinX, cavMaxX;

        enum Kind { Arm, Ribbon, Hair, Mouth, Iris, Neck, EyeWhite, EyeLash, MouthCavity, MouthLower, MouthChin, Dangle, EyeClosed, Ornament, MouthUpper, Braid, BlinkFrame, NeckBend, Teeth, Glow, Brow }
        class Node { public int idx; public CubismDrawable d; public Kind kind; public int group; public Vector3[] rest, outp; public float w; public float[] gap, stick, br; public bool up; public int[] mi; public Vector3[] mw; }

        class Rib { public Node n; public float yTop, len, x0, phase; public float[] cx = new float[121], cy = new float[121], phi = new float[121]; }

        class Arm
        {
            public Node[] parts; public float yTop, len, x0, sigma;
            public float q, peak; public int phase; public float phaseT, phaseDur, holdDur; public float seed; public int side; public bool gesture = true;
            public float[] cx, cy, phi; public float ds; public int n = 120;
            public bool joint; public Vector2 S, E, W, T; public float thS, thE, thW, elbowMax = 62f;              // lengan bersendi
            public Dictionary<Node, Vector3[]> jw;                                                  // bobot per vertex (bahu, siku, pergelangan)
            public Dictionary<Node, float[]> pin;                                                   // bobot semat sambungan lengan-badan per vertex (0 = bebas, 1 = ikut badan)
        }

        readonly CubismModel model;
        readonly Live2DCubismFxMap map;
        readonly Dictionary<int, Node> nodes = new Dictionary<int, Node>();
        readonly List<Arm> arms = new List<Arm>();
        readonly List<Rib> ribs = new List<Rib>();
        class Dng { public Node n; public float fx, fy, th, om, th2, om2, seed, px, py, top, bot; }
        public static float dbgMaxTh, dbgMaxLag;       // diagnosa: ayunan terbesar (derajat) & lag ujung
        readonly List<Dng> dangles = new List<Dng>();
        Node[] eyeLash = new Node[2]; int[] whiteIdx = { -1, -1 };
        readonly float[][] eX = { new float[16], new float[16] }, eTop = { new float[16], new float[16] }, eBot = { new float[16], new float[16] }; readonly int[] eN = new int[2];
        readonly float[] eClose = new float[2];
        float mouthLineY, mouthDrop, mouthOpenNow; Vector2 headPrev, headVel, headAcc; bool headInit;
        Node[] hair = Array.Empty<Node>(), mouth = Array.Empty<Node>(), mouthFollow = Array.Empty<Node>(), iris = Array.Empty<Node>();
        float fe = 0.385f, fw = 0.73f, ff = 0.86f;   // sendi lengan (pecahan panjang)
        Node neck; CubismDrawable neckTail, face;
        Node[] eyeWhite = Array.Empty<Node>(); CubismDrawable[] lids = new CubismDrawable[2]; float lidReach;
        readonly float[][] lidX = { new float[16], new float[16] }, lidY = { new float[16], new float[16] }; readonly int[] lidN = new int[2];
        Vector3[] neckTailRest; Vector3[] faceRest; int tailIdx = -1, faceIdx = -1; readonly int[] lidIdx = { -1, -1 };
        bool inited; float t, nextGesture = 4.5f; System.Random rnd = new System.Random(7);
        Input inp;

        // rambut
        float hairSpringX, hairSpringVX, hairSpringY, hairSpringVY; Vector2 faceCenRest, faceCenNow;
        float hairAmpX, hairAmpY;       // kelembaman (unit)
        // leher
        Vector3 tailDelta;
        // kepang, leher lentur & bibir bawah penuh
        Node[] braid = Array.Empty<Node>(), neckBend = Array.Empty<Node>(); CubismDrawable anchor; RigidFit braidFit, chinFit;
        float braidFace, braidTip, lipTop, lipBot;

        /// <summary>Gerak kaku (geser + putar) bagian bawah sebuah drawable terhadap posisi diamnya.</summary>
        class RigidFit
        {
            public int idx; Vector3[] rest; int[] sel; Vector2 c0, c1; float ang;
            public RigidFit(int index, Vector3[] restVerts, float band)
            {
                idx = index; rest = restVerts;
                float low = 1e9f; foreach (var v in rest) low = Mathf.Min(low, v.y);
                var s = new List<int>(); Vector2 c = Vector2.zero;
                for (int i = 0; i < rest.Length; i++) if (rest[i].y < low + band) { s.Add(i); c += (Vector2)rest[i]; }
                sel = s.ToArray(); c0 = c1 = c / Mathf.Max(1, sel.Length);
            }
            public void Step(Vector3[] cur)
            {
                Vector2 c = Vector2.zero; foreach (var i in sel) c += (Vector2)cur[i]; c /= Mathf.Max(1, sel.Length);
                float dot = 0f, cross = 0f;
                foreach (var i in sel) { Vector2 r = (Vector2)rest[i] - c0, q = (Vector2)cur[i] - c; dot += r.x * q.x + r.y * q.y; cross += r.x * q.y - r.y * q.x; }
                ang = Mathf.Atan2(cross, dot); c1 = c;
            }
            public Vector2 Apply(Vector2 r) { return Rot(r, c0, ang) + (c1 - c0); }
            /// <summary>Isi Apply sekali per frame untuk mesh besar: hasil = to + putar(r - from).</summary>
            public void Frame(out float ca, out float sa, out Vector2 from, out Vector2 to) { ca = Mathf.Cos(ang); sa = Mathf.Sin(ang); from = c0; to = c1; }
        }
        // mulut
        float mouthTopY, mouthCx;

        public Live2DCubismFx(CubismModel model, Live2DCubismFxMap map)
        {
            this.model = model; this.map = map;
        }

        public bool IsActive { get { return inited; } }
        /// <summary>Pengali gerak alis karakter ini (juga dipakai View untuk parameter alis model).</summary>
        public float BrowGain { get { return map.browLock ? 0f : map.browGain > 0f ? map.browGain : 1f; } }
        public float BrowDownGain { get { return map.browLock ? 0f : map.browDownGain > 0f ? map.browDownGain : BrowGain; } }
        public float BrowUpGain { get { return map.browLock ? 0f : map.browUpGain > 0f ? map.browUpGain : BrowGain; } }
        public bool FxBlink { get { return map.fxBlink; } }
        // kotak mata (putih mata) frame terakhir, koordinat lokal model; untuk efek air mata
        readonly Rect[] eyeBox = new Rect[2]; readonly bool[] eyeBoxOk = new bool[2];
        /// <summary>Kotak putih mata e (0/1) pada frame terakhir, koordinat lokal model. False bila model tidak punya mesh mata.</summary>
        public bool TryGetEyeBox(int e, out Rect box) { box = eyeBox[e]; return eyeBoxOk[e]; }
        static Rect Bounds(Vector3[] v) { float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue; for (int i = 0; i < v.Length; i++) { var p = v[i]; if (p.x < x0) x0 = p.x; if (p.x > x1) x1 = p.x; if (p.y < y0) y0 = p.y; if (p.y > y1) y1 = p.y; } return Rect.MinMaxRect(x0, y0, x1, y1); }
        /// <summary>Diagnosa: centroid (x,y) hasil akhir tiap node termodifikasi, urut nodes.</summary>
        public float[] DebugCentroids() { var l = new List<float>(); foreach (var n in nodes.Values) { if (n.outp == null) { l.Add(0); l.Add(0); continue; } Vector2 c = Centroid(n.outp); l.Add(c.x); l.Add(c.y); } return l.ToArray(); }
        /// <summary>Diagnosa kinerja: total tik (ms) Tick() dan Modify() sejak reset.</summary>
        public static double perfTickMs, perfModifyMs; public static int perfTicks, perfModifies;
        /// <summary>Diagnosa: pelanggaran terbesar (unit) putih mata di bawah garis kelopak, per sisi, pada frame terakhir.</summary>
        public readonly float[] lidViolation = new float[2];

        Node Add(string id, Kind k, int group)
        {
            if (string.IsNullOrEmpty(id)) return null;
            var d = Array.Find(model.Drawables, x => x.Id == id);
            if (d == null) { Debug.LogWarning("[Live2D] Fx: drawable tidak ada: " + id); return null; }
            var n = new Node { idx = Array.IndexOf(model.Drawables, d), d = d, kind = k, group = group };
            nodes[n.idx] = n; return n;
        }

        Node[] AddAll(string[] ids, Kind k, int group)
        {
            var l = new List<Node>();
            if (ids != null) foreach (var id in ids) { var n = Add(id, k, group); if (n != null) l.Add(n); }
            return l.ToArray();
        }

        // ------------------------------------------------------------------ init (rest = pose pertama, parameter masih default)
        void Init()
        {
            inited = true;
            var ci = model.CanvasInformation;
            foreach (var n in nodes.Values) { n.rest = n.d.VertexPositions; n.outp = new Vector3[n.rest.Length]; }

            foreach (var arm in arms)
            {
                float top = -1e9f, bot = 1e9f;
                foreach (var p in arm.parts) foreach (var v in p.rest) { top = Mathf.Max(top, v.y); bot = Mathf.Min(bot, v.y); }
                arm.yTop = top; arm.len = top - bot;
                float sx = 0; int c = 0;
                foreach (var v in arm.parts[0].rest) if (Mathf.Abs(v.y - (top - fe * arm.len)) < 0.04f) { sx += v.x; c++; }
                if (c == 0) foreach (var v in arm.parts[0].rest) { sx += v.x; c++; }
                arm.x0 = sx / c; arm.sigma = arm.x0 > 0 ? -1f : 1f;      // sigma = arah "ke dalam" (menuju badan)
                arm.cx = new float[arm.n + 1]; arm.cy = new float[arm.n + 1]; arm.phi = new float[arm.n + 1];
                arm.ds = (arm.len + 0.15f) / arm.n;
                var jp = arm.side == 0 ? map.armJointR : map.armJointL;
                if (jp != null && jp.Length >= 8) InitJointArm(arm, jp);
                InitSeamPin(arm);
            }
            InitBraid();
            InitNeckBend();

            foreach (var rb in ribs)
            {
                float top = -1e9f, bot = 1e9f;
                foreach (var v in rb.n.rest) { top = Mathf.Max(top, v.y); bot = Mathf.Min(bot, v.y); }
                rb.yTop = top; rb.len = top - bot;
                float sx = 0; int c = 0; foreach (var v in rb.n.rest) if (v.y > top - 0.04f) { sx += v.x; c++; }
                rb.x0 = sx / Mathf.Max(1, c);
            }

            foreach (var h in hair)
            {
                float top = -1e9f, bot = 1e9f, l = 1e9f, r = -1e9f;
                foreach (var v in h.rest) { top = Mathf.Max(top, v.y); bot = Mathf.Min(bot, v.y); l = Mathf.Min(l, v.x); r = Mathf.Max(r, v.x); }
                if (map.hairRootRow > 0f && !h.up) top = Mathf.Max(bot + 0.001f, Mathf.Min(top, (ci.CanvasOriginY - map.hairRootRow) / ci.PixelsPerUnit));
                h.w = Mathf.Max(0.001f, top - bot);
                hairBounds[h.idx] = new Vector4(l, r, top, bot);
            }

            // Selisih diam antara dasar putih mata dan garis kelopak bawah dipertahankan (tampilan diam tidak berubah);
            // yang dikoreksi hanya selisih TAMBAHAN akibat deformer yang berbeda.
            lidReach = map.lidStick / model.CanvasInformation.PixelsPerUnit;
            for (int e = 0; e < 2; e++)
            {
                if (lids[e] != null) { lidIdx[e] = Array.IndexOf(model.Drawables, lids[e]); BuildLid(e, lids[e].VertexPositions); }
                var ew = eyeWhite.Length > e ? eyeWhite[e] : null; if (ew == null) continue;
                ew.gap = new float[ew.rest.Length]; ew.stick = new float[ew.rest.Length];
                for (int i = 0; i < ew.rest.Length; i++) { float yl; bool on = LidY(e, ew.rest[i].x, out yl); ew.gap[i] = on ? Mathf.Max(0f, yl - ew.rest[i].y) : 1f; ew.stick[i] = on ? ew.rest[i].y - yl : 1f; }
            }

            foreach (var dg in dangles)
            {
                if (dg == ornDng) continue;
                float l = 1e9f, r = -1e9f, t = -1e9f, b = 1e9f;
                foreach (var v in dg.n.rest) { l = Mathf.Min(l, v.x); r = Mathf.Max(r, v.x); t = Mathf.Max(t, v.y); b = Mathf.Min(b, v.y); }
                dg.px = l + dg.fx * (r - l); dg.py = t - dg.fy * (t - b); dg.top = t; dg.bot = b;
            }
            for (int e = 0; e < 2; e++) if (eyeWhite.Length > e && eyeWhite[e] != null) whiteIdx[e] = eyeWhite[e].idx;
            if (!string.IsNullOrEmpty(map.mouthRef))
            {
                var rd = Array.Find(model.Drawables, x => x.Id == map.mouthRef);
                if (rd != null)
                {
                    refIdx = Array.IndexOf(model.Drawables, rd); refRest = rd.VertexPositions; refL = 0; refR = 0;
                    for (int i = 1; i < refRest.Length; i++) { if (refRest[i].x < refRest[refL].x) refL = i; if (refRest[i].x > refRest[refR].x) refR = i; }
                    refCrest = 0.5f * ((Vector2)refRest[refL] + (Vector2)refRest[refR]);
                }
                float tp = -1e9f, bt = 1e9f, sx = 0f; int cn = 0;
                foreach (var nn in nodes.Values) if (nn.kind == Kind.MouthCavity) foreach (var v in nn.rest) { tp = Mathf.Max(tp, v.y); bt = Mathf.Min(bt, v.y); sx += v.x; cn++; }
                cavTopRest = tp; cavBotRest = bt; cavCxRest = cn > 0 ? sx / cn : 0f;
                cavMinX = 1e9f; cavMaxX = -1e9f; foreach (var nn in nodes.Values) if (nn.kind == Kind.MouthCavity) foreach (var v in nn.rest) { cavMinX = Mathf.Min(cavMinX, v.x); cavMaxX = Mathf.Max(cavMaxX, v.x); }
            }
            if (neckTail != null) tailIdx = Array.IndexOf(model.Drawables, neckTail);
            if (face != null) faceIdx = Array.IndexOf(model.Drawables, face);
            if (face != null) { faceRest = face.VertexPositions; faceCenRest = Centroid(faceRest); faceCenNow = faceCenRest; }
            if (neckTail != null) neckTailRest = neckTail.VertexPositions;
            foreach (var nk in nodes.Values)
            {
                if (nk.kind != Kind.Neck) continue;
                float scale = ci.CanvasHeight / 4606f;
                bool own = map.neckFaceRow > 0f && map.neckFreeRow > 0f;
                float yFace = (ci.CanvasOriginY - (own ? map.neckFaceRow : neckFaceRow * scale)) / ci.PixelsPerUnit;
                float yFree = (ci.CanvasOriginY - (own ? map.neckFreeRow : neckFreeRow * scale)) / ci.PixelsPerUnit;
                var wts = new float[nk.rest.Length];
                for (int i = 0; i < wts.Length; i++)
                {
                    float k = Mathf.Clamp01((nk.rest[i].y - yFree) / Mathf.Max(1e-5f, yFace - yFree));   // 1 = wajah, 0 = terkunci
                    wts[i] = Mathf.Pow(k, neckLockPower);
                }
                nk.gap = wts;
            }
            InitOrnament();
            InitMouthCurve();
            lipTop = -1e9f; lipBot = 1e9f;
            foreach (var nn in nodes.Values) if (nn.kind == Kind.MouthLower) foreach (var v in nn.rest) { lipTop = Mathf.Max(lipTop, v.y - refCrest.y); lipBot = Mathf.Min(lipBot, v.y - refCrest.y); }
        }

        Vector2 CanvasPoint(float px, float py)
        {
            var ci = model.CanvasInformation;
            return new Vector2((px - ci.CanvasOriginX) / ci.PixelsPerUnit, (ci.CanvasOriginY - py) / ci.PixelsPerUnit);
        }

        // ---- lengan bersendi: bahu -> siku -> pergelangan, bobot halus di tiap sendi (untuk pose lengan menekuk / tangan di depan badan)
        void InitJointArm(Arm a, float[] p)
        {
            a.joint = true;
            if (p.Length > 8 && p[8] > 0f) a.elbowMax = p[8];
            a.S = CanvasPoint(p[0], p[1]); a.E = CanvasPoint(p[2], p[3]); a.W = CanvasPoint(p[4], p[5]); a.T = CanvasPoint(p[6], p[7]);
            a.sigma = a.S.x > 0 ? -1f : 1f;
            Vector2 se = a.E - a.S, ew = a.W - a.E, wt = a.T - a.W;
            Vector2 dE = (se.normalized + ew.normalized).normalized, dW = (ew.normalized + wt.normalized).normalized;
            float rE = 0.45f * ew.magnitude;
            a.jw = new Dictionary<Node, Vector3[]>();
            foreach (var n in a.parts)
            {
                var w = new Vector3[n.rest.Length];
                for (int i = 0; i < w.Length; i++)
                {
                    Vector2 v = n.rest[i];
                    w[i] = new Vector3(Ss(Vector2.Dot(v - a.S, se.normalized), 0f, 0.35f * se.magnitude),
                                       Ss(Vector2.Dot(v - a.E, dE), -rE, rE),
                                       Ss(Vector2.Dot(v - a.W, dW), 0.05f * wt.magnitude, 0.28f * wt.magnitude));
                }
                a.jw[n] = w;
            }
        }
        // ---- semat sambungan lengan-badan: garis tepi dalam lengan atas (yang menempel ke badan) tidak boleh ikut berputar bersama bahu,
        //      kalau tidak garis itu tampak patah/terlepas dari badan yang diam. Bobot 1 di tepi dalam, memudar ke dalam lengan (seamBand)
        //      dan ke arah siku (seamReach); siluet luar, siku, lengan bawah, dan tangan tetap bebas.
        void InitSeamPin(Arm a)
        {
            Vector2 O, D; float reach;
            if (a.joint) { O = a.S; D = (a.E - a.S).normalized; reach = (a.E - a.S).magnitude; }
            else { O = new Vector2(a.x0, a.yTop); D = new Vector2(0f, -1f); reach = fe * a.len; }
            if (reach < 1e-4f) return;
            Vector2 N = new Vector2(-D.y, D.x); if (N.x * a.sigma < 0f) N = -N;      // N = arah ke badan
            const int B = 48;
            var inner = new float[B]; var outer = new float[B]; var has = new bool[B];
            int Bin(float s) => Mathf.Clamp((int)(s / reach * B), 0, B - 1);
            foreach (var n in a.parts) foreach (var v3 in n.rest)
            {
                Vector2 d = (Vector2)v3 - O; float s = Vector2.Dot(d, D); if (s < 0f || s > reach) continue;
                float t = Vector2.Dot(d, N); int b = Bin(s);
                if (!has[b]) { inner[b] = outer[b] = t; has[b] = true; } else { inner[b] = Mathf.Max(inner[b], t); outer[b] = Mathf.Min(outer[b], t); }
            }
            for (int b = 0; b < B; b++) if (!has[b])        // isi bin kosong dari tetangga terdekat
                for (int k = 1; k < B; k++)
                {
                    if (b - k >= 0 && has[b - k]) { inner[b] = inner[b - k]; outer[b] = outer[b - k]; break; }
                    if (b + k < B && has[b + k]) { inner[b] = inner[b + k]; outer[b] = outer[b + k]; break; }
                }
            a.pin = new Dictionary<Node, float[]>();
            foreach (var n in a.parts)
            {
                var w = new float[n.rest.Length];
                for (int i = 0; i < w.Length; i++)
                {
                    Vector2 d = (Vector2)n.rest[i] - O; float s = Vector2.Dot(d, D);
                    if (s > reach) continue;
                    int b = Bin(Mathf.Max(0f, s)); float width = Mathf.Max(1e-4f, inner[b] - outer[b]);
                    float fromEdge = inner[b] - Vector2.Dot(d, N);
                    float across = 1f - Ss(fromEdge, 0.08f * width, seamBand * width);
                    float along = 1f - Ss(s, 0.55f * reach, seamReach * reach);
                    w[i] = across * along;
                }
                a.pin[n] = w;
            }
        }

        static Vector2 Rot(Vector2 p, Vector2 c, float a) { float ca = Mathf.Cos(a), sa = Mathf.Sin(a); Vector2 d = p - c; return new Vector2(c.x + d.x * ca - d.y * sa, c.y + d.x * sa + d.y * ca); }

        // ---- kepang: pangkal mengikuti kepala (gerak kaku dari drawable jangkar), bawah mengikuti badan, ujung berayun
        void InitBraid()
        {
            if (braid.Length == 0 || anchor == null || map.braidRows == null || map.braidRows.Length < 3) { braid = Array.Empty<Node>(); return; }
            braidFace = CanvasPoint(0, map.braidRows[0]).y; float free = CanvasPoint(0, map.braidRows[1]).y; braidTip = CanvasPoint(0, map.braidRows[2]).y;
            float span = Mathf.Max(1e-4f, braidFace - braidTip);
            foreach (var n in braid)
            {
                n.gap = new float[n.rest.Length]; n.br = new float[6 * n.rest.Length];      // bagian tetap per vertex dihitung sekali
                for (int i = 0; i < n.rest.Length; i++)
                {
                    n.gap[i] = Ss(n.rest[i].y, free, braidFace);
                    float sd = Mathf.Clamp01((braidFace - n.rest[i].y) / span); int j = 6 * i;
                    n.br[j] = Mathf.Cos(2.2f * sd); n.br[j + 1] = Mathf.Sin(2.2f * sd); n.br[j + 2] = Mathf.Cos(3.4f * sd); n.br[j + 3] = Mathf.Sin(3.4f * sd);
                    n.br[j + 4] = Mathf.Pow(sd, 1.6f); n.br[j + 5] = sd;
                }
            }
            braidFit = new RigidFit(Array.IndexOf(model.Drawables, anchor), anchor.VertexPositions, 0.10f);
        }

        // ---- leher lentur: satu lapis; tiap titik = campuran halus gerak badan (posisinya sendiri) dan gerak dagu
        void InitNeckBend()
        {
            if (neckBend.Length == 0 || face == null || map.neckBendRows == null || map.neckBendRows.Length < 2) { neckBend = Array.Empty<Node>(); return; }
            chinFit = new RigidFit(Array.IndexOf(model.Drawables, face), face.VertexPositions, 0.07f);
            float top = CanvasPoint(0, map.neckBendRows[0]).y, bottom = CanvasPoint(0, map.neckBendRows[1]).y, follow = map.neckFollow > 0f ? map.neckFollow : 0.5f;
            foreach (var n in neckBend) { n.gap = new float[n.rest.Length]; for (int i = 0; i < n.rest.Length; i++) n.gap[i] = follow * Ss(n.rest[i].y, bottom, top); }
        }

        void ModBraid(Node n, Vector3[] pr, Vector3[] o)
        {
            if (n.br == null || n.br.Length != 6 * pr.Length || braidFit == null) { Array.Copy(pr, o, pr.Length); return; }
            float live = inp.animate ? hairStrength : 0f, amp = map.braidSway > 0f ? map.braidSway : 0.0055f;
            braidFit.Frame(out float ca, out float sa, out Vector2 from, out Vector2 to);
            float wa = 6.2831853f * t / 5.3f, wb = 6.2831853f * t / 3.1f + 1.7f, slow = 0.2f * Mathf.Sin(6.2831853f * t / 8.7f + 0.5f);
            float sinA = Mathf.Sin(wa), cosA = Mathf.Cos(wa), sinB = Mathf.Sin(wb), cosB = Mathf.Cos(wb);
            float[] c = n.br, gap = n.gap;
            for (int i = 0; i < pr.Length; i++)
            {
                float qx = pr[i].x, qy = pr[i].y, k = gap[i];
                if (k > 0f)
                {
                    float rx = n.rest[i].x - from.x, ry = n.rest[i].y - from.y;
                    qx += (to.x + rx * ca - ry * sa - qx) * k; qy += (to.y + rx * sa + ry * ca - qy) * k;
                }
                int j = 6 * i;
                float wind = 0.6f * (sinA * c[j] - cosA * c[j + 1]) + 0.3f * (sinB * c[j + 2] - cosB * c[j + 3]) + slow;
                float dx = (amp * wind * live + 0.5f * hairAmpX * live) * c[j + 4];
                o[i] = new Vector3(qx + dx, qy - (dx < 0f ? -dx : dx) * 0.12f * c[j + 5], pr[i].z);
            }
        }
        readonly Dictionary<int, Vector4> hairBounds = new Dictionary<int, Vector4>();

        // ---- hiasan kepala: bobot pita/bulu per vertex (dari posisi diam)
        Node ornNode; Dng ornDng; float[] ornT, ornF, ornPh; Vector2 ornPivRest, ornRootRest; int ornPivI, ornRootI;
        void InitOrnament()
        {
            if (ornNode == null || map.ornP == null || map.ornP.Length < 9) return;
            var p = map.ornP; var r = ornNode.rest;
            float l = 1e9f, rr = -1e9f, t = -1e9f, b = 1e9f;
            foreach (var v in r) { l = Mathf.Min(l, v.x); rr = Mathf.Max(rr, v.x); t = Mathf.Max(t, v.y); b = Mathf.Min(b, v.y); }
            float W = Mathf.Max(1e-4f, rr - l), H = Mathf.Max(1e-4f, t - b);
            ornPivRest = new Vector2(l + p[0] * W, t - p[1] * H); ornRootRest = new Vector2(l + p[2] * W, t - p[3] * H);
            ornPivI = Nearest(r, ornPivRest); ornRootI = Nearest(r, ornRootRest);
            ornT = new float[r.Length]; ornF = new float[r.Length]; ornPh = new float[r.Length];
            for (int i = 0; i < r.Length; i++)
            {
                float fx = (r[i].x - l) / W, fy = (t - r[i].y) / H;
                float xdiv = p[4] + (fy - p[5]) * p[6];
                float tailSide = Mathf.Clamp01((xdiv - fx) / 0.05f + 0.5f) * Ss(fx, 0.27f, 0.33f);
                ornT[i] = Ss(fy, p[7], p[8]) * tailSide;
                float dx = (fx - p[2]) * W, dy = (fy - p[3]) * H;
                float dist = Mathf.Sqrt(dx * dx + dy * dy) / W;
                float notTail = 1f - tailSide * Ss(fy, p[7] - 0.04f, p[7] + 0.04f);
                ornF[i] = Ss(dist, 0.07f, 0.45f) * Ss(fx, p[2] - 0.02f, p[2] + 0.08f) * notTail;
                ornPh[i] = Mathf.Atan2(-dy, Mathf.Max(1e-4f, dx)) * 3f;            // tiap bulu sedikit beda fase (kontinu)
            }
            ornDng.px = ornPivRest.x; ornDng.py = ornPivRest.y; ornDng.top = t; ornDng.bot = b;
        }
        static int Nearest(Vector3[] v, Vector2 q) { int bi = 0; float best = 1e9f; for (int i = 0; i < v.Length; i++) { float d = ((Vector2)v[i] - q).sqrMagnitude; if (d < best) { best = d; bi = i; } } return bi; }

        // ---- mulut melengkung: profil tepi atas rongga (koordinat lokal relatif pusat garis bibir)
        const int MB = 24; readonly float[] mTopX = new float[MB], mTopY = new float[MB]; int mN; float mThick, mHalfW;
        void InitMouthCurve()
        {
            mN = 0; mThick = 0f;
            if (!map.mouthCurve || mouthCavityNode == null || refIdx < 0) return;
            var d = mouthCavityNode.d; var v = mouthCavityNode.rest; var ix = d.Indices;
            float mn = 1e9f, mx = -1e9f; foreach (var q in v) { mn = Mathf.Min(mn, q.x); mx = Mathf.Max(mx, q.x); }
            if (mx - mn < 1e-5f) return;
            var tp = new float[MB]; var bt = new float[MB]; for (int i = 0; i < MB; i++) { tp[i] = -1e9f; bt[i] = 1e9f; }
            for (int t3 = 0; t3 + 2 < ix.Length; t3 += 3)
                for (int k = 0; k < 3; k++)
                {
                    var A = v[ix[t3 + k]]; var B = v[ix[t3 + (k + 1) % 3]];
                    for (int j = 0; j <= 12; j++)
                    {
                        float u = j / 12f, px = Mathf.Lerp(A.x, B.x, u), py = Mathf.Lerp(A.y, B.y, u);
                        int bi = Mathf.Clamp((int)((px - mn) / (mx - mn) * MB), 0, MB - 1);
                        if (py > tp[bi]) tp[bi] = py; if (py < bt[bi]) bt[bi] = py;
                    }
                }
            for (int b = 0; b < MB; b++) if (tp[b] > -1e8f) { mTopX[mN] = mn + (b + 0.5f) / MB * (mx - mn) - refCrest.x; mTopY[mN] = tp[b] - refCrest.y; mThick = Mathf.Max(mThick, tp[b] - bt[b]); mN++; }
            for (int pass = 0; pass < 3; pass++)
                for (int i = 1; i < mN - 1; i++) mTopY[i] = 0.25f * mTopY[i - 1] + 0.5f * mTopY[i] + 0.25f * mTopY[i + 1];
            mHalfW = 0.5f * ((Vector2)refRest[refR] - (Vector2)refRest[refL]).magnitude;
            // lengkung mulus (parabola kuadrat terkecil) dari garis tepi atas rongga -> selisihnya = lekuk busur cupid
            double s0 = mN, s1 = 0, s2 = 0, s3 = 0, s4 = 0, t0 = 0, t1 = 0, t2 = 0;
            for (int i = 0; i < mN; i++) { double x = mTopX[i], y = mTopY[i]; s1 += x; s2 += x * x; s3 += x * x * x; s4 += x * x * x * x; t0 += y; t1 += x * y; t2 += x * x * y; }
            double det = s4 * (s2 * s0 - s1 * s1) - s3 * (s3 * s0 - s1 * s2) + s2 * (s3 * s1 - s2 * s2);
            bowOk = mN > 3 && System.Math.Abs(det) > 1e-18;
            if (bowOk)
            {
                bowA = (float)((t2 * (s2 * s0 - s1 * s1) - s3 * (t1 * s0 - s1 * t0) + s2 * (t1 * s1 - s2 * t0)) / det);
                bowB = (float)((s4 * (t1 * s0 - s1 * t0) - t2 * (s3 * s0 - s1 * s2) + s2 * (s3 * t0 - s2 * t1)) / det);
                bowC = (float)((s4 * (s2 * t0 - s1 * t1) - s3 * (s3 * t0 - s2 * t1) + t2 * (s3 * s1 - s2 * s2)) / det);
            }
        }
        bool bowOk; float bowA, bowB, bowC;
        /// <summary>Selisih garis bibir asli terhadap lengkung mulusnya pada posisi x (bingkai lokal mulut). Di luar rentang garis = 0.</summary>
        float LipBow(float x) { return bowOk && x > mTopX[0] && x < mTopX[mN - 1] ? MouthTopAt(x) - (bowA * x * x + bowB * x + bowC) : 0f; }
        // ---- bibir atas bergerak: tengah naik, sudut sedikit turun & merapat. Dipakai SAMA oleh garis bibir dan tepi atas rongga.
        bool UpperOn { get { return map.mouthUpper > 0f && mN > 1 && mHalfW > 1e-5f; } }
        const float MouthPinch = 0.045f, MouthCornerDrop = 0.22f;
        float UpperRise(float x, float open)
        {
            float u = x / mHalfW, b = Mathf.Max(0f, 1f - u * u), lift = map.mouthUpper * mThick;
            return open * lift * (b - MouthCornerDrop * (1f - b));
        }
        float LowerShare { get { return (UpperOn ? 1f - 0.43f * map.mouthUpper : 1f) * (map.mouthDepth > 0f ? map.mouthDepth : 1f); } }     // bagian yang turun dikurangi agar bukaan total tetap wajar
        float MouthTopAt(float x)
        {
            if (x <= mTopX[0]) return mTopY[0];
            if (x >= mTopX[mN - 1]) return mTopY[mN - 1];
            int i = 1; while (i < mN - 1 && x > mTopX[i]) i++;
            return Mathf.Lerp(mTopY[i - 1], mTopY[i], (x - mTopX[i - 1]) / Mathf.Max(1e-6f, mTopX[i] - mTopX[i - 1]));
        }

        static Vector2 Centroid(Vector3[] v) { Vector2 c = Vector2.zero; for (int i = 0; i < v.Length; i++) c += (Vector2)v[i]; return c / Mathf.Max(1, v.Length); }

        /// <summary>Daftarkan ke renderer. Panggil sekali setelah model dibuat.</summary>
        public void Install(CubismRenderController rc)
        {
            arms.Clear(); nodes.Clear();
            if (map.armElbow > 0f) fe = map.armElbow;
            if (map.armWrist > 0f) fw = map.armWrist;
            if (map.armFinger > 0f) ff = map.armFinger;
            var a = AddAll(map.armR, Kind.Arm, 0); if (a.Length > 0) arms.Add(new Arm { parts = a, seed = 1.3f, side = 0, gesture = !map.noGestureR });
            a = AddAll(map.armL, Kind.Arm, 1); if (a.Length > 0) arms.Add(new Arm { parts = a, seed = 4.1f, side = 1, gesture = !map.noGestureL });
            ribs.Clear();
            if (map.ribbon != null)
                for (int i = 0; i < map.ribbon.Length; i++) { var rn = Add(map.ribbon[i], Kind.Ribbon, i); if (rn != null) ribs.Add(new Rib { n = rn, phase = i * 1.7f }); }
            var hs = AddAll(map.hair, Kind.Hair, 0);
            var hu = AddAll(map.hairUp, Kind.Hair, 0); foreach (var h in hu) h.up = true;
            hair = new Node[hs.Length + hu.Length]; hs.CopyTo(hair, 0); hu.CopyTo(hair, hs.Length);
            mouth = AddAll(map.mouth, Kind.Mouth, 0);
            mouthFollow = AddAll(map.mouthFollow, Kind.Mouth, 0);
            iris = AddAll(map.iris, Kind.Iris, 0);
            eyeWhite = new Node[2];
            for (int e = 0; e < 2; e++)
            {
                if (map.eyeWhite != null && e < map.eyeWhite.Length) eyeWhite[e] = Add(map.eyeWhite[e], Kind.EyeWhite, e);
                if (map.lid != null && e < map.lid.Length) lids[e] = Array.Find(model.Drawables, x => x.Id == map.lid[e]);
            }
            if (map.fxBlink)
            {
                for (int e = 0; e < 2; e++)
                    if (map.eyeLash != null && e < map.eyeLash.Length) eyeLash[e] = Add(map.eyeLash[e], Kind.EyeLash, e);
                for (int e = 0; e < 2; e++)
                    if (map.eyeClosed != null && e < map.eyeClosed.Length) Add(map.eyeClosed[e], Kind.EyeClosed, e);
                if (Frames)
                    for (int e = 0; e < 2; e++)
                    {
                        var ids = e == 0 ? map.blinkR : map.blinkL;
                        for (int k = 0; ids != null && k < ids.Length; k++) { var bn = Add(ids[k], Kind.BlinkFrame, e); if (bn != null) bn.w = k + 1; }
                    }
            }
            var mc = AddAll(map.mouthCavity, Kind.MouthCavity, 0); mouthCavityNode = mc.Length > 0 ? mc[0] : null; AddAll(map.mouthLower, Kind.MouthLower, 0); AddAll(map.mouthChin, Kind.MouthChin, 0);
            AddAll(map.mouthTeeth, Kind.Teeth, 0);
            // lapis cahaya: vertex apa adanya, tetapi didaftarkan agar mesh (termasuk warna) diperbarui tiap frame
            glowRenderers = Array.ConvertAll(AddAll(map.glow, Kind.Glow, 0), g => g.d.GetComponent<CubismRenderer>());
            dimRenderers = Array.ConvertAll(AddAll(map.glowDim, Kind.Glow, 0), g => g.d.GetComponent<CubismRenderer>());
            glowBaseIdx = -1; glowBaseNow = null;
            gazeInit = false;
            if (map.gazeK > 0f && iris.Length >= 2 && eyeWhite[0] != null && eyeWhite[1] != null)
            {
                // selisih iris - putih mata pada pose bawaan = titik tengah lirikan
                for (int e = 0; e < 2; e++) { gazeRest[e] = Centroid(iris[e].d.VertexPositions) - Centroid(eyeWhite[e].d.VertexPositions); gazeWhite[e] = Centroid(eyeWhite[e].d.VertexPositions); }
                gazeInit = true;
            }
            var gb = string.IsNullOrEmpty(map.glowBase) ? null : Array.Find(model.Drawables, x => x.Id == map.glowBase);
            if (gb != null)
            {
                // ikatan dihitung pada pose bawaan model (belum ada parameter yang diubah): tiap titik lapis cahaya -> segitiga mesh dasar
                glowBaseIdx = Array.IndexOf(model.Drawables, gb);
                var bv = gb.VertexPositions; var tri = gb.Indices;
                foreach (var n in nodes.Values) if (n.kind == Kind.Glow) BindToMesh(n, bv, tri);
            }
            if (map.mouthCurve && map.mouthUpper > 0f) Add(map.mouthRef, Kind.MouthUpper, 0);   // data[] tetap posisi asli, jadi tetap sah sbg acuan bingkai mulut
            else if (!string.IsNullOrEmpty(map.mouthRef))
            {
                // garis bibir tetap ikut bentuk senyum/cemberut (case MouthUpper menyalin apa adanya bila bibir atas tidak aktif)
                var rd0 = Array.Find(model.Drawables, x => x.Id == map.mouthRef);
                if (rd0 != null && !nodes.ContainsKey(Array.IndexOf(model.Drawables, rd0))) Add(map.mouthRef, Kind.MouthUpper, 0);
            }
            string[] browIds = { "ArtMeshEyebrowL", "ArtMeshEyebrowR" };
            for (int b = 0; b < 2; b++)
            {
                var bd = Array.Find(model.Drawables, x => x.Id == browIds[b]);          // tidak semua model punya (Used3/Used7) -> diam saja
                if (bd != null && !nodes.ContainsKey(Array.IndexOf(model.Drawables, bd))) Add(browIds[b], Kind.Brow, b);
            }
            braid = AddAll(map.braid, Kind.Braid, 0);
            neckBend = AddAll(map.neckBend, Kind.NeckBend, 0);
            anchor = string.IsNullOrEmpty(map.braidAnchor) ? null : Array.Find(model.Drawables, x => x.Id == map.braidAnchor);
            dangles.Clear();
            if (map.dangle != null)
                for (int i = 0; i < map.dangle.Length; i++)
                {
                    var dn = Add(map.dangle[i], Kind.Dangle, i);
                    if (dn != null) dangles.Add(new Dng { n = dn, fx = map.dangleP[2 * i], fy = map.dangleP[2 * i + 1], seed = 1.9f * i + 0.6f });
                }
            neck = Add(map.neck, Kind.Neck, 0);
            AddAll(map.neckExtra, Kind.Neck, 1);
            ornNode = null; ornDng = null;
            if (!string.IsNullOrEmpty(map.ornament))
            {
                ornNode = Add(map.ornament, Kind.Ornament, 0);
                if (ornNode != null) { ornDng = new Dng { n = ornNode, seed = 2.3f }; dangles.Add(ornDng); }
            }
            string pinId = !string.IsNullOrEmpty(map.neckPin) ? map.neckPin : map.neckTail;
            neckTail = string.IsNullOrEmpty(pinId) ? null : Array.Find(model.Drawables, x => x.Id == pinId);
            face = string.IsNullOrEmpty(map.face) ? null : Array.Find(model.Drawables, x => x.Id == map.face);
            rc.VertexModifier = this;
        }

        public bool Wants(int unmanagedIndex) { return inited && nodes.ContainsKey(unmanagedIndex); }

        // ------------------------------------------------------------------ per-frame
        static float Ss(float x, float a, float b) { float u = Mathf.Clamp01((x - a) / (b - a)); return u * u * (3f - 2f * u); }
        static float Sm(float u) { u = Mathf.Clamp01(u); return u * u * u * (u * (u * 6f - 15f) + 10f); }
        static float Wob(float tt, float seed) { return 0.6f * Mathf.Sin(6.2831853f * tt / 4.7f + seed) + 0.4f * Mathf.Sin(6.2831853f * tt / 2.9f + seed * 2.1f); }
        const float Deg = Mathf.Deg2Rad;

        public void Tick(float dt, Input input)
        {
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            TickInner(dt, input);
            perfTickMs += (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; perfTicks++;
        }

        void TickInner(float dt, Input input)
        {
            if (!inited) { if (nodes.Count == 0) return; Init(); InitFormBrow(); }
            dt = Mathf.Clamp(dt, 0f, 0.05f);
            inp = input; t += dt;
            if (map.mouthGate != null && map.mouthGate.Length > 1) { float mo = Mathf.Clamp01(inp.mouth); inp.mouth = mo * Ss(mo, map.mouthGate[0], map.mouthGate[1]); }
            if (map.exprGain > 0f)
            {
                if (inp.mouthForm > 0f) inp.mouthForm *= map.exprGain;                           // hanya senyum; cemberut tetap
            }
            if (inp.mouthForm < 0f)
            {
                if (map.frownGain > 0f) inp.mouthForm *= map.frownGain;
                if (map.frownLimit > 0f) inp.mouthForm = Mathf.Max(inp.mouthForm, -map.frownLimit);
            }
            if (map.mouthSmallGain > 1f) { float mo = Mathf.Clamp01(inp.mouth); inp.mouth = mo * (1f + (map.mouthSmallGain - 1f) * (1f - Ss(mo, 0.3f, 0.8f))); }
            if (inp.mouthWide > 1f) inp.mouth = Mathf.Clamp01(inp.mouth) * Mathf.Min(inp.mouthWide, map.mouthWideMax > 1f ? Mathf.Min(map.mouthWideMax, MouthMax) : MouthMax);
            for (int ci = 0; ci < creaseRenderers.Length; ci++)
            {
                if (creaseRenderers[ci] == null) continue;
                bool g0 = creaseGroup[ci] == 0;
                float down = Mathf.Max(0f, -(g0 ? inp.browYL : inp.browYR)) * 0.7f + Mathf.Max(0f, -(g0 ? inp.browAngL : inp.browAngR)) * 0.6f;
                creaseRenderers[ci].Color = new Color(1f, 1f, 1f, 1f - Ss(down, 0.1f, 0.6f));
            }
            eClose[0] = Mathf.Clamp01(1f - input.eyeOpenR); eClose[1] = Mathf.Clamp01(1f - input.eyeOpenL);
            StepGlow(dt);

            // ---- gestur lengan
            if (input.animate && debugArm < 0f)
            {
                nextGesture -= dt;
                if (nextGesture <= 0f)
                {
                    nextGesture = 9f + (float)rnd.NextDouble() * 8f;
                    var ok = new List<int>(); for (int i = 0; i < arms.Count; i++) if (arms[i].gesture) ok.Add(i);
                    if (ok.Count == 0) goto noGesture;
                    int pickIdx = ok[rnd.Next(ok.Count)];
                    int mode = (ok.Count > 1 && rnd.Next(10) == 9) ? 2 : pickIdx;   // 2 = semua lengan (jarang)
                    for (int i = 0; i < arms.Count; i++)
                    {
                        bool pick = arms[i].gesture && (mode >= 2 || mode == i);
                        if (pick && arms[i].phase == 0)
                        {
                            arms[i].phase = 1; arms[i].phaseT = (mode >= 2 && i == 1) ? -0.7f : 0f;
                            arms[i].phaseDur = 2.8f + (float)rnd.NextDouble() * 0.6f;
                            arms[i].holdDur = 2.5f + (float)rnd.NextDouble() * 3f;
                            arms[i].peak = (mode >= 2 ? 0.40f : 0.6f) + (float)rnd.NextDouble() * (mode >= 2 ? 0.12f : 0.25f);
                        }
                    }
                }
            }
            noGesture:
            for (int i = 0; i < arms.Count; i++) StepArm(arms[i], dt, input.animate);
            for (int i = 0; i < arms.Count; i++) BuildArm(arms[i]);

            BuildRibbon();
        }

        /// <summary>
        /// Dipanggil renderer tepat sebelum Modify, dengan data dinamis frame INI. Semua yang bergantung pada posisi deformasi saat ini
        /// (ekor leher, kelopak bawah, mulut, kepala) dibaca di sini agar sefase dengan vertex yang dimodifikasi (tanpa kelambatan 1 frame)
        /// dan tanpa menyalin array dari memori unmanaged (tanpa alokasi).
        /// </summary>
        public void BeginFrame(CubismDynamicDrawableData[] data, Vector3[][] positions)
        {
            if (!inited) return;
            if (glowBaseIdx >= 0) glowBaseNow = positions[glowBaseIdx];   // posisi mesh dasar frame ini
            for (int e = 0; e < 2; e++) if (whiteIdx[e] >= 0) { eyeBox[e] = Bounds(positions[whiteIdx[e]]); eyeBoxOk[e] = true; }
            if (map.gazeK > 0f && gazeInit) for (int e = 0; e < 2; e++) if (e < eyeWhite.Length && eyeWhite[e] != null) gazeWhite[e] = Centroid(positions[eyeWhite[e].idx]);
            irisMidOk[0] = irisMidOk[1] = false;
            if (inp.irisCenter > 0f && !map.irisCenterOff && eyeWhite.Length >= 2 && eyeWhite[0] != null && eyeWhite[1] != null)
            {
                // titik tengah tiap mata (putih mata) & titik tengah iris terbesar di mata itu -> satu vektor geser per mata (iris, pupil, kilau ikut bersama)
                float[] best = { 0f, 0f };
                for (int e = 0; e < 2; e++) eyeMid[e] = Centroid(positions[eyeWhite[e].idx]);
                foreach (var m in iris)
                {
                    var vp = positions[m.idx]; Vector2 c = Centroid(vp); float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f;
                    for (int i = 0; i < vp.Length; i++) { x0 = Mathf.Min(x0, vp[i].x); x1 = Mathf.Max(x1, vp[i].x); y0 = Mathf.Min(y0, vp[i].y); y1 = Mathf.Max(y1, vp[i].y); }
                    int e = (c - eyeMid[0]).sqrMagnitude <= (c - eyeMid[1]).sqrMagnitude ? 0 : 1; float area = (x1 - x0) * (y1 - y0);
                    if (area > best[e]) { best[e] = area; irisMid[e] = new Vector2(0.5f * (x0 + x1), 0.5f * (y0 + y1)); irisMidOk[e] = true; }
                }
            }
            // leher: gerak ekor-V (terkunci badan) relatif terhadap posisi diam
            if (tailIdx >= 0 && neckTailRest != null)
            {
                var cur = positions[tailIdx]; float maxY = -1e9f; foreach (var v in neckTailRest) maxY = Mathf.Max(maxY, v.y);
                Vector3 sum = Vector3.zero; int c = 0;
                for (int i = 0; i < cur.Length && i < neckTailRest.Length; i++) if (neckTailRest[i].y > maxY - 0.025f) { sum += cur[i] - neckTailRest[i]; c++; }
                tailDelta = c > 0 ? sum / c : Vector3.zero; tailDelta.z = 0;
            }
            // garis kelopak bawah
            for (int e = 0; e < 2; e++) if (lidIdx[e] >= 0) BuildLid(e, positions[lidIdx[e]]);
            // mulut: jangkar atas bukaan
            if (mouth.Length > 0)
            {
                float top = -1e9f; float sx = 0; int c = 0;
                foreach (var m in mouth) { var cur = positions[m.idx]; for (int i = 0; i < cur.Length; i++) { top = Mathf.Max(top, cur[i].y); sx += cur[i].x; c++; } }
                mouthTopY = top; mouthCx = sx / Mathf.Max(1, c);
            }
            // celah mata (tepi atas/bawah putih mata, posisi saat ini) -> dasar kedip buatan sendiri
            if (map.fxBlink) for (int e = 0; e < 2; e++) if (whiteIdx[e] >= 0) BuildAperture(e, positions[whiteIdx[e]]);
            if (refIdx >= 0)
            {
                var cur = positions[refIdx];
                Vector2 vr = (Vector2)refRest[refR] - (Vector2)refRest[refL], vc = (Vector2)cur[refR] - (Vector2)cur[refL];
                float ang = Mathf.Atan2(vc.y, vc.x) - Mathf.Atan2(vr.y, vr.x);
                refCos = Mathf.Cos(ang); refSin = Mathf.Sin(ang); refK = vc.magnitude / Mathf.Max(1e-5f, vr.magnitude);
                refCcur = 0.5f * ((Vector2)cur[refL] + (Vector2)cur[refR]); refOk = true;
            }
            // mulut: garis bibir = tepi atas rongga; turunnya bibir bawah sebanding tinggi rongga
            if (mouthCavityNode != null && !refOk)
            {
                var cv = positions[mouthCavityNode.idx]; float t0 = -1e9f, b0 = 1e9f;
                for (int i = 0; i < cv.Length; i++) { t0 = Mathf.Max(t0, cv[i].y); b0 = Mathf.Min(b0, cv[i].y); }
                mouthLineY = t0; mouthDrop = (t0 - b0) * (map.mouthDropK > 0f ? map.mouthDropK : 0.96f);
                float sx0 = 0f; for (int i = 0; i < cv.Length; i++) sx0 += cv[i].x; mouthCavCx = sx0 / Mathf.Max(1, cv.Length);
            }
            // gerak kepala -> gantungan
            if (faceIdx >= 0)
            {
                var c = Centroid(positions[faceIdx]); float dtt = Mathf.Clamp(Time.deltaTime, 0.001f, 0.05f);
                if (!headInit) { headPrev = c; headInit = true; }
                var vNew = (c - headPrev) / dtt; headAcc = Vector2.Lerp(headAcc, (vNew - headVel) / dtt, 0.35f); headVel = vNew; headPrev = c;
                StepDangles(dtt);
            }
            // rambut: pegas kelembaman mengejar gerak kepala
            if (faceIdx >= 0 && (hair.Length > 0 || braid.Length > 0)) StepHair(Mathf.Clamp(Time.deltaTime, 0f, 0.05f), positions[faceIdx]);
            if (braid.Length > 0 && braidFit != null) braidFit.Step(positions[braidFit.idx]);
            if (neckBend.Length > 0 && chinFit != null) chinFit.Step(positions[chinFit.idx]);
        }

        // Garis tengah kelopak bawah: rata-rata y per kolom x (urut x).
        readonly float[] lidSy = new float[12]; readonly int[] lidCn = new int[12];
        void BuildLid(int e, Vector3[] v)
        {
            lidN[e] = 0;
            if (v.Length < 3) return;
            const int B = 12;
            float mn = 1e9f, mx = -1e9f; for (int i = 0; i < v.Length; i++) { mn = Mathf.Min(mn, v[i].x); mx = Mathf.Max(mx, v[i].x); }
            if (mx - mn < 1e-4f) return;
            var sy = lidSy; var cn = lidCn; Array.Clear(sy, 0, B); Array.Clear(cn, 0, B);
            for (int i = 0; i < v.Length; i++) { int b = Mathf.Min(B - 1, (int)((v[i].x - mn) / (mx - mn) * B)); sy[b] += v[i].y; cn[b]++; }
            int n = 0;
            for (int b = 0; b < B; b++) if (cn[b] > 0) { lidX[e][n] = mn + (b + 0.5f) / B * (mx - mn); lidY[e][n] = sy[b] / cn[b]; n++; }
            lidN[e] = n;
        }

        bool LidY(int e, float x, out float y)
        {
            y = 0; int n = lidN[e]; if (n < 2) return false;
            var X = lidX[e]; var Y = lidY[e];
            if (x < X[0] - 0.004f || x > X[n - 1] + 0.004f) return false;
            if (x <= X[0]) { y = Y[0]; return true; }
            for (int i = 1; i < n; i++) if (x <= X[i]) { float u = (x - X[i - 1]) / Mathf.Max(1e-6f, X[i] - X[i - 1]); y = Mathf.Lerp(Y[i - 1], Y[i], u); return true; }
            y = Y[n - 1]; return true;
        }

        Node mouthCavityNode; float mouthCavCx;
        // Bingkai lokal mulut: rotasi + skala + pusat HASIL deformer saat ini (dari dua ujung garis bibir) terhadap pose diam.
        int refIdx = -1, refL, refR; Vector3[] refRest; Vector2 refCrest, refCcur; float refK = 1f, refCos = 1f, refSin = 0f; bool refOk;
        float cavTopRest, cavBotRest, cavCxRest;

        int[][] eIdx = new int[2][];
        void BuildAperture(int e, Vector3[] v)
        {
            // Mesh putih mata sangat jarang (beberapa titik) -> ekstrem per-bin dari titik saja bergerigi. Ambil sampel padat sepanjang sisi segitiga.
            const int B = 16, SUB = 8;
            if (eIdx[e] == null) { var d = eyeWhite[e] != null ? eyeWhite[e].d : null; eIdx[e] = d != null ? d.Indices : new int[0]; }
            var ix = eIdx[e];
            float mn = 1e9f, mx = -1e9f; for (int i = 0; i < v.Length; i++) { mn = Mathf.Min(mn, v[i].x); mx = Mathf.Max(mx, v[i].x); }
            if (mx - mn < 1e-4f || ix.Length < 3) { eN[e] = 0; return; }
            var tp = eTop[e]; var bt = eBot[e]; var xs = eX[e];
            for (int b = 0; b < B; b++) { tp[b] = -1e9f; bt[b] = 1e9f; }
            for (int t3 = 0; t3 + 2 < ix.Length; t3 += 3)
                for (int k = 0; k < 3; k++)
                {
                    var A = v[ix[t3 + k]]; var Bv = v[ix[t3 + (k + 1) % 3]];
                    for (int j = 0; j <= SUB; j++)
                    {
                        float u = j / (float)SUB, px = Mathf.Lerp(A.x, Bv.x, u), py = Mathf.Lerp(A.y, Bv.y, u);
                        int bi = Mathf.Min(B - 1, (int)((px - mn) / (mx - mn) * B));
                        if (py > tp[bi]) tp[bi] = py; if (py < bt[bi]) bt[bi] = py;
                    }
                }
            int n = 0;
            for (int b = 0; b < B; b++) if (tp[b] > -1e8f) { tp[n] = tp[b]; bt[n] = bt[b]; xs[n] = mn + (b + 0.5f) / B * (mx - mn); n++; }
            // haluskan (rata-rata 3 titik) agar tidak ada patahan antar-bin
            for (int pass = 0; pass < 5; pass++)
                for (int i = 1; i < n - 1; i++) { tp[i] = 0.25f * tp[i - 1] + 0.5f * tp[i] + 0.25f * tp[i + 1]; bt[i] = 0.25f * bt[i - 1] + 0.5f * bt[i] + 0.25f * bt[i + 1]; }
            eN[e] = n;
        }

        // Peta kedip: titik di atas celah turun sebesar c*tinggi, titik di dalam celah dimampatkan ke tepi bawah, titik di bawah tetap.
        // Cincin tinta, putih mata dan iris memakai peta yang SAMA -> kelopak, bulu mata & bola mata selalu menyatu (tanpa potongan).
        float CloseY(int e, float x, float y)
        {
            int n = eN[e]; float c = eClose[e];
            if (n < 2 || c <= 0f) return y;
            var xs = eX[e]; var tp = eTop[e]; var bt = eBot[e];
            float top, bot;
            if (x <= xs[0]) { top = tp[0]; bot = bt[0]; }
            else if (x >= xs[n - 1]) { top = tp[n - 1]; bot = bt[n - 1]; }
            else { int i = 1; while (i < n - 1 && x > xs[i]) i++; float u = (x - xs[i - 1]) / Mathf.Max(1e-6f, xs[i] - xs[i - 1]); top = Mathf.Lerp(tp[i - 1], tp[i], u); bot = Mathf.Lerp(bt[i - 1], bt[i], u); }
            float h = top - bot; if (h < 1e-5f) return y;
            if (y >= top) return y - c * h;
            if (y <= bot) return y;
            return bot + (y - bot) * (1f - c);
        }

        // Cincin tinta (bulu mata atas) ikut turun UTUH (tebalnya tidak dimampatkan): geser penuh di bagian atas celah, nol di bagian bawah.
        float CloseYRigid(int e, float x, float y)
        {
            int n = eN[e]; float c = eClose[e];
            if (n < 2 || c <= 0f) return y;
            var xs = eX[e]; var tp = eTop[e]; var bt = eBot[e];
            float top, bot;
            if (x <= xs[0]) { top = tp[0]; bot = bt[0]; }
            else if (x >= xs[n - 1]) { top = tp[n - 1]; bot = bt[n - 1]; }
            else { int i = 1; while (i < n - 1 && x > xs[i]) i++; float u = (x - xs[i - 1]) / Mathf.Max(1e-6f, xs[i] - xs[i - 1]); top = Mathf.Lerp(tp[i - 1], tp[i], u); bot = Mathf.Lerp(bt[i - 1], bt[i], u); }
            float h = top - bot; if (h < 1e-5f) return y;
            float t = (y - bot) / h;
            return y - c * h * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.30f) / 0.40f));
        }

        float ClosedReveal(int e) { float u = Mathf.Clamp01((eClose[e] - 0.78f) / 0.22f); return u * u * (3f - 2f * u); }

        // Kedip bergambar (blinkR/blinkL): tiap tahap kelopak = satu gambar utuh; hanya tahap terdekat yang tampil.
        bool Frames { get { return map.blinkR != null && map.blinkR.Length > 0 && map.blinkAt != null && map.blinkAt.Length == map.blinkR.Length; } }
        int BlinkState(float c)       // 0 = mata terbuka (tanpa gambar tahap)
        {
            int best = 0; float bd = c;
            for (int k = 0; k < map.blinkAt.Length; k++) { float d = Mathf.Abs(c - map.blinkAt[k]); if (d < bd) { bd = d; best = k + 1; } }
            return best;
        }
        static void Flatten(Vector3[] o)      // semua titik satu baris -> segitiga tanpa luas = tak terlihat
        {
            float cy = 0f; for (int i = 0; i < o.Length; i++) cy += o[i].y; cy /= Mathf.Max(1, o.Length);
            for (int i = 0; i < o.Length; i++) o[i].y = cy;
        }

        // Gantungan = pendulum dua tahap: batang atas (th) + ujung bawah yang tertinggal & memantul (th2) -> ujung terlihat 'jiggle'.
        public float dangleSwing = 1f;       // pengali keseluruhan (Inspector Live2DCubismView.dangleSwing)
        void StepDangles(float dt)
        {
            if (dangles.Count == 0) return;
            float roll = inp.angleZ * Deg;
            const float w0 = 6.2831853f * 1.15f, z = 0.20f;       // batang atas: ~1.25 Hz, redaman rendah
            const float w2 = 6.2831853f * 2.2f, z2 = 0.16f;       // ujung: lebih cepat & lebih 'licin' -> jiggle
            foreach (var dg in dangles)
            {
                float idle = inp.animate ? (1.6f * Mathf.Sin(6.2831853f * t / 3.4f + dg.seed) + 0.7f * Mathf.Sin(6.2831853f * t / 2.0f + 2f * dg.seed)) * Deg : 0f;
                float target = -roll * 0.75f + idle * dangleSwing;
                float drive = -(headAcc.x * 5f + headVel.x * 26f) * dangleSwing;           // kelembaman horizontal kepala (satuan model/s)
                float acc = -w0 * w0 * (dg.th - target) - 2f * z * w0 * dg.om + drive;
                dg.om += acc * dt; dg.th += dg.om * dt; dg.th = Mathf.Clamp(dg.th, -50f * Deg, 50f * Deg);
                float tipTarget = dg.th + (inp.animate ? (0.9f * Mathf.Sin(6.2831853f * t / 1.1f + 1.7f * dg.seed)) * Deg * dangleSwing : 0f);   // goyangan halus ujung (selalu terlihat)
                float acc2 = -w2 * w2 * (dg.th2 - tipTarget) - 2f * z2 * w2 * dg.om2;           // ujung mengejar batang
                dg.om2 += acc2 * dt; dg.th2 += dg.om2 * dt; dg.th2 = Mathf.Clamp(dg.th2, -70f * Deg, 70f * Deg);
                dbgMaxTh = Mathf.Max(dbgMaxTh, Mathf.Abs(dg.th) / Deg); dbgMaxLag = Mathf.Max(dbgMaxLag, Mathf.Abs(dg.th2 - dg.th) / Deg);
            }
        }

        // ---- ikatkan titik-titik lapis n ke mesh lain: simpan segitiga (terdekat) + bobot barisentrik, sehingga keduanya berubah bentuk identik
        static void BindToMesh(Node n, Vector3[] bv, int[] tri)
        {
            var p = n.d.VertexPositions; n.mi = new int[p.Length * 3]; n.mw = new Vector3[p.Length];
            for (int i = 0; i < p.Length; i++)
            {
                Vector2 q = p[i]; float best = float.MaxValue;
                for (int t = 0; t + 2 < tri.Length && best > 0f; t += 3)
                {
                    Vector2 a = bv[tri[t]], b = bv[tri[t + 1]], c = bv[tri[t + 2]];
                    float area = Cross(b - a, c - a); if (Mathf.Abs(area) < 1e-10f) continue;
                    float wb = Cross(q - a, c - a) / area, wc = Cross(b - a, q - a) / area, wa = 1f - wb - wc;
                    float score = 0f;
                    if (wa < -1e-4f || wb < -1e-4f || wc < -1e-4f)
                        score = Mathf.Min(SegDist(q, a, b), Mathf.Min(SegDist(q, b, c), SegDist(q, c, a)))
                              + 0.002f * Mathf.Max(0f, Mathf.Max(Mathf.Abs(wa), Mathf.Max(Mathf.Abs(wb), Mathf.Abs(wc))) - 1.5f) + 1e-7f;   // hindari ekstrapolasi segitiga tipis
                    if (score < best) { best = score; n.mi[3 * i] = tri[t]; n.mi[3 * i + 1] = tri[t + 1]; n.mi[3 * i + 2] = tri[t + 2]; n.mw[i] = new Vector3(wa, wb, wc); }
                }
            }
        }
        static float Cross(Vector2 a, Vector2 b) { return a.x * b.y - a.y * b.x; }
        static float SegDist(Vector2 p, Vector2 a, Vector2 b) { var d = b - a; float u = Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(1e-12f, d.sqrMagnitude)); return (p - a - d * u).magnitude; }

        // ---- denyut cahaya: bergantian REDUP <-> TERANG, tertahan sebentar di kedua ujung agar bedanya terasa; tak beranimasi = gambar asli
        void StepGlow(float dt)
        {
            if (glowRenderers.Length == 0 && dimRenderers.Length == 0) return;
            float level = 0f;                                        // -1 = paling redup, 0 = gambar asli, 1 = paling terang
            if (debugGlow >= 0f) level = 2f * Mathf.Clamp01(debugGlow) - 1f;
            else if (inp.animate)
            {
                glowT += dt;
                float period = map.glowPeriod > 0f ? map.glowPeriod : 1.5f;
                level = 2f * Ss(0.5f - 0.5f * Mathf.Cos(6.2831853f * glowT / period), 0.18f, 0.82f) - 1f;
            }
            var on = new Color(1f, 1f, 1f, Mathf.Clamp01(level) * (map.glowMax > 0f ? map.glowMax : 1f));
            var off = new Color(1f, 1f, 1f, Mathf.Clamp01(-level) * (map.glowDimMax > 0f ? map.glowDimMax : 0.9f));
            foreach (var r in glowRenderers) if (r != null) r.Color = on;
            foreach (var r in dimRenderers) if (r != null) r.Color = off;
        }

        void StepArm(Arm a, float dt, bool animate)
        {
            if (debugArm >= 0f) { a.q = debugArm; return; }
            if (!animate) { a.q = Mathf.MoveTowards(a.q, 0f, dt * 0.6f); a.phase = 0; return; }
            switch (a.phase)
            {
                case 1: a.phaseT += dt; a.q = a.peak * Sm(a.phaseT / a.phaseDur); if (a.phaseT >= a.phaseDur) { a.phase = 2; a.phaseT = 0; } break;
                case 2: a.phaseT += dt; a.q = a.peak * (1f + 0.035f * Mathf.Sin(a.phaseT * 1.7f + a.seed) * Mathf.Clamp01(Mathf.Min(a.phaseT, a.holdDur - a.phaseT) / 0.8f)); if (a.phaseT >= a.holdDur) { a.phase = 3; a.phaseT = 0; } break;
                case 3: a.phaseT += dt; a.q = a.peak * (1f - Sm(a.phaseT / (a.phaseDur * 1.1f))); if (a.phaseT >= a.phaseDur * 1.1f) { a.phase = 0; a.q = 0f; } break;
                default: a.q = 0f; break;
            }
        }

        void BuildArm(Arm a)
        {
            if (a.cx == null) return;
            float L = a.len, k = armStrength;
            float live = inp.animate ? 1f : 0f;
            float q = a.q * k;
            if (a.joint)
            {
                // fase napas SAMA untuk kedua lengan supaya tangan yang bertumpuk tidak saling bergeser; gestur = lengan bawah naik ke arah dada
                float br = 0.5f + 0.5f * Mathf.Sin(6.2831853f * t / 5.1f);
                a.thS = a.sigma * (live * 0.30f * br * Deg * k + q * (map.armShoulderDeg > 0f ? map.armShoulderDeg : 4f) * Deg);
                a.thE = a.sigma * (live * 0.55f * br * Deg * k + q * a.elbowMax * Deg);
                a.thW = a.sigma * (live * Wob(t, a.seed) * 0.7f * Deg * k + q * (map.armWristDeg > 0f ? map.armWristDeg : 14f) * Deg);
                return;
            }
            // sudut (rad) arah "ke dalam"
            float breath = 0.5f + 0.5f * Mathf.Sin(6.2831853f * t / 5.1f + a.seed);
            float sh = live * (1.0f * Mathf.Sin(6.2831853f * t / 6.3f + a.seed) + 0.7f * breath) * Deg * k + q * 9f * Deg;
            float el = q * 100f * Deg;
            float wr = live * Wob(t, a.seed) * 2.2f * Deg * k + q * 18f * Deg;
            float fi = live * Wob(t + 3.7f, a.seed + 1f) * 3.2f * Deg * k + q * 4f * Deg;
            float cF = 0.38f * q, cH = 0.08f * q;
            float sE = fe * L, wE = 0.11f * L, sW = fw * L, wW = 0.05f * L, sF = ff * L, wF = 0.06f * L, sP = 0.23f * L;
            float cxv = a.x0, cyv = a.yTop;
            a.cx[0] = cxv; a.cy[0] = cyv;
            for (int i = 0; i <= a.n; i++)
            {
                float s = i * a.ds;
                a.phi[i] = sh * Ss(s, 0f, sP) + el * Ss(s, sE - wE, sE + wE) + wr * Ss(s, sW - wW, sW + wW) + fi * Ss(s, sF - wF, sF + wF);
            }
            for (int i = 0; i < a.n; i++)
            {
                float sm = (i + 0.5f) * a.ds;
                float ph = 0.5f * (a.phi[i] + a.phi[i + 1]);
                float kk = 1f - cF * Ss(sm, sE - wE, sE + wE) + (cF - cH) * Ss(sm, sW - wW, sW + wW);
                cxv += a.sigma * Mathf.Sin(ph) * kk * a.ds;
                cyv -= Mathf.Cos(ph) * kk * a.ds;
                a.cx[i + 1] = cxv; a.cy[i + 1] = cyv;
            }
        }

        void BuildRibbon()
        {
            if (ribs.Count == 0) return;
            float live = inp.animate ? ribbonStrength : 0f;
            float A = 3.4f * Deg * live;
            foreach (var rb in ribs)
            {
                float ds = (rb.len + 0.1f) / 120f;
                float cxv = rb.x0, cyv = rb.yTop;
                rb.cx[0] = cxv; rb.cy[0] = cyv;
                for (int i = 0; i <= 120; i++)
                {
                    float s = i * ds; float u = Mathf.Clamp01(s / Mathf.Max(0.01f, rb.len));
                    float g = Ss(u, 0.03f, 0.55f) * (0.35f + 0.65f * u);
                    float sw = 0.6f * Mathf.Sin(6.2831853f * t / 5.3f - 2.4f * u + rb.phase) + 0.3f * Mathf.Sin(6.2831853f * t / 3.1f - 3.5f * u + 1.7f + rb.phase) + 0.25f * Mathf.Sin(6.2831853f * t / 8.7f + 0.5f + rb.phase)
                             + 0.15f * inp.bodyZ / 10f * 4f;
                    rb.phi[i] = A * g * sw;
                }
                for (int i = 0; i < 120; i++)
                {
                    float ph = 0.5f * (rb.phi[i] + rb.phi[i + 1]);
                    cxv += Mathf.Sin(ph) * ds; cyv -= Mathf.Cos(ph) * ds;
                    rb.cx[i + 1] = cxv; rb.cy[i + 1] = cyv;
                }
            }
        }

        void StepHair(float dt, Vector3[] faceNow)
        {
            var c = Centroid(faceNow); faceCenNow = c;
            float hx = c.x, hy = c.y;
            if (hairSpringX == 0f && hairSpringY == 0f) { hairSpringX = hx; hairSpringY = hy; }
            const float w = 6.2831853f * 1.5f, z = 0.28f;
            // pegas yang mengejar posisi kepala -> rambut tertinggal & sedikit memantul
            float ax = w * w * (hx - hairSpringX) - 2f * z * w * hairSpringVX; hairSpringVX += ax * dt; hairSpringX += hairSpringVX * dt;
            float ay = w * w * (hy - hairSpringY) - 2f * z * w * hairSpringVY; hairSpringVY += ay * dt; hairSpringY += hairSpringVY * dt;
            hairAmpX = Mathf.Clamp((hairSpringX - hx) * 1.6f, -0.05f, 0.05f);     // negatif saat kepala bergerak ke +x
            hairAmpY = Mathf.Clamp((hairSpringY - hy) * 1.0f, -0.03f, 0.03f);
        }

        // ------------------------------------------------------------------ modifikasi vertex
        public Vector3[] Modify(int idx, Vector3[] pristine)
        {
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            var r = ModifyInner(idx, pristine);
            perfModifyMs += (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; perfModifies++;
            return r;
        }

        Vector3[] ModifyInner(int idx, Vector3[] pristine)
        {
            Node n;
            if (!nodes.TryGetValue(idx, out n) || n.rest == null || n.rest.Length != pristine.Length) return pristine;
            var o = n.outp;
            switch (n.kind)
            {
                case Kind.Arm: ModArm(n, pristine, o); break;
                case Kind.Ribbon: ModRibbon(n, pristine, o); break;
                case Kind.Hair: ModHair(n, pristine, o); break;
                case Kind.Mouth: ModMouth(pristine, o); break;
                case Kind.Iris:
                    {
                        var d = new Vector3((inp.gazeX) * irisBoost, (inp.gazeY) * irisBoost * 0.8f, 0f);
                        if (map.gazeK > 0f && gazeInit)
                        {
                            int e = Array.IndexOf(iris, n);
                            if (e >= 0 && e < 2) { Vector2 moved = Centroid(pristine) - gazeWhite[e] - gazeRest[e]; float gk = map.gazeK * (1f + inp.lookAmt * (map.lookGazeMul - 1f)); d = d * gk + (Vector3)(moved * (gk - 1f)); }
                        }
                        float isc = inp.irisScale > 0.3f ? inp.irisScale : 1f; Vector2 ic = Centroid(pristine);
                        Vector3 cshift = Vector3.zero;
                        if (inp.irisCenter > 0f && isc < 1f)
                        {
                            int ce = (ic - eyeMid[0]).sqrMagnitude <= (ic - eyeMid[1]).sqrMagnitude ? 0 : 1;
                            if (irisMidOk[ce]) { cshift = (Vector3)((eyeMid[ce] - irisMid[ce]) * (inp.irisCenter * Mathf.Clamp01((1f - isc) / 0.25f))); cshift.x *= map.irisCenterX; cshift.y *= map.irisCenterY; }
                        }
                        for (int i = 0; i < o.Length; i++)
                        {
                            Vector3 q = pristine[i]; if (isc != 1f) { q.x = ic.x + (q.x - ic.x) * isc; q.y = ic.y + (q.y - ic.y) * isc; }
                            o[i] = q + d + cshift; if (map.fxBlink && !Frames) o[i].y = CloseY(n.group, o[i].x, o[i].y);
                        }
                        break;
                    }
                case Kind.Neck: ModNeck(n, pristine, o); break;
                case Kind.BlinkFrame:
                    Array.Copy(pristine, o, pristine.Length); if ((int)n.w != BlinkState(eClose[n.group])) Flatten(o);
                    break;
                case Kind.EyeLash:
                    {
                        float s1 = ClosedReveal(n.group), cyl = 0f;
                        for (int i = 0; i < o.Length; i++) { o[i] = pristine[i]; o[i].y = CloseYRigid(n.group, pristine[i].x, pristine[i].y); cyl += o[i].y; }
                        cyl /= Mathf.Max(1, o.Length);
                        if (s1 > 0f) for (int i = 0; i < o.Length; i++) o[i].y = cyl + (o[i].y - cyl) * (1f - s1);     // cincin tinta 'melebur' ke gambar mata tertutup
                        break;
                    }
                case Kind.EyeClosed:
                    {
                        float s2 = ClosedReveal(n.group), cyc = 0f;
                        for (int i = 0; i < pristine.Length; i++) cyc += pristine[i].y; cyc /= Mathf.Max(1, pristine.Length);
                        for (int i = 0; i < o.Length; i++) { o[i] = pristine[i]; o[i].y = cyc + (pristine[i].y - cyc) * s2; }   // tumbuh dari garis (skala geometri, bukan alpha)
                        break;
                    }
                case Kind.MouthCavity:
                    if (refOk)
                    {
                        // skala di bingkai lokal mulut (ikut miring/menoleh), bukan sumbu dunia
                        float open = MouthAmt, sxl = 0.62f + 0.38f * Mathf.Min(1f, open);
                        float topL = cavTopRest - refCrest.y, cxL = cavCxRest - refCrest.x;
                        for (int i = 0; i < o.Length; i++)
                        {
                            Vector2 d = (Vector2)pristine[i] - refCcur;
                            float qx = (refCos * d.x + refSin * d.y) / refK, qy = (-refSin * d.x + refCos * d.y) / refK;
                            if (UpperOn)
                            {
                                float nx = cxL + (qx - cxL) * sxl, top0 = MouthTopAt(qx), depth = top0 - qy;
                                // 0 = tepi atas (ikut penuh bibir atas), 1 = dasar (diam). LINIER thd kedalaman supaya gigi/lidah tidak berkerut antar titik mesh.
                                float w = Mathf.Clamp(depth / mThick, -0.5f, 1f);
                                qy = MouthTopAt(nx) - depth * open * LowerShare + UpperRise(nx, Mathf.Min(1f, open)) * (1f - w);
                                qx = nx * (1f - MouthPinch * Mathf.Min(1f, open));
                            }
                            else if (mN > 1)
                            {
                                float nx = cxL + (qx - cxL) * sxl;                       // rongga mengecil ke lengkung bibir, bukan ke garis datar
                                float off = qy - MouthTopAt(qx), sc = open;
                                // tepi atas rongga DIKUNCI ke garis bibir: bukaan > 1 hanya meregangkan bagian yang lebih dalam (kalau tidak, tepi atas
                                // ikut melorot dan muncul celah kulit + garis ganda di bawah bibir atas)
                                if (map.mouthTopPin && open > 1f && mThick > 1e-6f) sc = 1f + (open - 1f) * Ss(-off / mThick, 0.06f, 0.45f);
                                qy = MouthTopAt(nx) + off * sc; qx = nx;
                            }
                            else { qy = topL + (qy - topL) * open; qx = cxL + (qx - cxL) * sxl; }
                            o[i] = new Vector3(refCcur.x + refK * (refCos * qx - refSin * qy), refCcur.y + refK * (refSin * qx + refCos * qy), pristine[i].z);
                        }
                        // mulut rapat: rongga diciutkan ke SATU titik. Diciutkan ke garis saja masih menyisakan segitiga tipis di lekuk bibir
                        // (garisnya melengkung, apalagi saat cemberut) -> bintik gelap 1 px di atas garis bibir.
                        if (open < 0.01f) for (int i = 1; i < o.Length; i++) o[i] = o[0];
                        break;
                    }
                    {
                        float open = Mathf.Clamp01(inp.mouth), top = mouthLineY, cx = mouthCavCx;
                        float sy = open, sx = 0.62f + 0.38f * open;
                        for (int i = 0; i < o.Length; i++) o[i] = new Vector3(cx + (pristine[i].x - cx) * sx, top - (top - pristine[i].y) * sy, pristine[i].z);
                        break;
                    }
                case Kind.MouthLower:
                case Kind.MouthChin:
                    if (n.kind == Kind.MouthLower && map.mouthLowerK > 0f && refOk && UpperOn)
                    {
                        float open = MouthAmt, span = Mathf.Max(1e-5f, lipTop - lipBot), dmax = open * mThick * map.mouthLowerK * LowerShare;
                        for (int i = 0; i < o.Length; i++)
                        {
                            Vector2 d = (Vector2)pristine[i] - refCcur;
                            float qx = (refCos * d.x + refSin * d.y) / refK, qy = (-refSin * d.x + refCos * d.y) / refK;
                            float u = qx / mHalfW, b = Mathf.Max(0f, 1f - u * u);
                            float wy = 1f - 0.72f * Ss((lipTop - qy) / span, 0.25f, 0.9f);       // tepi atas turun penuh, dagu hanya sedikit
                            qy -= dmax * b * wy; qx *= 1f - MouthPinch * Mathf.Min(1f, open) * wy;
                            o[i] = new Vector3(refCcur.x + refK * (refCos * qx - refSin * qy), refCcur.y + refK * (refSin * qx + refCos * qy), pristine[i].z);
                        }
                        break;
                    }
                    {
                        float d = MouthAmt * (refOk ? (mN > 1 ? mThick : cavTopRest - cavBotRest) * (map.mouthDropK > 0f ? map.mouthDropK : 0.96f) * LowerShare * refK : mouthDrop);
                        Vector2 dir = refOk ? new Vector2(refSin, -refCos) : new Vector2(0f, -1f);        // 'ke bawah' menurut kemiringan mulut
                        for (int i = 0; i < o.Length; i++) o[i] = new Vector3(pristine[i].x + dir.x * d, pristine[i].y + dir.y * d, pristine[i].z);
                        if (n.kind == Kind.MouthLower && map.mouthLowerSmooth > 0f && refOk && bowOk)
                        {
                            float ks = map.mouthLowerSmooth * Ss(MouthAmt, 0.1f, 0.5f);
                            if (ks > 0f) for (int i = 0; i < o.Length; i++)
                            {
                                Vector2 dd = (Vector2)pristine[i] - refCcur; float qx = (refCos * dd.x + refSin * dd.y) / refK, qy = (-refSin * dd.x + refCos * dd.y) / refK;
                                // hanya tepi atas bibir bawah; garis dagu di bawahnya tidak ikut (kalau ikut, garis itu jadi bergelombang)
                                float wl = 1f - Ss((lipTop - qy) / Mathf.Max(1e-5f, lipTop - lipBot), 0.15f, 0.55f), bw = LipBow(qx) * ks * wl * refK;
                                o[i].x += refSin * bw; o[i].y -= refCos * bw;         // geser berlawanan arah lekuk ('atas' lokal = (-sin, cos))
                            }
                        }
                        break;
                    }
                case Kind.MouthUpper:
                    {
                        float open = MouthAmt;
                        if (!refOk || !UpperOn)
                        {
                            Array.Copy(pristine, o, pristine.Length);
                            if (refOk && LineFit > 0f && cavMaxX > cavMinX) FitLipLine(o, o, open);
                            break;
                        }
                        for (int i = 0; i < o.Length; i++)
                        {
                            Vector2 d = (Vector2)pristine[i] - refCcur;
                            float qx = (refCos * d.x + refSin * d.y) / refK, qy = (-refSin * d.x + refCos * d.y) / refK;
                            float uo = Mathf.Min(1f, open); qy += UpperRise(qx, uo); qx *= 1f - MouthPinch * uo;      // bibir atas tak ikut 'tertawa lebar' (hanya rahang bawah)
                            o[i] = new Vector3(refCcur.x + refK * (refCos * qx - refSin * qy), refCcur.y + refK * (refSin * qx + refCos * qy), pristine[i].z);
                        }
                        if (LineFit > 0f && cavMaxX > cavMinX) FitLipLine(o, o, open);
                        break;
                    }
                case Kind.Dangle: ModDangle(n, pristine, o); break;
                case Kind.Braid: ModBraid(n, pristine, o); break;
                case Kind.Teeth:
                    {
                        Array.Copy(pristine, o, pristine.Length);
                        if (!refOk) break;
                        bool at = map.mouthTeethAt != null && map.mouthTeethAt.Length > 1;
                        float s = Ss(inp.mouth, at ? map.mouthTeethAt[0] : 0.02f, at ? map.mouthTeethAt[1] : 0.22f), qTop = -1e9f;
                        for (int i = 0; i < n.rest.Length; i++) qTop = Mathf.Max(qTop, n.rest[i].y - refCrest.y);
                        for (int i = 0; i < o.Length; i++)
                        {
                            Vector2 d = (Vector2)pristine[i] - refCcur;
                            float qx = (refCos * d.x + refSin * d.y) / refK, qy = (-refSin * d.x + refCos * d.y) / refK;
                            qy = qTop + (qy - qTop) * s;                 // bentuk tetap rata; hanya tinggi yang tersingkap (0 = tak terlihat)
                            o[i] = new Vector3(refCcur.x + refK * (refCos * qx - refSin * qy), refCcur.y + refK * (refSin * qx + refCos * qy), pristine[i].z);
                        }
                        break;
                    }
                case Kind.NeckBend:
                    for (int i = 0; i < o.Length; i++)
                    {
                        Vector2 q = chinFit != null && n.gap != null ? Vector2.Lerp(pristine[i], chinFit.Apply(n.rest[i]), neckLock ? n.gap[i] : 0f) : (Vector2)pristine[i];
                        o[i] = new Vector3(q.x, q.y, pristine[i].z);
                    }
                    break;
                case Kind.Ornament: ModOrnament(n, pristine, o); break;
                case Kind.Brow: ModBrow(n, pristine, o); break;
                case Kind.Glow:                                          // menempel persis pada mesh dasar (visor); hanya warnanya yang berdenyut
                    if (n.mi == null || glowBaseNow == null || n.mw.Length != pristine.Length) { Array.Copy(pristine, o, pristine.Length); break; }
                    for (int i = 0; i < o.Length; i++)
                    {
                        Vector3 q = glowBaseNow[n.mi[3 * i]] * n.mw[i].x + glowBaseNow[n.mi[3 * i + 1]] * n.mw[i].y + glowBaseNow[n.mi[3 * i + 2]] * n.mw[i].z;
                        o[i] = new Vector3(q.x, q.y, pristine[i].z);
                    }
                    break;
                case Kind.EyeWhite:
                    {
                        // kedip bergambar + peta kelopak bawah: putih mata tetap dijepit ke garis kelopak (cabang di bawah)
                        if (map.fxBlink && !(Frames && lids[n.group] != null)) { for (int i = 0; i < o.Length; i++) { o[i] = pristine[i]; if (!Frames) o[i].y = CloseY(n.group, pristine[i].x, pristine[i].y); } break; }
                        float worst = 0f;
                        for (int i = 0; i < o.Length; i++)
                        {
                            o[i] = pristine[i]; float yl;
                            if (n.gap != null && LidY(n.group, pristine[i].x, out yl))
                            {
                                float lim = yl - n.gap[i];
                                if (pristine[i].y < lim) { worst = Mathf.Max(worst, lim - pristine[i].y); if (lidClamp) o[i].y = lim; }
                                if (map.lidStick > 0f && n.stick != null)
                                {
                                    // tepi bawah putih mata tetap menempel pada garis kelopak bawah (tak muncul celah kulit)
                                    float reach = lidReach, k = 1f - Ss(n.stick[i], 0.5f * reach, reach), top = yl + n.stick[i];
                                    if (k > 0f && o[i].y > top) o[i].y = Mathf.Lerp(o[i].y, top, k);
                                }
                            }
                        }
                        lidViolation[n.group] = worst;
                        break;
                    }
            }
            if (map.closeHide && (n.kind == Kind.Iris || n.kind == Kind.EyeWhite || n.kind == Kind.EyeLash) && n.group >= 0 && n.group < 2 && ClosedReveal(n.group) >= 0.999f)
                for (int i = 1; i < o.Length; i++) o[i] = o[0];
            if (n.kind == Kind.Mouth || n.kind == Kind.MouthCavity || n.kind == Kind.MouthLower || n.kind == Kind.MouthUpper || n.kind == Kind.Teeth) ApplyMouthForm(o);
            return o;
        }

        Arm ArmOf(Node n) { foreach (var a in arms) if (Array.IndexOf(a.parts, n) >= 0) return a; return null; }

        void ModArm(Node n, Vector3[] pr, Vector3[] o)
        {
            var a = ArmOf(n);
            if (a == null || a.cx == null) { Array.Copy(pr, o, pr.Length); return; }
            if (a.joint)
            {
                Vector3[] w; if (!a.jw.TryGetValue(n, out w) || w.Length != pr.Length) { Array.Copy(pr, o, pr.Length); return; }
                for (int i = 0; i < pr.Length; i++)
                {
                    Vector2 v = n.rest[i], p = Rot(v, a.W, a.thW * w[i].z);
                    p = Rot(Rot(p, a.E, a.thE * w[i].y), a.S, a.thS * w[i].x);
                    o[i] = new Vector3(pr[i].x + (p.x - v.x), pr[i].y + (p.y - v.y), pr[i].z);
                }
                ApplySeamPin(a, n, pr, o);
                return;
            }
            for (int i = 0; i < pr.Length; i++)
            {
                var v = n.rest[i];
                float s = Mathf.Max(0f, a.yTop - v.y);
                float f = s / a.ds; int j = Mathf.Min(a.n - 1, (int)f); float u = Mathf.Min(1f, f - j);
                float ph = Mathf.Lerp(a.phi[j], a.phi[j + 1], u);
                float px = Mathf.Lerp(a.cx[j], a.cx[j + 1], u), py = Mathf.Lerp(a.cy[j], a.cy[j + 1], u);
                if (f > a.n) { float ex = s - a.n * a.ds; px += a.sigma * Mathf.Sin(a.phi[a.n]) * ex; py -= Mathf.Cos(a.phi[a.n]) * ex; }
                float tt = (v.x - a.x0) * a.sigma;
                float nx = a.sigma * Mathf.Cos(ph), ny = Mathf.Sin(ph);
                float bx = px + tt * nx, by = py + tt * ny;
                o[i] = new Vector3(pr[i].x + (bx - v.x), pr[i].y + (by - v.y), pr[i].z);
            }
            ApplySeamPin(a, n, pr, o);
        }

        // tepi dalam lengan atas kembali ke posisi badan (pr = hasil deformasi model, yang juga diikuti badan)
        void ApplySeamPin(Arm a, Node n, Vector3[] pr, Vector3[] o)
        {
            float[] w; if (!seamPin || a.pin == null || !a.pin.TryGetValue(n, out w) || w.Length != pr.Length) return;
            for (int i = 0; i < pr.Length; i++) if (w[i] > 0f) o[i] = Vector3.Lerp(o[i], pr[i], w[i]);
        }

        void ModRibbon(Node n, Vector3[] pr, Vector3[] o)
        {
            Rib rb = null; foreach (var r in ribs) if (r.n == n) { rb = r; break; }
            if (rb == null) { Array.Copy(pr, o, pr.Length); return; }
            float ds = (rb.len + 0.1f) / 120f;
            for (int i = 0; i < pr.Length; i++)
            {
                var v = n.rest[i];
                float s = Mathf.Max(0f, rb.yTop - v.y);
                float f = s / ds; int j = Mathf.Min(119, (int)f); float u = Mathf.Min(1f, f - j);
                float ph = Mathf.Lerp(rb.phi[j], rb.phi[j + 1], u);
                float px = Mathf.Lerp(rb.cx[j], rb.cx[j + 1], u), py = Mathf.Lerp(rb.cy[j], rb.cy[j + 1], u);
                float tt = v.x - rb.x0;
                float bx = px + tt * Mathf.Cos(ph), by = py + tt * Mathf.Sin(ph);
                o[i] = new Vector3(pr[i].x + (bx - v.x), pr[i].y + (by - v.y), pr[i].z);
            }
        }

        void ModHair(Node n, Vector3[] pr, Vector3[] o)
        {
            Vector4 b; if (!hairBounds.TryGetValue(n.idx, out b)) { Array.Copy(pr, o, pr.Length); return; }
            float live = inp.animate ? hairStrength : 0f, width = Mathf.Max(0.01f, b.y - b.x);
            for (int i = 0; i < pr.Length; i++)
            {
                var v = n.rest[i];
                float s = Mathf.Clamp01((n.up ? (v.y - b.w) : (b.z - v.y)) / n.w);   // 0 = akar, 1 = ujung (akar di atas; atau di bawah untuk 'up')
                float W = Mathf.Pow(s, 1.7f);
                float xn = (v.x - b.x) / width;
                float wind = 0.55f * Mathf.Sin(6.2831853f * t / 4.7f + 2.0f * xn) + 0.30f * Mathf.Sin(6.2831853f * t / 2.6f + 4.0f * xn + 1f) + 0.20f * Mathf.Sin(6.2831853f * t / 7.9f);
                float dx = (0.0075f * wind * live + hairAmpX * live) * W;
                float dy = (-Mathf.Abs(dx) * 0.22f + hairAmpY * live * 0.7f) * W;
                o[i] = new Vector3(pr[i].x + dx, pr[i].y + dy, pr[i].z);
            }
        }

        void ModDangle(Node n, Vector3[] pr, Vector3[] o)
        {
            Dng g = null; foreach (var d in dangles) if (d.n == n) { g = d; break; }
            if (g == null) { Array.Copy(pr, o, pr.Length); return; }
            // titik gantung mengikuti kepala: ambil dari vertex 'pristine' (posisi sekarang) pada titik yang sama dengan rest
            Vector3 pr0 = Vector3.zero; float best = 1e9f; int bi = 0;
            for (int i = 0; i < n.rest.Length; i++) { float dd = (n.rest[i].x - g.px) * (n.rest[i].x - g.px) + (n.rest[i].y - g.py) * (n.rest[i].y - g.py); if (dd < best) { best = dd; bi = i; } }
            pr0 = pristine_pivot(pr, n, g, bi);
            float span = Mathf.Max(1e-4f, g.py - g.bot);
            for (int i = 0; i < pr.Length; i++)
            {
                float sdown = Mathf.Clamp01((g.py - n.rest[i].y) / span);       // 0 di titik gantung, 1 di ujung bawah
                float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(sdown * 2.5f)) * (0.55f + 0.45f * sdown);
                float wt = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((sdown - 0.25f) / 0.75f));          // bobot ujung bawah
                float a = g.th * w + (g.th2 - g.th) * 1.5f * wt * dangleSwing; float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                float dx = pr[i].x - pr0.x, dy = pr[i].y - pr0.y;
                o[i] = new Vector3(pr0.x + dx * ca - dy * sa, pr0.y + dx * sa + dy * ca, pr[i].z);
            }
        }

        static Vector3 pristine_pivot(Vector3[] pr, Node n, Dng g, int nearest)
        {
            // pivot = vertex terdekat dari titik gantung, digeser sebesar selisih (pivot - vertex) di rest
            return pr[nearest] + new Vector3(g.px - n.rest[nearest].x, g.py - n.rest[nearest].y, 0f);
        }

        /// <summary>Garis bibir (gambar mulut tertutup) biasanya lebih panjang dari rongga mulut terbuka: saat menganga ujungnya menjulur di kiri-kanan.
        /// Bagian yang melewati sudut rongga dirapatkan ke sudut itu seiring mulut terbuka.</summary>
        float LineFit => Mathf.Max(map.mouthLineFit, Mathf.Clamp01(inp.mouthNarrow * map.mouthNarrowGain));     // mulut "O" (terkejut): ujung garis bibir yang melengkung senyum ikut dirapatkan di semua karakter
        void FitLipLine(Vector3[] src, Vector3[] o, float open)
        {
            float k = LineFit * Ss(open, 0.12f, 0.55f); if (k <= 0f) return;
            float sxl = 0.62f + 0.38f * Mathf.Min(1f, open), cx = cavCxRest - refCrest.x;
            float L = cx + (cavMinX - refCrest.x - cx) * sxl, R = cx + (cavMaxX - refCrest.x - cx) * sxl;
            for (int i = 0; i < o.Length; i++)
            {
                Vector2 d = (Vector2)src[i] - refCcur;
                float qx = (refCos * d.x + refSin * d.y) / refK, qy = (-refSin * d.x + refCos * d.y) / refK;
                if (qx > R) qx = R + (qx - R) * (1f - k); else if (qx < L) qx = L + (qx - L) * (1f - k); else continue;
                o[i] = new Vector3(refCcur.x + refK * (refCos * qx - refSin * qy), refCcur.y + refK * (refSin * qx + refCos * qy), src[i].z);
            }
        }

        void ModMouth(Vector3[] pr, Vector3[] o)
        {
            float me = map.mouthExtra >= 0f ? map.mouthExtra : mouthExtra;
            float S = 1f + me * Mathf.Clamp01(inp.mouth), Wd = 1f + 0.10f * me * Mathf.Clamp01(inp.mouth);
            for (int i = 0; i < pr.Length; i++)
                o[i] = new Vector3(mouthCx + (pr[i].x - mouthCx) * Wd, mouthTopY - (mouthTopY - pr[i].y) * S, pr[i].z);
        }

        void ModOrnament(Node n, Vector3[] pr, Vector3[] o)
        {
            if (ornT == null || ornT.Length != pr.Length) { Array.Copy(pr, o, pr.Length); return; }
            Vector2 piv = (Vector2)pr[ornPivI] + (ornPivRest - (Vector2)n.rest[ornPivI]);
            Vector2 root = (Vector2)pr[ornRootI] + (ornRootRest - (Vector2)n.rest[ornRootI]);
            float live = inp.animate ? dangleSwing : 0f;
            float tail = ornDng.th, tip = ornDng.th2 - ornDng.th, span = Mathf.Max(1e-4f, ornPivRest.y - ornDng.bot);
            for (int i = 0; i < pr.Length; i++)
            {
                Vector2 q = pr[i];
                if (ornT[i] > 0f)
                {
                    float down = Mathf.Clamp01((ornPivRest.y - n.rest[i].y) / span);
                    float a = (tail * 0.55f + tip * 1.2f * down) * ornT[i];                  // pita/taring menggantung: pendulum lembut
                    float ca = Mathf.Cos(a), sa = Mathf.Sin(a); Vector2 d = q - piv;
                    q = piv + new Vector2(d.x * ca - d.y * sa, d.x * sa + d.y * ca);
                }
                if (ornF[i] > 0f)
                {
                    float sway = (0.9f * Mathf.Sin(6.2831853f * t / 3.6f + ornPh[i]) + 0.4f * Mathf.Sin(6.2831853f * t / 2.1f + 1.7f * ornPh[i])) * Deg * live;
                    float a = (sway + tail * 0.18f) * ornF[i];                                // bulu: goyang halus + ikut ayunan kepala
                    float ca = Mathf.Cos(a), sa = Mathf.Sin(a); Vector2 d = q - root;
                    q = root + new Vector2(d.x * ca - d.y * sa, d.x * sa + d.y * ca);
                }
                o[i] = new Vector3(q.x, q.y, pr[i].z);
            }
        }

        // ------------------------------------------------------------------ ekspresi: bentuk sudut mulut & kemiringan alis
        const float MouthMax = 2.0f;
        float MouthAmt => Mathf.Clamp(inp.mouth, 0f, MouthMax);     // boleh >1 hanya bila mouthWide dipakai
        float refHalfW, fbHalfW; readonly float[] browSide = { 1f, -1f }; readonly int[] browOuter = { 0, 0 };
        void InitFormBrow()
        {
            if (refIdx >= 0 && refRest != null) refHalfW = 0.5f * ((Vector2)refRest[refR] - (Vector2)refRest[refL]).magnitude;
            float mn = 1e9f, mx = -1e9f;
            foreach (var m in mouth) foreach (var v in m.rest) { mn = Mathf.Min(mn, v.x); mx = Mathf.Max(mx, v.x); }
            fbHalfW = mx > mn ? 0.5f * (mx - mn) : 0f;
            Vector2[] bc = new Vector2[2]; bool[] has = new bool[2];
            foreach (var n in nodes.Values) if (n.kind == Kind.Brow) { bc[n.group] = Centroid(n.rest); has[n.group] = true; }
            if (has[0] && has[1])
                for (int b = 0; b < 2; b++) browSide[b] = (0.5f * (bc[0].x + bc[1].x)) >= bc[b].x ? 1f : -1f;   // +1 = ujung dalam ada di +x
            // poros putar = ujung LUAR alis (sering terpotong kerudung/rambut): ujung itu tetap di tempat, hanya ujung dalam yang naik/turun
            foreach (var n in nodes.Values) if (n.kind == Kind.Brow)
            {
                int bi = 0; float best = 1e9f;
                for (int i = 0; i < n.rest.Length; i++) { float sx = n.rest[i].x * browSide[n.group]; if (sx < best) { best = sx; bi = i; } }
                browOuter[n.group] = bi;
            }
            if (map.browCrease != null && has[0] && has[1])
            {
                var rl = new List<CubismRenderer>(); var gl = new List<int>();
                foreach (var id in map.browCrease)
                {
                    var cd = Array.Find(model.Drawables, x => x.Id == id); if (cd == null) continue;
                    var vp = cd.VertexPositions; float cx = 0f; for (int i = 0; i < vp.Length; i++) cx += vp[i].x; cx /= Mathf.Max(1, vp.Length);
                    rl.Add(cd.GetComponent<CubismRenderer>()); gl.Add(Mathf.Abs(cx - bc[0].x) <= Mathf.Abs(cx - bc[1].x) ? 0 : 1);
                }
                creaseRenderers = rl.ToArray(); creaseGroup = gl.ToArray();
            }
        }

        /// <summary>Senyum/cemberut: geser vertex mulut menurut posisi horizontal di bingkai lokal mulut (sudut naik/turun, tengah sedikit berlawanan).</summary>
        void ApplyMouthForm(Vector3[] o)
        {
            float f = Mathf.Clamp(inp.mouthForm, -1f, 1.6f), nar = 0.30f * Mathf.Clamp01(inp.mouthNarrow * map.mouthNarrowGain) * Ss(MouthAmt, 0.2f, 0.8f);   // "O": sempit hanya saat menganga
            if (Mathf.Abs(f) < 1e-3f && nar < 1e-4f) return;
            if (refOk)
            {
                float hw = mHalfW > 1e-5f ? mHalfW : refHalfW; if (hw <= 1e-5f) return;
                float amp = hw * mouthFormK * f * (f < 0f ? 2.3f : 0.75f), widen = 1f + 0.03f * Mathf.Max(0f, f);      // gambar mulut dasar sudah tersenyum -> cemberut perlu lebih kuat
                for (int i = 0; i < o.Length; i++)
                {
                    Vector2 d = (Vector2)o[i] - refCcur;
                    float qx = (refCos * d.x + refSin * d.y) / refK, qy = (-refSin * d.x + refCos * d.y) / refK;
                    float u = Mathf.Clamp(qx / hw, -1f, 1f), wv = 1f - Ss(Mathf.Abs(qy) / hw, 0.45f, 1.5f);   // jauh di atas/bawah mulut (dagu) hampir tidak ikut
                    qy += amp * (u * u - 0.28f) * wv; qx *= (1f + (widen - 1f) * wv) * (1f - nar * wv);
                    o[i] = new Vector3(refCcur.x + refK * (refCos * qx - refSin * qy), refCcur.y + refK * (refSin * qx + refCos * qy), o[i].z);
                }
            }
            else if (mouthFormFallback && fbHalfW > 1e-5f)     // mati bawaan: garis bibir tipis Used8/Ethrakidz menyilang keluar di sudut (TERUJI)
            {
                float amp = fbHalfW * mouthFormK * f * (f < 0f ? 2.3f : 1f);
                for (int i = 0; i < o.Length; i++)
                {
                    float u = Mathf.Clamp((o[i].x - mouthCx) / fbHalfW, -1.2f, 1.2f);
                    o[i].y += amp * (u * u - 0.28f); o[i].x = mouthCx + (o[i].x - mouthCx) * (1f + 0.05f * f);
                }
            }
        }

        void ModBrow(Node n, Vector3[] pr, Vector3[] o)
        {
            float bg = BrowGain;
            float k = Mathf.Clamp(n.group == 0 ? inp.browAngL : inp.browAngR, -1.3f, 1.3f) * bg;
            float lraw = Mathf.Clamp(n.group == 0 ? inp.browYL : inp.browYR, -1.2f, 1.2f);
            float lift = lraw * browLift * (lraw > 0f ? BrowUpGain : BrowDownGain);
            if (Mathf.Abs(k) < 1e-3f && Mathf.Abs(lift) < 1e-6f) { Array.Copy(pr, o, pr.Length); return; }
            float a = k * browMaxDeg * Deg * browSide[n.group], ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            Vector2 cen = Centroid(pr), c = browOuter[n.group] < pr.Length ? Vector2.Lerp((Vector2)pr[browOuter[n.group]], cen, 0.15f) : cen;
            const float pinch = 0f;
            for (int i = 0; i < pr.Length; i++)
            {
                float dx = pr[i].x - c.x, dy = pr[i].y - c.y;
                o[i] = new Vector3(c.x + dx * ca - dy * sa + pinch, c.y + dx * sa + dy * ca + lift, pr[i].z);
            }
        }

        void ModNeck(Node n, Vector3[] pr, Vector3[] o)
        {
            if (!neckLock || n.gap == null || n.gap.Length != pr.Length) { Array.Copy(pr, o, pr.Length); return; }
            for (int i = 0; i < pr.Length; i++)
            {
                var faceDelta = pr[i] - n.rest[i];
                var d = Vector3.Lerp(tailDelta, faceDelta, n.gap[i]);
                o[i] = new Vector3(n.rest[i].x + d.x, n.rest[i].y + d.y, pr[i].z);
            }
        }
    }
}
