# Ethrakidz

Produk tesis S2 PGSD: game edukasi untuk Android (minigame, karakter Live2D, Orbitarium tata surya 3D).

## Jadwal tesis

| Tahap | Waktu |
|---|---|
| Uji terbatas | perkiraan awal Februari 2028 |
| Target tesis selesai | Juli 2028 |

## Versi Unity dan rencananya

- **Sekarang: Unity 6000.7.0f1 (Unity 6.7 LTS).** Proyek dipindah dari 6000.6.12f1 pada 10 Desember 2026, langsung di proyek asli tanpa salinan uji.
  - Dukungan 6.7 LTS berjalan 2 tahun, sampai sekitar Desember 2028, jadi mencakup uji terbatas dan sidang.
  - Unity 6.7 adalah versi terakhir Unity 6. Setelah ini yang keluar hanya patch 6.7 (6000.7.1f1, 6000.7.2f1, dst.) sampai Unity 7.

### Catatan AI: hasil pindah ke Unity 6.7 (10 Desember 2026)

- **TERUJI:** proyek terbuka dan terkompilasi dengan **0 error**.
- **TERUJI:** peringatan di console 159 (sebelumnya 30 di 6.6):
  - 129 adalah peringatan baru Unity 6.7, kode **UAL0010/UAL0013**: tipe yang punya field statis diminta diberi atribut `AutoStaticsCleanup` atau `NoAutoStaticsCleanup`. Ini persiapan Unity 7 (yang tidak memakai domain reload lagi) dan tidak mengubah jalannya game di 6.7. Rinciannya: 63 di kode proyek, 66 di SDK Cubism.
  - **Sudah dibereskan (10 Desember 2026):** 16 kelas di kode proyek diberi `NoAutoStaticsCleanup`. Kode proyek sekarang 0 peringatan. Yang tersisa hanya peringatan di dalam SDK Cubism (lihat aturan di bawah).
  - 3 CS0618 di SDK Cubism (`CubismiOSPluginProcessor`, arsitektur simulator iOS). Tidak berpengaruh ke Android.
  - Sisanya peringatan SDK Cubism yang sudah ada di 6.6 (UAC0009/UAC1009/UAC1010).
- **TERUJI:** versi paket ikut naik otomatis:
  - URP dan Shader Graph 17.6.0 → 17.7.0
  - Input System 1.20.2 → 6.7.0 (sekarang paket inti, ikut versi editor)
  - uGUI 2.6.0 → 2.7.0, Timeline 6.7.0, Collections 6.7.0, Test Framework 1.9.0
  - 2D Animation 17.0.4, PSD Importer 16.0.3
- **TERUJI:** bahasa C# tetap versi 9 (`LangVersion 9.0`). CoreCLR di 6.7 masih eksperimen dan tidak untuk Android.
- **BELUM DIUJI:**
  - Play Mode semua scene
  - 13 karakter Live2D beserta kait `[Ethrakidz]` di SDK
  - tampilan cahaya Orbitarium (Light Falloff Mode dipindah ke Graphics Settings di 6.7)
  - minigame
  - build APK dan uji di HP

### Rencana versi

- **Tidak pindah ke Unity 7** (awal 2027) sebelum tesis selesai. Unity 7 adalah lompatan besar (CoreCLR, tanpa domain reload), dan dukungan SDK Live2D untuk versi itu belum pasti.
- **Bekukan versi editor dan paket paling lambat November 2027**, sekitar 3 bulan sebelum uji terbatas. Setelah itu yang boleh masuk hanya patch 6.7 yang memperbaiki masalah nyata, dan tiap patch diuji dulu.

## Aturan kode: variabel statis (WAJIB, persiapan Unity 7)

Proyek ini **sudah mematikan domain reload** (Project Settings → Editor → Enter Play Mode Settings, `DisableDomainReload`). Unity 7 juga akan mematikannya untuk semua proyek. Akibatnya **variabel `static` tidak kembali kosong saat Play ditekan lagi.** Nilai dari sesi Play sebelumnya terbawa.

Karena itu, **setiap kelas atau struct baru yang punya field `static`, auto-property `static`, atau event `static`** (selain `const`) wajib diberi salah satu atribut berikut. Tanpa atribut, Unity 6.7 memberi peringatan UAL0010/UAL0013.

