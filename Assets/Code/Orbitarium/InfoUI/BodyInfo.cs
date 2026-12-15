using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Isi teks UI 2D untuk satu objek (Matahari, planet, sabuk asteroid, Pluto, komet).
    /// Semua teks bisa diubah dari Inspector tanpa mengubah kode. Angka berasal dari "profil planet.docx";
    /// sumber tiap trivia ada di kolom source.
    /// </summary>
    [CreateAssetMenu(menuName = "Ethrakidz/Orbitarium/Body Info (UI 2D)", fileName = "BodyInfo")]
    public class BodyInfo : ScriptableObject
    {
        [Serializable]
        public class Satellite
        {
            [Tooltip("Sama dengan satelliteId di SatelliteData (Orbitarium 3D).")]
            public string satelliteId;
            public string displayName;
            [Tooltip("Penyesuaian ukuran huruf nama di tombol, dalam pt. Contoh: -2 untuk nama yang panjang.")]
            public float nameSizeOffset;
            [Tooltip("Kalimat pendek di bawah judul saat satelit ini dipilih.")]
            public string shortDescription;
            [TextArea(2, 3)] public string description;
            [Tooltip("Gambar tombol, dirender dari objek 3D Orbitarium.")]
            public Sprite portrait;
            [Tooltip("Foto di panel bawah (perbandingan 2:1).")]
            public Sprite photo;
        }

        [Serializable]
        public class Trivia
        {
            [TextArea(2, 4)] public string text;
            [Tooltip("Sumber untuk pertanggungjawaban data; tidak ditampilkan ke anak.")]
            public string source;
        }

        [Header("Identitas")]
        [Tooltip("Sama dengan bodyId di PlanetData. Matahari = Sun; sabuk asteroid = Ceres.")]
        public string bodyId;
        public string title;
        public string shortDescription;
        [Tooltip("Gambar di Panel Seleksi, dirender dari objek 3D Orbitarium.")]
        public Sprite portrait;

        [Header("Header 1: informasi")]
        public string diameter;
        public string revolution;
        public string temperatureLabel = "Suhu permukaan";
        [TextArea(1, 2)] public string temperature;
        public string rotation;
        public string sunDistance;
        [Min(0)] public int moonCount;

        [Header("Header 2: satelit")]
        public string moonsDescription;
        public List<Satellite> satellites = new List<Satellite>();

        [Header("Header 3: trivia")]
        public List<Trivia> trivia = new List<Trivia>();

        public bool HasSatellites => satellites.Count > 0;
        public string MoonCountText => moonCount > 0 ? moonCount.ToString() : "Tidak ada";
    }
}
