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

## Aturan utama: performa

Berlaku untuk **seluruh Ethrakidz**: objek 3D, shader, kode, font, gambar 2D, animasi 2D, UI, Live2D, dan semua minigame.
Semuanya harus lancar di HP lemah dan laptop, di grafis **Rendah, Sedang, dan Tinggi**. HP acuan: **Helio P35** (GPU sangat
lemah) dan **Snapdragon 680**. Grafis Rendah juga ditujukan untuk HP yang lebih lama lagi (contoh: Samsung J2 Prime).
Pekerjaan visual belum selesai sebelum diukur.

- **Ukur, jangan menebak.** Catat waktu GPU sebelum dan sesudah di ketiga tingkat. Bumi dipakai sebagai pembanding karena lancar di HP.
- **Laptop lancar bukan bukti.** GPU laptop jauh lebih kuat; hasil akhir hanya sah setelah dicoba di HP acuan.
- **Cari dulu penyebabnya.** Banyak piksel mahal = masalah GPU (shader, bloom, langit). Banyak objek = masalah CPU (baru di sini ECS/Jobs berguna).

Aturan menulis shader:

- Pola acak dibaca dari tekstur (`OrbitariumNoise3D.asset`), tidak dihitung dengan hash di setiap piksel.
- Nilai yang sama untuk semua piksel dihitung di C# atau vertex shader, bukan di fragment shader.
- Hindari `atan2`, `asin`, dan `acos` pada efek yang menutupi seluruh layar; pakai tekstur atau cubemap.
- Cabang grafis Rendah memakai `UNITY_BRANCH if` atau keyword. Bentuk `low ? a : mahal()` tetap bisa menghitung sisi yang mahal.
- Efek transparan dibungkus mesh yang rapat, supaya piksel kosong tidak ikut dihitung.
- Tekstur yang lebih besar bisa lebih lambat: cubemap langit 2048 lebih lambat daripada 1024.

| Tingkat | Resolusi render | FPS sasaran | Antialias | Bloom |
|---|---|---|---|---|
| Rendah | 60% | 30 | mati | mati |
| Sedang | 85% | 60 | 2× | seperempat resolusi |
| Tinggi | 100% | 60 | 4× | seperempat resolusi |

Aturan gambar 2D:

- **Periksa format hasil impor, bukan hanya setelannya.** Setelan bawaan proyek memakai ETC2, dan ETC2 hanya bekerja bila lebar dan
  tinggi gambar kelipatan 4. Bila tidak, Unity diam-diam memakai RGBA32 tanpa kompresi (4–8 kali lebih besar).
- Gambar baru di `Design/Mini-Game` dan `Design/Orbitarium/2D UI` otomatis memakai **ASTC 4×4** (`OrbitariumTexturePostprocessor.cs`).
  Gambar yang pikselnya dibaca kode (contoh: `Batas Tanah`) dikecualikan.
- **Mutu HP high-end tidak boleh turun.** Gambar yang selisihnya dari asli terlihat (di bawah 39 dB, atau lebih dari 1,2% piksel meleset
  lebih dari 16/255) dibiarkan RGBA32. Saat ini 43 ikon kecil, total 9 MB.
- Ukuran tekstur mengikuti ukuran tampilnya. Gambar pratinjau yang hanya dipakai di Editor tidak boleh ikut dimuat di HP.
- Hindari menumpuk gambar transparan selebar layar; gambar yang tidak terlihat dinonaktifkan.

Aturan kode dan animasi 2D:

- Tidak ada alokasi memori di `Update`/`LateUpdate`: tanpa `new List`, `new Vector3[4]`, LINQ, gabung string, atau `GetCommandLineArgs()`.
- `Find...`, `GetComponent`, dan `FindById` dipanggil sekali lalu disimpan.
- `SetVerticesDirty`, teks, dan layout hanya diperbarui saat nilainya berubah. Yang bergerak terus diletakkan di Canvas anak sendiri.
- Efek yang sering muncul memakai ulang objek dan material (pool), tidak membuat lalu menghancurkannya setiap kali.
- Setiap scene menetapkan `Application.targetFrameRate`; tanpa itu Android memakai 30 FPS.

Aturan font:

- Font TMP yang dipakai scene harus **Static** dengan atlas 1024 atau lebih kecil. Font Dynamic membuat huruf saat bermain dan bisa tersendat.
- Satu scene memakai sesedikit mungkin font. Teks yang sering berubah tidak memakai Auto Size.

Hasil optimisasi 2D dan Live2D (15 Desember 2026, TERUJI di Editor laptop, BELUM DIUJI di HP):