1. **`[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]`**: pakai ini jika
   - statisnya berupa cache yang dicek `== null` sebelum dipakai (sprite, material, shader, tekstur buatan kode), atau
   - kelasnya sudah punya reset sendiri lewat `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`, atau
   - statisnya data tetap atau tabel (`static readonly`), atau
   - kelasnya alat Editor (`[InitializeOnLoad]`, builder, katalog) yang **sengaja** menyimpan data melewati Play/Stop.
2. **`[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]`**: pakai ini jika statisnya menyimpan **keadaan permainan** (skor, level, penghitung, objek yang dipilih) dan tidak ada reset sendiri. Unity akan mengosongkannya otomatis setiap kali Play dimulai. Syaratnya kelas (dan kelas yang membungkusnya) harus ditulis `partial`.
3. Jika ragu, pilih cara yang **paling eksplisit**: tambahkan method reset `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` yang mengembalikan setiap statis ke nilai awal, lalu beri `NoAutoStaticsCleanup`.

**Jangan pernah** memasang `AutoStaticsCleanup` di `PlayVisibleOnly`, `ScenePlayShot`, atau `Live2DEyeSync`. Ketiganya alat editor yang memang harus mengingat data melewati Play/Stop.

Format yang dipakai di proyek ini (satu baris tepat di atas deklarasi kelas):

```csharp
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Unity 7 siap: statis di sini aman/di-reset sendiri (lihat README)
public class ContohKelas : MonoBehaviour
```

Kelas yang sudah diberi atribut (16), dengan alasannya:

| Kelas | Alasan aman |
|---|---|
| `OrbitariumPipelineSwitcher`, `Live2DCubismView` | punya reset `SubsystemRegistration` sendiri |
| `SatelliteBody` | `FocusedTransform` selalu dicek `!= null`; objek yang sudah hancur dianggap null |
| `TabrakMeteorRocket`, `DrawLineGameManager`, `CloudDivideBlend`, `Live2DTears` | cache yang dicek null lalu dibuat ulang |
| `Live2DCubismFx` | hanya penghitung diagnosa/kinerja (tidak memengaruhi game) |
| `OrbitariumBuilder`, `OrbitariumUIBuilder`, `PlanetCatalog`, `SatelliteCatalog`, `Live2DCubismSetup` | alat Editor / tabel data tetap |
| `PlayVisibleOnly`, `ScenePlayShot`, `Live2DEyeSync` | alat Editor yang sengaja mengingat data melewati Play/Stop |

SDK Cubism (`Assets/Live2D/Cubism/`) **tidak** diberi atribut ini, karena SDK tidak boleh diubah selain kait `[Ethrakidz]`. Peringatannya menunggu SDK Live2D versi berikutnya.

Cara cek cepat: setelah menambah atau mengubah skrip, console **tidak boleh** berisi UAL0010/UAL0013 dari `Assets/Code/` atau `Assets/Editor/`.

## Orbitarium: gerhana dan data posisi Bulan

Gerhana Matahari (bayangan Bulan di Bumi) dan gerhana Bulan (Bulan masuk bayangan Bumi, berwarna merah tembaga)
muncul dengan sendirinya pada tanggal yang benar. Tidak ada jadwal gerhana yang ditulis manual.

- Posisi Bulan dihitung dengan teori Bulan Meeus (*Astronomical Algorithms* ed. 2, bab 47, berdasarkan ELP-2000/82),
  diringkas ke suku terbesar: `Assets/Code/Orbitarium/Simulation/LunarEphemeris.cs`. Orbit elips biasa tidak cukup,
  karena simpul orbit Bulan mundur 19,3°/tahun (satu putaran per 18,6 tahun) dan perigee maju 40,7°/tahun.
- Bayangan dihitung dari ukuran dan jarak **asli** Bumi, Bulan, dan Matahari (km), bukan ukuran tampil
  (`EclipseShadowSystem.cs`, `OrbitariumEclipse.hlsl`). Karena itu umbra, penumbra, gerhana total, dan gerhana cincin
  punya ukuran yang benar.
- Satelit planet lain (Io, Titan, dan seterusnya) juga memberi bayangan transit, tetapi memakai ukuran tampil dan fase ilustrasi.

TERUJI (10 Desember 2026, 10 peristiwa 2026–2028): waktu terdekat Bulan–Matahari (atau Bulan–titik antimatahari)
meleset paling banyak **2 menit** dari waktu puncak gerhana dalam katalog. Bulan baru biasa 18 Jan 2026 tidak menghasilkan gerhana
(Bulan terpisah 3,4°). Gerhana cincin terjadi saat Bulan jauh (402–405 ribu km), gerhana total saat Bulan dekat (357–367 ribu km).

