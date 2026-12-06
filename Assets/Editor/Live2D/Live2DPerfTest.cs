using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Ethrakidz.Live2D;

/// <summary>
/// Ukur kinerja frame saat Play: Unity -batchmode -executeMethod Live2DPerfTest.Run -l2dPerfOut file.txt [-l2dPerfSecs 25]   (tanpa -quit)
/// Mencatat distribusi waktu frame, alokasi GC per frame, dan biaya Live2DCubismFx.
/// </summary>
[InitializeOnLoad]
public static class Live2DPerfTest
{
    static bool on; static double t0; static readonly System.Collections.Generic.List<float> ft = new System.Collections.Generic.List<float>();
    // ---- deteksi lompatan (diskontinuitas) parameter antar-frame
    static float[] prevP, prevD; static readonly System.Text.StringBuilder jumps = new System.Text.StringBuilder(); static int jumpCount;
    static void SampleJumps(double el)
    {
        var v = Live2DCubismView.FindTarget(); if (v == null || v.Model == null) return;
        var ps = v.Model.Parameters; float dt = Time.unscaledDeltaTime; if (prevP == null || prevP.Length != ps.Length) { prevP = new float[ps.Length]; for (int i = 0; i < ps.Length; i++) prevP[i] = ps[i].Value; return; }
        for (int i = 0; i < ps.Length; i++)
        {
            float range = ps[i].MaximumValue - ps[i].MinimumValue, d = Mathf.Abs(ps[i].Value - prevP[i]);
            // lompatan = perubahan > 12% rentang dalam satu frame (di ~150 fps itu > 18 rentang/detik)
            if (d > 0.12f * range && jumpCount < 60 && ps[i].Id != "ParamEyeLOpen" && ps[i].Id != "ParamEyeROpen") { jumps.AppendLine("t=" + (el - 4.0).ToString("0.00") + " " + ps[i].Id + " " + prevP[i].ToString("0.00") + " -> " + ps[i].Value.ToString("0.00") + " (dt=" + (dt * 1000f).ToString("0") + "ms)"); jumpCount++; }
            prevP[i] = ps[i].Value;
        }
        if (v.Fx != null)
        {
            var c = v.Fx.DebugCentroids();
            if (prevD == null || prevD.Length != c.Length) prevD = (float[])c.Clone();
            for (int i = 0; i < c.Length; i += 2)
            {
                float d = Mathf.Sqrt((c[i] - prevD[i]) * (c[i] - prevD[i]) + (c[i + 1] - prevD[i + 1]) * (c[i + 1] - prevD[i + 1]));
                if (d > 0.012f && jumpCount < 60) { jumps.AppendLine("t=" + (el - 4.0).ToString("0.00") + " mesh#" + (i / 2) + " loncat " + (d * 1447f).ToString("0") + "px kanvas (dt=" + (dt * 1000f).ToString("0") + "ms)"); jumpCount++; }
            }
            prevD = (float[])c.Clone();
        }
    }

    static int lastFrame = -1; static long lastMono, grown; static int lastGc, growFrames;
    static int gc0; static long alloc0, allocPrev; static double allocMax; static string outPath; static float secs = 25f; static int frames;