| Bagian | Sebelum | Sesudah |
|---|---|---|
| Tekstur per minigame | 17–47 MB | 7–17 MB |
| Efek puzzle terkumpul (`PilganCollectFx`) | berhenti 55–185 ms, 384 objek baru | 5–10 ms, 0 objek baru (pool 800 partikel) |
| Sampah memori kode Live2D per frame | 5,3 KB | 0 |
| Tekstur karakter Live2D di layar 720p | 1180×2652 | 797×1792 (1080p ke atas tetap penuh) |
| Grafis Rendah: Matahari, korona, ekor komet | 100% | 52–73% waktu GPU |

- `FrameRateDefault.cs`: semua scene 60 FPS; HP dengan RAM 3 GB ke bawah 30 FPS.
- `Live2DPreviewStripper.cs`: gambar `*_Preview.png` tidak ikut ke APK. Scene dan prefab asli tidak berubah.
- Grafis Rendah juga memakai 800 asteroid (dulu 1.500). Tekstur planet di Rendah tetap setengah ukuran: diperkecil lagi hanya menghemat
  memori, tidak menambah FPS, dan planet jadi buram.

### Layar pemuatan: aset berat disiapkan saat aplikasi dibuka

> **SEMENTARA (uji coba).** Tampilan dan sistem layar pemuatan ini hanya dipakai supaya aplikasi tidak tersendat selama uji coba.
> Nanti diganti dengan UI loading lain yang sistemnya berbeda. Jangan menghabiskan waktu memperindah atau memperluasnya.
> Yang tetap berlaku setelah diganti adalah aturannya: aset berat disiapkan di balik halaman loading. Saat mengganti, pindahkan
> juga tugas yang terdaftar lewat `LoadingScreen.Register`, `WhenDone`, dan `LoadScene` (cari `LoadingScreen.` di `Assets/Code`).

**Aturan:** apa pun yang tersendat saat dipakai pertama kali harus dimuat dan digambar sekali **di balik halaman loading/opening**.
Pemakaian pertama harus sama lancarnya dengan pemakaian berikutnya. Nama tekniknya:

- **Preloading**: aset dimuat lebih dulu, sebelum dibutuhkan.
- **Warm-up / prewarming**: shader, tekstur, dan efek digambar sekali supaya GPU sudah siap.
- **Hidden loading / masked loading**: semua itu disembunyikan di balik layar pemuatan. Inilah "akal-akalan" yang lazim dipakai game.

Cara kerjanya (`Assets/Code/Loading/`):

- `LoadingScreen.cs` muncul sendiri saat aplikasi dibuka, di scene mana pun. Waktu permainan ditahan (`timeScale = 0`) sampai layar terbuka,
  jadi animasi pembuka tidak terlewat. Layar selalu terbuka paling lama 25 detik, walaupun ada tugas yang gagal.
- Pindah scene memakai `LoadingScreen.LoadScene("NamaScene")`, bukan `SceneManager.LoadScene`. Halaman opening nanti juga memakai ini.
- Tampilannya: `Assets/Resources/Ethrakidz/LoadingScreen.prefab`. Boleh didesain ulang di Editor; jangan menghapus `Area Pemanasan`.
- `UiWarmup.cs` menyiapkan semua gambar, font, dan shader UI di scene, termasuk panel yang masih tersembunyi. Berlaku otomatis.
- `SceneWarmup.cs` menggambar semua benda 3D Orbitarium sekali. `PilganCollectFx` menyiapkan 800 partikel dan menjalankan komet sekali.

Menambahkan aset atau efek berat baru:

```csharp
private void Start()
{
    if (LoadingScreen.Active) LoadingScreen.Register(Siapkan());
}

private IEnumerator<float> Siapkan()   // satu yield = satu frame; nilainya kemajuan 0..1
{
    var request = Resources.LoadAsync<Texture2D>("Folder/GambarBesar");
    while (!request.isDone) yield return request.progress;
}
```

- Pekerjaan panjang dicicil: periksa `LoadingScreen.HasTime` di dalam loop supaya bar tetap bergerak.
- Pembuka yang memakai waktu nyata (`WaitForSecondsRealtime`) dijalankan lewat `LoadingScreen.WhenDone(...)`.
- Jangan memakai `Resources.Load` untuk aset besar saat bermain; pakai `Resources.LoadAsync`.
- Panel berisi banyak teks jangan dinyalakan-dimatikan berulang dengan `SetActive`; pakai `CanvasGroup.alpha = 0`.
- Mesh sabuk asteroid dan garis orbit dipanggang ke scene saat build (`OrbitariumMeshBaker.cs`), tidak dihitung di HP.

