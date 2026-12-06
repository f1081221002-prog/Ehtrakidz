using UnityEngine;

namespace Ethrakidz.Live2D
{
    /// <summary>
    /// Penghasil gerak mulut. Dua mode:
    ///  1. AUDIO     - menganalisis AudioSource yang sedang bermain (volume => buka mulut, spektrum => bentuk mulut).
    ///  2. PROSEDURAL - suku kata acak berirama bicara (untuk uji coba, atau teks tanpa audio).
    /// Hasil: <see cref="Mouth"/> (0..1), <see cref="Form"/> (-1..1), <see cref="Emphasis"/>.
    /// Dipanggil tiap frame oleh Live2DAnimator.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Ethrakidz/Live2D/Lip Sync")]
    public class Live2DLipSync : MonoBehaviour
    {
        [Header("Audio (opsional)")]
        public AudioSource source;
        [Tooltip("Kalau true, mulut otomatis mengikuti 'source' selama ia bermain.")]
        public bool autoDetectAudio = true;
        [Tooltip("Pengali volume -> buka mulut. Naikkan bila suara kecil.")]
        public float sensitivity = 7f;
        [Tooltip("Di bawah ambang ini dianggap hening.")]
        public float noiseGate = 0.012f;

        [Header("Respons")]
        public float attack = 6.5f;   // makin besar = mulut membuka makin cepat
        public float release = 4.5f;

        [Header("Prosedural")]
        public Vector2 syllableDuration = new Vector2(0.55f, 0.95f);
        public Vector2 phraseLength = new Vector2(2f, 5f);
        public Vector2 pauseDuration = new Vector2(0.45f, 1.0f);

        /// <summary>Sedang bicara (prosedural atau audio)?</summary>
        public bool IsTalking { get; private set; }
        public float Mouth { get; private set; }
        public float Form { get; private set; }
        /// <summary>Rata-rata lambat dari Mouth; dipakai untuk membuat kepala ikut "menekan" saat bicara.</summary>
        /// <summary>True hanya pada frame saat ada penekanan kata (dipakai untuk anggukan/alis).</summary>
        public bool Beat { get; private set; }
        float beatCooldown;
        float prevMouth;
        public float Envelope { get; private set; }
        /// <summary>Lonjakan tiba-tiba (penekanan kata) = Mouth - Envelope, minimum 0.</summary>
        public float Emphasis { get; private set; }
        /// <summary>0..1 halus: seberapa "sedang bicara" (untuk blending perilaku).</summary>
        public float TalkBlend { get; private set; }

        bool proceduralOn;
        /// <summary>Mode bicara prosedural (tanpa audio) sedang aktif?</summary>
        public bool ProceduralOn { get { return proceduralOn; } }
        bool externalOverride;
        float externalMouth, externalForm;

        // prosedural
        float sylTimer, sylDur = 0.15f, sylAmp, sylForm;
        int phraseLeft;
        float pauseTimer;

        // audio
        readonly float[] samples = new float[512];
        readonly float[] spectrum = new float[512];

        // ---------------------------------------------------------------- API
        public void StartTalking()
        {
            proceduralOn = true;
            phraseLeft = 0;
        }

        public void StopTalking()
        {
            proceduralOn = false;
        }

        public void Speak(AudioSource src)
        {
            source = src;
            if (src != null && !src.isPlaying) src.Play();
        }

        public void Speak(AudioClip clip)
        {
            if (clip == null) return;
            if (source == null)
            {
                source = gameObject.GetComponent<AudioSource>();
                if (source == null) source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
            }
            source.clip = clip;
            source.Play();
        }

        /// <summary>Untuk TTS/viseme eksternal: paksa nilai mulut. Panggil ClearExternal() setelah selesai.</summary>
        public void SetExternal(float mouth01, float form = 0f)
        {
            externalOverride = true;
            externalMouth = Mathf.Clamp01(mouth01);
            externalForm = Mathf.Clamp(form, -1f, 1f);
        }

        public void ClearExternal() { externalOverride = false; }

