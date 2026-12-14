using System;
using UnityEngine;

namespace Ethrakidz.Live2D
{
    /// <summary>Emosi siap pakai untuk dialog. Panggil <c>Live2DAnimator.SetEmotion(Live2DEmotion.Marah)</c> atau <c>SetEmotion("marah")</c>.</summary>
    /// <remarks>Emosi baru selalu ditambahkan DI AKHIR (nilai enum tersimpan sebagai angka di scene/prefab).
    /// Kikuk = salah tingkah / gelagapan: kaget kecil sambil menutupi sesuatu atau baru sadar lupa ("eh... hehe").</remarks>
    public enum Live2DEmotion { Biasa, Senyum, Bahagia, Tertawa, Sedih, Marah, Bingung, Terkejut, Kikuk }

    /// <summary>Gerak sekali jalan yang diputar saat emosi baru dipasang (aksen, seperti di video referensi).</summary>
    public enum Live2DReaction { None, Angguk, Mantul, TawaLepas, Desah, Hentak, Miring, Kaget }

    /// <summary>
    /// Aturan bawaan satu emosi. Semua nilai berupa offset/pengali yang ditambahkan ke gerak idle,
    /// jadi karakter tetap hidup (napas, kedip, tatapan) sambil memegang ekspresinya.
    /// Satuan sudut = derajat parameter Cubism (AngleX/Y/Z ±30, Body ±10). Alis/mulut -1..1.
    /// </summary>
    [Serializable]
    public class Live2DEmotionPreset
    {
        public Live2DEmotion emotion;

        [Header("Wajah")]
        [Tooltip("Alis naik(+)/turun(-), kiri & kanan layar.")] public float browL, browR;
        [Tooltip("Kemiringan alis: + = ujung dalam naik (sedih/cemas), - = ujung dalam turun (marah).")] public float browAngL, browAngR;
        [Tooltip("Kadar buka mata (1 = normal, 0.3 = sangat sipit, 0 = terpejam penuh memakai gambar mata tertutup).")] [Range(0f, 1f)] public float eyeOpen = 1f;
        [Tooltip("Bentuk mulut: + senyum (sudut naik), - cemberut.")] [Range(-1f, 1f)] public float mouthForm;
        [Tooltip("Mulut sedikit terbuka saat diam (0..1).")] [Range(0f, 1f)] public float mouthOpen;
        [Tooltip("Bukaan mulut maksimum (1 = normal, 1.6 = tertawa lebar).")] [Range(1f, 1.7f)] public float mouthWide = 1f;
        [Tooltip("Ukuran iris/pupil (1 = normal, 0.8 = mengecil -> mata terlihat melotot).")] [Range(0.6f, 1.1f)] public float irisScale = 1f;
        [Tooltip("Saat iris mengecil, geser ke tengah mata (0..1): tatapan lurus ke depan, putih mata terlihat di sekeliling iris (kaget).")] [Range(0f, 1f)] public float irisCenter;
        [Tooltip("Mulut disempitkan mendatar saat menganga (0..1): bentuk \"O\".")] [Range(0f, 1f)] public float mouthNarrow;
        [Tooltip("Air mata (0..1): mata berkaca-kaca + tetes yang menggenang lalu jatuh di pipi.")] [Range(0f, 1f)] public float tears;

        [Header("Sikap kepala & badan (bias pose)")]
        public float headX, headY, headZ, bodyX, bodyZ;
        [Tooltip("Tetes keringat besar di pelipis, digambar di atas rambut (0..1). Dipakai Kikuk.")] [Range(0f, 1f)] public float sweat;
        [Tooltip("Rona merah di pipi (0..1). Dipakai Kikuk.")] [Range(0f, 1f)] public float blush;
        [Tooltip("Arah tatapan bias (-1..1).")] public Vector2 gaze;
        [Tooltip("Lirikan tetap selama emosi ini (-1..1; x = samping, y = atas). Tatapan acak ikut diredam. Dipakai Kikuk: melirik ke atas-samping.")] public Vector2 lookAside;

        [Header("Watak gerak")]
        [Tooltip("Besar gerak idle (pose-ke-pose). 1 = normal.")] public float motionScale = 1f;
        [Tooltip("Lama menahan pose. >1 = lebih lambat/tenang, <1 = gelisah.")] public float holdScale = 1f;
        [Tooltip("Kecepatan transisi (kekakuan pegas). >1 = tajam/cepat, <1 = lembut/lambat.")] public float snap = 1f;
        [Tooltip("Pengali napas.")] public float breath = 1f;
        [Tooltip("Pengali gerak mulut saat bicara.")] public float talkMouth = 1f;
        [Tooltip("Goyang tawa ritmis (0..1): kepala & bahu berguncang, mulut 'ha-ha' bila tidak sedang bicara.")] [Range(0f, 1f)] public float laugh;

