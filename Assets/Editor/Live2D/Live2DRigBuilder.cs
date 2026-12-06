using System.Collections.Generic;
using Ethrakidz.Live2D;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menyiapkan objek CHARACTER menjadi rig Live2D:
///  - ukuran/posisi di Canvas: 620 x 1316 pada (0, 368)  (gambar asli 2170 x 4606 diskala 0.2857 di dalam "Rig")
///  - mask mata (iris/pupil/highlight dipangkas oleh bentuk Eye_White)
///  - menambahkan Live2DPart ke tiap layer, serta Live2DRig / Live2DAnimator / Live2DLipSync / Live2DDebugPanel
/// Aman dijalankan berulang (idempotent).
/// </summary>
public static class Live2DRigBuilder
{
    public static bool ResetTuningOnSetup = true;
    public const string ScenePath = "Assets/Scenes/Live2D testing.unity";
    public const string PrefabPath = "Assets/Prefabs/Ethrakidz_Live2D.prefab";

    public const float RigW = 2170f, RigH = 4606f;          // ukuran gambar asli
    public const float CharW = 620f, CharH = 1316f;         // ukuran di canvas
    public static readonly Vector2 CharPos = new Vector2(0f, 368f);

    [MenuItem("Tools/Ethrakidz/Live2D/Setup CHARACTER di scene terbuka")]
    public static void SetupMenu()
    {
        var go = FindCharacter();
        if (go == null)
        {
            EditorUtility.DisplayDialog("Live2D", "Objek bernama CHARACTER tidak ditemukan di scene yang terbuka.", "OK");
            return;
        }
        Setup(go);
        EditorSceneManager.MarkSceneDirty(go.scene);
        Selection.activeGameObject = go;
    }

    [MenuItem("Tools/Ethrakidz/Live2D/Preview pose diam (sembunyikan state alternatif)")]
    public static void PreviewRest()
    {
        var go = FindCharacter();
        if (go == null) return;
        var rig = go.GetComponent<Live2DRig>();
        if (rig == null) return;
        rig.ResetToDefaults();
        rig.Initialize();
        rig.Apply(true);
        Canvas.ForceUpdateCanvases();
        SceneView.RepaintAll();
    }

    /// <summary>Dipanggil dari command line: Unity -batchmode -executeMethod Live2DRigBuilder.BatchSetup</summary>
    public static void BatchSetup()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var go = FindCharacter();
        if (go == null) { Debug.LogError("[Live2D] CHARACTER tidak ditemukan"); EditorApplication.Exit(2); return; }
        if (PrefabUtility.IsPartOfPrefabInstance(go))
        {
            // Perubahan struktur (reparent, objek baru) harus dilakukan pada ISI PREFAB, bukan pada instance di scene.
            string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go);
            var contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Setup(contents);
                PrefabUtility.SaveAsPrefabAsset(contents, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
        }
        else
        {
            Setup(go);
            SavePrefab(go);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[Live2D] Setup selesai, prefab & scene disimpan.");
    }

