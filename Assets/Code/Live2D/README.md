# Ethrakidz Live2D-style rig

Penggerak karakter Live2D (model Cubism) di scene `Live2D Source alter 2` (objek `CHARACTER_*`).
Prefab siap pakai: `Assets/Prefabs/*_Live2D_Cubism.prefab`.
Rig C# lama (objek `CHARACTER`, `Live2DPart`, `Live2DRigBuilder`, prefab `Ethrakidz_Live2D.prefab`) dan panel `Live2DDebugPanel` sudah dihapus; bagian dokumen di bawah yang membahas deformer layer/gambar PNG berlaku untuk rig lama itu.

## Cara pakai
- **Play** scene: karakter langsung hidup (napas, kedip, tatapan, gesture acak, fisika rambut/pita).
- Panel uji di Game view (`Live2DExpressionTester`): tab Emosi dan tab Mulut.
- Dari kode (`Live2DAnimator` pada CHARACTER):
  - `StartTalking()` / `StopTalking()` — bicara prosedural.
  - `Speak(AudioSource)` / `Speak(AudioClip)` — mulut mengikuti volume & spektrum audio.
  - `lipSync.SetExternal(mouth01, form)` — untuk TTS/viseme eksternal.
  - `PlayGesture("Smile" | "Nod" | "Curious" | "Think" | "LookAround" | "Sigh" | "QuickGlance" | "Perk" | "WeightShift" | "HairFlick")`
  - `LookAt(Vector2 -1..1)` / `ClearLook()`; `followPointer = true` agar mata mengikuti jari/mouse.

## Mengatur seberapa hidup
Di komponen `Live2DAnimator`: `intensity` dan `motionScale` (pengali semua gerak idle), `blinkPattern` (selang kedip dalam detik, diulang;
default 4, 9, 4, 3, 5, 9), `gestureInterval`, `headFollowX/Y`, dan kanal fisika (rambut, pita, lengan, tangan).
Bicara: rahang turun + rongga mulut membesar sesuai `MouthOpenY`, anggukan/alis/miring kepala dipicu tiap penekanan kata.

## Catatan struktur
- `HAIR_BACK/Back_Hair` dihapus dari rig (PNG aslinya tetap ada di `Assets/Design/Live2D`).
- `Head_Fill` (tambalan kulit) ada di belakang BODY; `Mouth_Closed.png` (bibir rapat tanpa gigi; HANYA berisi bibir, lekuk dagu, dan highlight - kulitnya transparan sehingga yang terlihat kulit `Face` asli, tidak ada beda tone/tepi persegi) menggantikan sprite `Mouth_Original` di rig.
- Semua layer kepala (wajah, telinga, Head_Fill, rambut, aksesori, alis, mata, mulut) memakai satu fungsi warp yang sama (`FaceWarp`) sehingga bergerak sebagai satu kesatuan. Animator membatasi AngleX/Y pada ±18° dan AngleZ ±22°.
- Bagian atas layer `Neck` (panel besi di rahang) dan `Side_Hair` bergerak IDENTIK dengan `Face` (di atas y=930), lalu menyatu ke gerak badan (peralihan pendek y 900-1010, kurva `neckLockPower`); di bawah y=1010 Neck terkunci ke Collar/Clothes (`neckFaceY`, `neckFreeY`).
- `Collar_Front` (Assets/Design/Live2D/Underlay) = salinan sisi DEPAN kerah (sayap merah + garis emas V), digambar di atas `Neck` dan bergerak identik dengan `Collar`, sehingga leher selalu berada di dalam kerah.
- Kepala, leher, kerah, dan dada atas bergerak sebagai satu kesatuan (`upperFollowTilt`, `chinTurnDamp` di `Live2DRig.tuning`).

## Arsitektur
| File | Peran |
|---|---|
| `Live2DRig` | Penyimpan nilai parameter (`L2D.*`) + angka `tuning` yang dibaca `Live2DAnimator` |
| `Live2DAnimator` | Napas, kedip, gaze, gesture, fisika pegas -> menulis parameter |
| `Live2DLipSync` | Audio / prosedural -> `MouthOpenY`, `MouthForm` |

Angka rig (landmark, kekuatan parallax, dll) ada di `Live2DRig.tuning`; kekuatan fisika di `Live2DAnimator`.
**Catatan:** nilai ini ikut ter-serialize di prefab/scene. Setelah mengubah default di kode, jalankan
`Tools > Ethrakidz > Live2D > Setup CHARACTER di scene terbuka` (me-reset tuning ke default kode).

