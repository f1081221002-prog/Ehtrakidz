#if UNITY_EDITOR
using System.Collections;
using System.IO;
using Live2D.Cubism.Rendering;
using UnityEngine;

namespace Ethrakidz.Live2D
{
    /// <summary>
    /// Probe Play Mode untuk tampilan Cubism. Aktif hanya dengan argumen: -l2dCubismProbe &lt;folder&gt; [-l2dMagenta]
    /// Menyimpan frame RenderTexture ke PNG, mencatat diagnosa, lalu keluar.
    /// </summary>
    public class Live2DCubismProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++)
                if (a[i] == "-l2dCubismProbe")
                {
                    var go = new GameObject("Live2DCubismProbe"); DontDestroyOnLoad(go);
                    go.AddComponent<Live2DCubismProbe>().outDir = a[i + 1];
                    return;
                }
        }

        public string outDir;
        int errors;
        void OnEnable() { Application.logMessageReceived += OnLog; }
        void OnDisable() { Application.logMessageReceived -= OnLog; }
        void OnLog(string msg, string stack, LogType t)
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert)
            {
                if (msg.StartsWith("[C-Probe]")) return;
                errors++; Debug.Log("[C-Probe] ERROR tertangkap: " + msg);
            }
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(outDir);
            var view = Live2DCubismView.FindTarget();
            if (view == null) { Debug.Log("[C-Probe] FAIL: Live2DCubismView tidak ada"); UnityEditor.EditorApplication.Exit(2); yield break; }
            if (System.Array.Exists(System.Environment.GetCommandLineArgs(), x => x == "-l2dMagenta")) view.background = new Color(1f, 0f, 1f, 1f);
            yield return new WaitForSeconds(1.0f);

            var m = view.Model;
            Debug.Log("[C-Probe] model=" + (m != null) + " tex=" + (view.Texture != null ? view.Texture.width + "x" + view.Texture.height : "null") + " IsRevived=" + m.IsRevived + " drawables=" + m.Drawables.Length + " parameters=" + m.Parameters.Length);

            var cd = view.StageCamera.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            Debug.Log("[C-Probe] stage renderer=" + (cd != null && cd.scriptableRenderer != null ? cd.scriptableRenderer.GetType().Name : "null"));

            for (int di = 0; di < Mathf.Min(3, m.Drawables.Length); di++)
            {
                var d = m.Drawables[di]; var cr = d.GetComponent<CubismRenderer>();
                Debug.Log("[C-Probe] drawable[" + di + "] " + d.name + " verts=" + (d.VertexPositions != null ? d.VertexPositions.Length : -1)
                    + " rendererMesh=" + (cr != null && cr.Mesh != null ? cr.Mesh.vertexCount.ToString() : "null")
                    + " tex=" + (cr != null && cr.MainTexture != null ? cr.MainTexture.name : "null")
                    + " shader=" + (cr != null && cr.Material != null ? cr.Material.shader.name : "null"));
            }

            var grp = CubismRenderControllerGroup.GetInstance();
            Debug.Log("[C-Probe] RenderControllerGroup controllers=" + (grp.RenderControllers != null ? grp.RenderControllers.Length : -1) + " groups=" + (grp.GroupDataArray != null ? grp.GroupDataArray.Length : -1));
            var rc = m.GetComponent<CubismRenderController>();
            var r0 = rc.Renderers != null && rc.Renderers.Length > 0 ? rc.Renderers[0] : null;
            Debug.Log("[C-Probe] controller enabled=" + rc.enabled + " renderers=" + (rc.Renderers != null ? rc.Renderers.Length : -1) + " opacity=" + rc.Opacity + " DrawMaterial0=" + (r0 != null && r0.DrawMaterial != null ? r0.DrawMaterial.shader.name : "null") + " meshBounds0=" + (r0 != null && r0.Mesh != null ? r0.Mesh.bounds.size.ToString() : "null"));
            var p = m.Parameters;
            var ax = System.Array.Find(p, x => x.Id == "ParamAngleX");
            var eye = System.Array.Find(p, x => x.Id == "ParamEyeLOpen");
            var mouth = System.Array.Find(p, x => x.Id == "ParamMouthOpenY");
            float minX = 99, maxX = -99, maxMouth = 0, minEye = 1;
            float t0 = Time.time; int shots = 0; float nextShot = 2f;
            while (Time.time - t0 < 14f)
            {
                minX = Mathf.Min(minX, ax.Value); maxX = Mathf.Max(maxX, ax.Value);
                maxMouth = Mathf.Max(maxMouth, mouth.Value); minEye = Mathf.Min(minEye, eye.Value);
                if (Time.time - t0 >= nextShot && shots < 6)
                {
                    // 2 frame terakhir dipakai uji alpha: frame 4 latar transparan, frame 5 latar magenta.
                    Save(view.Texture, Path.Combine(outDir, "cubism_" + shots + ".png")); shots++; nextShot += 2f;
                    if (shots == 5 && System.Array.Exists(System.Environment.GetCommandLineArgs(), x => x == "-l2dAlphaTest")) view.background = new Color(1f, 0f, 1f, 1f);
                }
                yield return null;
            }
            if (System.Array.Exists(System.Environment.GetCommandLineArgs(), x => x == "-l2dPoseTest")) { yield return PoseTest(view); UnityEditor.EditorApplication.Exit(0); yield break; }
            if (System.Array.Exists(System.Environment.GetCommandLineArgs(), x => x == "-l2dUiTest")) { yield return UiTest(view); }
            Debug.Log("[C-Probe] AngleX " + minX.ToString("0.00") + ".." + maxX.ToString("0.00") + " | mouth max " + maxMouth.ToString("0.00") + " | eye min " + minEye.ToString("0.00") + " | shots " + shots);
            bool ok = errors == 0 && maxX - minX > 0.5f && maxMouth > 0.2f;
            Debug.Log("[C-Probe] " + (ok ? "PASS" : "FAIL") + " errors=" + errors);
            UnityEditor.EditorApplication.Exit(ok ? 0 : 1);
        }

        IEnumerator PoseTest(Live2DCubismView view)
        {
            // Pose parameter tetap (animator auto dimatikan) -> RenderTexture, untuk mengukur pergeseran piksel.
            {
                var sb = new System.Text.StringBuilder();
                foreach (var d in view.Model.Drawables)
                {
                    var cr = d.GetComponent<CubismRenderer>();
                    sb.AppendLine(d.Id + "	localSort=" + (cr != null ? cr.LocalSortingOrder : -1) + "	masks=" + (d.Masks != null ? d.Masks.Length : 0) + "	masked=" + d.IsMasked + "	inv=" + d.IsInverted
                        + "	tex=" + d.TextureIndex + "	verts=" + d.VertexPositions.Length + "	active=" + d.gameObject.activeInHierarchy + "	color=" + (cr != null ? cr.Color.ToString() : "-"));
                }
                foreach (var d in view.Model.Drawables)
                {
                    { var bp = d.VertexPositions; Vector3 bmn = new Vector3(1e9f, 1e9f, 0), bmx = -bmn; foreach (var v in bp) { bmn = Vector3.Min(bmn, v); bmx = Vector3.Max(bmx, v); }
                      var ci = view.Model.CanvasInformation; sb.AppendLine("BOX " + d.Id + " verts=" + bp.Length + " min=(" + bmn.x.ToString("0.000") + "," + bmn.y.ToString("0.000") + ") max=(" + bmx.x.ToString("0.000") + "," + bmx.y.ToString("0.000") + ") ppu=" + ci.PixelsPerUnit + " canvas=" + ci.CanvasWidth + "x" + ci.CanvasHeight + " origin=" + ci.CanvasOriginX + "," + ci.CanvasOriginY); }
                    if (!(d.Id.Contains("Eyewhite") || d.Id.Contains("Eyebrow") || d.Id.Contains("MouthClose") || d.Id == "ArtMeshFace")) continue;
                    var vp = d.VertexPositions; var uv = d.VertexUvs; var ix = d.Indices;
                    Vector3 mn = new Vector3(1e9f, 1e9f, 1e9f), mx = -mn; Vector2 umn = new Vector2(1e9f, 1e9f), umx = -umn; int nan = 0;
                    foreach (var v in vp) { if (float.IsNaN(v.x) || float.IsNaN(v.y)) nan++; mn = Vector3.Min(mn, v); mx = Vector3.Max(mx, v); }
                    foreach (var v in uv) { umn = Vector2.Min(umn, v); umx = Vector2.Max(umx, v); }
                    int cw = 0, ccw = 0; for (int t = 0; t + 2 < ix.Length; t += 3) { var A = vp[ix[t]]; var B = vp[ix[t + 1]]; var C = vp[ix[t + 2]]; float cr2 = (B.x - A.x) * (C.y - A.y) - (B.y - A.y) * (C.x - A.x); if (cr2 > 0) ccw++; else cw++; }
                    { var crr = d.GetComponent<CubismRenderer>(); var me = crr != null ? crr.Mesh : null;
                      sb.AppendLine("MESH " + d.Id + " rendMesh verts=" + (me != null ? me.vertexCount : -1) + " idx=" + (me != null ? (int)me.GetIndexCount(0) : -1) + " dIdx=" + ix.Length + " bounds=" + (me != null ? me.bounds.ToString() : "-") + " mat=" + (crr != null && crr.DrawMaterial != null ? crr.DrawMaterial.name + "/" + crr.DrawMaterial.shader.name : "null") + " sort=" + (crr != null ? crr.LocalSortingOrder : 0)); }
                    sb.AppendLine("GEOM " + d.Id + " pos " + mn + ".." + mx + " uv " + umn + ".." + umx + " nan=" + nan + " tris ccw=" + ccw + " cw=" + cw + " doubleSided=" + d.IsDoubleSided);
                }
                {
                    var t0 = view.Model.Drawables[0].GetComponent<CubismRenderer>().MainTexture;
                    sb.AppendLine("MAINTEX " + (t0 != null ? t0.name + " " + t0.width + "x" + t0.height + " fmt=" + t0.graphicsFormat + " mips=" + t0.mipmapCount + " id=" + UnityEditor.AssetDatabase.GetAssetPath(t0) : "null"));
                    if (t0 != null)
                    {
                        var rt0 = RenderTexture.GetTemporary(t0.width, t0.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                        Graphics.Blit(t0, rt0); Save(rt0, Path.Combine(outDir, "maintex.png")); RenderTexture.ReleaseTemporary(rt0);
                    }
                }
                File.WriteAllText(Path.Combine(outDir, "drawables.txt"), sb.ToString());
            }
            var rig = view.GetComponent<Live2DRig>(); var an = view.GetComponent<Live2DAnimator>();
            an.autoPose = false; an.StopTalking();
            var poses = new (string name, (L2D, float)[] set)[]
            {
                ("rest", new (L2D, float)[0]),
                ("bodyZ_p5", new[] { (L2D.BodyAngleZ, 5f) }), ("bodyZ_n5", new[] { (L2D.BodyAngleZ, -5f) }),
                ("bodyX_p5", new[] { (L2D.BodyAngleX, 5f) }), ("breath", new[] { (L2D.Breath, 1f) }),
                ("angleX_15", new[] { (L2D.AngleX, 15f) }), ("angleX_n15", new[] { (L2D.AngleX, -15f) }),
                ("angleY_15", new[] { (L2D.AngleY, 15f) }), ("angleY_n15", new[] { (L2D.AngleY, -15f) }),
                ("angleZ_15", new[] { (L2D.AngleZ, 15f) }), ("angleZ_n15", new[] { (L2D.AngleZ, -15f) }),
                ("mouth_1", new[] { (L2D.MouthOpenY, 1f) }), ("mouth_5", new[] { (L2D.MouthOpenY, 0.5f) }),
                ("eyes_0", new[] { (L2D.EyeLOpen, 0f), (L2D.EyeROpen, 0f) }),
                ("gaze_x", new[] { (L2D.EyeBallX, 1f) }), ("brow_up", new[] { (L2D.BrowLY, 1f), (L2D.BrowRY, 1f) }),
                ("smile", new[] { (L2D.MouthForm, 1f) }),
                ("arm_5", new (L2D, float)[0]), ("arm_9", new (L2D, float)[0]), ("arm_9_z15", new[] { (L2D.AngleZ, 15f) }),
                ("mouth_1_g", new[] { (L2D.MouthOpenY, 0.8f) }),
                ("eyes_2", new[] { (L2D.EyeLOpen, 0.2f), (L2D.EyeROpen, 0.2f) }), ("eyes_35", new[] { (L2D.EyeLOpen, 0.35f), (L2D.EyeROpen, 0.35f) }), ("eyes_65", new[] { (L2D.EyeLOpen, 0.65f), (L2D.EyeROpen, 0.65f) }), ("m5_z15", new[] { (L2D.MouthOpenY, 0.5f), (L2D.AngleZ, 25f) }), ("m1_z15", new[] { (L2D.MouthOpenY, 1f), (L2D.AngleZ, 25f) }), ("m0_z15", new[] { (L2D.AngleZ, 25f) }), ("m5_x15", new[] { (L2D.MouthOpenY, 0.5f), (L2D.AngleX, 18f) }), ("mouth_25", new[] { (L2D.MouthOpenY, 0.25f) }), ("mouth_75", new[] { (L2D.MouthOpenY, 0.75f) }), ("eyes_5", new[] { (L2D.EyeLOpen, 0.5f), (L2D.EyeROpen, 0.5f) }), ("eyes_8", new[] { (L2D.EyeLOpen, 0.8f), (L2D.EyeROpen, 0.8f) }), ("gaze_u", new[] { (L2D.EyeBallY, 1f) }), ("gaze_dl", new[] { (L2D.EyeBallX, 1f), (L2D.EyeBallY, -1f) }), ("gaze_dl_nc", new[] { (L2D.EyeBallX, 1f), (L2D.EyeBallY, -1f) }), ("gaze_dr", new[] { (L2D.EyeBallX, -1f), (L2D.EyeBallY, -1f) }), ("gaze_dz", new[] { (L2D.EyeBallY, -1f), (L2D.AngleZ, 20f) }),
                // batas terjauh yang dipakai animator (celah di sekitar rahang/leher)
                ("glow_0", new (L2D, float)[0]), ("glow_2", new (L2D, float)[0]), ("glow_4", new (L2D, float)[0]), ("glow_6", new (L2D, float)[0]), ("glow_8", new (L2D, float)[0]), ("glow_10", new (L2D, float)[0]), ("glow_10_miring", new[] { (L2D.AngleZ, 22f), (L2D.AngleX, -18f), (L2D.AngleY, -14f) }), ("glow_0_miring", new[] { (L2D.AngleZ, 22f), (L2D.AngleX, -18f), (L2D.AngleY, -14f) }), ("glow_5_miring", new[] { (L2D.AngleZ, 22f), (L2D.AngleX, -18f), (L2D.AngleY, -14f) }), ("tz_p", new[] { (L2D.AngleZ, 22f) }), ("tz_n", new[] { (L2D.AngleZ, -22f) }),
                ("tz_p_x", new[] { (L2D.AngleZ, 22f), (L2D.AngleX, 18f), (L2D.AngleY, 14f) }), ("tz_n_x", new[] { (L2D.AngleZ, -22f), (L2D.AngleX, -18f), (L2D.AngleY, 14f) }),
                ("tz_p_nx", new[] { (L2D.AngleZ, 22f), (L2D.AngleX, -18f), (L2D.AngleY, -14f), (L2D.BodyAngleZ, -10f) }), ("tz_n_nx", new[] { (L2D.AngleZ, -22f), (L2D.AngleX, 18f), (L2D.AngleY, -14f), (L2D.BodyAngleZ, 10f) }),
            };
            {
                // kedip sambil kepala miring/menoleh (tahap antara harus tetap bersih)
                var list = new System.Collections.Generic.List<(string name, (L2D, float)[] set)>(poses);
                foreach (var (tag, z, x, y) in new[] { ("p", 22f, 18f, 14f), ("n", -22f, -18f, 14f), ("q", 22f, -18f, -14f) })
                    foreach (var o in new[] { 80, 50, 35, 20 })
                        list.Add(("bt_" + tag + "_" + o, new[] { (L2D.AngleZ, z), (L2D.AngleX, x), (L2D.AngleY, y), (L2D.EyeLOpen, o / 100f), (L2D.EyeROpen, o / 100f) }));
                poses = list.ToArray();
            }
            {
                var args = System.Environment.GetCommandLineArgs(); string hide = null;
                for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-l2dHide") hide = args[i + 1];
                if (hide != null) foreach (var d in view.Model.Drawables) if (System.Array.IndexOf(hide.Split(','), d.Id) >= 0) d.gameObject.SetActive(false);
            }
            // sapuan bukaan mulut bertahap (periksa tahap antara buka <-> tutup)
            {
                var list = new System.Collections.Generic.List<(string name, (L2D, float)[] set)>(poses);
                for (int pct = 0; pct <= 72; pct += 3) list.Add(("ms_" + pct.ToString("00"), new[] { (L2D.MouthOpenY, pct / 100f) }));
                poses = list.ToArray();
            }
            foreach (var po in poses)
            {
                rig.ResetToDefaults();
                if (view.Fx != null) view.Fx.lidClamp = !po.name.EndsWith("_nc");
                if (view.Fx != null) view.Fx.debugArm = po.name.StartsWith("arm_") ? float.Parse(po.name.Substring(4, 1)) / 10f : -1f;
                if (view.Fx != null) view.Fx.debugGlow = po.name.StartsWith("glow_") ? float.Parse(po.name.Split('_')[1]) / 10f : 0.5f;
                foreach (var (prm, v) in po.set) rig.Set(prm, v);
                // Pose diam diberi waktu tenang: fisika Cubism (rambut dsb.) masih berayun dari animasi sebelumnya.
                float settle = po.name == "rest" ? 4f : 0f; float ts = Time.time; int fr = 0;
                while (fr < 6 || Time.time - ts < settle) { foreach (var (prm, v) in po.set) rig.Set(prm, v); fr++; yield return null; }
                {
                    System.Func<string, Vector2> cen = id => { var dd = System.Array.Find(view.Model.Drawables, q => q.Id == id); if (dd == null) return Vector2.zero; var vv = dd.VertexPositions; Vector2 c = Vector2.zero; foreach (var v in vv) c += (Vector2)v; return c / vv.Length; };
                    var ewL = cen("ArtMeshEyewhiteL"); var ewR = cen("ArtMeshEyewhiteR"); var irL = cen("ArtMeshIridesL"); var irR = cen("ArtMeshIridesR");
                    var hair = cen("ArtMeshFaceDetail4"); var face = cen("ArtMeshFace");
                    File.AppendAllText(Path.Combine(outDir, "poses_geom.txt"), po.name + "	eyeMid=" + ((ewL + ewR) * 0.5f).ToString("0.0000") + "	hair=" + hair.ToString("0.0000") + "	face=" + face.ToString("0.0000") + "	irisOffL=" + (irL - ewL).ToString("0.0000") + "	irisOffR=" + (irR - ewR).ToString("0.0000") + "	lidViol=" + (view.Fx != null ? view.Fx.lidViolation[0].ToString("0.0000") + "," + view.Fx.lidViolation[1].ToString("0.0000") : "-") + "\n");
                }
                if (po.name == "rest")
                {
                    var sb2 = new System.Text.StringBuilder();
                    foreach (var q in view.Model.Parameters) sb2.AppendLine(q.Id + "	value=" + q.Value.ToString("0.###") + "	def=" + q.DefaultValue.ToString("0.###") + "	min=" + q.MinimumValue.ToString("0.###") + "	max=" + q.MaximumValue.ToString("0.###"));
                    File.WriteAllText(Path.Combine(outDir, "params_rest.txt"), sb2.ToString());
                }
                Save(view.Texture, Path.Combine(outDir, "pose_" + po.name + ".png"));
                if (po.name.StartsWith("ms_"))
                {
                    var line = new System.Text.StringBuilder(po.name);
                    foreach (var d in view.Model.Drawables)
                    {
                        var vv = d.VertexPositions; if (vv.Length == 0) continue;
                        Vector2 lo = vv[0], hi = vv[0]; foreach (var v in vv) { lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v); }
                        if (hi.x - lo.x < 0.2f && Mathf.Abs((lo.x + hi.x) * 0.5f) < 0.08f) line.Append("	" + d.Id + " op=" + System.Convert.ToSingle(typeof(CubismRenderer).GetField("_opacity", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(d.GetComponent<CubismRenderer>())).ToString("0.00") + " h=" + (hi.y - lo.y).ToString("0.0000"));
                    }
                    File.AppendAllText(Path.Combine(outDir, "mouth_sweep.txt"), line.AppendLine().ToString());
                }
            }
        }

        IEnumerator UiTest(Live2DCubismView view)
        {
            // Komposit lewat jalur UI sungguhan di atas latar magenta: material UI bawaan vs shader premultiplied.
            var premult = view.display != null ? view.display.material : null;
            var def = Canvas.GetDefaultCanvasMaterial();
            for (int variant = 0; variant < 2; variant++)
            {
                var camGo = new GameObject("UiTestCam"); var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(1f, 0f, 1f, 1f);
                cam.cullingMask = 1 << 5; cam.transform.position = new Vector3(-5000, 0, -10);
                var rt = new RenderTexture(620, 1316, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt;
                var cgo = new GameObject("UiTestCanvas", typeof(RectTransform)); cgo.layer = 5;
                var canvas = cgo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 10;
                cgo.AddComponent<UnityEngine.UI.CanvasScaler>().uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ConstantPixelSize;
                var igo = new GameObject("Img", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.RawImage)); igo.layer = 5;
                igo.transform.SetParent(cgo.transform, false);
                var rect = (RectTransform)igo.transform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
                var ri = igo.GetComponent<UnityEngine.UI.RawImage>(); ri.texture = view.Texture; ri.material = variant == 0 ? def : premult;
                yield return null; yield return null;
                cam.Render();
                Save(rt, Path.Combine(outDir, variant == 0 ? "ui_default.png" : "ui_premult.png"));
                Destroy(camGo); Destroy(cgo); rt.Release();
            }
        }

        static void Save(RenderTexture rt, string path)
        {
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
            RenderTexture.active = prev;
            var px = tex.GetPixels32(); int colored = 0, alpha = 0; var bg = px[0];
            foreach (var c in px) { if (c.r != bg.r || c.g != bg.g || c.b != bg.b) colored++; if (c.a > 0) alpha++; }
            Debug.Log("[C-Probe] frame " + Path.GetFileName(path) + ": piksel beda dari latar=" + colored + "/" + px.Length + ", alpha>0=" + alpha);
            File.WriteAllBytes(path, tex.EncodeToPNG()); Destroy(tex);
        }
    }
}
#endif
