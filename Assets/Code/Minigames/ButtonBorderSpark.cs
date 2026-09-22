using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Traveling light line for a custom UI button border.
/// The path is editable directly in Scene View using draggable handles.
///
/// Put this script on the button "Lanjutkan".
/// The effect uses the existing UIGradientLine component used by
/// the DiamondBorderGlow system.
/// </summary>
[ExecuteAlways]
public class ButtonBorderLineGlowEditable : MonoBehaviour
{
    [Header("TARGET")]
    [SerializeField] private RectTransform targetButton;

    [Header("TRACK — EDIT DIRECTLY IN SCENE VIEW")]
    [SerializeField] private List<Vector2> trackPoints =
        new List<Vector2>();

    [SerializeField] private bool closedTrack = true;

    [Tooltip("If the track is empty, create a rounded rectangle automatically.")]
    [SerializeField] private bool createDefaultTrackOnEmpty = true;

    [Header("TRACK FORMAT — COPY / TEMPLATE")]
    [Tooltip("Use another ButtonBorderLineGlowEditable as the source of the point positions and point count.")]
    [SerializeField] private bool useTrackTemplate = false;

    [Tooltip("Drag the existing ButtonBorderLineGlowEditable that has the desired track format.")]
    [SerializeField] private ButtonBorderLineGlowEditable trackTemplate;

    [Tooltip("Automatically keep this track copied from the template when the component is enabled/validated.")]
    [SerializeField] private bool autoCopyTemplate = true;

    [Header("SCENE VIEW")]
    [SerializeField] private bool showTrackInScene = true;

    [SerializeField] private bool editTrack = true;

    [Min(2f)]
    [SerializeField] private float handleSize = 10f;

    [SerializeField] private Color editorTrackColor =
        new Color(0f, 1f, 1f, 0.9f);

    [SerializeField] private Color editorPointColor =
        Color.white;

    [Header("TRAVELING LIGHT")]
    [SerializeField] private bool enableTravelingLight = true;

    [Min(0.1f)]
    [SerializeField] private float travelDuration = 3.5f;

    [Range(0.01f, 0.8f)]
    [SerializeField] private float sparkLength = 0.20f;

    [Min(0.1f)]
    [SerializeField] private float sparkThickness = 4f;

    [Min(0f)]
    [SerializeField] private float sparkBrightness = 1.8f;

    [SerializeField] private Color sparkColor = Color.white;

    [SerializeField] private bool clockwise = true;