        [Header("Aksen saat emosi dipasang")]
        public Live2DReaction reaction;
        [Tooltip("Kekuatan aksen (0..2).")] public float reactionStrength = 1f;

        public Live2DEmotionPreset Clone() { return (Live2DEmotionPreset)MemberwiseClone(); }

        // ------------------------------------------------------------------ campuran (cross-fade)
        public static void Lerp(Live2DEmotionPreset a, Live2DEmotionPreset b, float t, Live2DEmotionPreset o)
        {
            o.browL = Mathf.Lerp(a.browL, b.browL, t); o.browR = Mathf.Lerp(a.browR, b.browR, t);
            o.browAngL = Mathf.Lerp(a.browAngL, b.browAngL, t); o.browAngR = Mathf.Lerp(a.browAngR, b.browAngR, t);
            o.eyeOpen = Mathf.Lerp(a.eyeOpen, b.eyeOpen, t); o.irisScale = Mathf.Lerp(a.irisScale, b.irisScale, t); o.tears = Mathf.Lerp(a.tears, b.tears, t); o.mouthWide = Mathf.Lerp(a.mouthWide, b.mouthWide, t); o.mouthForm = Mathf.Lerp(a.mouthForm, b.mouthForm, t); o.mouthOpen = Mathf.Lerp(a.mouthOpen, b.mouthOpen, t); o.irisCenter = Mathf.Lerp(a.irisCenter, b.irisCenter, t); o.mouthNarrow = Mathf.Lerp(a.mouthNarrow, b.mouthNarrow, t);
            o.headX = Mathf.Lerp(a.headX, b.headX, t); o.headY = Mathf.Lerp(a.headY, b.headY, t); o.headZ = Mathf.Lerp(a.headZ, b.headZ, t);
            o.bodyX = Mathf.Lerp(a.bodyX, b.bodyX, t); o.bodyZ = Mathf.Lerp(a.bodyZ, b.bodyZ, t);
            o.gaze = Vector2.Lerp(a.gaze, b.gaze, t);
            o.lookAside = Vector2.Lerp(a.lookAside, b.lookAside, t);
            o.sweat = Mathf.Lerp(a.sweat, b.sweat, t); o.blush = Mathf.Lerp(a.blush, b.blush, t);
            o.motionScale = Mathf.Lerp(a.motionScale, b.motionScale, t); o.holdScale = Mathf.Lerp(a.holdScale, b.holdScale, t);
            o.snap = Mathf.Lerp(a.snap, b.snap, t); o.breath = Mathf.Lerp(a.breath, b.breath, t);
            o.talkMouth = Mathf.Lerp(a.talkMouth, b.talkMouth, t); o.laugh = Mathf.Lerp(a.laugh, b.laugh, t);
            o.emotion = t < 0.5f ? a.emotion : b.emotion;
        }

