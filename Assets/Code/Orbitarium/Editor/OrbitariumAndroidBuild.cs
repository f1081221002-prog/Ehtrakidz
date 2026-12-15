using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ethrakidz.Orbitarium.EditorTools
{
    /// <summary>
    /// Membuat APK yang isinya hanya scene Orbitarium. Dipanggil GitHub Actions (.github/workflows/orbitarium-android.yml).
    /// Setelan di bawah hanya diubah di salinan proyek milik server; karena itu skrip menolak dijalankan dari Editor biasa.
    /// </summary>
    public static class OrbitariumAndroidBuild
    {
        private const string ScenePath = "Assets/Scenes/Orbitarium (testing).unity";
        private const string SettingsFolder = "Assets/Settings/Orbitarium/";

        public static void Build()
        {
            if (!Application.isBatchMode)
            {
                Debug.LogError("Build ini hanya untuk GitHub Actions, supaya setelan proyek di laptop tidak berubah.");
                return;
            }
            try
            {
                EditorApplication.Exit(Run() ? 0 : 1);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        private static bool Run()
        {
            var android = NamedBuildTarget.Android;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            // Harian: ARM64 saja supaya kode tidak dikompilasi dua kali. Lengkap: ditambah ARMv7 untuk HP murah yang Android-nya masih 32-bit.
            bool full = Argument("-orbitariumJenis") == "lengkap";
            PlayerSettings.Android.targetArchitectures = full ? AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64 : AndroidArchitecture.ARM64;
            Debug.Log($"[BUILD] jenis={(full ? "lengkap" : "harian")} arsitektur={PlayerSettings.Android.targetArchitectures} kompilasi={PlayerSettings.GetIl2CppCompilerConfiguration(android)}/{PlayerSettings.GetIl2CppCodeGeneration(android)}");
            if (int.TryParse(Argument("-androidVersionCode"), out int code)) PlayerSettings.Android.bundleVersionCode = code;

            // Tampilan dirancang mendatar.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;

            string keystore = Argument("-androidKeystoreName");
            if (!string.IsNullOrEmpty(keystore))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = System.IO.Path.GetFullPath(keystore);
                PlayerSettings.Android.keystorePass = Argument("-androidKeystorePass");
                PlayerSettings.Android.keyaliasName = Argument("-androidKeyaliasName");
                PlayerSettings.Android.keyaliasPass = Argument("-androidKeyaliasPass");
            }

            // Tanpa layar pembuka "Made with Unity". Sudah mati di setelan proyek; dikunci di sini supaya APK tidak ikut berubah.
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            Debug.Log($"[BUILD] splash Unity={PlayerSettings.SplashScreen.show}");

            UsePipelineAssets();
            EditorUserBuildSettings.buildAppBundle = false;

            string path = Argument("-customBuildPath");
            if (string.IsNullOrEmpty(path)) path = "build/Android/Orbitarium.apk";
            if (!path.EndsWith(".apk", StringComparison.OrdinalIgnoreCase)) path += ".apk";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
            });
            foreach (var step in report.steps)
                foreach (var m in step.messages.Where(m => m.type == LogType.Error || m.type == LogType.Exception))
                    Debug.Log("[BUILD] GALAT (" + step.name + "): " + m.content);
            foreach (var step in report.steps.Where(x => x.duration.TotalSeconds >= 15))
                Debug.Log($"[BUILD] waktu {step.duration:hh\\:mm\\:ss} {new string('-', step.depth)}{step.name}");
            var s = report.summary;
            Debug.Log($"[BUILD] hasil={s.result} semua berkas termasuk simbol debug={s.totalSize / 1048576f:F1} MB waktu={s.totalTime:hh\\:mm\\:ss} galat={s.totalErrors} berkas={path}");
            bool ok = s.result == BuildResult.Succeeded && System.IO.File.Exists(path);
            if (ok)
            {
                Debug.Log($"[BUILD] APK {new System.IO.FileInfo(path).Length / 1048576f:F1} MB");
                Debug.Log("Build succeeded!");   // tanda sukses yang dicari GameCI
            }
            return ok;
        }

        /// <summary>
        /// Unity membuang shader yang tidak dipakai aset URP di Quality Settings. Aset Orbitarium baru dipasang saat scene jalan,
        /// jadi harus didaftarkan di sini; tanpa ini bayangan dan efek bisa hilang di HP.
        /// </summary>
        private static void UsePipelineAssets()
        {
            string[] tiers = { "Low", "Medium", "High" };
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                string path = SettingsFolder + "Orbitarium_URP_" + tiers[i % tiers.Length] + ".asset";
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                if (asset == null) throw new Exception("Aset tidak ditemukan: " + path);
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = asset;
            }
            QualitySettings.SetQualityLevel(current, false);
            AssetDatabase.SaveAssets();
        }

        private static string Argument(string name)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : "";
        }
    }
}
