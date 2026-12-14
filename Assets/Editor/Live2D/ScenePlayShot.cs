using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tangkap tampilan Game (backbuffer, resolusi asli) dari sebuah scene saat Play, untuk memeriksa kualitas gambar (aliasing/kompresi).
/// Unity -batchmode -executeMethod ScenePlayShot.Run -shotScene "Assets/Scenes/X.unity" -shotOut file.png [-shotSecs 4] [-shotW 1920 -shotH 1080]   (tanpa -quit)
/// </summary>
[InitializeOnLoad]
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Unity 7 siap: statis di sini aman/di-reset sendiri (lihat README)
public static class ScenePlayShot
{
    static string outPath; static double t0; static bool on, shot;
    static ScenePlayShot() { EditorApplication.update += Update; }
    static string Arg(string n) { var a = System.Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == n) return a[i + 1]; return null; }

    public static void Run()
    {
        outPath = Arg("-shotOut") ?? "Temp/play_shot.png";
        EditorSceneManager.OpenScene(Arg("-shotScene"), OpenSceneMode.Single);
        on = true; t0 = 0; shot = false; EditorApplication.EnterPlaymode();
    }

    static void Update()
    {
        if (!on || !EditorApplication.isPlaying) return;
        if (t0 == 0) { t0 = EditorApplication.timeSinceStartup; return; }
        float secs = float.TryParse(Arg("-shotSecs"), out float s) ? s : 4f;
        if (!shot && EditorApplication.timeSinceStartup - t0 > secs)
        {
            shot = true; Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));
            // Batch tidak punya jendela -> backbuffer tak bisa ditangkap. Canvas Overlay dialihkan ke kamera + RenderTexture 1920x1080 (kualitas tekstur/AA sama).
            int w = int.TryParse(Arg("-shotW"), out int ww) ? ww : 1920, h = int.TryParse(Arg("-shotH"), out int hh) ? hh : 1080;
            var cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32); var prevTarget = cam.targetTexture; cam.targetTexture = rt;
            foreach (var c in Object.FindObjectsByType<Canvas>())
                if (c.renderMode == RenderMode.ScreenSpaceOverlay) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1f; }
            Canvas.ForceUpdateCanvases(); cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = prev;
            if (float.TryParse(Arg("-shotDown"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float down) && down > 0f && down < 1f)
            {
                // Meniru Game view dengan Scale < 1: frame penuh diperkecil dengan filter bilinear (tanpa mipmap).
                int dw = Mathf.RoundToInt(w * down), dh = Mathf.RoundToInt(h * down);
                var small = new RenderTexture(dw, dh, 0, RenderTextureFormat.ARGB32); small.filterMode = FilterMode.Bilinear;
                Graphics.Blit(rt, small);
                RenderTexture.active = small; var t2 = new Texture2D(dw, dh, TextureFormat.RGBA32, false); t2.ReadPixels(new Rect(0, 0, dw, dh), 0, 0); t2.Apply(); RenderTexture.active = prev;
                tex = t2;
            }
            File.WriteAllBytes(Path.GetFullPath(outPath), tex.EncodeToPNG()); cam.targetTexture = prevTarget;
            Debug.Log("[ShotPlay] -> " + outPath + " " + w + "x" + h);
        }
        else if (shot && EditorApplication.timeSinceStartup - t0 > secs + 1.5) EditorApplication.Exit(File.Exists(outPath) ? 0 : 2);
    }
}
