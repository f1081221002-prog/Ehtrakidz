using System.Collections;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class UniversalUIAnimator : MonoBehaviour
{
    // Dipanggil tepat saat SECOND OBJECT mulai dianimasikan.
    // Script lain dapat berlangganan event ini agar mulai bersamaan
    // dengan SECOND OBJECT.
    public event System.Action OnSecondObjectStarted;

    // True setelah SECOND OBJECT mulai.
    // Berguna jika listener aktif sedikit terlambat.
    public bool IsSecondObjectStarted { get; private set; } = false;
    // ============================================================
    // TARGETS
    // ============================================================

    [Header("TARGETS")]

    [SerializeField]
    private RectTransform firstTarget;

    [SerializeField]
    private RectTransform secondTarget;


    // ============================================================
    // PLAY
    // ============================================================

    [Header("PLAY")]

    [Tooltip("Animasi otomatis ketika object parent aktif.")]
    public bool playOnEnable = true;

    [Tooltip("Object dimulai dari kondisi Start Scale dan Start Alpha.")]
    public bool hideBeforePlay = true;


    // ============================================================
    // TIMING
    // ============================================================

    [Header("TIMING")]

    [Min(0f)]
    [Tooltip("Jeda sebelum FIRST OBJECT mulai.")]
    public float firstDelay = 0f;

    [Min(0f)]
    [Tooltip("Jeda sebelum SECOND OBJECT mulai.")]
    public float secondDelay = 0.7f;

    [Min(0.01f)]
    [Tooltip("Durasi animasi zoom.")]
    public float duration = 0.5f;


    // ============================================================
    // FIRST OBJECT
    // ============================================================

    [Header("FIRST OBJECT")]

    [Header("ZOOM")]

    [Tooltip(
        "Scale awal animasi.\n" +
        "Ukuran akhir tetap mengikuti Scale asli object di Canvas."
    )]
    public Vector3 firstStartScale =
        new Vector3(
            1.4f,
            1.4f,
            1f
        );

    [Range(1f, 1.5f)]
    [Tooltip(
        "Ukuran maksimum relatif terhadap Scale asli Canvas."
    )]
    public float firstOvershoot = 1.4f;

    [Range(0.4f, 0.95f)]
    [Tooltip(
        "Titik ketika overshoot tercapai."
    )]
    public float firstOvershootPoint = 0.819f;


    [Header("FADE")]

    [Range(0f, 1f)]
    public float firstStartAlpha = 0f;

    [Range(0f, 1f)]
    public float firstEndAlpha = 1f;


    [Header("CURVE")]

    public AnimationCurve firstZoomCurve =
        new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(0.25f, 0.35f),
            new Keyframe(0.65f, 0.90f),
            new Keyframe(1f, 1f)
        );


    // ============================================================
    // SECOND OBJECT
    // ============================================================

    [Header("SECOND OBJECT")]

    [Header("ZOOM")]

    [Tooltip(
        "Scale awal animasi.\n" +
        "Ukuran akhir tetap mengikuti Scale asli object di Canvas."
    )]
    public Vector3 secondStartScale =
        new Vector3(
            1.4f,
            1.4f,
            0f
        );

    [Range(1f, 1.5f)]
    [Tooltip(
        "Ukuran maksimum relatif terhadap Scale asli Canvas."
    )]
    public float secondOvershoot = 1.4f;

    [Range(0.4f, 0.95f)]
    [Tooltip(
        "Titik ketika overshoot tercapai."
    )]
    public float secondOvershootPoint = 0.662f;


    [Header("FADE")]

    [Range(0f, 1f)]
    public float secondStartAlpha = 0f;

    [Range(0f, 1f)]
    public float secondEndAlpha = 1f;


    [Header("CURVE")]

    public AnimationCurve secondZoomCurve =
        new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(0.20f, 0.40f),
            new Keyframe(0.55f, 0.90f),
            new Keyframe(1f, 1f)
        );


    // ============================================================
    // INTERNAL
    // ============================================================

    private CanvasGroup firstCanvasGroup;
    private CanvasGroup secondCanvasGroup;

    private Vector3 firstFinalScale;
    private Vector3 secondFinalScale;

    private bool finalScaleCaptured = false;

    private Coroutine animationCoroutine;


    // ============================================================
    // AWAKE
    // ============================================================

    private void Awake()
    {
        SetupTargets();

        CaptureFinalScales();

        finalScaleCaptured = true;

        if (hideBeforePlay)
        {
            PrepareTargets();
        }
    }


    // ============================================================
    // ENABLE
    // ============================================================

    private void OnEnable()
    {
        if (!Application.isPlaying)
            return;

        // Mulai setiap siklus dari status SECOND yang bersih.
        // Ini mencegah listener seperti animation_jawabanhiasan
        // membaca status lama dari siklus sebelumnya.
        IsSecondObjectStarted = false;

        if (!playOnEnable)
            return;

        Play();
    }


    // ============================================================
    // SETUP TARGETS
    // ============================================================

    private void SetupTargets()
    {
        if (firstTarget != null)
        {
            firstCanvasGroup =
                firstTarget.GetComponent<CanvasGroup>();

            if (firstCanvasGroup == null)
            {
                firstCanvasGroup =
                    firstTarget.gameObject.AddComponent<CanvasGroup>();
            }
        }


        if (secondTarget != null)
        {
            secondCanvasGroup =
                secondTarget.GetComponent<CanvasGroup>();

            if (secondCanvasGroup == null)
            {
                secondCanvasGroup =
                    secondTarget.gameObject.AddComponent<CanvasGroup>();
            }
        }
    }


    // ============================================================
    // CAPTURE ORIGINAL CANVAS SCALE
    //
    // INI UKURAN FINAL.
    //
    // START SCALE TIDAK PERNAH MENJADI UKURAN FINAL.
    // ============================================================

    private void CaptureFinalScales()
    {
        if (firstTarget != null)
        {
            firstFinalScale =
                firstTarget.localScale;
        }

        if (secondTarget != null)
        {
            secondFinalScale =
                secondTarget.localScale;
        }
    }


    // ============================================================
    // PREPARE
    // ============================================================

    private void PrepareTargets()
    {
        if (
            firstTarget != null &&
            firstCanvasGroup != null
        )
        {
            firstTarget.localScale =
                firstStartScale;

            firstCanvasGroup.alpha =
                firstStartAlpha;
        }


        if (
            secondTarget != null &&
            secondCanvasGroup != null
        )
        {
            secondTarget.localScale =
                secondStartScale;

            secondCanvasGroup.alpha =
                secondStartAlpha;
        }
    }


    // ============================================================
    // PLAY
    // ============================================================

    public void Play()
    {
        if (!Application.isPlaying)
            return;


        // Jangan capture ulang setiap Play.
        // Original Scale harus tetap Scale asli Canvas.

        if (!finalScaleCaptured)
        {
            CaptureFinalScales();

            finalScaleCaptured = true;
        }


        if (animationCoroutine != null)
        {
            StopCoroutine(
                animationCoroutine
            );
        }


        SetupTargets();


        animationCoroutine =
            StartCoroutine(
                PlaySequence()
            );
    }


    // ============================================================
    // PLAY SEQUENCE
    // ============================================================

    private IEnumerator PlaySequence()
    {
        // Setiap Play() dimulai dari status SECOND = belum dimulai.
        IsSecondObjectStarted = false;

        if (hideBeforePlay)
        {
            PrepareTargets();
        }


        // ========================================================
        // FIRST
        // ========================================================

        if (firstTarget != null)
        {
            if (firstDelay > 0f)
            {
                yield return new WaitForSeconds(
                    firstDelay
                );
            }

            StartCoroutine(
                AnimateFirst()
            );
        }


        // ========================================================
        // SECOND
        // ========================================================

        if (secondTarget != null)
        {
            if (secondDelay > 0f)
            {
                yield return new WaitForSeconds(
                    secondDelay
                );
            }

            // Beritahu listener TEPAT pada titik SECOND OBJECT mulai.
            IsSecondObjectStarted = true;
            OnSecondObjectStarted?.Invoke();

            StartCoroutine(
                AnimateSecond()
            );
        }


        yield return new WaitForSeconds(
            Mathf.Max(
                firstDelay,
                secondDelay
            )
            +
            duration
        );


        animationCoroutine = null;
    }


    // ============================================================
    // FIRST ANIMATION
    // ============================================================

    private IEnumerator AnimateFirst()
    {
        if (
            firstTarget == null ||
            firstCanvasGroup == null
        )
        {
            yield break;
        }


        float time = 0f;


        // Overshoot selalu berdasarkan ukuran asli Canvas.

        Vector3 overshootScale =
            firstFinalScale *
            firstOvershoot;


        while (time < duration)
        {
            time +=
                Time.deltaTime;


            float t =
                Mathf.Clamp01(
                    time / duration
                );


            Vector3 currentScale;


            // ====================================================
            // START → OVERSHOOT
            // ====================================================

            if (
                t <= firstOvershootPoint
            )
            {
                float phase =
                    Mathf.Clamp01(
                        t /
                        firstOvershootPoint
                    );


                float eased =
                    EaseOutCubic(
                        phase
                    );


                float curve =
                    firstZoomCurve.Evaluate(
                        eased
                    );


                currentScale =
                    Vector3.LerpUnclamped(
                        firstStartScale,
                        overshootScale,
                        curve
                    );
            }


            // ====================================================
            // OVERSHOOT → ORIGINAL SCALE
            // ====================================================

            else
            {
                float phase =
                    Mathf.Clamp01(
                        (
                            t -
                            firstOvershootPoint
                        )
                        /
                        (
                            1f -
                            firstOvershootPoint
                        )
                    );


                float eased =
                    EaseOutCubic(
                        phase
                    );


                currentScale =
                    Vector3.LerpUnclamped(
                        overshootScale,
                        firstFinalScale,
                        eased
                    );
            }


            firstTarget.localScale =
                currentScale;


            firstCanvasGroup.alpha =
                Mathf.Lerp(
                    firstStartAlpha,
                    firstEndAlpha,
                    t
                );


            yield return null;
        }


        // ========================================================
        // FORCE FINAL
        // ========================================================

        firstTarget.localScale =
            firstFinalScale;

        firstCanvasGroup.alpha =
            firstEndAlpha;
    }


    // ============================================================
    // SECOND ANIMATION
    // ============================================================

    private IEnumerator AnimateSecond()
    {
        if (
            secondTarget == null ||
            secondCanvasGroup == null
        )
        {
            yield break;
        }


        float time = 0f;


        Vector3 overshootScale =
            secondFinalScale *
            secondOvershoot;


        while (time < duration)
        {
            time +=
                Time.deltaTime;


            float t =
                Mathf.Clamp01(
                    time / duration
                );


            Vector3 currentScale;


            // ====================================================
            // START → OVERSHOOT
            // ====================================================

            if (
                t <= secondOvershootPoint
            )
            {
                float phase =
                    Mathf.Clamp01(
                        t /
                        secondOvershootPoint
                    );


                float eased =
                    EaseOutBack(
                        phase,
                        1.4f
                    );


                eased =
                    Mathf.Clamp01(
                        eased
                    );


                float curve =
                    secondZoomCurve.Evaluate(
                        eased
                    );


                currentScale =
                    Vector3.LerpUnclamped(
                        secondStartScale,
                        overshootScale,
                        curve
                    );
            }


            // ====================================================
            // OVERSHOOT → ORIGINAL SCALE
            // ====================================================

            else
            {
                float phase =
                    Mathf.Clamp01(
                        (
                            t -
                            secondOvershootPoint
                        )
                        /
                        (
                            1f -
                            secondOvershootPoint
                        )
                    );


                float eased =
                    EaseOutCubic(
                        phase
                    );


                currentScale =
                    Vector3.LerpUnclamped(
                        overshootScale,
                        secondFinalScale,
                        eased
                    );
            }


            secondTarget.localScale =
                currentScale;


            secondCanvasGroup.alpha =
                Mathf.Lerp(
                    secondStartAlpha,
                    secondEndAlpha,
                    t
                );


            yield return null;
        }


        // ========================================================
        // FORCE FINAL
        // ========================================================

        secondTarget.localScale =
            secondFinalScale;

        secondCanvasGroup.alpha =
            secondEndAlpha;
    }


    // ============================================================
    // EASE OUT CUBIC
    // ============================================================

    private float EaseOutCubic(
        float t
    )
    {
        t =
            Mathf.Clamp01(
                t
            );

        return 1f -
            Mathf.Pow(
                1f - t,
                3f
            );
    }


    // ============================================================
    // EASE OUT BACK
    // ============================================================

    private float EaseOutBack(
        float t,
        float strength
    )
    {
        t =
            Mathf.Clamp01(
                t
            );


        float c1 =
            strength;

        float c3 =
            c1 + 1f;


        return
            1f
            +
            c3 *
            Mathf.Pow(
                t - 1f,
                3f
            )
            +
            c1 *
            Mathf.Pow(
                t - 1f,
                2f
            );
    }


    // ============================================================
    // RESET
    // ============================================================

    public void ResetAnimation()
    {
        if (!Application.isPlaying)
            return;


        if (animationCoroutine != null)
        {
            StopCoroutine(
                animationCoroutine
            );

            animationCoroutine = null;
        }


        PrepareTargets();
    }


    // ============================================================
    // PUBLIC ACCESS
    // ============================================================

    public RectTransform FirstTarget
    {
        get
        {
            return firstTarget;
        }
    }


    public RectTransform SecondTarget
    {
        get
        {
            return secondTarget;
        }
    }


    public Vector3 FirstOriginalScale
    {
        get
        {
            return firstFinalScale;
        }
    }


    public Vector3 SecondOriginalScale
    {
        get
        {
            return secondFinalScale;
        }
    }
}