## Orbitarium: relief permukaan, bentuk, dan cahaya pantulan (10 Desember 2026)

- **Relief asli**: Bulan memakai data ketinggian LRO LOLA dan Mars memakai MGS MOLA (normal map + peta ketinggian 2K).
  Di grafis Tinggi, dekat terminator ada **bayangan relief** (6 sampel peta ketinggian per piksel, hanya di pita senja).
- **Regolit** (Bulan, Merkurius, satelit kecil): hukum Lommel–Seeliger + lonjakan oposisi, jadi Bulan purnama tampak rata
  sampai tepi dan reliefnya muncul di terminator, seperti aslinya.
- **Bentuk tak beraturan**: Phobos, Deimos, Proteus, Nereid, dan inti Halley memakai mesh buatan `ShapeMeshBuilder`
  (`Meshes/Shape_*.asset`, versi `_Low` untuk benda kecil di layar dan grafis Rendah). Kelonjongan triaksial ada di skala transform.
- **Detail dekat**: tekstur detail berulang yang muncul hanya bila kamera sangat dekat (< 8 radius benda).
- **Jupiter & Saturnus 4K**: dimuat dari `Resources/Orbitarium/` hanya di grafis Tinggi, dilepas di Sedang dan Rendah.
- **Cahaya pantulan planet**: earthshine di sisi malam Bulan, Jupiter-shine di Io, dan sebagainya (`EclipseShadowSystem`).
- **Asteroid**: warna menurut jenis spektral (S di sabuk dalam, C di sabuk luar, M ±6%), permukaan bersegi, bentuk tak beraturan.
- Setelan material ada di tabel `SurfaceLooks()` (`OrbitariumBuilder.cs`) dan diterapkan dengan `ApplySurfaceLookAll`.
  `LayoutVersion` sengaja **tidak** dinaikkan agar setelan material dan tata letak lain yang sudah diatur tidak ter-reset.
- Kesepakatan: **Callisto tidak ditambahkan**, supaya isi tetap sederhana untuk anak SD.

TERUJI (10 Desember 2026): EditMode 41/41, PlayMode 26/26. Tangkapan layar A/B earthshine (sisi malam ±30% lebih terang),
Jupiter-shine Io (21,3 vs 8,1), detail dekat (46.787 piksel berubah), sebaran jenis asteroid (S 74% di sabuk dalam, C 80% di sabuk luar).
BELUM DIUJI: FPS di ponsel.

## Orbitarium: UI 2D (14 Desember 2026)

UI ada di objek `Canvas` dalam `Assets/Scenes/Orbitarium (testing).unity` (scene UI yang terpisah sudah dihapus).
`OrbitariumBuilder` hanya menyambungkan UI ini ke jam, kamera, dan grafis; UI tidak pernah dibuat ulang dari kode.

- **Dua tampilan** diatur `OrbitariumView`: keseluruhan (Panel Seleksi) dan satu objek (Informasi panel, tombol mata,
  tombol Kembali). Mengetuk objek 3D sama hasilnya dengan mengklik kotaknya di Panel Seleksi.
- **Saat informasi panel tampil**, `BodyIsolation` menyembunyikan semua benda lain dan garis orbit; tombol mata atau
  Kembali memunculkannya lagi. Sabuk Asteroid tetap memperlihatkan batu-batunya.
- **Terang Panel Seleksi** diatur di material `2D UI/Prefab/Panel Redup.mat` (Kepekatan Warna dan Terang).
- **Panel Seleksi** (`BodySelectorPanel`): digeser dengan jari atau tombol kiri/kanan (4 kotak sekali klik). Setiap kotak
  adalah prefab `Kotak Benda Langit`; gambar dan namanya diambil dari `BodyInfo` (`portrait`, `title`).
- **Tombol waktu** (`TimeControls`): henti 0, normal 1/225, cepat 10, laju 365 hari per detik. Angkanya di Inspector tiap tombol.
  Acuan normal: satu putaran Bumi = satu hari simulasi = 225 detik (90 detik dirasa terlalu cepat, 450 detik terlalu lambat). Nilai yang
  sama ada di `SimulationSettings` (`defaultDaysPerSecond`, `maxVisualSpinTurnsPerSecond`); ubah ketiganya bersama-sama.
  Di kecepatan mana pun, tidak ada planet yang berputar lebih cepat dari ±10 detik per putaran.