    public static GameObject FindCharacter()
    {
        foreach (var rt in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include))
            if (rt.gameObject.name == "CHARACTER" && rt.gameObject.scene.IsValid()) return rt.gameObject;
        return null;
    }

    public static void Setup(GameObject character)
    {
        var charRt = (RectTransform)character.transform;
        int uiLayer = character.layer;

        // ---------- 1. Wadah "Rig" berisi gambar asli (2170x4606) ----------
        Transform rigT = charRt.Find("Rig");
        RectTransform rigRt;
        if (rigT == null)
        {
            var rigGo = new GameObject("Rig", typeof(RectTransform));
            rigGo.layer = uiLayer;
            rigRt = rigGo.GetComponent<RectTransform>();
            rigRt.SetParent(charRt, false);
            rigRt.anchorMin = rigRt.anchorMax = new Vector2(0.5f, 0.5f);
            rigRt.pivot = new Vector2(0.5f, 0.5f);
            rigRt.sizeDelta = new Vector2(RigW, RigH);
            rigRt.anchoredPosition = Vector2.zero;

            var kids = new List<Transform>();
            foreach (Transform c in charRt) if (c != rigRt) kids.Add(c);
            foreach (var k in kids) k.SetParent(rigRt, false); // anchor tengah => koordinat lokal tetap sama
            rigT = rigRt;
        }
        else rigRt = (RectTransform)rigT;

        // ---------- 2. Ukuran & posisi CHARACTER di canvas ----------
        charRt.anchorMin = charRt.anchorMax = new Vector2(0.5f, 0f);
        charRt.pivot = new Vector2(0.5f, 0.5f);
        charRt.sizeDelta = new Vector2(CharW, CharH);
        charRt.anchoredPosition = CharPos;
        charRt.localScale = Vector3.one;
        float s = CharW / RigW;
        rigRt.localScale = new Vector3(s, s, 1f);

        // Canvas bertingkat: perubahan mesh tiap frame tidak memicu rebuild seluruh UI game.
        var canvas = character.GetComponent<Canvas>();
        if (canvas == null) canvas = character.AddComponent<Canvas>();
        canvas.overrideSorting = false;

        // ---------- 3. Mask mata ----------
        foreach (string side in new[] { "L", "R" })
        {
            var white = FindDeep(rigRt, "Eye_White_" + side) as RectTransform;
            if (white == null) continue;
            foreach (string n in new[] { "Iris_", "Pupil_", "Eye_Highlight_" })
            {
                var t = FindDeep(rigRt, n + side) as RectTransform;
                if (t == null || t.parent == white) continue;
                Vector2 old = t.anchoredPosition;
                t.SetParent(white, false);
                t.anchoredPosition = old - white.anchoredPosition; // sama-sama anchor tengah di EYES
            }
            var mask = white.GetComponent<Mask>();
            if (mask == null) mask = white.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;
        }

        // ---------- 3a. Back_Hair dihapus (permintaan): kepala hanya memakai Front_Hair, Bangs, dst. ----------
        var hairBack = FindDeep(rigRt, "HAIR_BACK");
        if (hairBack != null) Object.DestroyImmediate(hairBack.gameObject);

        // ---------- 3a2. Mulut tertutup tanpa gigi (bibir rapat) menggantikan sprite plat asli ----------
        var closedSprite = EnsureSprite("Assets/Design/Live2D/Underlay/Mouth_Closed.png");
        var mouthOrig = FindDeep(rigRt, "Mouth_Original");
        if (closedSprite != null && mouthOrig != null)
        {
            var mi = mouthOrig.GetComponent<Image>();
            if (mi != null) mi.sprite = closedSprite;
        }

        // ---------- 3a3. Side_Hair_L/R digambar DI BELAKANG kepala & badan: ujung atas yang terpotong tersembunyi di balik panel rahang/telinga ----------
        int sideIdx = 1;
        foreach (string sn in new[] { "Side_Hair_L", "Side_Hair_R" })
        {
            var st = FindDeep(rigRt, sn) as RectTransform;
            if (st == null) continue;
            if (st.parent != rigRt) st.SetParent(rigRt, true);   // posisi dunia dipertahankan (skala sama)
            st.SetSiblingIndex(sideIdx++);
        }

        // ---------- 3b. Layer tambalan (underlay) agar gerak tidak membuka area kosong ----------
        // Head_Fill harus berada DI BELAKANG BODY (leher/pakaian) - tepat setelah HAIR_BACK - supaya tidak menimpa panel leher.
        EnsureUnderlay(rigRt, "Head_Fill", "Assets/Design/Live2D/Underlay/Head_Fill.png", null, 560f, 60f, 0);

        // ---------- 3c. Collar_Front: salinan sisi DEPAN kerah (sayap merah + garis emas V) di atas Neck, supaya leher selalu berada di dalam kerah ----------
        EnsureUnderlay(rigRt, "Collar_Front", "Assets/Design/Live2D/Underlay/Collar_Front.png", "BODY", 822f, 879f, 9999);

        // ---------- 4. Live2DPart di setiap layer ----------
        foreach (var img in rigRt.GetComponentsInChildren<Image>(true))
        {
            img.raycastTarget = false; // dekorasi saja; jangan menghalangi klik UI game
            var part = img.GetComponent<Live2DPart>();
            if (part == null) part = img.gameObject.AddComponent<Live2DPart>();
            var r = img.rectTransform.rect;
            float big = Mathf.Max(r.width, r.height);
            part.cellSize = big > 1500f ? 96f : big > 600f ? 56f : big > 150f ? 34f : 24f;
            EditorUtility.SetDirty(part);
        }

        // ---------- 5. Komponen kontrol ----------
        var rig = character.GetComponent<Live2DRig>();
        bool newRig = rig == null;
        if (newRig) rig = character.AddComponent<Live2DRig>();
        rig.rigRoot = rigRt;
        if (newRig) rig.ResetToDefaults();
        if (ResetTuningOnSetup) rig.tuning = new Live2DTuning(); // nilai rig dimiliki kode; hindari nilai lama yang basi di prefab

        var lip = character.GetComponent<Live2DLipSync>();
        if (lip != null && ResetTuningOnSetup) { Object.DestroyImmediate(lip); lip = null; } // default kecepatan bicara dimiliki kode
        if (lip == null) lip = character.AddComponent<Live2DLipSync>();

        var anim = character.GetComponent<Live2DAnimator>();
        if (anim != null && ResetTuningOnSetup) { Object.DestroyImmediate(anim); anim = null; } // default fisika/gerak dimiliki kode
        if (anim == null) anim = character.AddComponent<Live2DAnimator>();
        anim.rig = rig;
        anim.lipSync = lip;

        var dbg = character.GetComponent<Live2DDebugPanel>();
        if (dbg == null) dbg = character.AddComponent<Live2DDebugPanel>();
        dbg.animator = anim;

        EditorUtility.SetDirty(rig);
        EditorUtility.SetDirty(anim);
        EditorUtility.SetDirty(lip);
        EditorUtility.SetDirty(dbg);
        EditorUtility.SetDirty(character);
        Debug.Log("[Live2D] Setup CHARACTER selesai: " + CharW + "x" + CharH + " @ " + CharPos);
    }

    static Sprite EnsureSprite(string assetPath)
    {
        var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp == null) { Debug.LogWarning("[Live2D] Sprite tidak ditemukan: " + assetPath); return null; }
        if (imp.textureType != TextureImporterType.Sprite || imp.alphaIsTransparency == false || imp.mipmapEnabled)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.maxTextureSize = 2048;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    /// <summary>
    /// Membuat objek Image untuk sprite tambalan di bawah grup 'groupName'.
    /// (offsetX, offsetY) = pojok kiri-atas sprite di character space (piksel gambar asli, Y ke bawah).
    /// </summary>
    static void EnsureUnderlay(RectTransform rigRt, string objName, string assetPath, string groupName, float offsetX, float offsetY, int siblingIndex)
    {
        // groupName == null -> langsung di bawah Rig
        RectTransform parent = groupName == null ? rigRt : FindDeep(rigRt, groupName) as RectTransform;
        if (parent == null) return;

        var sprite = EnsureSprite(assetPath);
        if (sprite == null) return;

        var existing = FindDeep(rigRt, objName) as RectTransform;
        RectTransform rt = existing;
        if (rt == null)
        {
            var go = new GameObject(objName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = parent.gameObject.layer;
            rt = (RectTransform)go.transform;
        }
        // (re)parent: memindahkan underlay lama ke tempat yang benar bila sebelumnya berada di grup lain
        if (rt.parent != parent) rt.SetParent(parent, false);
        rt.SetSiblingIndex(siblingIndex);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        float w = sprite.rect.width, h = sprite.rect.height;
        rt.sizeDelta = new Vector2(w, h);
        // pusat sprite di rig-local, lalu relatif terhadap pusat parent
        Vector2 centerRig = new Vector2(offsetX + w * 0.5f - RigW * 0.5f, RigH * 0.5f - (offsetY + h * 0.5f));
        rt.anchoredPosition = centerRig - parent.anchoredPosition;
        var img = rt.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
    }

    public static void BatchSavePrefab()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var go = FindCharacter();
        if (go == null) { Debug.LogError("[Live2D] CHARACTER tidak ditemukan"); EditorApplication.Exit(2); return; }
        SavePrefab(go);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    public static void SavePrefab(GameObject character)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(character)) return;
        PrefabUtility.SaveAsPrefabAssetAndConnect(character, PrefabPath, InteractionMode.AutomatedAction);
        Debug.Log("[Live2D] Prefab disimpan: " + PrefabPath);
    }

    static Transform FindDeep(Transform root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }
}
