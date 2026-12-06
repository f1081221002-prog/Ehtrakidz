using System;
using System.Collections.Generic;
using System.IO;
using Ethrakidz.Live2D;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Alat verifikasi: merender rig pada pose-pose ekstrem ke PNG RGBA (resolusi gambar asli 2170x4606)
/// supaya bisa dianalisis apakah ada area kosong yang "terbuka" saat bergerak.
/// Dijalankan lewat: Unity -batchmode -executeMethod Live2DRigValidator.BatchCapture -l2dOut &lt;folder&gt; [-l2dPoses nama1,nama2]
/// Juga tersedia dari menu untuk pose tunggal.
/// </summary>
public static class Live2DRigValidator
{
    struct Pose
    {
        public string name;
        public (L2D, float)[] set;
        public Pose(string name, params (L2D, float)[] set) { this.name = name; this.set = set; }
    }

    static List<Pose> BuildPoses()
    {
        var p = new List<Pose>();
        p.Add(new Pose("rest"));

        foreach (float v in new[] { -30f, 30f })
        {
            string s = v > 0 ? "p" : "n";
            p.Add(new Pose("angleX_" + s, (L2D.AngleX, v)));
            p.Add(new Pose("angleY_" + s, (L2D.AngleY, v)));
            p.Add(new Pose("angleZ_" + s, (L2D.AngleZ, v)));
        }
        foreach (float v in new[] { -15f, 15f })
        {
            string s = v > 0 ? "p" : "n";
            p.Add(new Pose("angleX15_" + s, (L2D.AngleX, v)));
            p.Add(new Pose("angleY15_" + s, (L2D.AngleY, v)));
            p.Add(new Pose("angleZ15_" + s, (L2D.AngleZ, v)));
        }
        p.Add(new Pose("angleXY_pp", (L2D.AngleX, 30f), (L2D.AngleY, 30f), (L2D.AngleZ, 30f)));
        p.Add(new Pose("angleXY_nn", (L2D.AngleX, -30f), (L2D.AngleY, -30f), (L2D.AngleZ, -30f)));
        p.Add(new Pose("angleXY_pn", (L2D.AngleX, 30f), (L2D.AngleY, -30f), (L2D.AngleZ, 30f)));
        p.Add(new Pose("angleXY_np", (L2D.AngleX, -30f), (L2D.AngleY, 30f), (L2D.AngleZ, -30f)));

        foreach (float v in new[] { -10f, 10f })
        {
            string s = v > 0 ? "p" : "n";
            p.Add(new Pose("bodyX_" + s, (L2D.BodyAngleX, v)));
            p.Add(new Pose("bodyZ_" + s, (L2D.BodyAngleZ, v)));
        }
        p.Add(new Pose("breath", (L2D.Breath, 1f)));
        p.Add(new Pose("body_all", (L2D.BodyAngleX, 10f), (L2D.BodyAngleZ, -10f), (L2D.Breath, 1f), (L2D.AngleZ, 30f), (L2D.AngleX, -30f)));

        foreach (float v in new[] { -6f, 6f })
        {
            string s = v > 0 ? "p" : "n";
            p.Add(new Pose("arms_" + s, (L2D.ArmL, v), (L2D.ArmR, v), (L2D.HandL, v), (L2D.HandR, v)));
            p.Add(new Pose("armsOpp_" + s, (L2D.ArmL, v), (L2D.ArmR, -v), (L2D.HandL, -v), (L2D.HandR, v)));
        }
        foreach (float v in new[] { -2f, 2f })
        {
            string s = v > 0 ? "p" : "n";
            p.Add(new Pose("arms2_" + s, (L2D.ArmL, v), (L2D.ArmR, v), (L2D.HandL, v * 1.5f), (L2D.HandR, v * 1.5f)));
            p.Add(new Pose("armsOpp2_" + s, (L2D.ArmL, v), (L2D.ArmR, -v), (L2D.HandL, -v * 1.5f), (L2D.HandR, v * 1.5f)));
        }
        foreach (float v in new[] { -9f, 9f })
        {
            string s = v > 0 ? "p" : "n";
            p.Add(new Pose("hair_" + s, (L2D.HairBack, v), (L2D.HairFront, v), (L2D.HairBangs, v), (L2D.HairStrands, v),
                (L2D.HairSideL, v), (L2D.HairSideR, v), (L2D.HairAccessory, v), (L2D.Ribbon, v)));
        }

        p.Add(new Pose("eyes_closed", (L2D.EyeLOpen, 0f), (L2D.EyeROpen, 0f)));
        p.Add(new Pose("eyes_half", (L2D.EyeLOpen, 0.5f), (L2D.EyeROpen, 0.5f)));
        p.Add(new Pose("eyes_quarter", (L2D.EyeLOpen, 0.2f), (L2D.EyeROpen, 0.2f)));
        p.Add(new Pose("gaze_left", (L2D.EyeBallX, -1f)));
        p.Add(new Pose("gaze_right", (L2D.EyeBallX, 1f)));
        p.Add(new Pose("gaze_up", (L2D.EyeBallY, 1f)));
        p.Add(new Pose("gaze_down", (L2D.EyeBallY, -1f)));
        p.Add(new Pose("gaze_ul_half", (L2D.EyeBallX, -1f), (L2D.EyeBallY, 1f), (L2D.EyeLOpen, 0.6f), (L2D.EyeROpen, 0.6f)));

        foreach (float v in new[] { 0.2f, 0.4f, 0.6f, 0.8f, 1f })
            p.Add(new Pose("mouth_" + (int)(v * 100), (L2D.MouthOpenY, v)));
        p.Add(new Pose("mouth_smile", (L2D.MouthForm, 1f)));
        p.Add(new Pose("mouth_pout", (L2D.MouthForm, -1f)));
        p.Add(new Pose("mouth_open_smile", (L2D.MouthOpenY, 0.7f), (L2D.MouthForm, 1f)));

        p.Add(new Pose("brow_up", (L2D.BrowLY, 1f), (L2D.BrowRY, 1f)));
        p.Add(new Pose("brow_down", (L2D.BrowLY, -1f), (L2D.BrowRY, -1f)));
        p.Add(new Pose("brow_sad", (L2D.BrowLAngle, 1f), (L2D.BrowRAngle, 1f)));
        p.Add(new Pose("brow_angry", (L2D.BrowLAngle, -1f), (L2D.BrowRAngle, -1f)));

        // pose idle "terburuk" yang realistis
        p.Add(new Pose("idle_max",
            (L2D.AngleX, 9f), (L2D.AngleY, -6f), (L2D.AngleZ, 8f), (L2D.BodyAngleX, 2f), (L2D.BodyAngleZ, -2.5f), (L2D.Breath, 1f),
            (L2D.EyeBallX, 0.7f), (L2D.HairBack, -4f), (L2D.HairFront, -5f), (L2D.HairBangs, -6f), (L2D.Ribbon, 4f), (L2D.ArmL, 1.5f), (L2D.ArmR, -1.5f)));
        return p;
    }