// =================================================================
// CUSTOM INSPECTOR
// =================================================================

#if UNITY_EDITOR

[CustomEditor(typeof(UniversalUIAnimator))]
public class UniversalUIAnimatorEditor :
    Editor
{
    private SerializedProperty firstTarget;
    private SerializedProperty secondTarget;

    private SerializedProperty playOnEnable;
    private SerializedProperty hideBeforePlay;

    private SerializedProperty firstDelay;
    private SerializedProperty secondDelay;
    private SerializedProperty duration;

    private SerializedProperty firstStartScale;
    private SerializedProperty firstOvershoot;
    private SerializedProperty firstOvershootPoint;
    private SerializedProperty firstStartAlpha;
    private SerializedProperty firstEndAlpha;
    private SerializedProperty firstZoomCurve;

    private SerializedProperty secondStartScale;
    private SerializedProperty secondOvershoot;
    private SerializedProperty secondOvershootPoint;
    private SerializedProperty secondStartAlpha;
    private SerializedProperty secondEndAlpha;
    private SerializedProperty secondZoomCurve;


    // ============================================================
    // ENABLE
    // ============================================================

    private void OnEnable()
    {
        firstTarget =
            serializedObject.FindProperty(
                "firstTarget"
            );

        secondTarget =
            serializedObject.FindProperty(
                "secondTarget"
            );

        playOnEnable =
            serializedObject.FindProperty(
                "playOnEnable"
            );

        hideBeforePlay =
            serializedObject.FindProperty(
                "hideBeforePlay"
            );

        firstDelay =
            serializedObject.FindProperty(
                "firstDelay"
            );

        secondDelay =
            serializedObject.FindProperty(
                "secondDelay"
            );

        duration =
            serializedObject.FindProperty(
                "duration"
            );

        firstStartScale =
            serializedObject.FindProperty(
                "firstStartScale"
            );

        firstOvershoot =
            serializedObject.FindProperty(
                "firstOvershoot"
            );

        firstOvershootPoint =
            serializedObject.FindProperty(
                "firstOvershootPoint"
            );

        firstStartAlpha =
            serializedObject.FindProperty(
                "firstStartAlpha"
            );

        firstEndAlpha =
            serializedObject.FindProperty(
                "firstEndAlpha"
            );

        firstZoomCurve =
            serializedObject.FindProperty(
                "firstZoomCurve"
            );

        secondStartScale =
            serializedObject.FindProperty(
                "secondStartScale"
            );

        secondOvershoot =
            serializedObject.FindProperty(
                "secondOvershoot"
            );

        secondOvershootPoint =
            serializedObject.FindProperty(
                "secondOvershootPoint"
            );

        secondStartAlpha =
            serializedObject.FindProperty(
                "secondStartAlpha"
            );

        secondEndAlpha =
            serializedObject.FindProperty(
                "secondEndAlpha"
            );

        secondZoomCurve =
            serializedObject.FindProperty(
                "secondZoomCurve"
            );
    }


    // ============================================================
    // INSPECTOR
    // ============================================================

    public override void OnInspectorGUI()
    {
        serializedObject.Update();


        UniversalUIAnimator animator =
            (UniversalUIAnimator)target;


        Transform parent =
            animator.transform;


        // ========================================================
        // CHILD TARGETS
        // ========================================================

        EditorGUILayout.Space(5);


        EditorGUILayout.LabelField(
            "CHILD TARGETS",
            EditorStyles.boldLabel
        );


        EditorGUILayout.HelpBox(
            "Centang child yang ingin dianimasikan.\n\n" +
            "FIRST  = object muncul pertama.\n" +
            "SECOND = object muncul setelah delay.\n\n" +
            "Nama object yang dipilih ditampilkan " +
            "di bawah agar tidak salah pilih.",
            MessageType.Info
        );


        // ========================================================
        // TABLE HEADER
        // ========================================================

        EditorGUILayout.BeginHorizontal();

        GUILayout.Space(4);

        EditorGUILayout.LabelField(
            "OBJECT",
            EditorStyles.miniBoldLabel
        );

        GUILayout.FlexibleSpace();

        GUILayout.Label(
            "FIRST",
            EditorStyles.miniBoldLabel,
            GUILayout.Width(45)
        );

        GUILayout.Label(
            "SECOND",
            EditorStyles.miniBoldLabel,
            GUILayout.Width(55)
        );

        EditorGUILayout.EndHorizontal();


        // ========================================================
        // CHILD LIST
        // ========================================================

        for (
            int i = 0;
            i < parent.childCount;
            i++
        )
        {
            Transform child =
                parent.GetChild(i);


            RectTransform rect =
                child as RectTransform;


            if (rect == null)
                continue;


            bool isFirst =
                firstTarget.objectReferenceValue ==
                rect;


            bool isSecond =
                secondTarget.objectReferenceValue ==
                rect;


            EditorGUILayout.BeginHorizontal(
                EditorStyles.helpBox
            );


            EditorGUILayout.LabelField(
                child.name
            );


            bool newFirst =
                GUILayout.Toggle(
                    isFirst,
                    "",
                    GUILayout.Width(45)
                );


            bool newSecond =
                GUILayout.Toggle(
                    isSecond,
                    "",
                    GUILayout.Width(55)
                );


            EditorGUILayout.EndHorizontal();


            // ====================================================
            // FIRST
            // ====================================================

            if (
                newFirst !=
                isFirst
            )
            {
                if (newFirst)
                {
                    firstTarget.objectReferenceValue =
                        rect;


                    if (
                        secondTarget.objectReferenceValue ==
                        rect
                    )
                    {
                        secondTarget.objectReferenceValue =
                            null;
                    }
                }
                else
                {
                    if (
                        firstTarget.objectReferenceValue ==
                        rect
                    )
                    {
                        firstTarget.objectReferenceValue =
                            null;
                    }
                }
            }


            // ====================================================
            // SECOND
            // ====================================================

            if (
                newSecond !=
                isSecond
            )
            {
                if (newSecond)
                {
                    secondTarget.objectReferenceValue =
                        rect;


                    if (
                        firstTarget.objectReferenceValue ==
                        rect
                    )
                    {
                        firstTarget.objectReferenceValue =
                            null;
                    }
                }
                else
                {
                    if (
                        secondTarget.objectReferenceValue ==
                        rect
                    )
                    {
                        secondTarget.objectReferenceValue =
                            null;
                    }
                }
            }
        }


        // ========================================================
        // FIRST OBJECT
        // ========================================================

        EditorGUILayout.Space(12);


        DrawObjectInfo(
            "FIRST OBJECT",
            firstTarget.objectReferenceValue
        );


        EditorGUILayout.Space(5);


        EditorGUILayout.LabelField(
            "ZOOM / BOUNCE",
            EditorStyles.boldLabel
        );


        EditorGUILayout.PropertyField(
            firstStartScale,
            new GUIContent(
                "Start Scale"
            )
        );


        EditorGUILayout.PropertyField(
            firstOvershoot,
            new GUIContent(
                "Overshoot"
            )
        );


        EditorGUILayout.PropertyField(
            firstOvershootPoint,
            new GUIContent(
                "Overshoot Point"
            )
        );


        EditorGUILayout.PropertyField(
            firstZoomCurve,
            new GUIContent(
                "Zoom Curve"
            )
        );


        EditorGUILayout.Space(5);


        EditorGUILayout.LabelField(
            "FADE",
            EditorStyles.boldLabel
        );


        EditorGUILayout.PropertyField(
            firstStartAlpha,
            new GUIContent(
                "Start Alpha"
            )
        );


        EditorGUILayout.PropertyField(
            firstEndAlpha,
            new GUIContent(
                "End Alpha"
            )
        );


        // ========================================================
        // SECOND OBJECT
        // ========================================================

        EditorGUILayout.Space(15);


        DrawObjectInfo(
            "SECOND OBJECT",
            secondTarget.objectReferenceValue
        );


        EditorGUILayout.Space(5);


        EditorGUILayout.LabelField(
            "ZOOM / BOUNCE",
            EditorStyles.boldLabel
        );


        EditorGUILayout.PropertyField(
            secondStartScale,
            new GUIContent(
                "Start Scale"
            )
        );


        EditorGUILayout.PropertyField(
            secondOvershoot,
            new GUIContent(
                "Overshoot"
            )
        );


        EditorGUILayout.PropertyField(
            secondOvershootPoint,
            new GUIContent(
                "Overshoot Point"
            )
        );


        EditorGUILayout.PropertyField(
            secondZoomCurve,
            new GUIContent(
                "Zoom Curve"
            )
        );


        EditorGUILayout.Space(5);


        EditorGUILayout.LabelField(
            "FADE",
            EditorStyles.boldLabel
        );


        EditorGUILayout.PropertyField(
            secondStartAlpha,
            new GUIContent(
                "Start Alpha"
            )
        );


        EditorGUILayout.PropertyField(
            secondEndAlpha,
            new GUIContent(
                "End Alpha"
            )
        );


        // ========================================================
        // PLAY
        // ========================================================

        EditorGUILayout.Space(15);


        EditorGUILayout.LabelField(
            "PLAY",
            EditorStyles.boldLabel
        );


        EditorGUILayout.PropertyField(
            playOnEnable,
            new GUIContent(
                "Play On Enable"
            )
        );


        EditorGUILayout.PropertyField(
            hideBeforePlay,
            new GUIContent(
                "Hide Before Play"
            )
        );


        // ========================================================
        // TIMING
        // ========================================================

        EditorGUILayout.Space(10);


        EditorGUILayout.LabelField(
            "TIMING",
            EditorStyles.boldLabel
        );


        EditorGUILayout.PropertyField(
            firstDelay,
            new GUIContent(
                "First Delay"
            )
        );


        EditorGUILayout.PropertyField(
            secondDelay,
            new GUIContent(
                "Second Delay"
            )
        );


        EditorGUILayout.PropertyField(
            duration,
            new GUIContent(
                "Duration"
            )
        );


        // ========================================================
        // ORIGINAL SCALE
        // ========================================================

        EditorGUILayout.Space(15);


        EditorGUILayout.LabelField(
            "CANVAS ORIGINAL SCALE",
            EditorStyles.boldLabel
        );


        if (
            firstTarget.objectReferenceValue
            != null
        )
        {
            RectTransform first =
                firstTarget.objectReferenceValue
                as RectTransform;


            if (first != null)
            {
                EditorGUILayout.LabelField(
                    "FIRST (" +
                    first.name +
                    ")",
                    first.localScale.ToString()
                );
            }
        }


        if (
            secondTarget.objectReferenceValue
            != null
        )
        {
            RectTransform second =
                secondTarget.objectReferenceValue
                as RectTransform;


            if (second != null)
            {
                EditorGUILayout.LabelField(
                    "SECOND (" +
                    second.name +
                    ")",
                    second.localScale.ToString()
                );
            }
        }


        EditorGUILayout.HelpBox(
            "Original Scale = ukuran akhir animasi.\n\n" +
            "Start Scale = ukuran saat mulai.\n" +
            "Overshoot = ukuran maksimum saat bounce.\n\n" +
            "Posisi, Anchor, Width, dan Height " +
            "tidak disentuh oleh script.",
            MessageType.Info
        );


        // ========================================================
        // REPLAY
        // ========================================================

        EditorGUILayout.Space(10);


        if (Application.isPlaying)
        {
            if (
                GUILayout.Button(
                    "REPLAY ANIMATION"
                )
            )
            {
                animator.Play();
            }
        }


        serializedObject.ApplyModifiedProperties();
    }


    // ============================================================
    // OBJECT INFO
    // ============================================================

    private void DrawObjectInfo(
        string role,
        Object selectedObject
    )
    {
        EditorGUILayout.BeginVertical(
            EditorStyles.helpBox
        );


        EditorGUILayout.LabelField(
            role,
            EditorStyles.boldLabel
        );


        GUILayout.Space(3);


        if (selectedObject != null)
        {
            EditorGUILayout.LabelField(
                "OBJECT YANG DIKONTROL:",
                EditorStyles.miniBoldLabel
            );


            EditorGUILayout.ObjectField(
                selectedObject,
                typeof(GameObject),
                true
            );


            EditorGUILayout.LabelField(
                "Nama: " +
                selectedObject.name,
                EditorStyles.miniLabel
            );
        }
        else
        {
            EditorGUILayout.HelpBox(
                "Belum ada object yang dipilih.",
                MessageType.Warning
            );
        }


        EditorGUILayout.EndVertical();
    }
}

#endif