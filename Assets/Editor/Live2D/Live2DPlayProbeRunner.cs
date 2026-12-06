using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>Command line: Unity -batchmode -executeMethod Live2DPlayProbeRunner.Run -l2dPlayProbe  (tanpa -quit)</summary>
public static class Live2DPlayProbeRunner
{
    public static void Run()
    {
        EditorSceneManager.OpenScene(Live2DRigBuilder.ScenePath, OpenSceneMode.Single);
        // Karakter yang diuji harus aktif selama Play (hanya di memori, scene tidak disimpan) - status di berkas scene tidak diubah.
        var spec = Live2DCubismSetup.FromArgs();
        foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
            if (t.name == spec.objectName) t.gameObject.SetActive(true);
        EditorApplication.EnterPlaymode();
    }
}
