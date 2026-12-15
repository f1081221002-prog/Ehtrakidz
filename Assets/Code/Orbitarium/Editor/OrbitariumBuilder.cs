using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Ethrakidz.Orbitarium.EditorTools
{
    /// <summary>
    /// Membangun aset & isi scene Orbitarium secara idempoten (aman dijalankan ulang).
    /// Aset yang sudah ada tidak ditimpa, kecuali satu kali saat versi tata letak naik (LayoutVersion),
    /// sehingga angka yang Anda edit di Inspector setelahnya tetap aman.
    /// Dipanggil lewat Unity CLI: unity command script eval --file (return OrbitariumBuilder.BuildStage3();).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Unity 7 siap: statis di sini aman/di-reset sendiri (lihat README)
    public static class OrbitariumBuilder
    {
        // Catatan Des 2026: permukaan v7 (relief LOLA/MOLA, regolit, detail dekat, bayangan relief) diterapkan lewat
        // ApplySurfaceLookAll (script eval) TANPA menaikkan versi, agar setelan material lain tidak dikembalikan ke bawaan.
        public const int LayoutVersion = 6;

        public const string ScenePath = "Assets/Scenes/Orbitarium (testing).unity";
        public const string SettingsDir = "Assets/Settings/Orbitarium";
        public const string DesignDir = "Assets/Design/Orbitarium";
        public const string DataDir = DesignDir + "/PlanetData";
        public const string MaterialDir = DesignDir + "/Materials";
        public const string MeshDir = DesignDir + "/Meshes";
        public const string TextureDir = DesignDir + "/Textures";
        public const string ShaderDir = "Assets/Shader/Orbitarium";

        public static string RendererPath => SettingsDir + "/OrbitariumRenderer.asset";
        public static string VolumePath => SettingsDir + "/OrbitariumVolumeProfile.asset";
        public static string UrpPath(GraphicsTier t) => SettingsDir + "/Orbitarium_URP_" + t + ".asset";
        public static string SettingsAssetPath => DesignDir + "/SimulationSettings.asset";
        public static string PlanetDataPath(string id) => DataDir + "/" + id + ".asset";
        public static string Tex(string body, string file) => TextureDir + "/" + body + "/" + file;

        /// <summary>Planet + planet katai (urutan dari Matahari; juga urutan tombol UI).</summary>
        public static readonly string[] AllPlanets = { "Mercury", "Venus", "Earth", "Mars", "Ceres", "Jupiter", "Saturn", "Uranus", "Neptune", "Pluto", "Halley" };
        public static string SatelliteDataPath(string id) => DesignDir + "/SatelliteData/" + id + ".asset";

        // ---------- Tampilan per planet (nilai awal; setelah dibuat, edit di material/aset) ----------

        private class Look
        {
            public string color, normal;
            public float normalStrength = 1f, saturation = 1f, contrast = 1f, wrap = 0.12f;
            public Color rim = Color.white; public float rimStrength, rimPower = 4f;
            public Color atmo; public float atmoStrength, atmoScale = 1.05f, atmoPower = 2.5f;
            public string ringTex; public float ringInner, ringOuter, ringOpacity = 1f, ringBrightness = 1.1f;
            public Color ringTint = Color.white;
            public int ringLayers = 1;
            public Keyframe[] ringThickness;   // (radius ×R, ketebalan penuh ×R)
            public bool ringShadowOnPlanet;
        }

        // Ketebalan vertikal cincin Jupiter (NASA Jovian Rings Fact Sheet; RJ = 71.492 km):
        // halo ±12.500 km (0,175 RJ), cincin utama < 30 km (≈0), gossamer Amalthea 2.300 km (0,032 RJ), Thebe 8.400 km (0,117 RJ).
        private static readonly Keyframe[] JupiterThickness =
        {
            new Keyframe(1.29f, 0.175f, 0, 0), new Keyframe(1.70f, 0.175f, 0, 0), new Keyframe(1.72f, 0f, 0, 0),
            new Keyframe(1.806f, 0f, 0, 0), new Keyframe(1.82f, 0.032f, 0, 0), new Keyframe(2.54f, 0.032f, 0, 0),
            new Keyframe(2.56f, 0.117f, 0, 0), new Keyframe(3.16f, 0.117f, 0, 0),
        };

        private static readonly Dictionary<string, Look> Looks = new Dictionary<string, Look>
        {
            ["Mercury"] = new Look { color = "Mercury_Color_2k.jpg", normal = "Mercury_Normal_2k.png", normalStrength = 1.2f, wrap = 0.05f },
            ["Venus"] = new Look { color = "Venus_Color_2k.jpg", wrap = 0.25f, saturation = 1.05f,
                atmo = new Color(1.0f, 0.86f, 0.58f), atmoStrength = 1.1f, atmoScale = 1.05f, atmoPower = 3f },
            ["Earth"] = new Look { atmo = new Color(0.33f, 0.62f, 1.0f), atmoStrength = 1.5f, atmoScale = 1.045f, atmoPower = 3f },
            ["Mars"] = new Look { atmo = new Color(1.0f, 0.62f, 0.45f), atmoStrength = 0.45f, atmoScale = 1.03f, atmoPower = 4f },
            ["Jupiter"] = new Look { saturation = 1.35f, contrast = 1.2f, wrap = 0.08f,
                ringTex = "Jupiter_Ring_1k.png", ringInner = 1.29f, ringOuter = 3.16f, ringOpacity = 0.22f, ringBrightness = 0.9f,
                ringLayers = 5, ringThickness = JupiterThickness },
            ["Saturn"] = new Look { color = "Saturn_Color_2k.jpg", saturation = 1.2f, contrast = 1.1f, wrap = 0.08f,
                ringTex = "Saturn_Ring_2k.png", ringInner = 1.24f, ringOuter = 2.27f, ringOpacity = 1.0f, ringBrightness = 1.15f,
                ringShadowOnPlanet = true },
            ["Uranus"] = new Look { color = "Uranus_Color_2k.jpg", wrap = 0.1f, saturation = 1.1f,
                atmo = new Color(0.55f, 0.9f, 1.0f), atmoStrength = 0.6f, atmoScale = 1.04f,
                ringTex = "Uranus_Ring_1k.png", ringInner = 1.60f, ringOuter = 4.05f, ringOpacity = 0.35f, ringBrightness = 0.9f },
            ["Ceres"] = new Look { color = "Ceres_Color_2k.jpg", normal = "Ceres_Normal_2k.png", normalStrength = 1.3f, wrap = 0.05f },
            // Pluto: kabut biru tipis (New Horizons, Stern dkk. 2018).
            ["Pluto"] = new Look { color = "Pluto_Color_2k.jpg", wrap = 0.06f,
                atmo = new Color(0.45f, 0.62f, 1.0f), atmoStrength = 0.4f, atmoScale = 1.05f, atmoPower = 3.5f },
            ["Neptune"] = new Look { color = "Neptune_Color_2k.jpg", wrap = 0.1f, saturation = 1.15f,
                atmo = new Color(0.4f, 0.6f, 1.0f), atmoStrength = 0.7f, atmoScale = 1.04f,
                ringTex = "Neptune_Ring_1k.png", ringInner = 1.65f, ringOuter = 2.60f, ringOpacity = 0.35f, ringBrightness = 0.9f },
            // Inti komet Halley: prosedural (gelap, albedo asli 0,04; dicerahkan agar tampak), relief kuat.
            ["Halley"] = new Look { color = "Halley_Color_1k.jpg", normal = "Halley_Normal_2k.png", normalStrength = 1.2f, wrap = 0.04f },
        };

        // ---------- Entry point ----------

        public static string BuildStage3()
        {
            var log = new StringBuilder();
            EnsureFolders();
            var urp = EnsurePipelineAssets(log);
            var settings = EnsureSimulationSettings(log);
            bool upgrade = settings.layoutVersion < LayoutVersion;
            if (upgrade) ApplyLayoutDefaults(settings, log);
            var data = EnsurePlanetData(log);
            var sphere = EnsureSphereMesh(log);
            ConfigureTextures(log);
            var mats = EnsureMaterials(data, settings, upgrade, log);
            var volume = EnsureVolumeProfile(log);
            var sats = EnsureSatellites(log);
            if (upgrade) ApplyEffectDefaults(log);
            if (upgrade) ApplySurfaceLookAll(log);
            foreach (var kv in EnsureShapeMeshes(log)) mats.shapes[kv.Key] = kv.Value;
            mats.asteroid = EnsureMaterial(MaterialDir + "/AsteroidBelt.mat", "Ethrakidz/Orbitarium/AsteroidBelt", false, null, log);
            mats.cometTail = EnsureMaterial(MaterialDir + "/CometTail.mat", "Ethrakidz/Orbitarium/CometTail", false, null, log);
            mats.cometComa = EnsureMaterial(MaterialDir + "/CometComa.mat", "Ethrakidz/Orbitarium/CometComa", false, null, log);
            EnsureNoiseTexture(log);
            if (upgrade) { settings.layoutVersion = LayoutVersion; EditorUtility.SetDirty(settings); }
            AssetDatabase.SaveAssets();

            var list = new List<PlanetData>();
            foreach (var id in AllPlanets) list.Add(data[id]);
            BuildScene(settings, urp, sphere, mats, volume, list, sats, log);
            return log.ToString();
        }

        // ---------- Setelan ----------

        private static void ApplyLayoutDefaults(SimulationSettings s, StringBuilder log)
        {
            // Skala v7 (2026-12-10, komentar dosen: masih terlalu dekat): semua jarak heliosentris ×2,5 → 315 unit/SA
            // (v6 = 126). Planet dalam linear (proporsi asli), di luar Mars dikompres pangkat 0,75 (v6 = 0,55; dinaikkan
            // agar jarak planet luar lebih mendekati asli: Neptunus ±14× jarak Bumi, asli 30×). Jarak satelit
            // (dari radius induk) dan bayangan gerhana (km asli) tidak terpengaruh.
            // Ruang antarorbit lebar agar orbit tidak tampak berdempetan dan cukup untuk satelit di masa depan.
            s.planetRadiusBase = 0.8f; s.planetRadiusExponent = 0.5f;
            s.innerUnitsPerAU = 315f; s.linearLimitAU = 1.524f; s.outerExponent = 0.75f;
            s.sunDisplayRadius = 7f; s.sunLightRange = 400f;
            s.orbitWidthPixels = 2.4f; s.orbitGlowPixels = 9f; s.orbitBaseAlpha = 0.55f; s.orbitGlowAlpha = 0.35f;
            s.orbitTrailLength = 0.3f; s.orbitPlanetFadeRadii = 4f;
            s.markerSizePixels = 28f; s.markerFadeStartPixels = 5f; s.markerFadeEndPixels = 16f;
            EditorUtility.SetDirty(s);
            log.AppendLine("SimulationSettings: tata letak v" + LayoutVersion + " diterapkan");
        }

        // ---------- Aset dasar ----------

        public static void EnsureFolders()
        {
            foreach (var p in new[] { SettingsDir, DesignDir, DataDir, MaterialDir, MaterialDir + "/Moons", MeshDir, TextureDir, ShaderDir,
                         DesignDir + "/SatelliteData", "Assets/Tests/Orbitarium" })
                EnsureFolder(p);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        public static Dictionary<GraphicsTier, UniversalRenderPipelineAsset> EnsurePipelineAssets(StringBuilder log)
        {
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                    "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                AssetDatabase.CreateAsset(renderer, RendererPath);
                log.AppendLine("Dibuat: " + RendererPath);
            }

            var result = new Dictionary<GraphicsTier, UniversalRenderPipelineAsset>();
            foreach (GraphicsTier tier in System.Enum.GetValues(typeof(GraphicsTier)))
            {
                string path = UrpPath(tier);
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                if (asset == null)
                {
                    asset = UniversalRenderPipelineAsset.Create(renderer);
                    AssetDatabase.CreateAsset(asset, path);
                    ConfigureTier(asset, tier);
                    log.AppendLine("Dibuat: " + path);
                }
                result[tier] = asset;
            }
            return result;
        }

        private static void ConfigureTier(UniversalRenderPipelineAsset asset, GraphicsTier tier)
        {
            asset.useSRPBatcher = true;
            asset.supportsCameraDepthTexture = false;
            asset.supportsCameraOpaqueTexture = false;
            asset.shadowDistance = 0f;
            asset.maxAdditionalLightsCount = 2;
            switch (tier)
            {
                case GraphicsTier.Low: asset.renderScale = 0.6f; asset.supportsHDR = false; asset.msaaSampleCount = 1; break;
                case GraphicsTier.Medium: asset.renderScale = 0.85f; asset.supportsHDR = true; asset.msaaSampleCount = 2; break;
                default: asset.renderScale = 1.0f; asset.supportsHDR = true; asset.msaaSampleCount = 4; break;
            }
            var so = new SerializedObject(asset);
            SetInt(so, "m_MainLightRenderingMode", (int)LightRenderingMode.Disabled);
            SetInt(so, "m_AdditionalLightsRenderingMode", (int)LightRenderingMode.PerPixel);
            SetBool(so, "m_MainLightShadowsSupported", false);
            SetBool(so, "m_AdditionalLightShadowsSupported", false);
            SetBool(so, "m_SoftShadowsSupported", false);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        private static void SetInt(SerializedObject so, string name, int v) { var p = so.FindProperty(name); if (p != null) p.intValue = v; }
        private static void SetBool(SerializedObject so, string name, bool v) { var p = so.FindProperty(name); if (p != null) p.boolValue = v; }

        public static SimulationSettings EnsureSimulationSettings(StringBuilder log)
        {
            var s = AssetDatabase.LoadAssetAtPath<SimulationSettings>(SettingsAssetPath);
            if (s != null) return s;
            s = ScriptableObject.CreateInstance<SimulationSettings>();
            AssetDatabase.CreateAsset(s, SettingsAssetPath);
            log.AppendLine("Dibuat: " + SettingsAssetPath);
            return s;
        }

        public static Dictionary<string, PlanetData> EnsurePlanetData(StringBuilder log)
        {
            var dict = new Dictionary<string, PlanetData>();
            foreach (var r in PlanetCatalog.Planets)
            {
                string path = PlanetDataPath(r.id);
                var d = AssetDatabase.LoadAssetAtPath<PlanetData>(path);
                if (d == null)
                {
                    d = ScriptableObject.CreateInstance<PlanetData>();
                    d.bodyId = r.id; d.displayName = r.name; d.orderFromSun = r.order;
                    d.meanRadiusKm = r.radiusKm; d.flattening = r.flattening;
                    d.siderealRotationHours = r.rotationHours; d.axialTiltDeg = r.tiltDeg; d.poleEclipticLongitudeDeg = r.poleLonDeg;
                    d.semiMajorAxisAU = r.a; d.eccentricity = r.e; d.inclinationDeg = r.i;
                    d.meanLongitudeJ2000Deg = r.L; d.longitudePerihelionDeg = r.peri; d.longitudeAscendingNodeDeg = r.node;
                    d.orbitalPeriodDays = r.periodDays; d.orbitColor = r.orbit;
                    d.kind = r.kind; d.subtitle = r.subtitle ?? ""; d.distanceMode = r.distanceMode; d.triaxialRadiiKm = r.triaxial;
                    AssetDatabase.CreateAsset(d, path);
                    log.AppendLine("Dibuat: " + path);
                }
                dict[r.id] = d;
            }
            return dict;
        }

        public static Mesh EnsureSphereMesh(StringBuilder log)
        {
            string path = MeshDir + "/OrbitariumSphere_256x128.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            mesh = SphereMeshBuilder.Build(256, 128, "OrbitariumSphere_256x128");
            AssetDatabase.CreateAsset(mesh, path);
            log.AppendLine("Dibuat: " + path);
            return mesh;
        }

        /// <summary>Bola low-poly untuk tingkat Low (64×32 ≈ 4.096 segitiga; versi penuh 256×128 ≈ 65.536).</summary>
        public static Mesh EnsureSphereMeshLow(StringBuilder log)
        {
            string path = MeshDir + "/OrbitariumSphere_64x32.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            mesh = SphereMeshBuilder.Build(64, 32, "OrbitariumSphere_64x32");
            AssetDatabase.CreateAsset(mesh, path);
            log.AppendLine("Dibuat: " + path);
            return mesh;
        }

        private static Mesh EnsureRingMesh(PlanetData d, StringBuilder log)
        {
            string id = d.bodyId;
            string path = MeshDir + "/Ring_" + id + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool thick = d.ringLayers > 1;
            var fresh = RingMeshBuilder.Build(d.ringInnerRadius, d.ringOuterRadius, thick ? 128 : 256, "Ring_" + id,
                thick ? 48 : 1, d.ringLayers, d.ringThickness);
            if (mesh == null)
            {
                AssetDatabase.CreateAsset(fresh, path);
                log.AppendLine("Dibuat: " + path);
                return fresh;
            }
            // Radius cincin mengikuti PlanetData (bisa diedit) → selaraskan isi mesh.
            mesh.Clear();
            mesh.indexFormat = fresh.indexFormat;
            mesh.vertices = fresh.vertices; mesh.normals = fresh.normals; mesh.uv = fresh.uv; mesh.colors = fresh.colors;
            mesh.triangles = fresh.triangles;
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            Object.DestroyImmediate(fresh);
            return mesh;
        }

        /// <summary>Versi Low cincin tebal: satu lapis datar (halo/gossamer tetap ada di tekstur, tanpa ketebalan).</summary>
        private static Mesh EnsureRingMeshLow(PlanetData d, StringBuilder log)
        {
            string path = MeshDir + "/Ring_" + d.bodyId + "_Low.asset";
            var fresh = RingMeshBuilder.Build(d.ringInnerRadius, d.ringOuterRadius, 128, "Ring_" + d.bodyId + "_Low");
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null) { AssetDatabase.CreateAsset(fresh, path); log.AppendLine("Dibuat: " + path); return fresh; }
            mesh.Clear();
            mesh.vertices = fresh.vertices; mesh.normals = fresh.normals; mesh.uv = fresh.uv; mesh.colors = fresh.colors;
            mesh.triangles = fresh.triangles; mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            Object.DestroyImmediate(fresh);
            return mesh;
        }

        // ---------- Tekstur ----------

        public static void ConfigureTextures(StringBuilder log)
        {
            AssetDatabase.Refresh();
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { TextureDir });
            int warn = 0;
            foreach (var g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                // Aturan import ada di OrbitariumTexturePostprocessor; reimport hanya jika belum sesuai.
                if (ti != null && !OrbitariumTexturePostprocessor.Matches(ti, path))
                {
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                    log.AppendLine("Reimport: " + path);
                }
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (t != null && t.mipmapCount <= 1 && !path.Contains("/Sky_")) { warn++; log.AppendLine("PERINGATAN mipmap tidak ada: " + path); }
            }
            log.AppendLine("Tekstur diperiksa: " + guids.Length + (warn > 0 ? " (peringatan " + warn + ")" : ""));
        }

        private static Texture2D LoadTex(string body, string file) => file == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(Tex(body, file));

        // ---------- Material ----------

        public class Materials
        {
            public Material orbit, sun, corona, sky, marker, earthClouds, asteroid, cometTail, cometComa;
            public readonly Dictionary<string, Material> surface = new Dictionary<string, Material>();
            public readonly Dictionary<string, Material> atmosphere = new Dictionary<string, Material>();
            public readonly Dictionary<string, Material> ring = new Dictionary<string, Material>();
            public readonly Dictionary<string, Mesh> ringMesh = new Dictionary<string, Mesh>();
            /// <summary>Mesh bentuk tak beraturan (penuh, low-poly) per id benda.</summary>
            public readonly Dictionary<string, (Mesh full, Mesh low)> shapes = new Dictionary<string, (Mesh full, Mesh low)>();
            public Mesh quad;
        }

        private static Material EnsureMaterial(string path, string shaderName, bool reinit, System.Action<Material> init, StringBuilder log)
        {
            var shader = Shader.Find(shaderName);
            if (shader == null) { log.AppendLine("ERROR shader tidak ditemukan: " + shaderName); return null; }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = System.IO.Path.GetFileNameWithoutExtension(path) };
                init?.Invoke(mat);
                AssetDatabase.CreateAsset(mat, path);
                log.AppendLine("Dibuat: " + path);
                return mat;
            }
            bool changed = false;
            if (mat.shader != shader) { mat.shader = shader; changed = true; }
            if (changed || reinit) { init?.Invoke(mat); EditorUtility.SetDirty(mat); log.AppendLine("Diperbarui: " + path); }
            return mat;
        }

        /// <summary>Tekstur noise 3D untuk shader Matahari dan komet (ORB_NOISE_TEXTURE di OrbitariumNoise.hlsl): nilai acak per titik kisi, berulang tiap 64.</summary>
        public static void EnsureNoiseTexture(StringBuilder log)
        {
            const string path = TextureDir + "/Detail/OrbitariumNoise3D.asset";
            const int n = 64;
            var tex = AssetDatabase.LoadAssetAtPath<Texture3D>(path);
            if (tex == null)
            {
                var random = new System.Random(20261215);
                var values = new byte[n * n * n];
                random.NextBytes(values);
                tex = new Texture3D(n, n, n, TextureFormat.R8, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
                tex.SetPixelData(values, 0);
                tex.Apply(false, true);
                AssetDatabase.CreateAsset(tex, path);
                log.AppendLine("Dibuat: " + path);
            }
            foreach (var name in new[] { "Sun", "SunCorona", "CometTail", "CometComa" })
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialDir + "/" + name + ".mat");
                if (mat == null || mat.GetTexture("_NoiseTex") == tex) continue;
                mat.SetTexture("_NoiseTex", tex);
                EditorUtility.SetDirty(mat);
            }
        }

        public static Materials EnsureMaterials(Dictionary<string, PlanetData> data, SimulationSettings settings, bool upgrade, StringBuilder log)
        {
            var m = new Materials();
            m.quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");

            m.orbit = EnsureMaterial(MaterialDir + "/OrbitLine.mat", "Ethrakidz/Orbitarium/OrbitLine", upgrade, mat =>
            {
                mat.SetFloat("_TrailBoost", 1.2f); mat.SetFloat("_Brightness", 1.15f);
            }, log);
            m.marker = EnsureMaterial(MaterialDir + "/PlanetMarker.mat", "Ethrakidz/Orbitarium/PlanetMarker", false, null, log);

            m.sun = EnsureMaterial(MaterialDir + "/Sun.mat", "Ethrakidz/Orbitarium/SunSurface", upgrade, mat =>
            {
                mat.SetTexture("_BaseMap", LoadTex("Sun", "Sun_Color_2k.jpg"));
                // Dijaga agar tidak terpotong putih: hanya kanal merah sedikit > 1 (granulasi/bintik tetap terlihat).
                mat.SetColor("_Tint", Color.white);
                mat.SetFloat("_Intensity", 1.3f);
                mat.SetFloat("_LimbDarkening", 0.5f);
                mat.SetFloat("_Contrast", 0.5f);
                mat.SetColor("_ColorDark", new Color(1.0f, 0.55f, 0.16f));
                mat.SetColor("_ColorBright", new Color(1.0f, 0.9f, 0.68f));
                mat.SetColor("_LimbColor", new Color(1.0f, 0.45f, 0.12f));
                mat.SetFloat("_GranScale", 34f); mat.SetFloat("_GranMix", 0.6f); mat.SetFloat("_BoilSpeed", 0.12f);
                mat.SetFloat("_Spots", 0.55f); mat.SetFloat("_Faculae", 0.5f);
            }, log);
            m.corona = EnsureMaterial(MaterialDir + "/SunCorona.mat", "Ethrakidz/Orbitarium/SunCorona", upgrade, mat =>
            {
                mat.SetColor("_CoronaColor", new Color(1.0f, 0.72f, 0.38f));
                mat.SetFloat("_Intensity", 1.4f); mat.SetFloat("_Extent", 3.2f); mat.SetFloat("_Falloff", 5f);
                mat.SetFloat("_Rays", 0.7f); mat.SetFloat("_RaySpeed", 0.05f); mat.SetFloat("_OuterGlow", 0.35f);
                mat.SetColor("_ChromoColor", new Color(1.0f, 0.32f, 0.14f)); mat.SetFloat("_Chromo", 1.6f);
                mat.SetColor("_PromColor", new Color(1.0f, 0.3f, 0.12f)); mat.SetFloat("_Prominence", 2.5f);
                mat.SetFloat("_PromSpeed", 1f);
            }, log);
            if (m.corona != null) { m.corona.SetFloat("_SunRadius", settings.sunDisplayRadius); EditorUtility.SetDirty(m.corona); }

            m.sky = EnsureMaterial(MaterialDir + "/Sky.mat", "Ethrakidz/Orbitarium/Sky", upgrade, mat =>
            {
                mat.SetTexture("_SkyTex", AssetDatabase.LoadAssetAtPath<Cubemap>(Tex("Sky", "Sky_MilkyWay_4k.jpg")));
                mat.SetFloat("_Exposure", 1.0f); mat.SetFloat("_Saturation", 1.15f);
            }, log);

            foreach (var id in AllPlanets)
            {
                var look = Looks[id];
                string matPath = MaterialDir + "/" + id + ".mat";
                bool earth = id == "Earth";
                var surf = EnsureMaterial(matPath, "Ethrakidz/Orbitarium/PlanetSurface", upgrade, mat =>
                {
                    if (look.color != null) mat.SetTexture("_BaseMap", LoadTex(id, look.color));
                    mat.SetColor("_BaseColor", Color.white);
                    if (look.normal != null)
                    {
                        mat.SetTexture("_NormalMap", LoadTex(id, look.normal));
                        mat.SetFloat("_UseNormal", 1); mat.EnableKeyword("_NORMALMAP");
                        mat.SetFloat("_NormalStrength", look.normalStrength);
                    }
                    mat.SetFloat("_Saturation", look.saturation);
                    mat.SetFloat("_Contrast", look.contrast);
                    mat.SetFloat("_Wrap", look.wrap);
                    if (earth)
                    {
                        mat.SetFloat("_NormalStrength", 4f);
                        mat.SetFloat("_NightIntensity", 2.2f);
                        mat.SetColor("_NightColor", new Color(1.3f, 0.92f, 0.55f));
                        mat.SetFloat("_RimStrength", 0.5f);
                    }
                    ApplySurfaceLook(mat, id, id, null);
                }, log);
                m.surface[id] = surf;
                if (data[id].surfaceMaterial != surf) { data[id].surfaceMaterial = surf; EditorUtility.SetDirty(data[id]); }

                if (look.atmoStrength > 0f)
                {
                    var atmo = EnsureMaterial(MaterialDir + "/" + id + "_Atmosphere.mat", "Ethrakidz/Orbitarium/PlanetAtmosphere", upgrade, mat =>
                    {
                        mat.SetColor("_AtmoColor", look.atmo);
                        mat.SetFloat("_Strength", look.atmoStrength);
                        mat.SetFloat("_InnerFalloff", look.atmoPower + 0.5f);
                    }, log);
                    // Shader perlu tahu skala cangkang agar puncak pendar tepat di tepi planet.
                    atmo.SetFloat("_ShellScale", upgrade ? look.atmoScale : data[id].atmosphereScale);
                    EditorUtility.SetDirty(atmo);
                    m.atmosphere[id] = atmo;
                    if (data[id].atmosphereMaterial != atmo || upgrade)
                    {
                        data[id].atmosphereMaterial = atmo;
                        if (upgrade) data[id].atmosphereScale = look.atmoScale;
                        EditorUtility.SetDirty(data[id]);
                    }
                }

                if (look.ringTex != null)
                {
                    var ring = EnsureMaterial(MaterialDir + "/" + id + "_Ring.mat", "Ethrakidz/Orbitarium/PlanetRing", upgrade, mat =>
                    {
                        mat.SetTexture("_RingTex", LoadTex(id, look.ringTex));
                        mat.SetFloat("_Opacity", look.ringOpacity);
                        mat.SetFloat("_Brightness", look.ringBrightness);
                        mat.SetColor("_Tint", look.ringTint);
                    }, log);
                    m.ring[id] = ring;
                    var d = data[id];
                    if (upgrade || !d.hasRing)
                    {
                        d.hasRing = true; d.ringInnerRadius = look.ringInner; d.ringOuterRadius = look.ringOuter;
                        d.ringLayers = look.ringLayers;
                        d.ringThickness = look.ringThickness != null ? new AnimationCurve(look.ringThickness) : AnimationCurve.Constant(0f, 10f, 0f);
                    }
                    d.ringMaterial = ring;
                    EditorUtility.SetDirty(d);
                    m.ringMesh[id] = EnsureRingMesh(d, log);

                    if (look.ringShadowOnPlanet && surf != null)
                    {
                        // Bayangan cincin di permukaan planet (mengikuti radius cincin di PlanetData).
                        surf.SetFloat("_UseRingShadow", 1); surf.EnableKeyword("_RINGSHADOW");
                        surf.SetTexture("_RingTex", LoadTex(id, look.ringTex));
                        surf.SetFloat("_RingInner", d.ringInnerRadius);
                        surf.SetFloat("_RingOuter", d.ringOuterRadius);
                        EditorUtility.SetDirty(surf);
                    }
                }
            }

            m.earthClouds = EnsureMaterial(MaterialDir + "/EarthClouds.mat", "Ethrakidz/Orbitarium/PlanetClouds", false, mat =>
                mat.SetTexture("_MaskMap", LoadTex("Earth", "Earth_Masks_2k.png")), log);
            return m;
        }

        /// <summary>Aset SatelliteData + material tiap satelit (dibuat bila belum ada; data yang sudah diedit tidak ditimpa).</summary>
        public static List<SatelliteData> EnsureSatellites(StringBuilder log)
        {
            var list = new List<SatelliteData>();
            foreach (var r in SatelliteCatalog.Moons)
            {
                string path = SatelliteDataPath(r.id);
                var d = AssetDatabase.LoadAssetAtPath<SatelliteData>(path);
                if (d == null)
                {
                    d = ScriptableObject.CreateInstance<SatelliteData>();
                    d.satelliteId = r.id; d.displayName = r.name; d.parentId = r.parent; d.order = r.order;
                    d.meanRadiusKm = r.radiusKm; d.triaxialRadiiKm = r.triaxial; d.tidallyLocked = r.locked; d.rotationHours = r.rotationHours;
                    d.semiMajorAxisKm = r.aKm; d.eccentricity = r.e; d.inclinationDeg = r.i; d.ascendingNodeDeg = r.node;
                    d.argumentOfPeriapsisDeg = r.argPeri; d.meanAnomalyJ2000Deg = r.m0; d.orbitalPeriodDays = r.periodDays;
                    d.referencePlane = r.plane; d.orbitColor = r.orbit;
                    d.lunarEphemeris = r.id == "Moon";
                    d.sourceNotes = "Ukuran/periode: dokumen profil planet (Archinal dkk. 2018, dkk.). Elemen orbit rata-rata: JPL SSD. " +
                                    (r.id == "Moon" ? "Posisi: teori Bulan Meeus bab 47 (gerhana sesuai tanggal); elemen J2000 untuk garis orbit." : "Fase awal: ilustrasi.");
                    AssetDatabase.CreateAsset(d, path);
                    log.AppendLine("Dibuat: " + path);
                }

                var mat = EnsureMaterial(MaterialDir + "/Moons/" + r.id + ".mat", "Ethrakidz/Orbitarium/PlanetSurface", false, m =>
                {
                    m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Tex("Moons", r.texture)));
                    m.SetColor("_BaseColor", Color.white);
                    m.SetFloat("_Wrap", r.atmoStrength > 0 ? 0.25f : 0.04f);
                    m.SetFloat("_Ambient", 0.02f);
                    if (r.normal != null)
                    {
                        m.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Tex("Moons", r.normal)));
                        m.SetFloat("_UseNormal", 1); m.EnableKeyword("_NORMALMAP");
                        m.SetFloat("_NormalStrength", 1.5f);
                    }
                    ApplySurfaceLook(m, r.id, "Moons", null);
                }, log);
                if (d.surfaceMaterial != mat) { d.surfaceMaterial = mat; EditorUtility.SetDirty(d); }

                if (r.atmoStrength > 0f)
                {
                    var atmo = EnsureMaterial(MaterialDir + "/Moons/" + r.id + "_Atmosphere.mat", "Ethrakidz/Orbitarium/PlanetAtmosphere", false, m =>
                    {
                        m.SetColor("_AtmoColor", r.atmo); m.SetFloat("_Strength", r.atmoStrength); m.SetFloat("_InnerFalloff", 3f);
                    }, log);
                    atmo.SetFloat("_ShellScale", d.atmosphereScale);
                    if (d.atmosphereMaterial != atmo) { d.atmosphereMaterial = atmo; EditorUtility.SetDirty(d); }
                }
                list.Add(d);
            }
            return list;
        }

        // ---------- Efek visual planet (Des 2026): awan mengalir, aurora, kabut, kilau cincin ----------

        /// <summary>
        /// Nilai efek pada material yang SUDAH ada (dipanggil saat LayoutVersion naik, atau manual lewat script eval).
        /// Pusat bintik: diukur dari tekstur (Jupiter_Color_2k: Bintik Merah Besar u 0,365 v 0,395;
        /// Neptune_Color_2k: Bintik Gelap u 0,557 v 0,414). Kecepatan aliran = ilustrasi (bukan skala waktu simulasi).
        /// </summary>
        public static void ApplyEffectDefaults(StringBuilder log)
        {
            void Surf(string id, System.Action<Material> f)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(MaterialDir + "/" + id + ".mat");
                if (m == null) { log?.AppendLine("PERINGATAN: material " + id + " tidak ada"); return; }
                f(m); EditorUtility.SetDirty(m);
            }
            void Flow(Material m, Vector4 flow, float bands, Vector4 spot)
            {
                m.SetFloat("_UseFlow", 1f); m.EnableKeyword("_FLOW");
                m.SetVector("_FlowParams", flow); m.SetFloat("_FlowBands", bands); m.SetFloat("_FlowPeriod", 10f);
                m.SetVector("_SpotParams", spot);
            }
            void Aurora(Material m, float strength, Color low, Color high, float oval, float width)
            {
                m.SetFloat("_Aurora", strength); m.SetColor("_AuroraColor", low); m.SetColor("_AuroraColor2", high);
                m.SetFloat("_AuroraOval", oval); m.SetFloat("_AuroraWidth", width);
            }
            // 1. Pita awan planet gas (jet bergantian; Neptunus: angin ekuator berlawanan arah rotasi).
            Surf("Jupiter", m => { Flow(m, new Vector4(0.0008f, 0f, 0f, 1f), 12f, new Vector4(0.365f, 0.395f, 0.035f, 0.04f));
                Aurora(m, 0.9f, new Color(0.85f, 0.35f, 1.0f), new Color(0.35f, 0.55f, 1.0f), 15f, 3.5f); });
            Surf("Saturn", m => { Flow(m, new Vector4(0.0005f, 0f, 0f, 1f), 10f, Vector4.zero);
                Aurora(m, 0.6f, new Color(0.9f, 0.4f, 1.0f), new Color(0.4f, 0.5f, 1.0f), 15f, 3f); });
            Surf("Neptune", m => Flow(m, new Vector4(0.0008f, 0f, -1f, 0.3f), 6f, new Vector4(0.557f, 0.414f, 0.04f, 0.05f)));
            // 4. Venus: super-rotasi awan (seragam) + ekuator lebih cepat → pola "Y".
            Surf("Venus", m => Flow(m, new Vector4(0.002f, 1f, 0.5f, 0f), 6f, Vector4.zero));
            // 6. Aurora Bumi: oval hijau (oksigen) dengan tepi atas ungu-merah.
            Surf("Earth", m => Aurora(m, 1.0f, new Color(0.25f, 1.0f, 0.5f), new Color(0.8f, 0.3f, 0.9f), 20f, 4f));

            // 3 & 5. Atmosfer: senja Bumi, hamburan maju kabut (Pluto biru, Mars, Venus, Titan).
            void Atmo(string path, System.Action<Material> f)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) return;
                f(m); EditorUtility.SetDirty(m);
            }
            Atmo(MaterialDir + "/Earth_Atmosphere.mat", m => { m.SetFloat("_Sunset", 1f); m.SetFloat("_Forward", 0.5f); });
            Atmo(MaterialDir + "/Pluto_Atmosphere.mat", m => { m.SetFloat("_Strength", 0.8f); m.SetFloat("_Forward", 2.0f); });
            // Senja di Mars justru kebiruan (debu halus menghamburkan biru ke depan).
            Atmo(MaterialDir + "/Mars_Atmosphere.mat", m => { m.SetFloat("_Forward", 0.8f); m.SetFloat("_Sunset", 0.6f);
                m.SetColor("_SunsetColor", new Color(0.45f, 0.65f, 1.0f)); });
            Atmo(MaterialDir + "/Venus_Atmosphere.mat", m => m.SetFloat("_Forward", 0.6f));
            Atmo(MaterialDir + "/Moons/Titan_Atmosphere.mat", m => m.SetFloat("_Forward", 1.5f));

            // 7. Cincin Saturnus: kilau butiran es dari dekat (hamburan maju aktif di semua cincin, bawaan shader).
            Atmo(MaterialDir + "/Saturn_Ring.mat", m => { m.SetFloat("_Sparkle", 0.8f); m.SetFloat("_SparkleScale", 150f); });
            log?.AppendLine("Efek visual planet diterapkan (aliran awan, aurora, kabut, kilau cincin).");
        }

        // ---------- Permukaan benda padat (Des 2026, v7): relief, regolit, detail dekat, bayangan relief ----------

        private class SurfaceLook
        {
            public string normal;              // normal map (null = biarkan yang ada)
            public float normalStrength = 1f;
            public float lunarLambert, opposition;
            public float detail, detailScale = 16f;   // detail = 0 → mati
            public string height; public float heightScale;
        }

        /// <summary>
        /// Nilai permukaan per benda. Relief Bulan = NASA LRO LOLA, Mars = MGS MOLA (peta ketinggian asli);
        /// satelit berkawah = relief TURUNAN dari peta warna. Pluto & Charon = peta ketinggian New Horizons (46% permukaan yang terpotret).
        /// Io/Europa/Enceladus/Triton sengaja tanpa relief turunan
        /// dan tanpa detail kawah (belang warnanya bukan relief; permukaannya muda dan hampir tanpa kawah).
        /// Rentang ketinggian (× R) = (maks − min) / radius × 3 (pembesaran vertikal agar bayangan terlihat).
        /// Lommel–Seeliger: regolit gelap ±0,9; es terang lebih Lambert (0,3); Mars 0,3 (debu + atmosfer tipis).
        /// </summary>
        private static Dictionary<string, SurfaceLook> SurfaceLooks() => new Dictionary<string, SurfaceLook>
        {
            ["Moon"] = new SurfaceLook { normal = "Moon_Normal_2k.png", lunarLambert = 0.9f, opposition = 0.3f, detail = 0.7f, detailScale = 24f,
                                         height = "Moon_Height_2k.png", heightScale = 19152f / 1737400f * 3f },   // LOLA: −8,66 … +10,49 km
            ["Mars"] = new SurfaceLook { normal = "Mars_Normal_2k.png", lunarLambert = 0.3f, opposition = 0.1f, detail = 0.45f, detailScale = 24f,
                                         height = "Mars_Height_2k.png", heightScale = 29266f / 3396000f * 3f },   // MOLA: −8,12 … +21,15 km
            ["Mercury"] = new SurfaceLook { normalStrength = 1.2f, lunarLambert = 0.9f, opposition = 0.3f, detail = 0.7f, detailScale = 24f },
            ["Ceres"] = new SurfaceLook { normalStrength = 1.3f, lunarLambert = 0.8f, opposition = 0.25f, detail = 0.6f },
            ["Halley"] = new SurfaceLook { normal = "Halley_Normal_2k.png", normalStrength = 1.2f, lunarLambert = 0.9f, opposition = 0.2f, detail = 0.6f, detailScale = 12f },
            ["Pluto"] = new SurfaceLook { normal = "Pluto_Normal_2k.png", detail = 0.25f, detailScale = 24f, lunarLambert = 0.4f, opposition = 0.1f },
            ["Phobos"] = new SurfaceLook { normal = "Phobos_Normal_2k.png", normalStrength = 1.3f, lunarLambert = 0.9f, opposition = 0.3f, detail = 0.6f, detailScale = 12f },
            ["Deimos"] = new SurfaceLook { normal = "Deimos_Normal_2k.png", normalStrength = 1.3f, lunarLambert = 0.9f, opposition = 0.3f, detail = 0.5f, detailScale = 12f },
            ["Mimas"] = new SurfaceLook { normal = "Mimas_Normal_1k.png", lunarLambert = 0.6f, opposition = 0.15f, detail = 0.5f },
            ["Ganymede"] = new SurfaceLook { normal = "Ganymede_Normal_1k.png", lunarLambert = 0.6f, opposition = 0.15f, detail = 0.5f },
            ["Charon"] = new SurfaceLook { normal = "Charon_Normal_2k.png", lunarLambert = 0.6f, opposition = 0.15f, detail = 0.5f },
            ["Oberon"] = new SurfaceLook { normal = "Oberon_Normal_1k.png", lunarLambert = 0.6f, opposition = 0.15f, detail = 0.5f },
            ["Titania"] = new SurfaceLook { normal = "Titania_Normal_1k.png", lunarLambert = 0.6f, opposition = 0.15f, detail = 0.5f },
            ["Proteus"] = new SurfaceLook { normal = "Proteus_Normal_2k.png", normalStrength = 1.2f, lunarLambert = 0.8f, opposition = 0.2f, detail = 0.5f, detailScale = 12f },
            ["Nereid"] = new SurfaceLook { normal = "Nereid_Normal_2k.png", normalStrength = 1.2f, lunarLambert = 0.8f, opposition = 0.2f, detail = 0.5f, detailScale = 12f },
            ["Io"] = new SurfaceLook { lunarLambert = 0.6f, opposition = 0.1f },
            ["Miranda"] = new SurfaceLook { lunarLambert = 0.6f, opposition = 0.1f },
            ["Europa"] = new SurfaceLook { lunarLambert = 0.3f, opposition = 0.1f },
            ["Enceladus"] = new SurfaceLook { lunarLambert = 0.3f, opposition = 0.1f },
            ["Triton"] = new SurfaceLook { lunarLambert = 0.3f, opposition = 0.1f },
        };

        /// <summary>Terapkan nilai permukaan ke satu material (folder tekstur: id planet, atau "Moons" untuk satelit).</summary>
        private static void ApplySurfaceLook(Material m, string id, string folder, StringBuilder log)
        {
            if (m == null || !SurfaceLooks().TryGetValue(id, out var s)) return;
            if (s.normal != null)
            {
                var nt = AssetDatabase.LoadAssetAtPath<Texture2D>(Tex(folder, s.normal));
                if (nt != null)
                {
                    m.SetTexture("_NormalMap", nt);
                    m.SetFloat("_UseNormal", 1f); m.EnableKeyword("_NORMALMAP");
                    m.SetFloat("_NormalStrength", s.normalStrength);
                }
                else log?.AppendLine("PERINGATAN: normal map tidak ada: " + Tex(folder, s.normal));
            }
            else if (m.IsKeywordEnabled("_NORMALMAP")) m.SetFloat("_NormalStrength", s.normalStrength);
            m.SetFloat("_LunarLambert", s.lunarLambert);
            m.SetFloat("_Opposition", s.opposition);

            bool hasNormal = m.IsKeywordEnabled("_NORMALMAP");
            var detailTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Tex("Detail", "Rock_Detail_1k.png"));
            if (s.detail > 0f && hasNormal && detailTex != null)
            {
                m.SetTexture("_DetailMap", detailTex);
                m.SetFloat("_DetailScale", s.detailScale);
                m.SetFloat("_DetailStrength", s.detail);
                m.SetVector("_DetailFade", new Vector4(8f, 3.5f, 0f, 0f));
                m.SetFloat("_UseDetail", 1f); m.EnableKeyword("_DETAIL");
            }
            else { m.SetFloat("_UseDetail", 0f); m.DisableKeyword("_DETAIL"); }

            var ht = s.height != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(Tex(folder, s.height)) : null;
            if (ht != null && hasNormal)
            {
                m.SetTexture("_HeightMap", ht);
                m.SetFloat("_HeightScale", s.heightScale);
                m.SetFloat("_ShadowReach", 0.03f);
                m.SetFloat("_TerrainShadow", 0.85f);
                m.SetFloat("_UseTerrainShadow", 1f); m.EnableKeyword("_TERRAINSHADOW");
            }
            else
            {
                if (s.height != null) log?.AppendLine("PERINGATAN: peta ketinggian tidak ada: " + Tex(folder, s.height));
                m.SetFloat("_UseTerrainShadow", 0f); m.DisableKeyword("_TERRAINSHADOW");
            }
            EditorUtility.SetDirty(m);
        }

        /// <summary>Terapkan nilai permukaan ke semua planet & satelit yang terdaftar (saat LayoutVersion naik, atau manual).</summary>
        public static void ApplySurfaceLookAll(StringBuilder log)
        {
            int n = 0;
            foreach (var id in SurfaceLooks().Keys)
            {
                bool planet = System.Array.IndexOf(AllPlanets, id) >= 0;
                string path = planet ? MaterialDir + "/" + id + ".mat" : MaterialDir + "/Moons/" + id + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { log?.AppendLine("PERINGATAN: material " + path + " tidak ada"); continue; }
                ApplySurfaceLook(m, id, planet ? id : "Moons", log);
                n++;
            }
            var belt = AssetDatabase.LoadAssetAtPath<Material>(MaterialDir + "/AsteroidBelt.mat");
            if (belt != null) { belt.SetFloat("_Facet", 0.7f); belt.SetFloat("_LunarLambert", 0.9f); EditorUtility.SetDirty(belt); }
            log?.AppendLine("Permukaan benda padat diterapkan: " + n + " material (relief LOLA/MOLA, regolit, detail, bayangan relief).");
        }

        /// <summary>Mesh bentuk tak beraturan (penuh 320×160 dan low 48×24); isi disegarkan tiap build mengikuti ShapeMeshBuilder.</summary>
        public static Dictionary<string, (Mesh full, Mesh low)> EnsureShapeMeshes(StringBuilder log)
        {
            var dict = new Dictionary<string, (Mesh full, Mesh low)>();
            foreach (string id in ShapeMeshBuilder.Ids)
            {
                string n = "Shape_" + id, radius = MeshDir + "/Radius_" + id + ".bytes";
                var full = EnsureGeneratedMesh(MeshDir + "/" + n + ".asset", ShapeMeshBuilder.Build(radius, 320, 160, n), log);
                var low = EnsureGeneratedMesh(MeshDir + "/" + n + "_Low.asset", ShapeMeshBuilder.Build(radius, 48, 24, n + "_Low"), log);
                dict[id] = (full, low);
            }
            return dict;
        }

        private static Mesh EnsureGeneratedMesh(string path, Mesh fresh, StringBuilder log)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                AssetDatabase.CreateAsset(fresh, path);
                log.AppendLine("Dibuat: " + path);
                return fresh;
            }
            mesh.Clear();
            mesh.vertices = fresh.vertices; mesh.normals = fresh.normals; mesh.tangents = fresh.tangents; mesh.uv = fresh.uv;
            mesh.triangles = fresh.triangles;
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            Object.DestroyImmediate(fresh);
            return mesh;
        }

        public static VolumeProfile EnsureVolumeProfile(StringBuilder log)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if (profile != null) return profile;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumePath);
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.0f);
            bloom.intensity.Override(0.7f);
            bloom.scatter.Override(0.7f);
            bloom.highQualityFiltering.Override(false);
            bloom.downscale.Override(BloomDownscaleMode.Quarter);   // seperempat resolusi + Dual: ±60% lebih ringan, pendarnya setara
            bloom.filter.Override(BloomFilterMode.Dual);
            bloom.name = "Bloom";
            AssetDatabase.AddObjectToAsset(bloom, profile);
            EditorUtility.SetDirty(profile);
            log.AppendLine("Dibuat: " + VolumePath + " (Bloom)");
            return profile;
        }

        // ---------- Scene ----------

        public static void BuildScene(SimulationSettings settings, Dictionary<GraphicsTier, UniversalRenderPipelineAsset> urp,
            Mesh sphere, Materials mats, VolumeProfile volumeProfile, IList<PlanetData> planets, IList<SatelliteData> satelliteData, StringBuilder log)
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                log.AppendLine("BATAL: scene aktif bukan " + ScenePath + " (aktif: " + scene.path + ")");
                return;
            }

            var root = FindOrCreate(null, "Orbitarium");
            var clock = GetOrAdd<SimulationClock>(root);
            var so = new SerializedObject(clock);
            so.FindProperty("settings").objectReferenceValue = settings;
            so.ApplyModifiedPropertiesWithoutUndo();

            var switcher = GetOrAdd<OrbitariumPipelineSwitcher>(root);
            switcher.Configure(urp[GraphicsTier.Low], urp[GraphicsTier.Medium], urp[GraphicsTier.High], settings);
            var swSo = new SerializedObject(switcher);
            swSo.FindProperty("initialTier").enumValueIndex = (int)GraphicsTier.High;   // bawaan: Tinggi
            swSo.ApplyModifiedPropertiesWithoutUndo();

            // Matahari + korona
            var sunGo = FindOrCreate(root.transform, "Sun");
            var sunTilt = FindOrCreate(sunGo.transform, "Tilt");
            var sunBodyGo = FindOrCreate(sunTilt.transform, "Body");
            SetupMesh(sunBodyGo, sphere, mats.sun);
            var lightGo = FindOrCreate(sunGo.transform, "SunLight");
            var light = GetOrAdd<Light>(lightGo);
            var corona = FindOrCreate(sunGo.transform, "Corona");
            SetupMesh(corona, mats.quad, mats.corona);
            var sun = GetOrAdd<SunBody>(sunGo);
            sun.Configure(clock, sunTilt.transform, sunBodyGo.transform, light);

            // Planet, cincin, atmosfer, penanda, orbit
            var planetsRoot = FindOrCreate(root.transform, "Planets");
            var orbitsRoot = FindOrCreate(root.transform, "Orbits");
            var bodies = new List<PlanetBody>();
            foreach (var p in planets)
            {
                string id = p.bodyId;
                var pGo = FindOrCreate(planetsRoot.transform, id);
                var tilt = FindOrCreate(pGo.transform, "Tilt");
                var body = FindOrCreate(tilt.transform, "Body");
                SetupMesh(body, mats.shapes.TryGetValue(id, out var pShape) ? pShape.full : sphere, p.surfaceMaterial);

                if (id == "Earth" && mats.earthClouds != null)
                {
                    var clouds = FindOrCreate(body.transform, "Clouds");
                    SetupMesh(clouds, sphere, mats.earthClouds);
                    GetOrAdd<PlanetCloudLayer>(pGo).Configure(clouds.transform);
                }
                if (p.atmosphereMaterial != null)
                {
                    var atmo = FindOrCreate(body.transform, "Atmosphere");
                    SetupMesh(atmo, sphere, p.atmosphereMaterial);
                    atmo.transform.localScale = Vector3.one * p.atmosphereScale;
                }
                Transform ringT = null;
                if (p.hasRing && p.ringMaterial != null && mats.ringMesh.TryGetValue(id, out var ringMesh))
                {
                    var ring = FindOrCreate(tilt.transform, "Ring");
                    SetupMesh(ring, ringMesh, p.ringMaterial);
                    ringT = ring.transform;
                }
                var planetBody = GetOrAdd<PlanetBody>(pGo);
                planetBody.Configure(p, clock, tilt.transform, body.transform, ringT);
                bodies.Add(planetBody);

                var marker = FindOrCreate(pGo.transform, "Marker");
                SetupMesh(marker, mats.quad, mats.marker);
                GetOrAdd<PlanetMarker>(marker).Configure(p, settings);

                var oGo = FindOrCreate(orbitsRoot.transform, "Orbit_" + id);
                var lr = oGo.GetComponent<LineRenderer>();
                if (lr != null) Object.DestroyImmediate(lr);   // versi lama (TAHAP 1–2)
                GetOrAdd<MeshFilter>(oGo);
                GetOrAdd<MeshRenderer>(oGo);
                GetOrAdd<OrbitPath>(oGo).Configure(p, settings, clock, mats.orbit);

                if (p.kind == BodyKind.Comet)
                {
                    // Komet: koma + ekor ion + ekor debu (anak dari objek komet, tidak ikut miring/berputar).
                    var ion = FindOrCreate(pGo.transform, "IonTail");
                    var dust = FindOrCreate(pGo.transform, "DustTail");
                    var comaGo = FindOrCreate(pGo.transform, "Coma");
                    SetupMesh(ion, null, mats.cometTail);
                    SetupMesh(dust, null, mats.cometTail);
                    SetupMesh(comaGo, mats.quad, mats.cometComa);
                    GetOrAdd<CometTail>(pGo).Configure(planetBody, sunGo.transform,
                        ion.GetComponent<MeshRenderer>(), dust.GetComponent<MeshRenderer>(), comaGo.GetComponent<MeshRenderer>());
                }
                log.AppendLine("Scene: " + id + (ringT != null ? " + cincin" : "") + (p.atmosphereMaterial != null ? " + atmosfer" : "") + " + orbit + penanda");
            }

            // Satelit: Planet/Moons/<id> = kerangka acuan (SatelliteBody) → Body (bergerak) + Orbit (pita orbit).
            var satellites = new List<SatelliteBody>();
            foreach (var sd in satelliteData)
            {
                var parentBody = bodies.Find(b => b.Data.bodyId == sd.parentId);
                if (parentBody == null) { log.AppendLine("PERINGATAN: induk tidak ada untuk " + sd.satelliteId); continue; }
                var moonsRoot = FindOrCreate(parentBody.transform, "Moons");
                var frame = FindOrCreate(moonsRoot.transform, sd.satelliteId);
                var mBody = FindOrCreate(frame.transform, "Body");
                SetupMesh(mBody, mats.shapes.TryGetValue(sd.satelliteId, out var sShape) ? sShape.full : sphere, sd.surfaceMaterial);
                var rends = new List<Renderer> { mBody.GetComponent<MeshRenderer>() };
                if (sd.atmosphereMaterial != null)
                {
                    var atmo = FindOrCreate(mBody.transform, "Atmosphere");
                    SetupMesh(atmo, sphere, sd.atmosphereMaterial);
                    atmo.transform.localScale = Vector3.one * sd.atmosphereScale;
                    rends.Add(atmo.GetComponent<MeshRenderer>());
                }
                var orbitGo = FindOrCreate(frame.transform, "Orbit");
                GetOrAdd<MeshFilter>(orbitGo);
                var orbitR = GetOrAdd<MeshRenderer>(orbitGo);
                var sat = GetOrAdd<SatelliteBody>(frame);
                sat.Configure(sd, clock, parentBody, mBody.transform, rends, orbitR);
                sat.ApplyStatic();
                GetOrAdd<OrbitPath>(orbitGo).ConfigureSatellite(sat, settings, clock, mats.orbit);
                satellites.Add(sat);
            }
            log.AppendLine("Scene: " + satellites.Count + " satelit");

            // Sabuk asteroid (1 mesh, orbit dihitung di GPU)
            var beltGo = FindOrCreate(root.transform, "AsteroidBelt");
            GetOrAdd<MeshFilter>(beltGo);
            var beltR = GetOrAdd<MeshRenderer>(beltGo);
            beltR.sharedMaterial = mats.asteroid;
            GetOrAdd<AsteroidBelt>(beltGo).Configure(settings, clock, switcher);
            log.AppendLine("Scene: sabuk asteroid (" + settings.asteroidCountLow + "/" + settings.asteroidCountMedium + "/" + settings.asteroidCountHigh + ")");

            // Bloom (Volume global; aktif bila kamera merender post-processing = Medium/High)
            var postGo = FindOrCreate(root.transform, "PostFX");
            var vol = GetOrAdd<Volume>(postGo);
            vol.isGlobal = true;
            vol.sharedProfile = volumeProfile;

            GetOrAdd<OrbitariumBackground>(root).Configure(Camera.main);

            // Skybox Bima Sakti (setelan lighting milik scene ini saja)
            RenderSettings.skybox = mats.sky;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;

            var cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = false; // scene dibuat dari template 2D
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.backgroundColor = Color.black;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 8000f;
                cam.fieldOfView = 60f;
                cam.transform.position = new Vector3(0f, 1500f, -1500f);
                cam.transform.LookAt(Vector3.zero);
                var camData = cam.GetUniversalAdditionalCameraData();
                camData.renderPostProcessing = true;
                camData.renderShadows = false;
                EditorUtility.SetDirty(cam);
                EditorUtility.SetDirty(cam.transform);

                // TAHAP 4: kamera sentuh + UI
                var controller = GetOrAdd<OrbitCameraController>(cam.gameObject);
                controller.Configure(settings);

                // TAHAP 5: tingkat grafis adaptif + isi per tingkat
                var graphics = GetOrAdd<GraphicsTierManager>(root);
                graphics.Configure(switcher);
                var optional = new List<GameObject>();
                var ringSwaps = new List<TierContentApplier.RingSwap>();
                MeshRenderer earthBody = null;
                foreach (var b in bodies)
                {
                    var bodyT = b.transform.Find("Tilt/Body");
                    if (b.Data.bodyId == "Earth" && bodyT != null) earthBody = bodyT.GetComponent<MeshRenderer>();
                    foreach (var n in new[] { "Clouds", "Atmosphere" })
                    {
                        var t = bodyT != null ? bodyT.Find(n) : null;
                        if (t != null) optional.Add(t.gameObject);
                    }
                    var ringT = b.transform.Find("Tilt/Ring");
                    if (ringT != null && b.Data.ringLayers > 1 && mats.ringMesh.TryGetValue(b.Data.bodyId, out var full))
                        ringSwaps.Add(new TierContentApplier.RingSwap
                        {
                            filter = ringT.GetComponent<MeshFilter>(), fullMesh = full,
                            lowMesh = EnsureRingMeshLow(b.Data, log),
                        });
                }
                foreach (var s in satellites)
                {
                    var a = s.FocusTransform.Find("Atmosphere");
                    if (a != null) optional.Add(a.gameObject);
                }
                var applier = GetOrAdd<TierContentApplier>(root);
                applier.Configure(switcher, optional, ringSwaps, earthBody);
                GetOrAdd<EclipseShadowSystem>(root);   // gerhana Bumi–Bulan (ukuran asli) + transit satelit
                var sphereFilters = new List<MeshFilter> { sunBodyGo.GetComponent<MeshFilter>() };
                var shapeSwaps = new List<TierContentApplier.ShapeSwap>();
                void AddBodyFilter(MeshFilter f, string bodyId)
                {
                    if (f == null) return;
                    if (mats.shapes.TryGetValue(bodyId, out var shp))
                        shapeSwaps.Add(new TierContentApplier.ShapeSwap { filter = f, fullMesh = shp.full, lowMesh = shp.low });
                    else sphereFilters.Add(f);
                }
                foreach (var s in satellites)
                {
                    AddBodyFilter(s.FocusTransform.GetComponent<MeshFilter>(), s.Data.satelliteId);
                    var a = s.FocusTransform.Find("Atmosphere");
                    if (a != null) sphereFilters.Add(a.GetComponent<MeshFilter>());
                }
                var highRes = new List<TierContentApplier.HighResSwap>();
                foreach (var b in bodies)
                {
                    var bt = b.transform.Find("Tilt/Body");
                    if (bt == null) continue;
                    AddBodyFilter(bt.GetComponent<MeshFilter>(), b.Data.bodyId);
                    foreach (var n in new[] { "Clouds", "Atmosphere" })
                    {
                        var c = bt.Find(n);
                        if (c != null) sphereFilters.Add(c.GetComponent<MeshFilter>());
                    }
                    // Peta warna 4K khusus High (Solar System Scope, sama dengan peta 2K, hanya lebih tajam).
                    if (b.Data.bodyId == "Jupiter" || b.Data.bodyId == "Saturn")
                        highRes.Add(new TierContentApplier.HighResSwap
                        {
                            renderer = bt.GetComponent<MeshRenderer>(), resourcePath = "Orbitarium/" + b.Data.bodyId + "_Color_4k",
                        });
                }
                applier.ConfigureSpheres(sphereFilters, sphere, EnsureSphereMeshLow(log));
                applier.ConfigureShapes(shapeSwaps);
                applier.ConfigureHighRes(highRes);
                log.AppendLine("Grafis adaptif: " + optional.Count + " objek opsional, " + ringSwaps.Count + " cincin berlapis, "
                               + shapeSwaps.Count + " bentuk tak beraturan, " + highRes.Count + " tekstur 4K tambahan");

                OrbitariumUIBuilder.Connect(clock, controller, bodies, graphics, GetOrAdd<BodyIsolation>(root), log);
            }
            else log.AppendLine("PERINGATAN: Main Camera tidak ditemukan");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine("Scene disimpan: " + scene.path);
        }

        private static void SetupMesh(GameObject go, Mesh mesh, Material mat)
        {
            GetOrAdd<MeshFilter>(go).sharedMesh = mesh;
            var mr = GetOrAdd<MeshRenderer>(go);
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private static GameObject FindOrCreate(Transform parent, string name)
        {
            if (parent != null)
            {
                var t = parent.Find(name);
                if (t != null) return t.gameObject;
            }
            else
            {
                foreach (var g in SceneManager.GetActiveScene().GetRootGameObjects())
                    if (g.name == name) return g;
            }
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }
    }
}
