using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ethrakidz.Loading
{
    /// <summary>
    /// Layar pemuatan Ethrakidz (teknik preloading + warm-up, "hidden loading"): semua yang berat dimuat dan digambar sekali
    /// di balik layar ini, jadi tidak tersendat saat dipakai pertama kali. Muncul sendiri saat aplikasi dibuka, dan saat pindah
    /// scene lewat <see cref="LoadScene"/>. Tampilannya ada di Assets/Resources/Ethrakidz/LoadingScreen.prefab.
    /// Aset berat baru cukup didaftarkan dengan <see cref="Register"/> dari Awake/Start (lihat README, "Layar pemuatan").
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // statis diisi ulang oleh Boot di setiap Play (lihat README)
    public class LoadingScreen : MonoBehaviour
    {
        private const string PrefabPath = "Ethrakidz/LoadingScreen";
        private const float StepBudget = 0.012f;     // detik kerja per frame supaya bar tetap bergerak
        private const float MinVisible = 0.8f;       // lebih singkat dari ini tampak seperti kedipan
        private const float MaxSeconds = 25f;        // pengaman: permainan selalu terbuka walau ada tugas yang macet

        private static LoadingScreen current;

        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform barFill;
        [SerializeField] private RectTransform spinner;
        [Tooltip("Tempat gambar kecil untuk memanaskan tekstur dan shader UI; tertutup latar.")]
        [SerializeField] private RectTransform warmupArea;
        [SerializeField] private float spinnerDegreesPerSecond = -70f;
        [SerializeField] private float fadeSeconds = 0.35f;

        private readonly List<IEnumerator<float>> tasks = new List<IEnumerator<float>>();
        private readonly List<Action> whenDone = new List<Action>();
        private AsyncOperation sceneLoad;
        private float target, shown, shownAt, stepStart, previousTimeScale;
        private bool finished;

        /// <summary>Layar pemuatan sedang menutupi scene dan masih menerima tugas.</summary>
        public static bool Active => current != null && !current.finished;

        /// <summary>Masih ada sisa waktu kerja di frame ini. Tugas yang mencicil memeriksanya di dalam loop.</summary>
        public static bool HasTime => current != null && Time.realtimeSinceStartup - current.stepStart < StepBudget;

        /// <summary>Induk objek UI sementara untuk pemanasan (di belakang latar layar pemuatan).</summary>
        public static RectTransform WarmupArea => current != null ? current.warmupArea : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            current = null;
            if (SceneManager.GetActiveScene().name.StartsWith("InitTestScene")) return;   // Test Runner menampilkannya sendiri bila perlu
            Show(null);
        }

        /// <summary>Pindah scene di balik layar pemuatan. Pakai ini sebagai ganti SceneManager.LoadScene.</summary>
        public static void LoadScene(string sceneName)
        {
            if (Show(null)) current.sceneLoad = SceneManager.LoadSceneAsync(sceneName);
            else SceneManager.LoadScene(sceneName);
        }

        /// <summary>Tampilkan layar; bila <paramref name="load"/> diisi, tugas dimulai setelah scene itu selesai dimuat.</summary>
        public static bool Show(AsyncOperation load)
        {
            if (current != null) Destroy(current.gameObject);
            current = null;
            var prefab = Resources.Load<LoadingScreen>(PrefabPath);
            if (prefab == null) return false;   // tanpa prefab aplikasi tetap jalan, hanya tanpa layar pemuatan
            current = Instantiate(prefab);
            current.name = "Layar Pemuatan";
            current.sceneLoad = load;
            DontDestroyOnLoad(current.gameObject);
            return true;
        }

        /// <summary>
        /// Daftarkan pekerjaan berat. Setiap MoveNext = satu cicilan dalam satu frame; nilai yang dikembalikan = kemajuan 0..1.
        /// Mengembalikan false bila tidak ada layar pemuatan (pemanggil memakai jalur biasanya).
        /// </summary>
        public static bool Register(IEnumerator<float> task)
        {
            if (!Active) return false;
            current.tasks.Add(task);
            return true;
        }

        /// <summary>Jalankan setelah layar terbuka, atau langsung bila tidak ada layar. Untuk pembuka yang harus dilihat anak.</summary>
        public static void WhenDone(Action action)
        {
            if (Active) current.whenDone.Add(action);
            else action();
        }

        private void Awake()
        {
            shownAt = Time.realtimeSinceStartup;
            // Animasi pembuka scene ditahan supaya tidak terlewat di balik layar ini.
            previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            SetBar(0f);
        }

        private void OnDestroy()
        {
            foreach (var t in tasks) t.Dispose();
            if (!finished) Time.timeScale = previousTimeScale;
            if (current == this) current = null;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (spinner != null) spinner.Rotate(0f, 0f, spinnerDegreesPerSecond * dt);
            // Bar mengejar kemajuan asli, dan merambat pelan bila satu tugas lama, supaya tidak tampak macet.
            shown = Mathf.Max(shown, Mathf.Lerp(shown, target, 1f - Mathf.Exp(-9f * dt)));
            if (!finished) shown = Mathf.Min(0.97f, shown + 0.012f * dt);
            SetBar(shown);
        }

        private IEnumerator Start()
        {
            while (sceneLoad != null && !sceneLoad.isDone)
            {
                target = 0.25f * sceneLoad.progress;
                yield return null;
            }
            // Dua frame: semua Start() scene sudah jalan dan sudah mendaftarkan tugasnya.
            yield return null;
            yield return null;
            target = 0.25f;
            tasks.Add(UiWarmup.Run());

            for (int i = 0; i < tasks.Count; i++)   // daftar boleh bertambah selagi berjalan
            {
                while (Time.realtimeSinceStartup - shownAt < MaxSeconds && Step(tasks[i], out float progress))
                {
                    target = 0.25f + 0.75f * (i + Mathf.Clamp01(progress)) / tasks.Count;
                    yield return null;
                }
            }

            GC.Collect();   // sampah pemuatan dibersihkan di sini, bukan di tengah permainan
            // Baru dibuka setelah geraknya rata (paling lama 1 detik) dan layar cukup lama terlihat.
            float limit = Time.realtimeSinceStartup + 1f;
            for (int smooth = 0; smooth < 3 && Time.realtimeSinceStartup < limit;)
            {
                yield return null;
                smooth = Time.unscaledDeltaTime < 0.05f ? smooth + 1 : 0;
            }
            target = 1f;
            while (Time.realtimeSinceStartup - shownAt < MinVisible) yield return null;

            finished = true;
            Time.timeScale = previousTimeScale;
            foreach (var action in whenDone)
            {
                try { action(); }
                catch (Exception e) { Debug.LogException(e); }
            }
            group.blocksRaycasts = false;
            for (float t = 0f; t < fadeSeconds; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                group.alpha = 1f - t / fadeSeconds;
                yield return null;
            }
            Destroy(gameObject);
        }

        private bool Step(IEnumerator<float> task, out float progress)
        {
            stepStart = Time.realtimeSinceStartup;
            progress = 1f;
            try
            {
                if (!task.MoveNext()) return false;
                progress = task.Current;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogException(e);   // satu tugas gagal tidak boleh mengunci permainan
                return false;
            }
        }

        private void SetBar(float value)
        {
            if (barFill != null) barFill.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
        }
    }
}