        // ---------------------------------------------------------------- step
        public void Step(float dt)
        {
            Beat = false;
            beatCooldown -= dt;
            bool audioPlaying = autoDetectAudio && source != null && source.isPlaying;
            float target;
            float formTarget = 0f;

            if (externalOverride)
            {
                target = externalMouth;
                formTarget = externalForm;
                IsTalking = externalMouth > 0.02f;
            }
            else if (audioPlaying)
            {
                AnalyzeAudio(out target, out formTarget);
                IsTalking = true;
            }
            else if (proceduralOn)
            {
                StepProcedural(dt, out target, out formTarget);
                IsTalking = true;
            }
            else
            {
                target = 0f;
                IsTalking = false;
            }

            float rate = target > Mouth ? attack : release;
            Mouth += (target - Mouth) * (1f - Mathf.Exp(-rate * dt));
            Mouth = Mathf.Clamp01(Mouth);
            if (IsTalking && beatCooldown <= 0f && Mouth > 0.5f && prevMouth <= 0.5f) { Beat = true; beatCooldown = 2.4f; }
            prevMouth = Mouth;
            Form += (formTarget - Form) * (1f - Mathf.Exp(-8f * dt));

            Envelope += (Mouth - Envelope) * (1f - Mathf.Exp(-3.5f * dt));
            Emphasis = Mathf.Max(0f, Mouth - Envelope);

            float tb = IsTalking ? 1f : 0f;
            TalkBlend += (tb - TalkBlend) * (1f - Mathf.Exp((tb > TalkBlend ? -4f : -1.6f) * dt));
        }

        void AnalyzeAudio(out float mouth, out float form)
        {
            source.GetOutputData(samples, 0);
            double sum = 0;
            for (int i = 0; i < samples.Length; i++) sum += samples[i] * samples[i];
            float rms = Mathf.Sqrt((float)(sum / samples.Length));
            float v = Mathf.Clamp01((rms - noiseGate) * sensitivity);
            mouth = Mathf.Pow(v, 0.75f);

            // Bentuk mulut kasar dari spektrum: banyak energi tinggi (i/e) => melebar, banyak rendah (o/u) => menyempit.
            form = 0f;
            if (mouth > 0.08f)
            {
                source.GetSpectrumData(spectrum, 0, FFTWindow.Hamming);
                float low = 0, high = 0;
                for (int i = 2; i < 12; i++) low += spectrum[i];
                for (int i = 33; i < 90; i++) high += spectrum[i];
                float tot = low + high + 1e-6f;
                form = Mathf.Clamp(((high - low) / tot) * 0.7f, -0.6f, 0.6f);
            }
        }

        void StepProcedural(float dt, out float mouth, out float form)
        {
            if (pauseTimer > 0f)
            {
                pauseTimer -= dt;
                mouth = 0f;
                form = 0f;
                return;
            }

            sylTimer -= dt;
            if (sylTimer <= 0f)
            {
                if (phraseLeft <= 0)
                {
                    // frasa baru: kadang jeda dulu
                    phraseLeft = Mathf.RoundToInt(Random.Range(phraseLength.x, phraseLength.y));
                    if (Mouth > 0.01f && Random.value < 0.8f)
                    {
                        pauseTimer = Random.value < 0.25f ? Random.Range(0.9f, 1.9f)   // jeda akhir kalimat
                                                          : Random.Range(pauseDuration.x, pauseDuration.y);
                        mouth = 0f; form = 0f;
                        sylTimer = 0f;
                        return;
                    }
                }
                phraseLeft--;
                sylDur = Random.Range(syllableDuration.x, syllableDuration.y) * (Random.value < 0.3f ? 1.5f : 1f); // sesekali vokal panjang
                sylTimer = sylDur;
                sylAmp = Random.Range(0.35f, 0.72f) * (Random.value < 0.25f ? 0.6f : 1f);
                sylForm = Random.Range(-0.35f, 0.55f);
            }

            float phase = 1f - Mathf.Clamp01(sylTimer / Mathf.Max(0.01f, sylDur));
            float bump = Mathf.Pow(Mathf.Sin(phase * Mathf.PI), 1.1f);   // naik-turun lembut, tanpa ketukan tajam
            mouth = sylAmp * bump;
            form = sylForm;
        }
    }
}
