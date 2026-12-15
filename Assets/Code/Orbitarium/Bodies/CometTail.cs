using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Koma + dua ekor komet (ion dan debu) yang aktivitasnya mengikuti jarak ASLI ke Matahari.
    ///
    /// Fisika (disederhanakan, lihat SKALA.md bagian komet):
    /// • Komet TIDAK terbakar. Panas Matahari membuat es di inti menyublim (padat → gas) dan melepas debu.
    ///   Sublimasi es air efektif di dalam ±3 SA; es CO/CO₂ bisa memicu koma tipis mulai ±6 SA.
    /// • Ekor ion (gas terionisasi) didorong angin surya → lurus menjauhi Matahari (miring beberapa derajat
    ///   karena gerak komet / aberasi), kebiruan.
    /// • Ekor debu didorong tekanan radiasi yang lemah → melengkung, tertinggal di belakang arah gerak, kekuningan.
    /// • Jauh dari Matahari (> ±6 SA) tidak ada koma/ekor: yang tersisa hanya inti es-debu yang gelap.
    ///
    /// Kedua ekor adalah volume 3D (dihitung di shader), jadi bentuknya utuh dari semua arah.
    /// Optimasi: 1 kotak pembungkus kecil untuk kedua ekor (posisi dihitung di vertex shader) + 1 quad koma;
    /// per frame hanya MaterialPropertyBlock. Renderer dimatikan saat komet tidak aktif.
    /// </summary>
    [DefaultExecutionOrder(115)]   // setelah kamera orbit (100) dan mode AR (110): ukuran minimum di layar memakai posisi kamera frame ini
    public class CometTail : MonoBehaviour
    {
        private static readonly int AxisId = Shader.PropertyToID("_TailAxis");
        private static readonly int BendId = Shader.PropertyToID("_TailBend");
        private static readonly int ShapeId = Shader.PropertyToID("_TailShape");
        private static readonly int ColorHeadId = Shader.PropertyToID("_ColorHead");
        private static readonly int ColorTipId = Shader.PropertyToID("_ColorTip");
        private static readonly int ComaId = Shader.PropertyToID("_Coma");
        private static readonly int ComaColorId = Shader.PropertyToID("_ComaColor");

        [SerializeField] private PlanetBody body;
        [SerializeField] private Transform sun;
        [SerializeField] private MeshRenderer ionTail;
        [SerializeField] private MeshRenderer dustTail;
        [SerializeField] private MeshRenderer coma;

        [Header("Aktivitas (jarak ASLI ke Matahari, SA)")]
        [Tooltip("Koma mulai muncul (es CO/CO₂). Halley 1985: koma terdeteksi ±6 SA.")]
        [SerializeField] private float comaStartAU = 6f;
        [Tooltip("Koma penuh (sublimasi es air).")]
        [SerializeField] private float comaFullAU = 2f;
        [Tooltip("Ekor mulai tampak.")]
        [SerializeField] private float tailStartAU = 3f;
        [SerializeField] private float tailFullAU = 1.2f;

        [Header("Ukuran ekor saat perihelion (SA, nyata)")]
        [Tooltip("Halley 1910/1986: ekor ion ±0,2–0,3 SA (30–45 juta km).")]
        [SerializeField] private float ionLengthAU = 0.25f;
        [SerializeField] private float dustLengthAU = 0.19f;
        [Tooltip("Lebar ekor ion di pangkal & ujung (SA).")]
        [SerializeField] private Vector2 ionWidthAU = new Vector2(0.004f, 0.022f);
        [SerializeField] private Vector2 dustWidthAU = new Vector2(0.006f, 0.042f);
        [Tooltip("Kelengkungan ekor debu (fraksi panjang yang tertinggal di belakang arah gerak).")]
        [SerializeField, Range(0f, 1f)] private float dustCurvature = 0.45f;
        [Tooltip("Kemiringan ekor ion dari arah anti-Matahari (aberasi, v_komet / v_angin surya ±0,1).")]
        [SerializeField, Range(0f, 0.3f)] private float ionAberration = 0.08f;
        [Tooltip("Radius koma tampak (unit) saat aktivitas penuh.")]
        [SerializeField] private float comaRadius = 0.45f;

        [Header("Agar terlihat (tampilan, bukan fisika)")]
        [Tooltip("Panjang minimum ekor di layar (piksel 1080p) saat aktif penuh, supaya tetap terlihat dari jauh.")]
        [SerializeField] private float minTailPixels = 120f;
        [Tooltip("Lebar minimum ekor di layar (piksel 1080p).")]
        [SerializeField] private float minWidthPixels = 4f;
        [SerializeField] private float minComaPixels = 10f;
        [SerializeField] private float brightness = 1.6f;

        [Header("Warna")]
        [SerializeField, ColorUsage(false, true)] private Color ionHead = new Color(0.55f, 0.80f, 1.6f, 1f);
        [SerializeField, ColorUsage(false, true)] private Color ionTip = new Color(0.20f, 0.45f, 1.2f, 1f);
        [SerializeField, ColorUsage(false, true)] private Color dustHead = new Color(1.6f, 1.38f, 1.0f, 1f);
        [SerializeField, ColorUsage(false, true)] private Color dustTip = new Color(1.1f, 0.78f, 0.42f, 1f);
        [SerializeField, ColorUsage(false, true)] private Color comaColor = new Color(0.75f, 1.15f, 1.0f, 1f);

        private MaterialPropertyBlock block;
        private Camera cam;
        private Mesh box;

        /// <summary>Jarak asli ke Matahari (SA) pada frame terakhir.</summary>
        public double DistanceAU { get; private set; }
        /// <summary>0..1 kekuatan koma.</summary>
        public float ComaActivity { get; private set; }
        /// <summary>0..1 kekuatan ekor.</summary>
        public float TailActivity { get; private set; }
        /// <summary>Panjang ekor ion (unit dunia, tanpa penambahan minimum piksel).</summary>
        public float IonLength { get; private set; }
        public float DustLength { get; private set; }
        public Vector3 IonDirection { get; private set; }
        public Vector3 AntiSunDirection { get; private set; }
        public Vector3 VelocityDirection { get; private set; }
        /// <summary>Titik ujung ekor debu (unit dunia) — dipakai uji kelengkungan.</summary>
        public Vector3 DustTipWorld { get; private set; }
        public bool IsVisible => ionTail != null && ionTail.enabled || coma != null && coma.enabled;
        /// <summary>Radius bingkai kamera saat difokus (inti kecil; ekor panjang).</summary>
        public float FramingRadius => Mathf.Max(body != null ? body.FocusRadius : 0.05f, IonLength * 0.5f, ComaActivity > 0f ? comaRadius * 3f : 0f);

        public void Configure(PlanetBody comet, Transform sunTransform, MeshRenderer ion, MeshRenderer dust, MeshRenderer comaRenderer)
        {
            body = comet; sun = sunTransform; ionTail = ion; dustTail = dust; coma = comaRenderer;
            foreach (var r in new[] { ionTail, dustTail, coma })
            {
                if (r == null) continue;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            }
            if (ionTail != null) ionTail.GetComponent<MeshFilter>().sharedMesh = null;   // dibuat saat runtime
            if (dustTail != null) dustTail.GetComponent<MeshFilter>().sharedMesh = null;
        }

        private void Start()
        {
            box = BuildBox();
            if (ionTail != null) ionTail.GetComponent<MeshFilter>().sharedMesh = box;
            if (dustTail != null) dustTail.GetComponent<MeshFilter>().sharedMesh = box;
            UpdateTail();
        }

        private void OnDestroy()
        {
            if (box == null) return;
            if (Application.isPlaying) Destroy(box); else DestroyImmediate(box);
        }

        private void LateUpdate() => UpdateTail();

        /// <summary>
        /// Selubung satuan (0..1) pembungkus ekor, terdiri dari beberapa ruas; vertex shader menaruhnya di sepanjang ekor dan
        /// merapatkannya ke bentuk kabut, supaya GPU tidak menghitung piksel kosong. Selalu cembung: tiap piksel tergambar sekali.
        /// </summary>
        private static Mesh BuildBox()
        {
            var rings = new[] { 0f, 0.03f, 0.1f, 0.25f, 0.5f, 0.75f, 1f };
            var verts = new Vector3[rings.Length * 4];
            for (int i = 0; i < verts.Length; i++) verts[i] = new Vector3(rings[i / 4], (i >> 1) & 1, i & 1);
            var tris = new System.Collections.Generic.List<int>();
            void Quad(int a, int b, int c, int d) => tris.AddRange(new[] { a, b, c, b, d, c });
            for (int i = 0; i < verts.Length - 4; i += 4)
            {
                Quad(i, i + 2, i + 4, i + 6);       // z = 0
                Quad(i + 1, i + 5, i + 3, i + 7);   // z = 1
                Quad(i, i + 4, i + 1, i + 5);       // y = 0
                Quad(i + 2, i + 3, i + 6, i + 7);   // y = 1
            }
            int last = verts.Length - 4;
            Quad(0, 1, 2, 3);                              // pangkal
            Quad(last, last + 2, last + 1, last + 3);      // ujung
            return new Mesh { name = "CometTailBox", hideFlags = HideFlags.DontSave, vertices = verts, triangles = tris.ToArray() };
        }

        private static float Smooth(float from, float to, float x)
        {
            float t = Mathf.Clamp01((x - from) / (to - from));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Aktivitas koma & ekor dari jarak asli r (SA). Statis agar bisa diuji tanpa scene.</summary>
        public static void Activity(double rAU, double perihelionAU, float comaStart, float comaFull, float tailStart, float tailFull,
            out float comaAct, out float tailAct, out float sizeFactor)
        {
            float r = (float)rAU;
            comaAct = Smooth(comaStart, comaFull, r);
            tailAct = Smooth(tailStart, tailFull, r);
            // Laju sublimasi ∝ r⁻²; panjang ekor dibuat ∝ (q/r)^0,5 (pertumbuhan lebih lambat dari laju gas).
            sizeFactor = Mathf.Clamp01(Mathf.Sqrt((float)(perihelionAU / System.Math.Max(rAU, 1e-3))));
        }

        public void UpdateTail()
        {
            if (body == null || body.Data == null || body.Clock == null) return;
            var data = body.Data;
            var clock = body.Clock;
            var s = clock.Settings;
            double days = clock.DaysSinceJ2000;
            double q = data.semiMajorAxisAU * (1.0 - data.eccentricity);
            DistanceAU = KeplerOrbit.TrueDistanceAU(data, days);
            Activity(DistanceAU, q, comaStartAU, comaFullAU, tailStartAU, tailFullAU, out float comaAct, out float tailAct, out float size);
            ComaActivity = comaAct; TailActivity = tailAct;

            Vector3 pos = transform.position;
            Vector3 sunPos = sun != null ? sun.position : Vector3.zero;
            Vector3 anti = (pos - sunPos).normalized;
            Vector3 vel = KeplerOrbit.PositionAt(data, s, days + 0.5) - KeplerOrbit.PositionAt(data, s, days - 0.5);
            if (transform.parent != null) vel = transform.parent.TransformDirection(vel);
            Vector3 velDir = vel.sqrMagnitude > 1e-12f ? vel.normalized : Vector3.Cross(anti, Vector3.up).normalized;
            AntiSunDirection = anti; VelocityDirection = velDir;

            // Panjang nyata (SA) → unit tampil memakai rumus skala jarak: ujung ekor (radial) jatuh di D(r + L).
            float r = (float)DistanceAU;
            float ionAU = ionLengthAU * tailAct * size;
            float dustAU = dustLengthAU * tailAct * size;
            float dR = s.DisplayDistanceSmooth(r);
            IonLength = s.DisplayDistanceSmooth(r + ionAU) - dR;
            DustLength = s.DisplayDistanceSmooth(r + dustAU) - dR;
            float unitsPerAU = r > 1e-3f ? Mathf.Max(1f, (s.DisplayDistanceSmooth(r + 0.01f) - dR) / 0.01f) : s.innerUnitsPerAU;

            // Arah ekor ion: anti-Matahari, sedikit tertinggal dari arah gerak (aberasi).
            Vector3 ionDir = (anti - velDir * ionAberration).normalized;
            IonDirection = ionDir;
            // Ekor debu tertinggal: komponen kecepatan yang tegak lurus arah anti-Matahari.
            Vector3 lag = Vector3.ProjectOnPlane(-velDir, anti);
            lag = lag.sqrMagnitude > 1e-8f ? lag.normalized : Vector3.zero;
            DustTipWorld = pos + DustLength * (anti + lag * dustCurvature);

            bool tailOn = tailAct > 0.002f;
            bool comaOn = comaAct > 0.002f;
            SetEnabled(ionTail, tailOn); SetEnabled(dustTail, tailOn); SetEnabled(coma, comaOn);
            if (!tailOn && !comaOn) return;

            // Panjang minimum di layar (tampilan): ekor tetap terlihat saat kamera jauh. Arah tidak berubah.
            if (cam == null) cam = Camera.main;
            float pixelWorld = 0f;
            if (cam != null)
            {
                float dist = Vector3.Distance(cam.transform.position, pos);
                pixelWorld = 2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / 1080f;
            }
            float minLen = minTailPixels * pixelWorld * tailAct;
            float ionLen = Mathf.Max(IonLength, minLen);
            float dustLen = Mathf.Max(DustLength, minLen * 0.6f);
            float stretch = IonLength > 1e-4f ? ionLen / IonLength : 1f;   // lebar ikut diperbesar bila panjang diperbesar

            block ??= new MaterialPropertyBlock();
            float intensity = brightness * Mathf.Lerp(0.35f, 1f, size * size);
            if (tailOn)
            {
                if (box != null)
                {
                    // Kotak dihitung di GPU → batas manual (mesh dipakai kedua ekor; cukup untuk yang terpanjang).
                    float ext = Mathf.Max(ionLen, dustLen) * 1.6f + dustWidthAU.y * unitsPerAU * 4f * Mathf.Min(stretch, 4f) + 1f;
                    box.bounds = new Bounds(Vector3.zero, Vector3.one * ext * 2f);
                }
                Push(ionTail, ionDir, ionLen, Vector3.zero, 0f,
                    new Vector4(ionWidthAU.x * unitsPerAU * Mathf.Min(stretch, 4f), ionWidthAU.y * unitsPerAU * Mathf.Min(stretch, 4f), minWidthPixels, intensity * tailAct),
                    ionHead, ionTip, 0f);
                Push(dustTail, anti, dustLen, lag, dustCurvature,
                    new Vector4(dustWidthAU.x * unitsPerAU * Mathf.Min(stretch, 4f), dustWidthAU.y * unitsPerAU * Mathf.Min(stretch, 4f), minWidthPixels * 1.6f, intensity * tailAct * 1.35f),
                    dustHead, dustTip, 1f);
            }
            if (comaOn)
            {
                block.Clear();
                block.SetVector(ComaId, new Vector4(comaRadius * Mathf.Lerp(0.4f, 1f, size), minComaPixels, intensity * comaAct, 0f));
                block.SetColor(ComaColorId, comaColor);
                coma.SetPropertyBlock(block);
            }
        }

        private void Push(MeshRenderer r, Vector3 axis, float length, Vector3 bend, float bendAmount, Vector4 shape, Color head, Color tip, float kind)
        {
            if (r == null) return;
            block.Clear();
            block.SetVector(AxisId, new Vector4(axis.x, axis.y, axis.z, length));
            block.SetVector(BendId, new Vector4(bend.x, bend.y, bend.z, bendAmount));
            block.SetVector(ShapeId, shape);
            block.SetColor(ColorHeadId, new Color(head.r, head.g, head.b, kind));
            block.SetColor(ColorTipId, tip);
            r.SetPropertyBlock(block);
        }

        private static void SetEnabled(Renderer r, bool on)
        {
            if (r != null && r.enabled != on) r.enabled = on;
        }
    }
}