    [SerializeField]
    private AnimationCurve sparkAlphaCurve =
        new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(0.5f, 1f),
            new Keyframe(1f, 0f)
        );

    [Header("SOFT BORDER GLOW — DIMATIKAN DI GAME")]
    [SerializeField] private bool enableOuterGlow = false;

    [Min(0.1f)]
    [SerializeField] private float glowThickness = 12f;

    [Range(0f, 1f)]
    [SerializeField] private float glowOpacity = 0.22f;

    [Min(0f)]
    [SerializeField] private float glowBrightness = 1.1f;

    [SerializeField] private Color glowColor = Color.white;

    [Header("QUALITY")]
    [Range(8, 256)]
    [SerializeField] private int linePointCount = 96;

    private UIGradientLine travelLine;
    private UIGradientLine glowLine;

    private readonly List<Vector2> travelPoints =
        new List<Vector2>();

    private readonly List<float> travelAlphas =
        new List<float>();

    private readonly List<Vector2> glowPoints =
        new List<Vector2>();

    private readonly List<float> glowAlphas =
        new List<float>();

    private Material additiveGlowMaterial;
    private float instanceTimeOffset;

    // Public read-only access used only by the custom editor.
    public RectTransform TargetButton => targetButton;
    public List<Vector2> TrackPoints => trackPoints;
    public bool ClosedTrack => closedTrack;
    public bool ShowTrackInScene => showTrackInScene;
    public bool EditTrack => editTrack;
    public float HandleSize => handleSize;
    public Color EditorTrackColor => editorTrackColor;
    public bool UseTrackTemplate => useTrackTemplate;
    public bool AutoCopyTemplate => autoCopyTemplate;
    public ButtonBorderLineGlowEditable TrackTemplate => trackTemplate;
    public Color EditorPointColor => editorPointColor;

    private void Awake()
    {
        if (targetButton == null)
            targetButton = transform as RectTransform;

        ApplyTrackTemplateIfNeeded();
        EnsureTrack();

        if (Application.isPlaying)
            instanceTimeOffset = UnityEngine.Random.Range(0f, 10000f);

        EnsureMaterial();
        EnsureLineObjects();
    }

    private void OnEnable()
    {
        if (targetButton == null)
            targetButton = transform as RectTransform;

        ApplyTrackTemplateIfNeeded();
        EnsureTrack();
        EnsureMaterial();
        EnsureLineObjects();
        Refresh();
    }

    private void Update()
    {
        EnsureTrack();

        if (!Application.isPlaying)
        {
            Refresh();
            return;
        }

        // Full track/editor guide TIDAK dirender saat Play.
        // Hanya traveling light yang berjalan.
        if (enableTravelingLight && travelLine != null)
            UpdateTravel();
    }

    private void OnValidate()
    {
        if (targetButton == null)
            targetButton = transform as RectTransform;

        if (autoCopyTemplate)
            ApplyTrackTemplateIfNeeded();

        EnsureTrack();

        if (!Application.isPlaying)
            Refresh();
    }

    public void CopyTrackFormatFromTemplate()
    {
        if (trackTemplate == null ||
            trackTemplate == this ||
            trackTemplate.trackPoints == null ||
            trackTemplate.trackPoints.Count < 2)
            return;

        if (trackPoints == null)
            trackPoints = new List<Vector2>();

        #if UNITY_EDITOR
        Undo.RecordObject(this, "Copy Button Border Track Format");
        #endif

        trackPoints.Clear();
        trackPoints.AddRange(trackTemplate.trackPoints);
        closedTrack = trackTemplate.closedTrack;

        Refresh();

        #if UNITY_EDITOR
        EditorUtility.SetDirty(this);
        SceneView.RepaintAll();
        #endif
    }

    private void ApplyTrackTemplateIfNeeded()
    {
        if (!useTrackTemplate ||
            !autoCopyTemplate ||
            trackTemplate == null ||
            trackTemplate == this)
            return;

        CopyTrackFormatFromTemplate();
    }

    private void EnsureTrack()
    {
        if (targetButton == null)
            return;

        if (trackPoints == null)
            trackPoints = new List<Vector2>();

        if (useTrackTemplate &&
            trackTemplate != null &&
            trackTemplate != this &&
            trackTemplate.trackPoints != null &&
            trackTemplate.trackPoints.Count >= 2)
        {
            if (autoCopyTemplate)
                CopyTrackFormatFromTemplate();

            return;
        }

        if (trackPoints.Count < 2 &&
            createDefaultTrackOnEmpty)
        {
            trackPoints.Clear();
            CreateDefaultRoundedTrack();
        }
    }

    private void CreateDefaultRoundedTrack()
    {
        if (targetButton == null)
            return;

        Rect r = targetButton.rect;

        float left = r.xMin + 2f;
        float right = r.xMax - 2f;
        float bottom = r.yMin + 2f;
        float top = r.yMax - 2f;

        float radius = Mathf.Clamp(
            Mathf.Min(r.width, r.height) * 0.16f,
            6f,
            Mathf.Min(r.width, r.height) * 0.35f
        );

        int samples = 6;

        trackPoints.Add(
            new Vector2(left + radius, top));

        trackPoints.Add(
            new Vector2(right - radius, top));

        AddArc(
            new Vector2(right - radius, top - radius),
            radius, 90f, 0f, samples);

        trackPoints.Add(
            new Vector2(right, bottom + radius));

        AddArc(
            new Vector2(right - radius, bottom + radius),
            radius, 0f, -90f, samples);

        trackPoints.Add(
            new Vector2(left + radius, bottom));

        AddArc(
            new Vector2(left + radius, bottom + radius),
            radius, -90f, -180f, samples);

        trackPoints.Add(
            new Vector2(left, top - radius));

        AddArc(
            new Vector2(left + radius, top - radius),
            radius, 180f, 90f, samples);
    }

    private void AddArc(
        Vector2 center,
        float radius,
        float startAngle,
        float endAngle,
        int sampleCount)
    {
        for (int i = 1; i <= sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float angle = Mathf.Lerp(
                startAngle,
                endAngle,
                t) * Mathf.Deg2Rad;

            trackPoints.Add(
                center +
                new Vector2(
                    Mathf.Cos(angle),
                    Mathf.Sin(angle)
                ) * radius
            );
        }
    }

    private void EnsureMaterial()
    {
        if (additiveGlowMaterial != null)
            return;

        Shader shader = Shader.Find("UI/Additive Glow");

        if (shader == null)
            return;

        additiveGlowMaterial = new Material(shader);
        additiveGlowMaterial.hideFlags = HideFlags.DontSave;
    }

    private void EnsureLineObjects()
    {
        if (targetButton == null)
            return;

        // Jangan membuat full border glow runtime.
        // Border tombol asli sudah menjadi garis dasarnya;
        // script ini hanya menampilkan traveling light.
        if (glowLine != null)
            glowLine.gameObject.SetActive(false);

        if (enableTravelingLight && travelLine == null)
        {
            travelLine = CreateLine(
                "Button Border Traveling Spark"
            );

            travelLine.transform.SetAsLastSibling();
        }
    }

    private UIGradientLine CreateLine(string objectName)
    {
        Transform existing =
            targetButton.Find(objectName);

        if (existing != null)
        {
            UIGradientLine existingLine =
                existing.GetComponent<UIGradientLine>();

            if (existingLine != null)
                return existingLine;
        }

        GameObject go = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(UIGradientLine)
        );

        RectTransform rect =
            go.GetComponent<RectTransform>();

        rect.SetParent(
            targetButton,
            false
        );

        rect.anchorMin =
            new Vector2(0.5f, 0.5f);

        rect.anchorMax =
            new Vector2(0.5f, 0.5f);

        rect.pivot =
            new Vector2(0.5f, 0.5f);

        rect.anchoredPosition =
            Vector2.zero;

        rect.localRotation =
            Quaternion.identity;

        rect.localScale =
            Vector3.one;

        UIGradientLine line =
            go.GetComponent<UIGradientLine>();

        line.raycastTarget = false;

        if (additiveGlowMaterial != null)
            line.material = additiveGlowMaterial;

        return line;
    }

    private void Refresh()
    {
        if (targetButton == null ||
            trackPoints == null ||
            trackPoints.Count < 2)
            return;

        // Full border glow tidak dipakai.
        // Scene View hanya menampilkan track editor + preview traveling spark.
        if (glowLine != null)
            glowLine.gameObject.SetActive(false);

        if (enableTravelingLight && travelLine != null)
            UpdateTravelPreview();
    }

    private void UpdateGlow()
    {
        // Sengaja tidak menggambar full-track glow.
        // Garis cyan full border adalah track/guideline, bukan efek gameplay.
        if (glowLine != null)
            glowLine.gameObject.SetActive(false);
    }

    private void UpdateTravel()
    {
        float direction =
            clockwise ? 1f : -1f;

        float baseT =
            Mathf.Repeat(
                (
                    (Time.time + instanceTimeOffset) /
                    Mathf.Max(0.01f, travelDuration)
                ) * direction,
                1f
            );

        BuildTravelSegment(
            baseT
        );
    }

    private void UpdateTravelPreview()
    {
        BuildTravelSegment(0.5f);
    }

    private void BuildTravelSegment(float baseT)
    {
        if (travelLine == null)
            return;

        travelPoints.Clear();
        travelAlphas.Clear();

        int count =
            Mathf.Max(8, linePointCount);

        float direction =
            clockwise ? 1f : -1f;

        for (int i = 0; i < count; i++)
        {
            float u =
                (float)i /
                (count - 1);

            float t =
                Mathf.Repeat(
                    baseT -
                    u *
                    sparkLength *
                    direction,
                    1f
                );

            travelPoints.Add(
                EvaluateTrack(t)
            );

            travelAlphas.Add(
                Mathf.Clamp01(
                    sparkAlphaCurve.Evaluate(u)
                ) *
                sparkBrightness
            );
        }

        travelLine.Thickness =
            sparkThickness;

        travelLine.color =
            sparkColor;

        travelLine.SetPoints(
            travelPoints,
            travelAlphas
        );
    }

    // Full border glow tidak pernah dipanggil saat ini (lihat komentar
    // "DIMATIKAN DI GAME" di header field-nya) — method ini reserved
    // untuk kalau fitur soft glow-nya diaktifkan lagi nanti.
    private void BuildFullTrack(
        List<Vector2> points,
        List<float> alphas)
    {
        if (!enableOuterGlow)
            return;

        points.Clear();
        alphas.Clear();

        int count =
            Mathf.Max(8, linePointCount);

        for (int i = 0; i < count; i++)
        {
            float t =
                (float)i /
                count;

            points.Add(
                EvaluateTrack(t)
            );

            alphas.Add(
                glowOpacity *
                glowBrightness
            );
        }

        if (glowLine != null)
            glowLine.Thickness = glowThickness;
    }

    private Vector2 EvaluateTrack(float t)
    {
        if (trackPoints == null ||
            trackPoints.Count == 0)
            return Vector2.zero;

        if (trackPoints.Count == 1)
            return trackPoints[0];

        float total = 0f;
        int pointCount = trackPoints.Count;

        for (int i = 0; i < pointCount - 1; i++)
        {
            total += Vector2.Distance(
                trackPoints[i],
                trackPoints[i + 1]
            );
        }

        if (closedTrack)
        {
            total += Vector2.Distance(
                trackPoints[pointCount - 1],
                trackPoints[0]
            );
        }

        if (total <= 0.0001f)
            return trackPoints[0];

        float wanted =
            Mathf.Repeat(t, 1f) *
            total;

        float accumulated = 0f;

        for (int i = 0; i < pointCount - 1; i++)
        {
            Vector2 a =
                trackPoints[i];

            Vector2 b =
                trackPoints[i + 1];

            float length =
                Vector2.Distance(a, b);

            if (wanted <= accumulated + length)
            {
                float local =
                    (wanted - accumulated) /
                    Mathf.Max(0.0001f, length);

                return Vector2.Lerp(
                    a,
                    b,
                    local
                );
            }

            accumulated += length;
        }

        if (closedTrack)
        {
            Vector2 a =
                trackPoints[pointCount - 1];

            Vector2 b =
                trackPoints[0];

            float length =
                Vector2.Distance(a, b);

            float local =
                (wanted - accumulated) /
                Mathf.Max(0.0001f, length);

            return Vector2.Lerp(
                a,
                b,
                Mathf.Clamp01(local)
            );
        }

        return trackPoints[pointCount - 1];
    }

    public void ResetTrackToButtonBorder()
    {
        if (trackPoints == null)
            trackPoints = new List<Vector2>();

        trackPoints.Clear();
        CreateDefaultRoundedTrack();

        Refresh();
    }

    public void AddTrackPoint(Vector2 localPoint)
    {
        if (trackPoints == null)
            trackPoints = new List<Vector2>();

        trackPoints.Add(localPoint);
        Refresh();
    }

    public void RemoveLastTrackPoint()
    {
        if (trackPoints == null ||
            trackPoints.Count <= 2)
            return;

        trackPoints.RemoveAt(
            trackPoints.Count - 1
        );

        Refresh();
    }

    private void OnDestroy()
    {
        if (travelLine != null)
            SafeDestroy(travelLine.gameObject);

        if (glowLine != null)
            SafeDestroy(glowLine.gameObject);

        if (additiveGlowMaterial != null)
            SafeDestroy(additiveGlowMaterial);
    }

    private static void SafeDestroy(
        UnityEngine.Object obj)
    {
        if (obj == null)
            return;

        if (Application.isPlaying)
            Destroy(obj);
        else
            DestroyImmediate(obj);
    }
}

