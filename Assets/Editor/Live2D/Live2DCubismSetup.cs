using System.Linq;
using Ethrakidz.Live2D;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// Menyiapkan tampilan model Cubism asli di scene:
///  1. mendaftarkan 'CubismURPRenderer' ke daftar renderer URP Asset (tidak mengubah renderer 2D game)
///  2. membuat prefab Assets/Prefabs/Ethrakidz_Live2D_Cubism.prefab (620x1316 @ y=368, RawImage + Live2DAnimator + Live2DCubismView)
///  3. menaruhnya di scene 'Live2D testing' dan menonaktifkan CHARACTER versi rig C# (tetap ada sebagai cadangan)
/// Idempotent. Batch: Unity -batchmode -executeMethod Live2DCubismSetup.BatchSetup
/// </summary>
public static class Live2DCubismSetup
{
    const string UrpAssetPath = "Assets/Settings/UniversalRP.asset";
    const string CubismRendererPath = "Assets/Live2D/Cubism/Rendering/URP/CubismURPRenderer.asset";
    public const string ViewPrefabPath = "Assets/Prefabs/Ethrakidz_Live2D_Cubism.prefab";

    /// <summary>Satu karakter Cubism: lokasi model, prefab tampilan, ukuran kanvas UI, dan peta Fx.</summary>
    public class CharSpec
    {
        public string key, modelDir, modelName, viewPrefab, objectName, fxMap; public Vector2 size, pos; public int textureHeight;
        public bool mirror;      // tampilan dicerminkan mendatar (karakter menghadap arah sebaliknya dari gambar sumber)
        public string ModelPrefab { get { return modelDir + "/" + modelName + ".prefab"; } }
        public string Model3 { get { return modelDir + "/" + modelName + ".model3.json"; } }
        public string Preview { get { return modelDir + "/" + key + "_Preview.png"; } }
    }
    public static readonly CharSpec Ethrakidz = new CharSpec { key = "Ethrakidz", modelDir = "Assets/Live2D/Models/Ethrakidz", modelName = "Ethrakidz_Cubism", viewPrefab = ViewPrefabPath, objectName = "CHARACTER_Cubism", fxMap = "Ethrakidz_FxMap", size = new Vector2(620, 1316), pos = new Vector2(0, 368), textureHeight = 2632 };
    public static readonly CharSpec Used8 = new CharSpec { key = "Used8", modelDir = "Assets/Live2D/Models/Used8", modelName = "Used8_Cubism", viewPrefab = "Assets/Prefabs/Used8_Live2D_Cubism.prefab", objectName = "CHARACTER_Used8", fxMap = "Used8_FxMap", size = new Vector2(568, 1154), pos = new Vector2(0, 368), textureHeight = 2308 };
    public static readonly CharSpec Used3 = new CharSpec { key = "Used3", modelDir = "Assets/Live2D/Models/Used3", modelName = "Used3_Cubism", viewPrefab = "Assets/Prefabs/Used3_Live2D_Cubism.prefab", objectName = "CHARACTER_Used3", fxMap = "Used3_FxMap", size = new Vector2(590, 1326), pos = new Vector2(0, 368), textureHeight = 2652 };
    public static readonly CharSpec Used1 = new CharSpec { key = "Used1", modelDir = "Assets/Live2D/Models/Used1", modelName = "Used1_Cubism", viewPrefab = "Assets/Prefabs/Used1_Live2D_Cubism.prefab", objectName = "CHARACTER_Used1", fxMap = "Used1_FxMap", size = new Vector2(760, 1265), pos = new Vector2(0, 368), textureHeight = 2530 };
    public static readonly CharSpec Used2 = new CharSpec { key = "Used2", modelDir = "Assets/Live2D/Models/Used2", modelName = "Used2_Cubism", viewPrefab = "Assets/Prefabs/Used2_Live2D_Cubism.prefab", objectName = "CHARACTER_Used2", fxMap = "Used2_FxMap", size = new Vector2(684, 1265), pos = new Vector2(0, 368), textureHeight = 2530 };
    public static readonly CharSpec Used4 = new CharSpec { key = "Used4", modelDir = "Assets/Live2D/Models/Used4", modelName = "Used4_Cubism", viewPrefab = "Assets/Prefabs/Used4_Live2D_Cubism.prefab", objectName = "CHARACTER_Used4", fxMap = "Used4_FxMap", size = new Vector2(633, 1265), pos = new Vector2(0, 368), textureHeight = 2530 };
    public static readonly CharSpec Used7 = new CharSpec { key = "Used7", modelDir = "Assets/Live2D/Models/Used7", modelName = "Used7_Cubism", viewPrefab = "Assets/Prefabs/Used7_Live2D_Cubism.prefab", objectName = "CHARACTER_Used7", fxMap = "Used7_FxMap", size = new Vector2(633, 1265), pos = new Vector2(0, 368), textureHeight = 2530 };
    public static readonly CharSpec MCM1 = new CharSpec { key = "MCM1", modelDir = "Assets/Live2D/Models/MCM1", modelName = "MCM1_Cubism", viewPrefab = "Assets/Prefabs/MCM1_Live2D_Cubism.prefab", objectName = "CHARACTER_MCM1", fxMap = "MCM1_FxMap", size = new Vector2(633, 1265), pos = new Vector2(0, 368), textureHeight = 2530 };
    public static readonly CharSpec MCM2 = new CharSpec { key = "MCM2", modelDir = "Assets/Live2D/Models/MCM2", modelName = "MCM2_Cubism", viewPrefab = "Assets/Prefabs/MCM2_Live2D_Cubism.prefab", objectName = "CHARACTER_MCM2", fxMap = "MCM2_FxMap", size = new Vector2(633, 1265), pos = new Vector2(0, 368), textureHeight = 2530 };
    public static readonly CharSpec MCM3 = new CharSpec { key = "MCM3", modelDir = "Assets/Live2D/Models/MCM3", modelName = "MCM3_Cubism", viewPrefab = "Assets/Prefabs/MCM3_Live2D_Cubism.prefab", objectName = "CHARACTER_MCM3", fxMap = "MCM3_FxMap", size = new Vector2(633, 1265), pos = new Vector2(0, 368), textureHeight = 2530 };
    public static readonly CharSpec MCF1 = new CharSpec { key = "MCF1", modelDir = "Assets/Live2D/Models/MCF1", modelName = "MCF1_Cubism", viewPrefab = "Assets/Prefabs/MCF1_Live2D_Cubism.prefab", objectName = "CHARACTER_MCF1", fxMap = "MCF1_FxMap", size = new Vector2(633, 1265), pos = new Vector2(0, 368), textureHeight = 2530, mirror = true };
    public static readonly CharSpec MCF2 = new CharSpec { key = "MCF2", modelDir = "Assets/Live2D/Models/MCF2", modelName = "MCF2_Cubism", viewPrefab = "Assets/Prefabs/MCF2_Live2D_Cubism.prefab", objectName = "CHARACTER_MCF2", fxMap = "MCF2_FxMap", size = new Vector2(633, 1265), pos = new Vector2(0, 368), textureHeight = 2530 };
    public static readonly CharSpec MCF3 = new CharSpec { key = "MCF3", modelDir = "Assets/Live2D/Models/MCF3", modelName = "MCF3_Cubism", viewPrefab = "Assets/Prefabs/MCF3_Live2D_Cubism.prefab", objectName = "CHARACTER_MCF3", fxMap = "MCF3_FxMap", size = new Vector2(633, 1265), pos = new Vector2(0, 368), textureHeight = 2530 };
    static readonly CharSpec[] All = { Ethrakidz, Used8, Used3, Used1, Used2, Used4, Used7, MCM1, MCM2, MCM3, MCF1, MCF2, MCF3 };