    [MenuItem("Tools/Ethrakidz/Live2D/Capture semua pose uji ke Temp/L2DCapture")]
    public static void MenuCapture()
    {
        Capture("Temp/L2DCapture", null);
        EditorUtility.RevealInFinder("Temp/L2DCapture");
    }

    public static void BatchCapture()
    {
        string outDir = GetArg("-l2dOut") ?? "Temp/L2DCapture";
        string filter = GetArg("-l2dPoses");
        try
        {
            Capture(outDir, filter == null ? null : new HashSet<string>(filter.Split(',')));
        }
        catch (Exception e)
        {
            Debug.LogError("[Live2D] Capture gagal: " + e);
            EditorApplication.Exit(3);
        }
    }

    static string GetArg(string name)
    {
        var a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
        return null;
    }

    class Stage
    {
        public Camera cam; public RenderTexture rt; public Texture2D tex;
        public Live2DRig rig; public Live2DAnimator anim; public GameObject inst;
        public Color32[] black, white, rgba;
        public int W, H;

        public static Stage Build()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Live2DRigBuilder.PrefabPath);
            if (prefab == null) throw new Exception("Prefab tidak ada: " + Live2DRigBuilder.PrefabPath);
            var st = new Stage { W = (int)Live2DRigBuilder.RigW, H = (int)Live2DRigBuilder.RigH };

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("CaptureCam");
            st.cam = camGo.AddComponent<Camera>();
            st.cam.orthographic = true;
            st.cam.orthographicSize = st.H * 0.5f;
            st.cam.transform.position = new Vector3(0, 0, -10);
            st.cam.clearFlags = CameraClearFlags.SolidColor;
            st.cam.nearClipPlane = 0.1f; st.cam.farClipPlane = 1000f;
            st.cam.cullingMask = 1 << LayerMask.NameToLayer("UI");

            var canvasGo = new GameObject("CaptureCanvas", typeof(RectTransform));
            canvasGo.layer = LayerMask.NameToLayer("UI");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = st.cam;
            canvas.planeDistance = 100f;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;

