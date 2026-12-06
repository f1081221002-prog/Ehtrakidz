using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Merender Canvas scene 'Live2D testing' dalam mode EDIT (tanpa Play) ke PNG, untuk memastikan karakter terlihat di editor.
/// Scene tidak diubah (Canvas hanya dialihkan sementara ke kamera uji lalu dikembalikan).
/// Batch: Unity -batchmode -executeMethod Live2DEditModeShot.Run -l2dShotOut &lt;file.png&gt; [-l2dShotH 1500] [-l2dOnly CHARACTER_X]
/// </summary>
public static class Live2DEditModeShot
{
    static string Arg(string n) { var a = System.Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == n) return a[i + 1]; return null; }

    public static void Run()
    {
        string outPath = Arg("-l2dShotOut") ?? "Temp/edit_mode_shot.png";
        int h = int.TryParse(Arg("-l2dShotH"), out int hh) ? hh : 1500;
        int w = int.TryParse(Arg("-l2dShotW"), out int ww) ? ww : 900;
        EditorSceneManager.OpenScene(Live2DRigBuilder.ScenePath, OpenSceneMode.Single);

        var canvas = Object.FindFirstObjectByType<Canvas>();
        string only = Arg("-l2dOnly");     // hanya untuk gambar ini; scene tidak disimpan
        if (only != null)
            foreach (var t in canvas.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("CHARACTER")) t.gameObject.SetActive(t.name == only);
        var oldMode = canvas.renderMode; var oldCam = canvas.worldCamera;

        var camGo = new GameObject("EditShotCam"); var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.2f, 0.2f, 0.25f, 1f);
        cam.transform.position = new Vector3(0, 0, -10);
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt;
        canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 10;
        Canvas.ForceUpdateCanvases();
        cam.Render();

        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = prev;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));
        File.WriteAllBytes(outPath, tex.EncodeToPNG());

        canvas.renderMode = oldMode; canvas.worldCamera = oldCam;
        Object.DestroyImmediate(camGo); rt.Release();
        Debug.Log("[Live2D] Edit-mode shot -> " + Path.GetFullPath(outPath));
    }
}