    static Live2DPerfTest() { EditorApplication.update += Update; }
    static string Arg(string n) { var a = System.Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == n) return a[i + 1]; return null; }

    public static void Run()
    {
        outPath = Arg("-l2dPerfOut") ?? "Temp/perf.txt"; if (float.TryParse(Arg("-l2dPerfSecs"), out float s)) secs = s;
        EditorSceneManager.OpenScene(Live2DRigBuilder.ScenePath, OpenSceneMode.Single);
        var args = System.Environment.GetCommandLineArgs();
        foreach (var v in Object.FindObjectsByType<Live2DCubismView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (System.Array.IndexOf(args, "-l2dPerfNoFx") >= 0) v.secondaryMotion = false;
        if (System.Array.IndexOf(args, "-l2dPerfNoPanel") >= 0)
            foreach (var d in Object.FindObjectsByType<Live2DDebugPanel>(FindObjectsInactive.Include, FindObjectsSortMode.None)) d.enabled = false;
        if (System.Array.IndexOf(args, "-l2dSolo") >= 0)     // hanya karakter -l2dChar yang aktif (di memori saja, scene tidak disimpan)
        {
            var spec = Live2DCubismSetup.FromArgs();
            foreach (var v in Object.FindObjectsByType<Live2DCubismView>(FindObjectsInactive.Include, FindObjectsSortMode.None)) v.gameObject.SetActive(v.gameObject.name == spec.objectName);
        }
        on = true; EditorApplication.EnterPlaymode();
    }

    static void Update()
    {
        if (!on || !EditorApplication.isPlaying) return;
        if (t0 == 0) { t0 = EditorApplication.timeSinceStartup; return; }
        double el = EditorApplication.timeSinceStartup - t0;
        if (el < 4.0) { gc0 = System.GC.CollectionCount(0); alloc0 = allocPrev = System.GC.GetTotalMemory(false); Live2DCubismFx.perfTickMs = Live2DCubismFx.perfModifyMs = 0; Live2DCubismFx.perfTicks = Live2DCubismFx.perfModifies = 0; ft.Clear(); frames = 0; return; }
        if (Time.frameCount == lastFrame) return; lastFrame = Time.frameCount;
        ft.Add(Time.unscaledDeltaTime * 1000f); frames++; SampleJumps(el);
        { long m = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong(); int gcc = System.GC.CollectionCount(0); if (gcc == lastGc && m > lastMono) { grown += m - lastMono; growFrames++; } lastMono = m; lastGc = gcc; }
        long a = System.GC.GetTotalMemory(false); allocMax = System.Math.Max(allocMax, a - allocPrev); allocPrev = a;
        if (el < 4.0 + secs) return;
        ft.Sort(); float P(float q) { return ft[Mathf.Min(ft.Count - 1, (int)(q * ft.Count))]; }
        int over50 = 0, over100 = 0; foreach (var f in ft) { if (f > 50) over50++; if (f > 100) over100++; }
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("frames=" + ft.Count + " avg=" + (secs * 1000f / ft.Count).ToString("0.00") + "ms p50=" + P(0.5f).ToString("0.00") + " p95=" + P(0.95f).ToString("0.00") + " p99=" + P(0.99f).ToString("0.00") + " max=" + ft[ft.Count - 1].ToString("0.00") + " >50ms=" + over50 + " >100ms=" + over100);
        sb.AppendLine("GC gen0 collections=" + (System.GC.CollectionCount(0) - gc0) + " alloc/frame(avg)=" + ((System.GC.GetTotalMemory(false) - alloc0) / (double)frames / 1024.0).ToString("0.0") + "KB max=" + (allocMax / 1024.0).ToString("0.0") + "KB");
        sb.AppendLine("Fx.Tick avg=" + (Live2DCubismFx.perfTickMs / Mathf.Max(1, Live2DCubismFx.perfTicks)).ToString("0.000") + "ms  Fx.Modify total/frame=" + (Live2DCubismFx.perfModifyMs / Mathf.Max(1, Live2DCubismFx.perfTicks)).ToString("0.000") + "ms (calls/frame=" + (Live2DCubismFx.perfModifies / (float)Mathf.Max(1, Live2DCubismFx.perfTicks)).ToString("0.0") + ")");
        sb.AppendLine("Mono growth/frame (tanpa GC) = " + (grown / (double)Mathf.Max(1, growFrames) / 1024.0).ToString("0.00") + " KB");
        sb.AppendLine("Dangle: ayunan maks = " + Live2DCubismFx.dbgMaxTh.ToString("0.0") + " deg, lag ujung maks = " + Live2DCubismFx.dbgMaxLag.ToString("0.0") + " deg");
        sb.AppendLine("LOMPATAN terdeteksi: " + jumpCount); sb.Append(jumps.ToString());
        File.WriteAllText(outPath, sb.ToString()); Debug.Log("[L2DPerf]\n" + sb);
        EditorApplication.Exit(0);
    }
}