#if UNITY_EDITOR

[CustomEditor(typeof(ButtonBorderLineGlowEditable))]
public class ButtonBorderLineGlowEditableEditor : Editor
{
    private SerializedProperty targetButton;
    private SerializedProperty trackPoints;
    private SerializedProperty closedTrack;
    private SerializedProperty createDefaultTrackOnEmpty;
    private SerializedProperty showTrackInScene;
    private SerializedProperty editTrack;
    private SerializedProperty handleSize;
    private SerializedProperty editorTrackColor;
    private SerializedProperty editorPointColor;

    private void OnEnable()
    {
        targetButton = serializedObject.FindProperty("targetButton");
        trackPoints = serializedObject.FindProperty("trackPoints");
        closedTrack = serializedObject.FindProperty("closedTrack");
        createDefaultTrackOnEmpty =
            serializedObject.FindProperty("createDefaultTrackOnEmpty");
        showTrackInScene =
            serializedObject.FindProperty("showTrackInScene");
        editTrack =
            serializedObject.FindProperty("editTrack");
        handleSize =
            serializedObject.FindProperty("handleSize");
        editorTrackColor =
            serializedObject.FindProperty("editorTrackColor");
        editorPointColor =
            serializedObject.FindProperty("editorPointColor");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.PropertyField(targetButton);
        EditorGUILayout.Space(4f);

        EditorGUILayout.LabelField(
            "TRACK — KLIK KANAN UNTUK TAMBAH",
            EditorStyles.boldLabel);

        EditorGUILayout.HelpBox(
            "Scene View:\n" +
            "• Klik kanan pada border/garis track → Add Track Point\n" +
            "• Drag titik putih → pindahkan titik\n" +
            "• Shift + klik titik → hapus titik\n\n" +
            "Jadi titik bisa ditambahkan tepat di lokasi yang kamu inginkan, " +
            "bukan selalu di akhir.",
            MessageType.Info);

        EditorGUILayout.PropertyField(closedTrack);
        EditorGUILayout.PropertyField(createDefaultTrackOnEmpty);

        EditorGUILayout.Space(4f);
        EditorGUILayout.LabelField("TRACK FORMAT — OPSI OTOMATIS", EditorStyles.boldLabel);

        SerializedProperty useTemplate =
            serializedObject.FindProperty("useTrackTemplate");
        SerializedProperty template =
            serializedObject.FindProperty("trackTemplate");
        SerializedProperty autoCopy =
            serializedObject.FindProperty("autoCopyTemplate");

        EditorGUILayout.PropertyField(
            useTemplate,
            new GUIContent("Use Track Template"));

        if (useTemplate.boolValue)
        {
            EditorGUILayout.PropertyField(
                template,
                new GUIContent("Track Template"));

            EditorGUILayout.PropertyField(
                autoCopy,
                new GUIContent("Auto Copy Format"));

            ButtonBorderLineGlowEditable current =
                (ButtonBorderLineGlowEditable)target;

            if (current.TrackTemplate == current)
            {
                EditorGUILayout.HelpBox(
                    "Track Template tidak boleh menunjuk object yang sama.",
                    MessageType.Warning);
            }
            else if (current.TrackTemplate != null)
            {
                EditorGUILayout.HelpBox(
                    "Posisi titik, urutan titik, dan jumlah titik akan mengikuti template.",
                    MessageType.Info);

                if (GUILayout.Button("SALIN FORMAT TRACK SEKARANG"))
                    current.CopyTrackFormatFromTemplate();
            }
        }

        EditorGUILayout.PropertyField(showTrackInScene);
        EditorGUILayout.PropertyField(editTrack);
        EditorGUILayout.PropertyField(handleSize);
        EditorGUILayout.PropertyField(editorTrackColor);
        EditorGUILayout.PropertyField(editorPointColor);

        EditorGUILayout.Space(4f);
        EditorGUILayout.PropertyField(trackPoints, true);

        EditorGUILayout.Space(5f);

        if (GUILayout.Button("RESET TRACK KE BORDER TOMBOL"))
        {
            ButtonBorderLineGlowEditable script =
                (ButtonBorderLineGlowEditable)target;

            Undo.RecordObject(
                script,
                "Reset Button Border Track");

            script.ResetTrackToButtonBorder();
            EditorUtility.SetDirty(script);
            SceneView.RepaintAll();
        }

        serializedObject.ApplyModifiedProperties();
    }