    static string Arg(string n) { var a = System.Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == n) return a[i + 1]; return null; }
    /// <summary>Karakter terpilih dari argumen batch -l2dChar used8 (default Ethrakidz).</summary>
    public static CharSpec FromArgs() { var k = Arg("-l2dChar"); return All.FirstOrDefault(c => string.Equals(c.key, k, System.StringComparison.OrdinalIgnoreCase)) ?? Ethrakidz; }

    [MenuItem("Tools/Ethrakidz/Live2D/Cubism - pasang ke scene terbuka")]
    public static void MenuSetup() { Setup(Ethrakidz); }
    [MenuItem("Tools/Ethrakidz/Live2D/Cubism - pasang Used#3 ke scene terbuka")]
    public static void MenuSetupUsed3() { Setup(Used3); }
    [MenuItem("Tools/Ethrakidz/Live2D/Cubism - pasang Used#1 ke scene terbuka")]
    public static void MenuSetupUsed1() { Setup(Used1); }
    [MenuItem("Tools/Ethrakidz/Live2D/Cubism - pasang Used#2 ke scene terbuka")]
    public static void MenuSetupUsed2() { Setup(Used2); }
    [MenuItem("Tools/Ethrakidz/Live2D/Cubism - pasang Used#4 ke scene terbuka")]
    public static void MenuSetupUsed4() { Setup(Used4); }
    [MenuItem("Tools/Ethrakidz/Live2D/Cubism - pasang Used#7 ke scene terbuka")]
    public static void MenuSetupUsed7() { Setup(Used7); }
    [MenuItem("Tools/Ethrakidz/Live2D/Cubism - pasang MCM#1 ke scene terbuka")]
    public static void MenuSetupMCM1() { Setup(MCM1); }
    [MenuItem("Tools/Ethrakidz/Live2D/Cubism - pasang MCM#2 ke scene terbuka")]
    public static void MenuSetupMCM2() { Setup(MCM2); }
    [MenuItem("Tools/Ethrakidz/Live2D/Cubism - pasang MCM#3 ke scene terbuka")]
    public static void MenuSetupMCM3() { Setup(MCM3); }
    [MenuItem("Tools/Ethrakidz/Live2D/Cubism - pasang MCF#1 ke scene terbuka")]
    public static void MenuSetupMCF1() { Setup(MCF1); }
    [MenuItem("Tools/Ethrakidz/Live2D/Cubism - pasang MCF#2 ke scene terbuka")]
    public static void MenuSetupMCF2() { Setup(MCF2); }
    [MenuItem("Tools/Ethrakidz/Live2D/Cubism - pasang MCF#3 ke scene terbuka")]
    public static void MenuSetupMCF3() { Setup(MCF3); }
    [MenuItem("Tools/Ethrakidz/Live2D/Cubism - pasang Used#8 ke scene terbuka")]
    public static void MenuSetupUsed8() { Setup(Used8); }

    public static void BatchSetup()
    {
        var scene = EditorSceneManager.OpenScene(Live2DRigBuilder.ScenePath, OpenSceneMode.Single);
        Setup(FromArgs());
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    /// <summary>Batch: terapkan ukuran & posisi bawaan karakter ke objek yang sudah ada di scene (mis. setelah kanvas model berubah). Status aktif tidak diubah.
    /// Unity -batchmode -quit -executeMethod Live2DCubismSetup.BatchApplyRect -l2dChar used1</summary>
    public static void BatchApplyRect()
    {
        var scene = EditorSceneManager.OpenScene(Live2DRigBuilder.ScenePath, OpenSceneMode.Single);
        var c = FromArgs(); var go = FindIncludingInactive(c.objectName);
        if (go != null)
        {
            var rt = (RectTransform)go.transform; rt.sizeDelta = c.size; rt.anchoredPosition = c.pos;
            PrefabUtility.RecordPrefabInstancePropertyModifications(rt);
        }
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
    }

    /// <summary>Batch: aktif/sembunyikan satu karakter di berkas scene. Unity -batchmode -quit -executeMethod Live2DCubismSetup.BatchSetActive -l2dChar used8 -l2dActive 0</summary>
    public static void BatchSetActive()
    {
        var scene = EditorSceneManager.OpenScene(Live2DRigBuilder.ScenePath, OpenSceneMode.Single);
        var go = FindIncludingInactive(FromArgs().objectName);
        if (go != null) go.SetActive(Arg("-l2dActive") != "0");
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
    }

    /// <summary>Pasang karakter c di scene. Status aktif objek yang sudah ada TIDAK diubah.</summary>
    static void Setup(CharSpec c)
    {
        int rendererIndex = RegisterRenderer();
        var prefab = BuildViewPrefab(c, rendererIndex);

        // taruh di scene
        var canvas = Object.FindFirstObjectByType<Canvas>();
        var existing = FindIncludingInactive(c.objectName);
        bool createdNow = false;
        if (existing == null && canvas != null)
        {
            existing = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvas.transform);
            existing.name = c.objectName;
            createdNow = true;
        }
        // Status aktif/sembunyi objek di scene MILIK USER: objek yang sudah ada tidak diubah (hide/unhide di Hierarchy dihormati).
        // Hanya objek yang baru dibuat yang aktif.
        if (c == Ethrakidz && createdNow) { var old = Live2DRigBuilder.FindCharacter(); if (old != null) old.SetActive(false); }   // rig C# lama tetap tersimpan sebagai cadangan
        EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[Live2D] Cubism terpasang: " + c.key + ". rendererIndex=" + rendererIndex + ", prefab=" + c.viewPrefab);
    }

    static GameObject FindIncludingInactive(string name)
    {
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == name && t.gameObject.scene.IsValid()) return t.gameObject;
        return null;
    }

    static int RegisterRenderer()
    {
        var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
        var data = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(CubismRendererPath);
        if (urp == null || data == null) throw new System.Exception("URP asset atau CubismURPRenderer tidak ditemukan");
        var so = new SerializedObject(urp);
        var list = so.FindProperty("m_RendererDataList");
        for (int i = 0; i < list.arraySize; i++)
            if (list.GetArrayElementAtIndex(i).objectReferenceValue == data) return i;
        list.arraySize++;
        list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = data;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(urp);
        AssetDatabase.SaveAssets();
        return list.arraySize - 1;
    }

    /// <summary>Paksa import ulang model3.json (importer SDK hanya jalan bila model3.json berubah; moc3/tekstur saja tidak memicunya).</summary>
    public static void ReimportModel()
    {
        AssetDatabase.ImportAsset(FromArgs().Model3, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        AssetDatabase.SaveAssets();
        Debug.Log("[Live2D] Model di-import ulang.");
    }

    /// <summary>
    /// Gambar pose-diam karakter (dirender dari model Cubism sungguhan) untuk ditampilkan di Editor saat TIDAK Play,
    /// supaya posisi/ukuran karakter terhadap Canvas terlihat. Isinya premultiplied alpha -> jangan diubah pengaturan alfa-nya.
    /// </summary>
    static Texture2D EnsurePreviewTexture(string PreviewPath)
    {
        var imp = AssetImporter.GetAtPath(PreviewPath) as TextureImporter;
        if (imp == null) { Debug.LogWarning("[Live2D] Preview belum ada: " + PreviewPath + " (jalankan Tools/Live2DCubism/make_preview.py)"); return null; }
        if (imp.textureType != TextureImporterType.Default || imp.alphaIsTransparency || imp.mipmapEnabled || imp.textureCompression != TextureImporterCompression.Uncompressed || imp.maxTextureSize < 4096)
        {
            imp.textureType = TextureImporterType.Default;
            imp.alphaSource = TextureImporterAlphaSource.FromInput;
            imp.alphaIsTransparency = false;     // RGB apa adanya (sudah premultiplied)
            imp.mipmapEnabled = false;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.maxTextureSize = 4096;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(PreviewPath);
    }

    const string MaterialPath = "Assets/Code/Live2D/Cubism/Shaders/Live2DPremultipliedUI.mat";

    /// <summary>Material UI untuk RenderTexture Cubism (premultiplied alpha).</summary>
    static Material EnsurePremultipliedMaterial()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (mat != null) return mat;
        var shader = Shader.Find("Ethrakidz/Live2D Premultiplied UI");
        if (shader == null) throw new System.Exception("Shader 'Ethrakidz/Live2D Premultiplied UI' tidak ditemukan");
        mat = new Material(shader) { name = "Live2DPremultipliedUI" };
        AssetDatabase.CreateAsset(mat, MaterialPath);
        return mat;
    }

    static GameObject BuildViewPrefab(CharSpec c, int rendererIndex)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(c.ModelPrefab);
        if (model == null) throw new System.Exception("Model prefab tidak ada: " + c.ModelPrefab);

        var go = new GameObject(c.objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        go.layer = LayerMask.NameToLayer("UI");
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = c.size;
        rt.anchoredPosition = c.pos;
        var raw = go.GetComponent<RawImage>(); raw.raycastTarget = false; raw.color = Color.white;
        raw.material = EnsurePremultipliedMaterial();
        if (c.mirror) raw.uvRect = new Rect(1f, 0f, -1f, 1f);     // berlaku untuk preview mode Edit dan RenderTexture saat Play
        raw.texture = EnsurePreviewTexture(c.Preview);   // tampilan di Editor (mode Edit); saat Play diganti RenderTexture live

        var rig = go.AddComponent<Live2DRig>(); rig.rigRoot = rt; rig.ResetToDefaults();
        go.AddComponent<Live2DLipSync>();
        var anim = go.AddComponent<Live2DAnimator>();
        var dbg = go.AddComponent<Live2DDebugPanel>(); dbg.animator = anim;
        var view = go.AddComponent<Live2DCubismView>();
        view.modelPrefab = model; view.display = raw; view.rendererIndex = rendererIndex; view.fxMapName = c.fxMap; view.textureHeight = c.textureHeight;

        var saved = PrefabUtility.SaveAsPrefabAsset(go, c.viewPrefab);
        Object.DestroyImmediate(go);
        return saved;
    }
}