Grafis awal mengikuti HP (`DeviceTier.cs`): RAM 3 GB ke bawah atau GPU sangat lemah (Helio P35) = Rendah; GPU menengah
(Snapdragon 680) = Sedang; GPU kuat = Tinggi. Pilihan pengguna di menu selalu menang.

Hasil (16 Desember 2026, TERUJI di Editor laptop, BELUM DIUJI di HP):

| Bagian | Sebelum | Sesudah |
|---|---|---|
| Puzzle pertama terkumpul (Tap Pou) | 61–155 ms | 6,5 ms |
| Menutup kartu planet | 30–154 ms setiap kali | 15–29 ms |
| Kunjungan pertama planet dibanding kunjungan kedua | Saturnus 50 vs 17 ms | setara, 17–21 ms |
| Pindah ke Tinggi (tekstur 4K) | layar berhenti 344 ms | dimuat di latar |
| Lama layar pemuatan | tidak ada | 0,3–1,0 detik |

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
- **Bentuk tak beraturan**: Phobos dan Deimos memakai bentuk hasil pengukuran wahana antariksa; Proteus, Nereid, dan inti Halley
  masih ilustrasi. Semuanya dibuat `ShapeMeshBuilder` dari peta radius `Meshes/Radius_*.bytes`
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

## Orbitarium: Matahari, garis orbit, dan gerak (15 Desember 2026)

- **Permukaan Matahari mengalir** (`SunSurface.shader`): atur di material `Sun`. `Aliran Plasma` 0 = permukaan tenang seperti dulu,
  1 = paling kuat; `Kecepatan Aliran` = laju gerak. **Lidah api** ada di material `SunCorona` (`Lidah Api di Tepi`, 0 = mati).
  - Fakta untuk pertimbangan: permukaan Matahari memang bergerak (gas panas naik dan turun, disebut granulasi), tetapi itu plasma, bukan lava.
    Geraknya di sini dipercepat dan polanya diperbesar. Warna jingga seperti di foto teleskop berfilter; dari luar angkasa Matahari tampak putih menyilaukan.
- **Objek yang dipilih selalu di titik 0**: seluruh tata surya yang digeser (`OrbitCameraController.KeepTargetAtOrigin`). Tanpa ini, objek
  jauh seperti komet bergetar karena angka posisinya terlalu besar. Jadi Matahari **tidak** selalu di titik 0; pakai `SunBody.transform.position`.
- **Pindah objek** (Next/Back, satelit): kamera langsung sampai. Dari tampilan keseluruhan ke objek dan sebaliknya tetap meluncur.
- **Ekor komet** (`CometTail.cs`, `CometTail.shader`): volume kabut 3D yang dihitung di GPU, bukan pita datar, jadi tetap utuh dari
  semua sudut. Grafis Rendah memakai lebih sedikit langkah. Panjang dan lebar ekor diatur di komponen `CometTail` pada Halley.
- **Beban GPU Matahari dan komet**: pola acaknya dibaca dari `Textures/Detail/OrbitariumNoise3D.asset` (dibuat `EnsureNoiseTexture`,
  `#define ORB_NOISE_TEXTURE` di shader), bukan dihitung per piksel. Hitungan yang sama untuk semua piksel ditaruh di vertex shader.
  Beban ini soal piksel, bukan jumlah objek, jadi ECS/DOTS tidak membantu.
- **Zoom dua jari** (`PinchZoom.cs`, dipakai juga di AR): hanya dihitung antara dua jari yang sama dengan frame sebelumnya, baru
  mulai setelah jarak jari berubah sedikit, dan dibatasi per frame. Yang dikalikan adalah jarak ke permukaan objek.
- **Dua jari** hanya memperbesar/memperkecil; objek terkunci di tengah.
- **Ganti kecepatan waktu**: putaran memakai `SimulationClock.StepRate`/`StepDays` (laju yang benar-benar dipakai di frame itu), jadi tidak meloncat.
- **Garis orbit** dihitung per titik di `OrbitLine.shader`, terhadap objek yang diikuti; `OrbitPath` hanya mengirim bentuk elipsnya.
- **Font SDF** yang dipakai sekarang **Static** (berisi huruf dan tanda baca yang dibutuhkan). Font Dynamic menulis huruf baru ke berkasnya
  sendiri saat Play, sehingga berkas .asset terus berubah. Jika butuh simbol baru, buat ulang atlas font itu lewat Font Asset Creator.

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
  berkedip. Kembali ke Normal, satelit melanjutkan dari tempatnya (tidak meloncat). Posisinya tepat lagi menurut tanggal setelah satelit
  itu tidak terlihat, misalnya setelah membuka objek lain. Sebelum itu, fase dan gerhana Bulan bisa berbeda dari tanggalnya.