    private void OnSceneGUI()
    {
        ButtonBorderLineGlowEditable script =
            (ButtonBorderLineGlowEditable)target;

        RectTransform rect =
            script.TargetButton;

        List<Vector2> points =
            script.TrackPoints;

        // Track editor hanya boleh digambar pada Scene View
        // dan tidak pernah pada Game View / Play Mode.
        if (Application.isPlaying)
            return;

        if (rect == null ||
            points == null ||
            points.Count < 2 ||
            !script.ShowTrackInScene)
            return;

        DrawTrack(script, rect, points);

        if (!script.EditTrack)
            return;

        if (script.UseTrackTemplate &&
            script.AutoCopyTemplate &&
            script.TrackTemplate != null)
            return;

        Event e = Event.current;

        // =============================================================
        // RIGHT CLICK DI TRACK = TAMBAH TITIK TEPAT DI POSISI KURSOR
        // Pakai MouseDown button 1, BUKAN ContextClick.
        // Ini mencegah menu Cut/Copy/Paste bawaan Unity muncul.
        // =============================================================
        if (e.type == EventType.MouseDown &&
            e.button == 1)
        {
            Vector2 localMouse =
                ScreenPointToTargetLocal(
                    rect,
                    e.mousePosition);

            FindNearestSegmentInsertion(
                rect,
                localMouse,
                points,
                out float localDistance);

            // Hanya aktif kalau klik cukup dekat dengan garis track.
            float worldToGui =
                HandleUtility.GetHandleSize(
                    rect.TransformPoint(localMouse));

            float maxLocalDistance =
                Mathf.Max(8f, worldToGui * 0.25f);

            if (localDistance <= maxLocalDistance)
            {
                int insertIndex =
                    FindNearestSegmentInsertion(
                        rect,
                        localMouse,
                        points,
                        out _);

                Vector2 capturedPoint = localMouse;
                int capturedIndex = insertIndex;

                GenericMenu menu =
                    new GenericMenu();

                menu.AddItem(
                    new GUIContent("Tambah Titik di Sini"),
                    false,
                    () =>
                    {
                        Undo.RecordObject(
                            script,
                            "Add Button Border Track Point");

                        int safeIndex =
                            Mathf.Clamp(
                                capturedIndex,
                                0,
                                points.Count);

                        points.Insert(
                            safeIndex,
                            capturedPoint);

                        EditorUtility.SetDirty(script);
                        SceneView.RepaintAll();
                    });

                menu.ShowAsContext();

                // Sangat penting: hentikan event agar Unity
                // tidak membuka menu Cut/Copy/Paste.
                e.Use();
                GUIUtility.hotControl = 0;
                GUIUtility.keyboardControl = 0;
                return;
            }
        }

        // =============================================================
        // SHIFT + KLIK TITIK = HAPUS TITIK
        // Diproses SEBELUM FreeMoveHandle supaya handle tidak
        // mengambil alih klik lebih dulu.
        // =============================================================
        if (e.type == EventType.MouseDown &&
            e.button == 0 &&
            e.shift &&
            points.Count > 2)
        {
            int hitIndex = FindPointNearMouse(
                rect,
                points,
                e.mousePosition,
                14f);

            if (hitIndex >= 0)
            {
                Undo.RecordObject(
                    script,
                    "Delete Button Border Track Point");

                points.RemoveAt(hitIndex);

                EditorUtility.SetDirty(script);
                SceneView.RepaintAll();

                e.Use();
                GUIUtility.hotControl = 0;
                GUIUtility.keyboardControl = 0;
                return;
            }
        }

        // =============================================================
        // DRAG TITIK = PINDAHKAN TITIK
        // =============================================================
        for (int i = 0; i < points.Count; i++)
        {
            Vector3 world =
                rect.TransformPoint(points[i]);

            float handleWorldSize =
                HandleUtility.GetHandleSize(world) *
                Mathf.Max(
                    0.08f,
                    script.HandleSize / 80f);

            Handles.color =
                script.EditorPointColor;

            EditorGUI.BeginChangeCheck();

            Vector3 moved =
                Handles.FreeMoveHandle(
                    world,
                    handleWorldSize,
                    Vector3.zero,
                    Handles.DotHandleCap);

            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(
                    script,
                    "Move Button Border Track Point");

                Vector3 local =
                    rect.InverseTransformPoint(moved);

                points[i] =
                    new Vector2(
                        local.x,
                        local.y);

                EditorUtility.SetDirty(script);
                SceneView.RepaintAll();
            }

            Handles.color =
                script.EditorTrackColor;

            Handles.Label(
                world +
                Vector3.up * (handleWorldSize * 1.2f),
                i.ToString());
        }
    }

    private static int FindPointNearMouse(
        RectTransform rect,
        List<Vector2> points,
        Vector2 guiMouse,
        float maxPixelDistance)
    {
        int bestIndex = -1;
        float bestDistance = maxPixelDistance;

        for (int i = 0; i < points.Count; i++)
        {
            Vector3 world =
                rect.TransformPoint(points[i]);

            Vector2 guiPoint =
                HandleUtility.WorldToGUIPoint(world);

            float distance =
                Vector2.Distance(
                    guiMouse,
                    guiPoint);

            if (distance <= bestDistance)
            {
                bestDistance = distance;
                bestIndex = i;
            }
        }

        return bestIndex;
    }

    private static void DrawTrack(
        ButtonBorderLineGlowEditable script,
        RectTransform rect,
        List<Vector2> points)
    {
        int segmentCount =
            script.ClosedTrack
                ? points.Count
                : points.Count - 1;

        Handles.color =
            script.EditorTrackColor;

        for (int i = 0; i < segmentCount; i++)
        {
            int next =
                (i + 1) % points.Count;

            Vector3 a =
                rect.TransformPoint(points[i]);

            Vector3 b =
                rect.TransformPoint(points[next]);

            Handles.DrawAAPolyLine(
                4f,
                a,
                b);
        }
    }

    private static bool IsInsideTargetRect(
        RectTransform rect,
        Vector2 localPoint)
    {
        return rect.rect.Contains(localPoint);
    }

    private static Vector2 ScreenPointToTargetLocal(
        RectTransform rect,
        Vector2 guiPosition)
    {
        Vector2 screen =
            HandleUtility.GUIPointToScreenPixelCoordinate(
                guiPosition);

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rect,
            screen,
            null,
            out Vector2 local);

        return local;
    }

    private static int FindNearestSegmentInsertion(
        RectTransform rect,
        Vector2 localPoint,
        List<Vector2> points,
        out float distance)
    {
        int count = points.Count;

        distance = float.MaxValue;
        int bestIndex = count;

        for (int i = 0; i < count - 1; i++)
        {
            Vector2 a = points[i];
            Vector2 b = points[i + 1];

            Vector2 closest =
                ClosestPointOnSegment(
                    localPoint,
                    a,
                    b);

            float d =
                Vector2.Distance(
                    localPoint,
                    closest);

            if (d < distance)
            {
                distance = d;
                bestIndex = i + 1;
            }
        }

        if (points.Count > 2)
        {
            Vector2 a =
                points[count - 1];

            Vector2 b =
                points[0];

            Vector2 closest =
                ClosestPointOnSegment(
                    localPoint,
                    a,
                    b);

            float d =
                Vector2.Distance(
                    localPoint,
                    closest);

            if (d < distance)
            {
                distance = d;
                bestIndex = count;
            }
        }

        return bestIndex;
    }

    private static Vector2 ClosestPointOnSegment(
        Vector2 point,
        Vector2 a,
        Vector2 b)
    {
        Vector2 ab = b - a;

        float denominator =
            Vector2.Dot(ab, ab);

        if (denominator <= 0.000001f)
            return a;

        float t =
            Vector2.Dot(
                point - a,
                ab) /
            denominator;

        t = Mathf.Clamp01(t);

        return a + ab * t;
    }
}

#endif