- **Kamera terkunci**: saat objek dipilih, kamera menuju sisi siangnya lalu diam terhadap ruang, sehingga putaran objek terlihat.
  Di Cepat/Laju arah cahaya pada objek itu ditahan (`SunBody.LightPosition`) supaya siang-malam tidak berkedip; jadi arah
  cahayanya tidak lagi sama dengan posisi Matahari pada tanggal itu. Memilih objek lagi atau Kembali memulihkannya. Di Normal selalu asli.
- **Satelit** di Cepat/Laju beredar dan berputar lebih lambat dari rasio asli (rumus yang sama dengan putaran planet), supaya tidak
  berkedip. Kembali ke Normal, Bulan meluncur ke posisi yang benar menurut tanggal, jadi fase dan gerhana tetap tepat.
- **Tombol mata**: panel informasi memudar cepat (0,18 detik) sambil objek bergeser halus ke tengah (±0,8 detik) dan garis orbit muncul
  perlahan, jadi panel sudah bersih sebelum objek sampai di tengah.
- **Awan Bumi** bergeser mengikuti putaran Bumi (`PlanetCloudLayer`), bukan waktu nyata, supaya ikut tombol waktu.
- **Arah usapan** seperti Google Earth: permukaan mengikuti jari ke atas, bawah, kiri, dan kanan,
  lalu meluncur sebentar setelah jari diangkat. Kepekaannya diatur di `OrbitCameraController` (Kepekaan).
- **Tombol Kembali** langsung muncul/hilang tanpa animasi: prefab `Assets/Prefabs/Tombol Kembali.prefab`, bisa dipakai di scene lain.
- **Bingkai kamera**: `OrbitCameraController.SetFrame` menempatkan objek di ruang kosong samping panel (`Area3DViewport`)
  lewat pergeseran proyeksi, sehingga planet tetap bulat di tepi layar.
- `OrbitariumUI` (objek `Kontrol Tambahan`) tinggal berisi tanggal, tingkat grafis, dan dua tombol komet.

- **Pengendali**: `OrbitariumInfoUI` (di objek `Canvas`), kode di `Assets/Code/Orbitarium/InfoUI/`.
- **Isi tiap objek**: `Assets/Design/Orbitarium/2D UI/Data/Info_<bodyId>.asset` (12 objek). Judul, deskripsi, kartu,
  satelit, dan 50 trivia beserta alamat sumbernya bisa disunting langsung di Inspector.
- **Prefab**: `Assets/Design/Orbitarium/2D UI/Prefab/` (tombol header, kartu informasi, tombol satelit, panel satelit,
  kotak benda langit, kotak_aktif yang belum dipakai).
- **Gambar tombol satelit** dan **gambar Panel Seleksi** (`2D UI/Gambar Benda Langit/`) dirender dari objek 3D Orbitarium; **foto panel** disalin dari kumpulan foto satelit.
- Objek tanpa satelit: kartu menulis "Tidak ada", tombol Satelit abu-abu dan tidak bisa diklik.
- **Sorotan kuning header** (`HeaderHighlight` di `Header tombol`) meluncur ke tombol yang ditekan. Lama gerak dan
  panjang tarikannya bisa diatur di Inspector.
- **Efek cahaya judul** (`TitleGlow` di `spark_namaplanet`) melebar mengikuti panjang nama; hanya lengkung tengahnya yang
  memanjang. Gambar aslinya dipecah dua: `spark_namaplanet.png` (efek) dan `garis_planet_desc.png` (garis). Impor ulang PSD
  akan mengembalikannya menjadi satu gambar.
- **Warna tombol**: header aktif = kuning dengan tulisan hitam; tidak bisa diklik = abu-abu 65%. Satelit terpilih =
  cahaya kuning; satelit lain = 65% tetapi tetap berwarna. Angkanya bisa diubah di Inspector.
- **Ikon kartu** jarak, rotasi, revolusi, dan suhu dipisah kiri/kanan di `2D UI/Ikon Kartu/` agar bisa digeser sendiri.
  Ikon dan tulisan tombol header juga dipisah, di `2D UI/Ikon Header/`.
