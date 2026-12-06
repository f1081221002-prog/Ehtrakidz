using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Ethrakidz.Live2D;

/// <summary>
/// Uji Play berulang dalam satu sesi Editor (Domain Reload mati -> static bertahan antar Play).
/// Batch: Unity -batchmode -executeMethod Live2DMultiPlayTest.Run -l2dMultiOut &lt;folder&gt; [-l2dMultiCount 3]   (tanpa -quit)
/// Menyimpan RenderTexture tiap Play ke play_N.png dan mencatat berapa piksel terisi.
/// </summary>
[InitializeOnLoad]
public static class Live2DMultiPlayTest
{
    const string KeyOut = "L2DMulti_Out", KeyN = "L2DMulti_N", KeyMax = "L2DMulti_Max";
    static double playStart; static bool shotDone;

    static Live2DMultiPlayTest()
    {
        EditorApplication.playModeStateChanged += OnState;
        EditorApplication.update += Update;
    }

    static string Arg(string n) { var a = System.Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == n) return a[i + 1]; return null; }

    public static void Run()
    {
        SessionState.SetString(KeyOut, Arg("-l2dMultiOut") ?? "Temp/multiplay");
        SessionState.SetInt(KeyN, 0);
        SessionState.SetInt(KeyMax, int.TryParse(Arg("-l2dMultiCount"), out int c) ? c : 3);
        EditorSceneManager.OpenScene(Live2DRigBuilder.ScenePath, OpenSceneMode.Single);
        EditorApplication.EnterPlaymode();
    }

    static void OnState(PlayModeStateChange s)
    {
        if (string.IsNullOrEmpty(SessionState.GetString(KeyOut, ""))) return;
        if (s == PlayModeStateChange.EnteredPlayMode) { playStart = EditorApplication.timeSinceStartup; shotDone = false; }
        if (s == PlayModeStateChange.EnteredEditMode)
        {
            if (SessionState.GetInt(KeyN, 0) >= SessionState.GetInt(KeyMax, 3)) EditorApplication.Exit(0);
            else EditorApplication.EnterPlaymode();
        }
    }

    static void Update()
    {
        if (!EditorApplication.isPlaying || shotDone || string.IsNullOrEmpty(SessionState.GetString(KeyOut, ""))) return;
        if (EditorApplication.timeSinceStartup - playStart < 4.0) return;
        shotDone = true;
        int n = SessionState.GetInt(KeyN, 0) + 1; SessionState.SetInt(KeyN, n);
        var view = Live2DCubismView.FindTarget();
        int filled = -1;
        if (view != null && view.Texture != null)
        {
            var rt = view.Texture; var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply(); RenderTexture.active = prev;
            filled = 0; foreach (var p in tex.GetPixels32()) if (p.a > 0) filled++;
            var dir = SessionState.GetString(KeyOut, ""); Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, "play_" + n + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
        if (view != null && view.Model != null)
        {
            var m = view.Model; var d0 = m.Drawables[0]; var cr = d0.GetComponent<Live2D.Cubism.Rendering.CubismRenderer>();
            var cam = view.StageCamera; var cd = cam != null ? cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() : null;
            Debug.Log("[L2DMulti] revived=" + m.IsRevived + " drawables=" + m.Drawables.Length + " d0.verts=" + d0.VertexPositions.Length + " rendMesh=" + (cr != null && cr.Mesh != null ? cr.Mesh.vertexCount : -1)
                + " meshRendererEnabled=" + (cr != null && cr.MeshRenderer != null && cr.MeshRenderer.enabled) + " camEnabled=" + (cam != null && cam.enabled) + " camTarget=" + (cam != null && cam.targetTexture != null)
                + " renderer=" + (cd != null && cd.scriptableRenderer != null ? cd.scriptableRenderer.GetType().Name : "null") + " pos=" + m.transform.position + " camPos=" + (cam != null ? cam.transform.position.ToString() : "-")
                + " group=" + Live2D.Cubism.Rendering.CubismRenderControllerGroup.GetInstance().RenderControllers.Length + " rcEnabled=" + m.GetComponent<Live2D.Cubism.Rendering.CubismRenderController>().enabled
                + " stage=" + (view.transform.parent != null));
        }
        Debug.Log("[L2DMulti] play #" + n + " piksel terisi=" + filled + " view=" + (view != null));
        EditorApplication.ExitPlaymode();
    }
}