- **Membuka daftar satelit** belum memilih apa pun: tidak ada yang menyala dan kotak foto/penjelasan kosong sampai satu satelit diketuk.
- **Judul mengikuti objek yang dilihat**: satelit dipilih → nama dan deskripsi singkat satelit itu (`shortDescription` di `Info_*.asset`).
  Pindah ke Informasi atau Tahukah Kamu → judul dan kamera kembali ke planet induk, karena isinya hanya tentang induk.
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

Objek yang sedang dibuka tampil di atas gambar kamera HP, tanpa kartu, login, atau layanan berbayar. Ada dua pelacak;
aplikasi memilih sendiri saat tombol AR ditekan, dan tampilannya sama:

| HP | Pelacak | Bedanya |
|---|---|---|
| Mendukung ARCore | AR Foundation + ARCore 6.7.1 (`ArCoreTracking`) | Letak HP ikut dilacak, jadi objek bisa dikelilingi. Jarak awal 1,3 m |
| Lainnya (mis. Oppo A17) | Buatan sendiri (`ArPoseTracker`) | Hanya arah HP yang dilacak. Tidak wajib punya giroskop |

- Pelacak sendiri juga dipakai jika ARCore gagal dimuat, tidak mengirim gambar dalam 8 detik, atau "Layanan Google Play untuk AR" tidak dipasang (ditawarkan sekali saja).
- ARCore hanya menyala selama mode AR terbuka. Statusnya *Optional*: HP tanpa ARCore tetap bisa memasang aplikasi.
- Objek **melayang** di depan pengguna dan tetap di tempatnya saat HP menoleh. Fitur menaruh di lantai dihapus (keputusan 15 Desember 2026).
- Satu tombol, **Muat ulang**: objek kembali ke depan pengguna. Usap = putar, cubit = besar/kecil, tombol Kembali = keluar.

| Berkas (`Assets/Code/Orbitarium/AR/`) | Isi |
|---|---|
| `ArPoseTracker.cs` | Menghitung gerak HP dari gambar kamera (160×120, abu-abu) |
| `ArCameraSource.cs`, `ArCameraFeed.cs` | Sumber gambar; kamera HP lewat WebCamTexture |
| `ArSdkTracking.cs`, `ArCoreTracking.cs` | Pelacak SDK; memeriksa dukungan, izin kamera, dan menyalakan ARCore |
| `ArMotionSensors.cs` | Akselerometer dan giroskop bila ada (hanya membantu) |
| `ArMode.cs` | Buka/tutup AR, menaruh objek, sentuhan, petunjuk, posisi kamera |

Batasan: butuh tempat terang yang bercorak. Dinding polos, lantai sangat halus, dan meja gelap bisa membuat jejak hilang.
Gim tidak menyimpan dan tidak mengirim gambar kamera. Dengan ARCore, pengolahan dilakukan Layanan Google Play untuk AR; Google mewajibkan
aplikasi ber-ARCore memberi tahu pengguna soal itu (lihat developers.google.com/ar/develop/privacy-requirements). Pemberitahuan ini belum ada di gim.

Setelan ARCore: `Assets/XR/` (hanya Android, `Initialize XR on Startup` mati) dan dua Renderer Feature di `OrbitariumRenderer.asset`
(`ARBackgroundRendererFeature` menggambar latar kamera, `ARCommandBufferSupportRendererFeature` wajib untuk Vulkan). Jangan dihapus.

### Membuat APK lewat GitHub

`.github/workflows/orbitarium-android.yml` membuat APK berisi scene Orbitarium saja. Perlu secret
`UNITY_EMAIL` dan `UNITY_PASSWORD` (tanpa `UNITY_LICENSE`: berkas .ulf akun Personal ditolak Unity 6). Build jalan saat ada push ke branch `build/...`, atau lewat tombol
**Run workflow** setelah berkas itu ada di `main`.

- **Harian** (bawaan): ARM64 saja, untuk dicoba di HP 64-bit.
- **Lengkap**: ARMv7 + ARM64, untuk dibagikan ke siswa. Push ke branch yang namanya berakhiran `-lengkap`, atau pilih `lengkap` di Run workflow.
- APK tersimpan 3 hari di GitHub; unduh yang penting. Mode kompilasi tetap bawaan Unity (bukan "Faster (smaller) builds").

Ringkasan hasil ditulis ke branch `hasil-build`.

### Catatan AI

- `ArPoseTracker` masih punya mode `Surface` (lantai) beserta tesnya, tetapi `ArMode` tidak memakainya lagi.
- ARCore tidak bisa jalan di Editor (`ArCoreTracking` langsung Unavailable). Uji `ArMode` dengan `ArFakeSdk`.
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