        // ------------------------------------------------------------------ aturan bawaan
        /// <summary>Preset bawaan per emosi. Disalin ke Inspector animator saat pertama kali dipakai; ubah di sana bila perlu.</summary>
        public static Live2DEmotionPreset[] Defaults()
        {
            return new[]
            {
                new Live2DEmotionPreset { emotion = Live2DEmotion.Biasa, reaction = Live2DReaction.None },
                new Live2DEmotionPreset { emotion = Live2DEmotion.Senyum,
                    browL = 0.25f, browR = 0.25f, browAngL = 0.05f, browAngR = 0.05f, eyeOpen = 1f, mouthForm = 0.85f,
                    headZ = 3f, headY = 1f, motionScale = 1f, holdScale = 1f, snap = 1f, reaction = Live2DReaction.Angguk, reactionStrength = 0.6f },
                new Live2DEmotionPreset { emotion = Live2DEmotion.Bahagia,
                    browL = 0.50f, browR = 0.50f, browAngL = 0.05f, browAngR = 0.05f, eyeOpen = 1f, mouthForm = 1f, mouthOpen = 0.35f, mouthWide = 1.15f,
                    headY = 3f, headZ = 4f, bodyZ = 1f, gaze = new Vector2(0f, 0.05f),
                    motionScale = 1.25f, holdScale = 0.85f, snap = 1.15f, breath = 1.1f, talkMouth = 1.1f, reaction = Live2DReaction.Mantul },
                new Live2DEmotionPreset { emotion = Live2DEmotion.Tertawa,
                    browL = 0.30f, browR = 0.30f, browAngL = 0.35f, browAngR = 0.35f, eyeOpen = 0f, mouthForm = 0.8f, mouthOpen = 0.7f, mouthWide = 1.6f,
                    headY = 4f, headZ = 5f, bodyZ = 1.5f,
                    motionScale = 1.2f, holdScale = 0.8f, snap = 1.2f, breath = 1.3f, talkMouth = 1.15f, laugh = 1f, reaction = Live2DReaction.TawaLepas },
                new Live2DEmotionPreset { emotion = Live2DEmotion.Sedih,
                    browL = 0.10f, browR = 0.10f, browAngL = 1f, browAngR = 1f, eyeOpen = 0.62f, irisScale = 1.06f, tears = 1f, mouthForm = -0.35f,
                    headY = -8f, headZ = -3f, bodyZ = -1f, gaze = new Vector2(-0.10f, -0.60f),
                    motionScale = 0.5f, holdScale = 1.6f, snap = 0.65f, breath = 1.25f, talkMouth = 0.75f, reaction = Live2DReaction.Desah },
                new Live2DEmotionPreset { emotion = Live2DEmotion.Marah,
                    browL = -0.70f, browR = -0.70f, browAngL = -1f, browAngR = -1f, eyeOpen = 0.78f, irisScale = 0.92f, mouthForm = -0.65f,
                    headY = -4f, headX = 2f, bodyZ = 0f, gaze = new Vector2(0f, 0.05f),
                    motionScale = 0.75f, holdScale = 0.8f, snap = 1.45f, breath = 1.3f, talkMouth = 1.2f, reaction = Live2DReaction.Hentak },
                new Live2DEmotionPreset { emotion = Live2DEmotion.Bingung,
                    browL = 0.75f, browR = -0.45f, browAngL = 0.55f, browAngR = -0.50f, eyeOpen = 0.92f, mouthForm = -0.30f,
                    headZ = 10f, headX = -4f, headY = 2f, gaze = new Vector2(0.40f, 0.25f),
                    motionScale = 0.85f, holdScale = 1.2f, snap = 0.9f, reaction = Live2DReaction.Miring },
                // Terkejut = kaget sungguhan: mata melotot (iris mengecil & dipusatkan -> menatap lurus), alis naik penuh, mulut menganga "O" (disempitkan), kepala tersentak.
                // mouthForm tetap kecil: cemberut besar + bukaan lebar membuat bibir bawah tampak miring pada wajah 3/4 (MCM/MCF).
                new Live2DEmotionPreset { emotion = Live2DEmotion.Terkejut,
                    browL = 1f, browR = 1f, browAngL = 0.45f, browAngR = 0.45f, eyeOpen = 1f, irisScale = 0.70f, irisCenter = 1f, mouthForm = -0.15f, mouthOpen = 1f, mouthWide = 1.45f, mouthNarrow = 1f,
                    headY = 6f, bodyZ = 0f, gaze = new Vector2(0f, 0f),
                    motionScale = 0.45f, holdScale = 1.5f, snap = 1.9f, breath = 0.7f, talkMouth = 1.1f, reaction = Live2DReaction.Kaget, reactionStrength = 1.5f },
                // Kikuk (salah tingkah) = nilai "Terkejut" versi lama, yang hasilnya lebih mirip kaget-tapi-menutupi-sesuatu (acuan: Used#3).
                new Live2DEmotionPreset { emotion = Live2DEmotion.Kikuk,
                    browL = 1f, browR = 1f, browAngL = 0.25f, browAngR = 0.25f, eyeOpen = 1f, irisScale = 0.80f, mouthForm = -0.15f, mouthOpen = 0.6f,
                    headY = 4f, bodyZ = 0f, lookAside = new Vector2(-0.6f, 0.3f), sweat = 1f, blush = 0.7f,
                    motionScale = 0.6f, holdScale = 1.3f, snap = 1.7f, breath = 0.8f, reaction = Live2DReaction.Kaget, reactionStrength = 1.1f },
            };
        }

        /// <summary>"marah", "Sedih", "senang", "happy", "kaget"... -> enum. Mengembalikan false bila tidak dikenal.</summary>
        public static bool TryParse(string name, out Live2DEmotion e)
        {
            e = Live2DEmotion.Biasa;
            if (string.IsNullOrWhiteSpace(name)) return false;
            switch (name.Trim().ToLowerInvariant())
            {
                case "biasa": case "netral": case "normal": case "neutral": case "biasa aja": case "biasa saja": e = Live2DEmotion.Biasa; return true;
                case "senyum": case "smile": e = Live2DEmotion.Senyum; return true;
                case "bahagia": case "senang": case "gembira": case "happy": case "joy": e = Live2DEmotion.Bahagia; return true;
                case "tertawa": case "ketawa": case "tawa": case "laugh": e = Live2DEmotion.Tertawa; return true;
                case "sedih": case "sad": e = Live2DEmotion.Sedih; return true;
                case "marah": case "kesal": case "angry": e = Live2DEmotion.Marah; return true;
                case "bingung": case "heran": case "confused": e = Live2DEmotion.Bingung; return true;
                case "terkejut": case "kaget": case "surprised": case "surprise": case "shock": e = Live2DEmotion.Terkejut; return true;
                case "kikuk": case "salah tingkah": case "salting": case "canggung": case "gelagapan": case "tolol": case "awkward": case "sheepish": case "flustered": e = Live2DEmotion.Kikuk; return true;
            }
            return Enum.TryParse(name.Trim(), true, out e);
        }
    }
}