## Tool Editor
- `Tools/Ethrakidz/Live2D/Setup CHARACTER...` — menyiapkan ulang rig (idempotent).
- `Tools/Ethrakidz/Live2D/Preview pose diam` — pratinjau pose default di Edit Mode.
- `Tools/Ethrakidz/Live2D/Capture semua pose uji` — render pose ekstrem ke PNG untuk memeriksa area kosong.

## Batas aman gerak (hasil uji render)
- Idle/bicara memakai AngleX/Y/Z <= ~12 derajat: tidak ada area kosong.
- Hingga +/-30 (batas parameter): tidak ada celah transparan berkat tambalan `Head_Fill`;
  kombinasi X,Y,Z = +/-30 sekaligus masih menampilkan sedikit kulit kepala di tepi rambut.
- Lengan/tangan: gunakan <= +/-2 derajat.

## Emosi & gerak pose-ke-pose (Cubism)
- `Live2DAnimator.motionStyle`: `Klasik` (bawaan, perilaku lama) atau `PoseKePose`. Pada `PoseKePose`, pose ditahan 1,8–4,2 detik, lalu target berpindah dengan ease (0,4–0,8 detik). Pegas orde-2 di belakangnya memberi follow-through. Tatapan pindah lebih dulu, lalu kepala menyusul. Gesture acak tidak dipakai di mode ini.
- Emosi siap pakai (`Live2DEmotion`): Biasa, Senyum, Bahagia, Tertawa, Sedih, Marah, Bingung, Terkejut.
  - Pemakaian di dialog:
    ```csharp
    var a = karakter.GetComponent<Live2DAnimator>();
    a.motionStyle = Live2DAnimator.MotionStyle.PoseKePose;   // sekali saja
    a.SetEmotion("marah");          // atau a.SetEmotion(Live2DEmotion.Marah)
    a.StartTalking();  /* ... */  a.StopTalking();
    ```
  - Perpindahan emosi di-cross-fade selama 0,45 detik, lalu memutar aksen bawaannya (angguk/mantul/tawa/desah/hentak/miring/kaget).
- Aturan per emosi ada di `Live2DEmotionPreset.Defaults()` (berkas `Live2DEmotion.cs`).
  - Saat Play, aturan itu disalin ke Inspector animator (`emotionPresets`). Nilainya bisa disetel langsung di sana.
- Senyum/cemberut dan kemiringan alis dikerjakan di `Live2DCubismFx` sebagai deformasi vertex, karena `ParamMouthForm` model tidak berefek.
  - Deformasi ini hanya aktif bila mode `PoseKePose` dipakai atau `SetEmotion` dipanggil, jadi scene lama tidak berubah.
  - Kemiringan alis memakai mesh `ArtMeshEyebrowL/R`. Used3 dan Used7 tidak punya mesh ini, jadi alisnya hanya naik-turun lewat parameter.
- Penguji: komponen `Live2DExpressionTester` (objek `EXPRESSION_TESTER` di scene "Live2D Source alter 2").
  - Karakter yang tampil saat Play diatur dari Editor: centang aktif `CHARACTER_*` atau ikon mata Hierarchy. Yang tidak tampil tidak dirender.
  - Tombol 8 emosi berlaku ke semua karakter yang tampil, atau ke satu karakter yang dipilih. Ada juga sakelar bicara dan demo dialog.
- Alis berputar dengan poros di ujung LUAR, jadi ujung yang terpotong kerudung/rambut tetap di tempat. Emosi Terkejut/Marah juga mengecilkan iris (`irisScale`) supaya mata terlihat melotot.
- Air mata: preset punya `tears` (0..1; bawaan Sedih = 1). `Live2DTears` (lapisan UI di atas RawImage karakter, tekstur dibuat lewat kode) menggambar kilau basah di kelopak bawah + tetes yang menggenang lalu jatuh di pipi, mengikuti kotak putih mata dari `Live2DCubismFx.TryGetEyeBox`. Matikan per karakter lewat `Live2DCubismView.tearsEnabled`. Karakter tanpa mesh mata di FxMap (Used7) tidak mendapat air mata.
- `Live2DCubismView` kini ikut mematikan panggung (model + kamera) saat karakternya dinonaktifkan.
  - Sebelumnya, karakter yang dinonaktifkan tetap dirender di latar.
