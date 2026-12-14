using Ethrakidz.Live2D;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Di scene yang punya Live2DExpressionTester (followHierarchyEye menyala): ikon mata Hierarchy pada karakter Live2D langsung
/// menyalakan/mematikan objeknya. Tanpa ini, karakter yang centang aktifnya mati tidak pernah muncul di Scene view walau ikon matanya
/// dibuka, sehingga terlihat seolah hanya satu karakter yang bisa tampil. Hanya bekerja di mode Edit, dan hanya saat ikon mata diubah.
/// </summary>
[InitializeOnLoad]
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Unity 7 siap: statis di sini aman/di-reset sendiri (lihat README)
public static class Live2DEyeSync
{
    static bool busy;

    static Live2DEyeSync() { SceneVisibilityManager.visibilityChanged += Sync; }

    static void Sync()
    {
        if (busy || EditorApplication.isPlayingOrWillChangePlaymode) return;
        var tester = Object.FindAnyObjectByType<Live2DExpressionTester>();
        if (tester == null || !tester.followHierarchyEye || tester.soloCharacter) return;
        busy = true;
        try
        {
            var vis = SceneVisibilityManager.instance;
            foreach (var v in Object.FindObjectsByType<Live2DCubismView>(FindObjectsInactive.Include))
            {
                var go = v.gameObject; bool want = !vis.IsHidden(go, false);
                if (go.activeSelf == want) continue;
                Undo.RecordObject(go, "Tampilkan/sembunyikan karakter Live2D");
                go.SetActive(want);
                EditorSceneManager.MarkSceneDirty(go.scene);
            }
        }
        finally { busy = false; }
    }
}