            st.inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvasGo.transform);
            var charRt = (RectTransform)st.inst.transform;
            charRt.anchorMin = charRt.anchorMax = new Vector2(0.5f, 0.5f);
            charRt.anchoredPosition = Vector2.zero;
            charRt.localScale = Vector3.one * (Live2DRigBuilder.RigW / Live2DRigBuilder.CharW); // Rig menjadi tepat 1:1 piksel

            st.rig = st.inst.GetComponent<Live2DRig>();
            st.rig.rigRoot = (RectTransform)st.inst.transform.Find("Rig");
            st.rig.Initialize();
            st.anim = st.inst.GetComponent<Live2DAnimator>();

            st.rt = new RenderTexture(st.W, st.H, 24, RenderTextureFormat.ARGB32);
            st.tex = new Texture2D(st.W, st.H, TextureFormat.RGBA32, false);
            st.cam.targetTexture = st.rt;
            st.black = new Color32[st.W * st.H];
            st.white = new Color32[st.W * st.H];
            st.rgba = new Color32[st.W * st.H];
            return st;
        }

        public void Shot(string file)
        {
            Canvas.ForceUpdateCanvases();
            Render(cam, rt, tex, Color.black, black);
            Render(cam, rt, tex, Color.white, white);
            for (int i = 0; i < rgba.Length; i++)
            {
                // alpha dari selisih render latar putih vs hitam
                float a = 1f - ((white[i].r - black[i].r) + (white[i].g - black[i].g) + (white[i].b - black[i].b)) / (3f * 255f);
                a = Mathf.Clamp01(a);
                if (a < 0.003f) { rgba[i] = new Color32(0, 0, 0, 0); continue; }
                rgba[i] = new Color32(
                    (byte)Mathf.Clamp(black[i].r / a, 0, 255),
                    (byte)Mathf.Clamp(black[i].g / a, 0, 255),
                    (byte)Mathf.Clamp(black[i].b / a, 0, 255),
                    (byte)Mathf.RoundToInt(a * 255f));
            }
            tex.SetPixelData(rgba, 0);
            tex.Apply(false);
            File.WriteAllBytes(file, tex.EncodeToPNG());
        }

        public void Dispose()
        {
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }

    static void Capture(string outDir, HashSet<string> only)
    {
        Directory.CreateDirectory(outDir);
        var st = Stage.Build();
        int count = 0;
        int maxNew = int.TryParse(GetArg("-l2dMax"), out int mx) ? mx : int.MaxValue;
        foreach (var pose in BuildPoses())
        {
            if (only != null && !only.Contains(pose.name)) continue;
            string file = Path.Combine(outDir, "pose_" + pose.name + ".png");
            if (File.Exists(file)) continue; // sudah ada (capture bertahap)
            if (count >= maxNew) break;

            st.rig.ResetToDefaults();
            foreach (var (param, v) in pose.set) st.rig[param] = v;
            st.rig.Apply(true);
            st.Shot(file);
            count++;
            if (count % 8 == 0) { GC.Collect(); Resources.UnloadUnusedAssets(); }
        }
        st.Dispose();
        Debug.Log("[Live2D] Capture selesai: " + count + " pose baru -> " + Path.GetFullPath(outDir));
    }

    /// <summary>
    /// Simulasi animator tanpa Play Mode: Tick(1/60) selama N detik, lalu cetak statistik tiap parameter
    /// (min/maks/rata2), jumlah kedip, dan statistik saat bicara. Juga menyimpan beberapa frame.
    /// Argumen: -l2dOut folder  -l2dSeconds 60
    /// </summary>
    public static void BatchSimulate()
    {
        string outDir = GetArg("-l2dOut") ?? "Temp/L2DSim";
        float seconds = float.TryParse(GetArg("-l2dSeconds"), out float sec) ? sec : 60f;
        Directory.CreateDirectory(outDir);
        try
        {
            var st = Stage.Build();
            var anim = st.anim; var rig = st.rig;
            anim.rig = rig;
            UnityEngine.Random.InitState(1234);

            int n = (int)L2D.Count;
            var mn = new float[n]; var mxv = new float[n]; var sum = new double[n];
            for (int i = 0; i < n; i++) { mn[i] = float.MaxValue; mxv[i] = float.MinValue; }
            int frames = 0, blinks = 0; bool closed = false;
            var blinkTimes = new List<float>(); float simT = 0f;
            Vector2 hMin = new Vector2(1e9f, 1e9f), hMax = -hMin, bMin = hMin, bMax = -hMin, chMin = hMin, chMax = -hMin;
            float dt = 1f / 60f;

            Action<string> report = (title) =>
            {
                var sb = new System.Text.StringBuilder("[Live2D][SIM] " + title + " (" + frames + " frame)\n");
                for (int i = 0; i < n; i++)
                    sb.AppendFormat("   {0,-14} min={1,7:0.00} max={2,7:0.00} avg={3,7:0.00}\n", (L2D)i, mn[i], mxv[i], sum[i] / Mathf.Max(1, frames));
                sb.AppendFormat("   blinks={0} ({1:0.0}/menit)\n", blinks, blinks / (frames * dt / 60f));
                float sc = 0.2857f;
                sb.AppendFormat("   GERAK DI LAYAR (px, skala 0.2857): kepala x={0:0.0} y={1:0.0} | dagu x={2:0.0} y={3:0.0} | dada x={4:0.0} y={5:0.0}\n",
                    (hMax.x - hMin.x) * sc, (hMax.y - hMin.y) * sc, (chMax.x - chMin.x) * sc, (chMax.y - chMin.y) * sc, (bMax.x - bMin.x) * sc, (bMax.y - bMin.y) * sc);
                var iv = new System.Text.StringBuilder("   selang kedip (detik): ");
                for (int q = 1; q < blinkTimes.Count; q++) iv.Append((blinkTimes[q] - blinkTimes[q - 1]).ToString("0.0")).Append(' ');
                sb.Append("   kedip pertama pada t=" + (blinkTimes.Count > 0 ? blinkTimes[0].ToString("0.0") : "-") + "\n" + iv);
                Debug.Log(sb.ToString());
            };
            Action reset = () =>
            {
                for (int i = 0; i < n; i++) { mn[i] = float.MaxValue; mxv[i] = float.MinValue; sum[i] = 0; }
                frames = 0; blinks = 0; blinkTimes.Clear(); simT = 0f;
                hMin = new Vector2(1e9f, 1e9f); hMax = -hMin; bMin = hMin; bMax = -hMin; chMin = hMin; chMax = -hMin;
            };
            Action<float> run = (secs) =>
            {
                int steps = (int)(secs / dt);
                for (int f = 0; f < steps; f++)
                {
                    anim.Tick(dt);
                    for (int i = 0; i < n; i++)
                    {
                        float v = rig.Get((L2D)i);
                        if (v < mn[i]) mn[i] = v;
                        if (v > mxv[i]) mxv[i] = v;
                        sum[i] += v;
                    }
                    float eo = rig.Get(L2D.EyeLOpen);
                    simT += dt;
                    Vector2 hp = rig.TransformHeadPoint(new Vector2(1041f, 540f));
                    Vector2 bp = rig.TransformBodyPoint(new Vector2(1085f, 2300f));
                    Vector2 cp = rig.TransformHeadPoint(new Vector2(1045f, 960f)); // dagu
                    hMin = Vector2.Min(hMin, hp); hMax = Vector2.Max(hMax, hp);
                    bMin = Vector2.Min(bMin, bp); bMax = Vector2.Max(bMax, bp);
                    chMin = Vector2.Min(chMin, cp); chMax = Vector2.Max(chMax, cp);
                    if (!closed && eo < 0.3f) { closed = true; blinks++; blinkTimes.Add(simT); }
                    else if (closed && eo > 0.7f) closed = false;
                    frames++;
                }
            };

            // 1) idle
            run(seconds);
            report("IDLE " + seconds + " detik");
            st.Shot(Path.Combine(outDir, "sim_idle_end.png"));

            // 2) bicara prosedural
            reset();
            anim.StartTalking();
            run(20f);
            report("BICARA 20 detik");
            for (int k = 0; k < 5; k++)
            {
                run(0.37f);
                st.Shot(Path.Combine(outDir, "sim_talk_" + k + ".png"));
            }
            anim.StopTalking();
            Debug.Log("[Live2D][SIM] selesai -> " + Path.GetFullPath(outDir));
            st.Dispose();
        }
        catch (Exception e)
        {
            Debug.LogError("[Live2D] Simulasi gagal: " + e);
            EditorApplication.Exit(3);
        }
    }

    static void Render(Camera cam, RenderTexture rt, Texture2D tex, Color bg, Color32[] dst)
    {
        cam.backgroundColor = bg;
        cam.targetTexture = rt;
        cam.Render();
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); // hasil ReadPixels bisa dibaca langsung tanpa Apply
        RenderTexture.active = prev;
        tex.GetRawTextureData<Color32>().CopyTo(dst);
    }
}