- **Bahasa trivia dan satelit untuk anak SD**: paling banyak 14 kata per kalimat, tanpa mitologi (nama dewa), tanpa
  istilah berat (hidrogen, massa, poros, persen), dan memakai perbandingan benda sehari-hari.
- Teks tidak boleh keluar dari areanya. Setelah mengubah isi, jalankan tes PlayMode `InfoUIPlayTests` dan `OrbitariumViewPlayTests`.

### Catatan AI

- **Tombol `AR` aktif sejak 15 Desember 2026.** Lihat bagian "Orbitarium: mode AR".
- Teks hasil impor PSD membawa `margin` negatif, sehingga teks melewati kotaknya. Nolkan setelah impor ulang.
- Impor ulang PSD bisa memunculkan lagi gambar posisi yang sudah dihapus (`Header tombol/Position`, `Group 11 copy`,
  `Kotak Venus` sampai `Kotak Komet Halley`).
- Ikon mata di Hierarchy yang tertutup membuat objek tidak terlihat saat Play (alat `PlayVisibleOnly`). Jika isi Header 2
  atau 3 kosong, periksa ikon mata dulu.
- Data planet dari `profil planet.docx`. Yang tidak ada di sana (jarak ke Matahari, ukuran dan revolusi Halley) dari NASA.

## Orbitarium: mode AR (15 Desember 2026)

Objek yang sedang dibuka tampil di atas gambar kamera HP. Tidak memakai kartu, ARCore, login, atau layanan berbayar,
dan tidak wajib punya giroskop, jadi bisa dipakai di HP seperti Oppo A17.

- **Melayang**: objek di depan pengguna, tetap di tempatnya saat HP menoleh.
- **Di lantai**: ketuk lantai atau meja; objek bisa didekati dan dikelilingi.
- **Taruh ulang**: menaruh objek lagi. Usap = putar, cubit = besar/kecil, tombol Kembali = keluar.

| Berkas (`Assets/Code/Orbitarium/AR/`) | Isi |
|---|---|
| `ArPoseTracker.cs` | Menghitung gerak HP dari gambar kamera (160×120, abu-abu) |
| `ArCameraSource.cs`, `ArCameraFeed.cs` | Sumber gambar; kamera HP lewat WebCamTexture |
| `ArMotionSensors.cs` | Akselerometer dan giroskop bila ada (hanya membantu) |
| `ArMode.cs` | Buka/tutup AR, menaruh objek, sentuhan, petunjuk, posisi kamera |

Batasan: butuh tempat terang yang bercorak. Dinding polos, lantai sangat halus, dan meja gelap bisa membuat jejak hilang.
Gambar kamera hanya diolah di memori HP; tidak disimpan dan tidak dikirim.

### Membuat APK lewat GitHub

`.github/workflows/orbitarium-android.yml` membuat APK berisi scene Orbitarium saja (ARMv7 + ARM64). Perlu secret
`UNITY_EMAIL` dan `UNITY_PASSWORD` (tanpa `UNITY_LICENSE`: berkas .ulf akun Personal ditolak Unity 6). Build jalan saat ada push ke branch `build/...`, atau lewat tombol
**Run workflow** setelah berkas itu ada di `main`. Ringkasan hasil ditulis ke branch `hasil-build`.

### Catatan AI

- Jangan menguji dengan webcam pengguna; pakai `ArRoomSource` (tes PlayMode) sebagai gambar buatan.
- `OrbitariumAndroidBuild` mengubah PlayerSettings/QualitySettings, jadi hanya boleh jalan di server (batch mode).
  Aset URP Orbitarium harus terdaftar di Quality Settings saat build, kalau tidak shader-nya ikut terbuang.
- Pakai `game-ci/unity-builder` v6.0.1 ke atas: v4 gagal di Unity 6.6+ karena memori bersama Docker kurang.

## Komponen utama

- URP 17.7.0 (Renderer2D bawaan; Orbitarium memakai aset URP sendiri di `Assets/Settings/Orbitarium/`)
- Input System 6.7.0 (paket inti Unity 6.7)
- Live2D Cubism SDK for Unity 5-r.6.2, dengan modifikasi bertanda `[Ethrakidz]` di dalam SDK. Jangan timpa SDK tanpa memindahkan modifikasi itu.
- Android: Min SDK 26, Target SDK otomatis, ARM64

Aturan kerja untuk Claude Code ada di `CLAUDE.md`.
