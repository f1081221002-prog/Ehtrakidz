using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ethrakidz.Live2D
{
    /// <summary>
    /// Panel uji ekspresi di Game view (scene "Live2D Source alter 2").
    ///  - Karakter yang TAMPIL saat Play diatur dari Editor, seperti scene asli:
    ///      centang aktif GameObject CHARACTER_* di Inspector, ATAU ikon mata di Hierarchy (karakter yang disembunyikan ikon mata ikut tidak tampil saat Play).
    ///    Karakter yang tidak tampil tidak dirender sama sekali -> makin sedikit yang tampil, makin ringan.
    ///  - Semua karakter yang tampil memakai gaya gerak PoseKePose (pose ditahan, transisi halus) + sistem emosi.
    ///  - Panel dua tab: "Emosi" (9 emosi, demo dialog, ulangi aksen) dan "Mulut" (Bicara / Diam).
    /// Perubahan hanya saat Play; isi scene tidak diubah.
    /// Contoh pemakaian di sistem dialog (tanpa komponen ini):
    ///   var a = karakter.GetComponent&lt;Live2DAnimator&gt;();
    ///   a.motionStyle = Live2DAnimator.MotionStyle.PoseKePose;
    ///   a.SetEmotion("marah"); a.StartTalking();   // ... a.StopTalking();
    /// </summary>
    [DefaultExecutionOrder(-500)]          // jalan sebelum Awake karakter -> karakter yang disembunyikan tidak sempat membuat panggung
    [AddComponentMenu("Ethrakidz/Live2D/Expression Tester")]
    public class Live2DExpressionTester : MonoBehaviour
    {
        [Tooltip("Ikon mata Hierarchy menentukan karakter yang tampil saat Play: mata terbuka = tampil, mata tertutup = tidak (centang aktif diabaikan).")]
        public bool followHierarchyEye = true;
        [Tooltip("Mode lama: hanya satu karakter (startCharacter) yang tampil, yang lain dimatikan saat Play.")]
        public bool soloCharacter = false;
        [Tooltip("Dipakai bila soloCharacter aktif: nama (sebagian) karakter, mis. \"MCF3\".")]
        public string startCharacter = "";
        [Tooltip("Pakai gaya gerak pose-ke-pose (seperti video referensi). Matikan untuk membandingkan dengan gaya lama.")]
        public bool poseToPose = true;
        [Tooltip("Tombol emosi/bicara berlaku untuk semua karakter yang tampil. Matikan untuk mengatur satu per satu.")]
        public bool applyToAll = true;
        public Live2DEmotion startEmotion = Live2DEmotion.Biasa;
        public bool talkOnStart = false;

        [Header("Demo dialog")]
        public bool demoOnStart = false;
        [Tooltip("Lama satu baris dialog (detik).")]
        public float demoLineSeconds = 3.6f;
        [Tooltip("Urutan emosi demo.")]
        public Live2DEmotion[] demoSequence =
        {
            Live2DEmotion.Biasa, Live2DEmotion.Senyum, Live2DEmotion.Bingung, Live2DEmotion.Terkejut,
            Live2DEmotion.Bahagia, Live2DEmotion.Tertawa, Live2DEmotion.Sedih, Live2DEmotion.Marah,
        };

        [Header("Panel")]
        public bool showPanel = true;
        [Tooltip("0 = otomatis menurut tinggi layar.")]
        public float guiScale = 0f;
        [Tooltip("Sembunyikan panel lama \"Live2D Debug\" (Live2DDebugPanel pada prefab karakter) saat Play, supaya tidak menumpuk dengan panel ini. Prefab tidak diubah.")]

        static readonly string[] TabNames = { "Emosi", "Mulut" };
        int tab;
        readonly List<Live2DCubismView> views = new List<Live2DCubismView>();
        readonly List<Live2DAnimator> shown = new List<Live2DAnimator>();
        readonly HashSet<Live2DAnimator> prepared = new HashSet<Live2DAnimator>();
        int index;
        bool talking, demo;
        float demoTimer, refreshTimer; int demoIdx;
        Live2DEmotion lastEmotion;
        Vector2 scroll;

        /// <summary>Karakter yang sedang dipilih di panel (atau yang pertama tampil).</summary>
        public Live2DAnimator Current => shown.Count > 0 ? shown[Mathf.Clamp(index, 0, shown.Count - 1)] : null;
        public IReadOnlyList<Live2DAnimator> Shown => shown;

        void Awake()
        {
            views.Clear();
            views.AddRange(FindObjectsByType<Live2DCubismView>(FindObjectsInactive.Include));
            views.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            if (views.Count == 0) { Debug.LogWarning("[Live2D] ExpressionTester: tidak ada Live2DCubismView di scene."); return; }

            if (soloCharacter)
            {
                int f = string.IsNullOrEmpty(startCharacter) ? 0 : views.FindIndex(v => v.name.IndexOf(startCharacter, StringComparison.OrdinalIgnoreCase) >= 0);
                for (int j = 0; j < views.Count; j++) views[j].gameObject.SetActive(j == Mathf.Max(0, f));
            }
#if UNITY_EDITOR
            else if (followHierarchyEye)
            {
                // Ikon mata saja yang menentukan: mata terbuka -> tampil (walau centang aktifnya mati), mata tertutup -> tidak tampil.
                // (Dulu perlu centang aktif DAN mata terbuka sekaligus; kalau satu-satunya karakter aktif matanya tertutup, layar kosong.)
                var vis = UnityEditor.SceneVisibilityManager.instance;
                bool any = false;
                foreach (var v in views) if (!vis.IsHidden(v.gameObject, false)) { any = true; break; }
                if (any) foreach (var v in views) v.gameObject.SetActive(!vis.IsHidden(v.gameObject, false));
                else Debug.LogWarning("[Live2D] ExpressionTester: semua karakter ikon matanya tertutup -> memakai centang aktif apa adanya. Buka ikon mata karakter yang ingin ditampilkan.");
            }
#endif
            lastEmotion = startEmotion;
            Refresh();
            demo = demoOnStart;
        }

        void Start()
        {
            foreach (var a in shown) a.SetEmotion(startEmotion, false);
            SetTalking(talkOnStart);
        }

        /// <summary>Kumpulkan karakter yang tampil; karakter yang baru dimunculkan saat Play ikut disiapkan.</summary>
        void Refresh()
        {
            shown.Clear();
            foreach (var v in views)
            {
                if (v == null || !v.gameObject.activeInHierarchy) continue;
                var a = v.GetComponent<Live2DAnimator>(); if (a == null) continue;
                shown.Add(a);
                if (prepared.Add(a))
                {
                    a.motionStyle = poseToPose ? Live2DAnimator.MotionStyle.PoseKePose : Live2DAnimator.MotionStyle.Klasik;
                    if (Time.frameCount > 1) { a.SetEmotion(lastEmotion, false); if (talking) a.StartTalking(); else a.StopTalking(); }
                }
            }
            if (index >= shown.Count) index = 0;
        }

        IEnumerable<Live2DAnimator> Targets()
        {
            if (applyToAll) { foreach (var a in shown) yield return a; }
            else if (Current != null) yield return Current;
        }

        void SetEmotion(Live2DEmotion e)
        {
            lastEmotion = e;
            foreach (var a in Targets()) a.SetEmotion(e);
        }

        void SetTalking(bool on)
        {
            talking = on;
            foreach (var a in Targets()) { if (on) a.StartTalking(); else a.StopTalking(); }
        }

        void Update()
        {
            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer <= 0f) { refreshTimer = 0.5f; Refresh(); }   // centang aktif diubah saat Play -> ikut

            if (!demo || shown.Count == 0 || demoSequence == null || demoSequence.Length == 0) return;
            demoTimer -= Time.deltaTime;
            if (demoTimer > 0f) return;
            demoTimer = demoLineSeconds;
            var e = demoSequence[demoIdx++ % demoSequence.Length];
            SetEmotion(e);
            // seperti dialog: bicara di sebagian besar baris, kadang hanya bereaksi diam
            SetTalking(e != Live2DEmotion.Terkejut && e != Live2DEmotion.Tertawa);
        }

        void EmotionTab()
        {
            bool d = GUILayout.Toggle(demo, " Demo dialog (ganti emosi otomatis)");
            if (d != demo) { demo = d; demoTimer = 0f; }

            GUILayout.Label("Emosi: <b>" + (applyToAll ? lastEmotion : Current.CurrentEmotion) + "</b>");
            var names = (Live2DEmotion[])Enum.GetValues(typeof(Live2DEmotion));
            for (int i = 0; i < names.Length; i += 2)
            {
                GUILayout.BeginHorizontal();
                for (int k = i; k < Mathf.Min(i + 2, names.Length); k++)
                    if (GUILayout.Button(names[k].ToString())) { demo = false; SetEmotion(names[k]); }
                GUILayout.EndHorizontal();
            }
            if (GUILayout.Button("Ulangi aksen"))
                foreach (var a in Targets()) { var pr = a.GetPreset(a.CurrentEmotion); a.PlayReaction(pr.reaction, pr.reactionStrength); }
        }

        /// <summary>Tab "Mulut": animasi mulut bicara (prosedural, tanpa audio) atau diam. Emosi yang sedang aktif tetap dipakai.</summary>
        void MouthTab()
        {
            bool now = applyToAll ? talking : Current.IsTalking;
            GUILayout.Label("Mulut: <b>" + (now ? "Bicara" : "Diam") + "</b>   <size=10>(emosi: " + (applyToAll ? lastEmotion : Current.CurrentEmotion) + ")</size>");
            GUILayout.BeginHorizontal();
            var old = GUI.backgroundColor;
            GUI.backgroundColor = now ? new Color(0.55f, 1f, 0.6f) : old;
            if (GUILayout.Button("Bicara", GUILayout.Height(34))) { demo = false; SetTalking(true); }
            GUI.backgroundColor = !now ? new Color(0.55f, 1f, 0.6f) : old;
            if (GUILayout.Button("Diam", GUILayout.Height(34))) { demo = false; SetTalking(false); }
            GUI.backgroundColor = old;
            GUILayout.EndHorizontal();
            GUILayout.Label("<size=10>Bicara = gerak mulut otomatis tanpa audio. Ganti emosi di tab Emosi; status mulut tetap.</size>");
        }

        void OnGUI()
        {
            if (!showPanel) return;
            float s = guiScale > 0f ? guiScale : Mathf.Max(1f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float w = 270f, h = Mathf.Min(Screen.height / s - 20f, 540f);
            GUILayout.BeginArea(new Rect(10, 10, w, h), GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
            GUILayout.BeginVertical(GUILayout.Width(w - 30f));     // isi tidak melebar -> tidak terpotong / tanpa scroll mendatar
            GUI.skin.label.richText = true; GUI.skin.label.wordWrap = true;
            GUILayout.Label("<b>Uji Ekspresi Live2D</b>");
            GUILayout.Label("Tampil: " + shown.Count + " karakter  <size=10>(atur dari ikon mata di Hierarchy)</size>");
            if (shown.Count == 0) { GUILayout.EndVertical(); GUILayout.EndScrollView(); GUILayout.EndArea(); return; }

            applyToAll = GUILayout.Toggle(applyToAll, " Berlaku ke semua karakter");
            if (!applyToAll)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("<", GUILayout.Width(30))) index = (index - 1 + shown.Count) % shown.Count;
                GUILayout.Label(Current.name.Replace("CHARACTER_", ""), GUILayout.ExpandWidth(true));
                if (GUILayout.Button(">", GUILayout.Width(30))) index = (index + 1) % shown.Count;
                GUILayout.EndHorizontal();
            }

            bool p = GUILayout.Toggle(poseToPose, " Gerak pose-ke-pose (halus)");
            if (p != poseToPose)
            {
                poseToPose = p;
                foreach (var a in shown) a.motionStyle = p ? Live2DAnimator.MotionStyle.PoseKePose : Live2DAnimator.MotionStyle.Klasik;
            }

            GUILayout.Space(4);
            tab = GUILayout.Toolbar(tab, TabNames);
            GUILayout.Space(4);
            if (tab == 0) EmotionTab(); else MouthTab();
            GUILayout.EndVertical();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
