using System.Collections.Generic;
using UnityEngine;

namespace Ethrakidz.Live2D
{
    /// <summary>
    /// Panel uji cepat di Game view (hanya Editor / Development Build):
    /// tombol bicara, gesture, ikuti pointer, dan slider semua parameter.
    /// Hapus/nonaktifkan komponen ini untuk build rilis.
    /// </summary>
    [AddComponentMenu("Ethrakidz/Live2D/Debug Panel")]
    public class Live2DDebugPanel : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public Live2DAnimator animator;
        public bool visible = true;
        [Tooltip("0 = otomatis berdasarkan tinggi layar")]
        public float guiScale = 0f;

        Vector2 scroll;
        bool showSliders;
        bool talking;
        List<string> gestureNames;

        void Awake()
        {
            if (animator == null) animator = GetComponent<Live2DAnimator>();
        }

        void OnGUI()
        {
            if (!visible || animator == null || animator.rig == null) return;
            if (gestureNames == null)
            {
                gestureNames = new List<string>();
                foreach (var n in animator.GestureNames) gestureNames.Add(n);
            }

            float s = guiScale > 0f ? guiScale : Mathf.Max(1f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float w = 250f;
            float h = Mathf.Min(Screen.height / s - 20f, showSliders ? 640f : 300f);
            GUILayout.BeginArea(new Rect(10, 10, w, h), GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll);

            GUI.skin.label.richText = true;
            GUILayout.Label("<b>Live2D Debug</b>");

            animator.autoPose = GUILayout.Toggle(animator.autoPose, " Auto pose (idle hidup)");
            animator.physicsEnabled = GUILayout.Toggle(animator.physicsEnabled, " Fisika rambut/pita");
            animator.gesturesEnabled = GUILayout.Toggle(animator.gesturesEnabled, " Gesture acak");
            animator.followPointer = GUILayout.Toggle(animator.followPointer, " Mata ikut pointer");

            talking = animator.lipSync != null && animator.lipSync.ProceduralOn;
            bool t = GUILayout.Toggle(talking, " Bicara (prosedural, tanpa audio)");
            if (t != talking)
            {
                talking = t;
                if (talking) animator.StartTalking(); else animator.StopTalking();
            }

            GUILayout.Label("Intensitas gerak: " + animator.intensity.ToString("0.00"));
            animator.intensity = GUILayout.HorizontalSlider(animator.intensity, 0f, 2f);

            GUILayout.Space(4);
            GUILayout.Label("Gesture:");
            int col = 0;
            GUILayout.BeginHorizontal();
            foreach (var g in gestureNames)
            {
                if (GUILayout.Button(g, GUILayout.Width(76))) animator.PlayGesture(g);
                if (++col % 3 == 0) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4);
            showSliders = GUILayout.Toggle(showSliders, " Slider parameter");
            if (showSliders)
            {
                if (animator.autoPose) GUILayout.Label("<i>(matikan Auto pose agar slider berlaku)</i>");
                for (int i = 0; i < (int)L2D.Count; i++)
                {
                    var p = (L2D)i;
                    L2DInfo.Range(p, out float mn, out float mx, out _);
                    float v = animator.rig[p];
                    GUILayout.Label(p + ": " + v.ToString("0.00"));
                    float nv = GUILayout.HorizontalSlider(v, mn, mx);
                    if (!animator.autoPose && !L2DInfo.IsPhysicsOutput(p))
                        animator.rig[p] = nv;
                }
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
#endif
    }
}
