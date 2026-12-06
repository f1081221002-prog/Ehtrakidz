# Ethrakidz Live2D-style rig

Rig prosedural bergaya Live2D untuk karakter di scene `Live2D testing` (objek `CHARACTER`, 620x1316 @ (0, 368)).
Prefab siap pakai: `Assets/Prefabs/Ethrakidz_Live2D.prefab`.

## Cara pakai
- **Play** scene: karakter langsung hidup (napas, kedip, tatapan, gesture acak, fisika rambut/pita).
- Panel debug di pojok kiri-atas Game view: bicara, gesture, slider parameter.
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
| `Live2DPart` | Mesh effect pada tiap `Image`: quad -> grid yang bisa di-warp |
| `Live2DRig` | Parameter + semua deformer (kepala pseudo-3D, leher, badan/napas, rambut, lengan, mata, mulut) + aturan visibilitas layer |
| `Live2DAnimator` | Napas, kedip, gaze, gesture, fisika pegas -> menulis parameter |
| `Live2DLipSync` | Audio / prosedural -> `MouthOpenY`, `MouthForm` |
| `Live2DDebugPanel` | IMGUI uji cepat (hapus untuk build rilis) |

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
