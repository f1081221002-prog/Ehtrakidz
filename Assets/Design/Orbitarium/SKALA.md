# Orbitarium – Skala Tampilan dan Alasan Pedagogis

Dokumen ini menjelaskan bagaimana ukuran, jarak, dan waktu tata surya dikompresi di Orbitarium, apa yang **tetap memakai nilai asli**, dan mengapa. Semua angka tersimpan di aset `SimulationSettings.asset` dan `PlanetData/*.asset`, sehingga bisa diubah tanpa mengubah kode.

## 1. Mengapa skala harus dikompres

Dalam skala sebenarnya, jika Bumi digambar selebar 1 piksel, Matahari selebar ±109 piksel berjarak ±11.700 piksel, dan Neptunus berada ±350.000 piksel dari Matahari. Di layar HP, semua planet akan lebih kecil dari satu piksel. Karena itu planetarium, buku pelajaran, dan aplikasi pendidikan memakai **skala terkompresi**. Kompresi di sini dirancang supaya hubungan penting tetap benar:

| Hubungan | Status |
|---|---|
| Urutan ukuran planet (Jupiter > Saturnus > Uranus > Neptunus > Bumi > Venus > Mars > Merkurius) | **Benar** |
| Urutan jarak dari Matahari | **Benar** |
| Jarak planet dalam (Merkurius–Mars) | **Proporsi asli, tanpa kompresi** (linear) |
| Planet luar jauh lebih renggang daripada planet dalam | **Benar** (dikompres agar muat di layar) |
| Bentuk orbit (eksentrisitas), kemiringan orbit (inklinasi), kemiringan sumbu | **Nilai asli** |
| Rasio periode revolusi antarplanet | **Nilai asli** (deterministik, hukum Kepler) |
| Posisi planet pada tanggal tertentu | **Sesuai kenyataan** (elemen orbit JPL J2000) |
| Ukuran Matahari terhadap planet | **Tidak sesuai skala** (lihat 2.3) |
| Kecepatan putar sumbu saat simulasi dipercepat | Dikompres untuk tampilan (lihat 4) |

## 2. Rumus

### 2.1 Radius planet
```
R_tampil = 0,8 × (R_planet / R_Bumi)^0,5        (satuan Unity; Bumi = 0,8)
```
Akar kuadrat mempersempit rentang ukuran (Jupiter aslinya 11× Bumi, tampil 3,3×) tanpa mengubah urutan, karena fungsi pangkat dengan eksponen positif selalu monoton naik.

### 2.2 Jarak (sumbu semi-mayor)
```
a ≤ 1,524 SA (sampai Mars):   d = 126 × a                          (linear, proporsi asli)
a > 1,524 SA (di luar Mars):  d = 126 × 1,524 × (a / 1,524)^0,55  (dikompres)
```
- **Planet dalam tidak dikompres sama sekali.** Perbandingan jarak Merkurius : Venus : Bumi : Mars di layar = 0,387 : 0,723 : 1 : 1,524, persis seperti aslinya. Planet dalam terlihat terpisah jelas: selisihnya 35–66 unit, atau 22–41 kali diameter Bumi tampil. Ruang ini juga cukup untuk menambahkan satelit (misalnya Bulan) di masa depan tanpa bertabrakan dengan orbit planet tetangga.
- Di luar Mars, jarak dikompres dengan pangkat 0,55 agar Neptunus tetap muat di layar HP. Fungsi ini kontinu dan monoton naik, sehingga urutan planet tidak pernah tertukar.
- Matahari tampil (radius 7) berada jauh di dalam perihelion Merkurius (11,1).
- Bentuk elips **tidak** dikompres: posisi dihitung dengan persamaan Kepler memakai eksentrisitas asli, dan Matahari berada di salah satu fokus elips.

**Riwayat revisi (untuk transparansi):**
- v1: `8 + 12·a^0,5`. Ditolak: Bumi–Mars hanya 2,8 unit dan orbit Mars hampir menyentuh orbit Bumi.
- v3: `6,5 + 17·a^0,85`. Ditolak (komentar dosen): di tampilan penuh planet dalam tampak berdesakan di dekat Matahari, yang bisa menimbulkan miskonsepsi bahwa planet dalam saling berdekatan.
- v5: linear 36 unit/SA di dalam, kompresi hanya di luar Mars.
- **v6 (sekarang)**: semua jarak ×3,5 (126 unit/SA). Orbit planet dalam masih dinilai terlalu berdekatan, dan perlu ruang untuk satelit di masa depan. Ukuran planet dan Matahari tidak diubah; jarak kamera tampilan penuh dihitung otomatis dari orbit terjauh.

**Keterbatasan yang disadari:** karena planet luar dikompres, selisih Jupiter–Saturnus (149,2) tampil sedikit lebih kecil daripada Mars–Jupiter (185,3), padahal aslinya 4,33 vs 3,68 SA (hampir sama). Hal serupa terjadi pada Uranus–Neptunus vs Saturnus–Uranus (aslinya 10,9 vs 9,7 SA). Pesan utama tetap benar: selisih antarplanet luar **jauh** lebih besar daripada antarplanet dalam.

### 2.3 Matahari
Radius tampil 7 unit (**tidak sesuai skala**; aslinya ±109× radius Bumi). Matahari dibuat jelas paling besar; perihelion Merkurius (38,7) jauh di luarnya.

### 2.4 Hal yang memakai nilai asli tanpa kompresi
- Eksentrisitas e, inklinasi I, bujur simpul naik Ω, bujur perihelion ϖ, bujur rata-rata L (JPL, J2000).
- Kemiringan sumbu (obliquity) dan arah kutub (IAU), termasuk Venus 177,4° (berputar terbalik) dan Uranus 97,8° (berguling; cincinnya tampak tegak).
- Kepepatan kutub (flattening), misalnya Saturnus 9,8% dan Jupiter 6,5%.
- Periode revolusi dan periode rotasi sideris.
- Proporsi dan bentuk cincin terhadap planetnya:
  - **Saturnus:** 1,24–2,27 R, termasuk celah Cassini. Bayangan planet jatuh di cincin dan bayangan cincin jatuh di planet.
  - **Jupiter:** halo tebal 1,29–1,71 RJ, cincin utama tipis 1,72–1,81 RJ, gossamer Amalthea sampai 2,54 RJ dan Thebe sampai 3,11 RJ, dengan ketebalan vertikal masing-masing sesuai NASA.
  - **Uranus:** 10 cincin sempit dari cincin 6 sampai ε, ditambah cincin debu ν dan μ.
  - **Neptunus:** Galle, Le Verrier, Lassell, Arago, dan Adams, dengan 5 busur Adams (Courage, Liberté, Égalité 1 & 2, Fraternité).
  - Kepekatan cincin Jupiter, Uranus, dan Neptunus dibuat sangat rendah agar tidak menyaingi Saturnus, sesuai kenyataan bahwa cincin itu sangat redup.

## 3. Tabel nilai asli vs nilai tampil

### 3.1 Per planet
| Planet | Radius asli (km) | R/R_Bumi | Radius tampil | a asli (SA) | Jarak tampil a | Perihelion–aphelion tampil | e | Inklinasi (°) | Periode revolusi (hari) | Rotasi (jam) | Kemiringan sumbu (°) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Merkurius | 2.439,7 | 0,383 | 0,50 | 0,387 | 48,8 | 38,7–58,8 | 0,2056 | 7,00 | 88,0 | 1.407,60 | 0,03 |
| Venus | 6.051,8 | 0,950 | 0,78 | 0,723 | 91,1 | 90,5–91,8 | 0,0068 | 3,40 | 224,7 | −5.832,50 | 177,36 |
| Bumi | 6.371,0 | 1,000 | 0,80 | 1,000 | 126,0 | 123,9–128,1 | 0,0167 | 0,00 | 365,3 | 23,93 | 23,44 |
| Mars | 3.389,5 | 0,532 | 0,58 | 1,524 | 192,0 | 174,1–209,9 | 0,0934 | 1,85 | 687,0 | 24,62 | 25,19 |
| Jupiter | 69.911,0 | 10,973 | 2,65 | 5,203 | 377,3 | 359,0–395,5 | 0,0484 | 1,30 | 4.332,6 | 9,93 | 3,13 |
| Saturnus | 58.232,0 | 9,140 | 2,42 | 9,537 | 526,5 | 498,1–554,8 | 0,0539 | 2,49 | 10.759,2 | 10,66 | 26,73 |
| Uranus | 25.362,0 | 3,981 | 1,60 | 19,189 | 773,4 | 736,8–809,9 | 0,0473 | 0,77 | 30.685,4 | −17,24 | 97,77 |
| Neptunus | 24.622,0 | 3,865 | 1,57 | 30,070 | 990,1 | 981,6–998,6 | 0,0086 | 1,77 | 60.189,0 | 16,11 | 28,32 |

Tanda negatif pada rotasi mengikuti NASA Fact Sheet (retrograde). Di simulasi, arah putar ditentukan oleh kemiringan sumbu > 90° (konvensi IAU), sehingga tidak terhitung dua kali.

### 3.2 Selisih jarak antarplanet bertetangga
| Pasangan | Selisih asli (SA) | Selisih tampil (unit) | Catatan |
|---|---|---|---|
| Merkurius–Venus | 0,34 | 42,4 | linear (proporsi asli) |
| Venus–Bumi | 0,28 | 34,9 | linear |
| Bumi–Mars | 0,52 | 66,0 | linear |
| Mars–Jupiter | 3,68 | 185,3 | dikompres |
| Jupiter–Saturnus | 4,33 | 149,2 | dikompres |
| Saturnus–Uranus | 9,65 | 246,9 | dikompres |
| Uranus–Neptunus | 10,88 | 216,7 | dikompres |

## 3A. Pluto, Ceres, sabuk asteroid, dan satelit (ditambahkan 2026-12-04)

### Pluto (planet katai) — perpotongan dengan orbit Neptunus
- Elemen orbit asli JPL J2000: a = 39,48 SA, **e = 0,249**, **i = 17,14°**, ω = 113,8°. Rotasi 6,39 hari, kemiringan sumbu 122,5° (berputar terbalik).
- **Mode jarak khusus (berjangkar di perihelion):** `a_tampil = D(q_asli) / (1 − e)`, dengan `q_asli = a(1 − e) = 29,66 SA`.
  - Alasannya: jika rumus D diterapkan pada a lalu bentuk elips dipertahankan, perihelion Pluto akan masuk ±13% ke dalam orbit Neptunus. Aslinya hanya ±1,4%.
  - Dengan mode ini, **perihelion tampil 982,6 < jari-jari orbit Neptunus 990,1**, sesuai kenyataan (29,66 < 30,07 SA). Eksentrisitas tetap asli.
  - Akibatnya aphelion tampil 1.633,6 (Pluto jauh di luar Neptunus).
- **Mengapa tidak bertabrakan:** orbit Pluto miring 17° dan perihelionnya terjadi saat Pluto jauh di atas bidang ekliptika (ω ≈ 114°). Selain itu ada resonansi 3:2 dengan Neptunus.
  - Di simulasi, jarak terdekat Pluto–Neptunus selama 600 tahun adalah **0,65 × jari-jari orbit Neptunus**. Nilai aslinya ±17 SA, atau 0,57 ×. Ini terverifikasi otomatis oleh test `Pluto_NeverCollidesWithNeptune_Over600Years`.
- Satelit yang ditampilkan hanya **Charon** (sesuai permintaan).

### Ceres dan sabuk asteroid
- Ceres: elemen orbit JPL Small-Body Database (a = 2,766 SA, e = 0,080, i = 10,6°), rotasi 9,07 jam, ukuran 964 × 964 × 892 km.
  - Mengetuk sabuk asteroid akan **mengunci kamera ke Ceres**.
- Sabuk asteroid: 1.500 / 3.000 / 5.000 asteroid (Rendah/Sedang/Tinggi).
  - Sebarannya: a 2,1–3,3 SA (DeMeo & Carry 2014), e dan i acak terdistribusi Rayleigh (rata-rata ±0,1 dan ±9°).
  - **Celah Kirkwood** (resonansi 3:1, 5:2, 7:3, 2:1 dengan Jupiter) dibuat sangat jarang.
  - Jarak tampil memakai rumus D yang sama (229–294 unit).
  - **Ukuran asteroid dibesarkan** (tetap jauh lebih kecil dari Ceres) dan diberi ukuran minimum ±1,3 piksel di layar agar sabuk terlihat sebagai pita debu dari jauh. Jumlah asteroid juga jauh lebih sedikit dari aslinya (jutaan).
- Optimasi: semua asteroid digabung dalam **satu mesh / satu draw call**, dan orbit Kepler tiap asteroid dihitung di **GPU**. CPU tidak menghitung posisi apa pun per frame.

### Satelit
- Satelit yang ditampilkan mengikuti dokumen profil planet: Bumi 1, Mars 2, Jupiter/Saturnus/Uranus/Neptunus masing-masing 3, Pluto 1.
- **Ukuran:** rumus yang sama dengan planet, `0,8 × (R / R_Bumi)^0,5`. Urutan besar-kecil antara satelit dan planet tetap benar (misalnya Ganimede dan Titan lebih besar dari Merkurius).
- **Jarak dari planet induk:** `d = R_induk_tampil × (1,5 + 1,2 × (a / R_induk)^0,6)`.
  - Rumus ini monoton naik, jadi urutan jarak satelit dalam satu sistem tetap benar.
  - Jaraknya dikompres supaya orbit satelit tidak mendekati orbit planet tetangga (diuji otomatis: apoapsis < 45% celah ke orbit tetangga) dan selalu di luar cincin terang.
- **Bidang orbit:** ekuator planet induk. Akibatnya satelit Uranus mengorbit "tegak" karena Uranus miring 98°, dan Charon ikut kemiringan Pluto. Bulan mengacu ke ekliptika (5,1°). **Triton retrograd** (i = 156,9°). Nereid sangat lonjong (e = 0,75).
- **Rotasi:** sinkron (sisi yang sama menghadap induk), kecuali Nereid (11,6 jam).
- **Fase:** hanya **Bulan** yang posisinya sesuai tanggal sebenarnya (elemen rata-rata J2000, Meeus). Satelit lain memakai fase ilustrasi. Periode revolusi semua satelit asli.
- Satelit dan orbitnya disembunyikan otomatis bila sistem planetnya terlalu kecil di layar, supaya tampilan penuh tidak ramai dan lebih hemat. Semuanya muncul saat planetnya difokus.

| Satelit | Induk | a asli (km) | a / R induk | Radius asli (km) | Radius tampil | Jarak tampil dari induk |
|---|---|---|---|---|---|---|
| Bulan | Bumi | 384.400 | 60,3 | 1.737,4 | 0,418 | 12,4 |
| Phobos | Mars | 9.376 | 2,8 | 11,1 | 0,033 | 2,2 |
| Deimos | Mars | 23.458 | 6,9 | 6,2 | 0,025 | 3,1 |
| Io | Jupiter | 421.800 | 6,0 | 1.821,5 | 0,428 | 13,3 |
| Europa | Jupiter | 671.100 | 9,6 | 1.560,8 | 0,396 | 16,3 |
| Ganimede | Jupiter | 1.070.400 | 15,3 | 2.631,2 | 0,514 | 20,3 |
| Mimas | Saturnus | 185.539 | 3,2 | 198,2 | 0,141 | 9,4 |
| Enceladus | Saturnus | 237.948 | 4,1 | 252,1 | 0,159 | 10,4 |
| Titan | Saturnus | 1.221.870 | 21,0 | 2.575,0 | 0,509 | 21,7 |
| Miranda | Uranus | 129.900 | 5,1 | 235,8 | 0,154 | 7,5 |
| Titania | Uranus | 436.300 | 17,2 | 788,9 | 0,282 | 13,0 |
| Oberon | Uranus | 583.500 | 23,0 | 761,4 | 0,277 | 15,0 |
| Proteus | Neptunus | 117.647 | 4,8 | 210,0 | 0,145 | 7,2 |
| Triton | Neptunus | 354.759 | 14,4 | 1.352,6 | 0,369 | 11,7 |
| Nereid | Neptunus | 5.513.818 | 223,9 | 170,0 | 0,131 | 50,9 (e = 0,75) |
| Charon | Pluto | 19.591 | 16,5 | 606,0 | 0,247 | 2,7 |

### Arah sumbu putar
Arah sumbu tiap benda dibentuk dari kemiringan sumbu (NASA) dan parameter bujur kutub. Bujur kutub ini disetel numerik supaya arah sumbu sedekat mungkin dengan kutub IAU 2015 (Archinal dkk. 2018). Selisihnya ≤ 0,5°, kecuali Mars (1,3°) dan Pluto (2,9°). Sisa selisih itu muncul karena kemiringan sumbu menurut NASA sedikit berbeda dengan yang tersirat dari kutub IAU (misalnya Pluto 122,5° vs 119,6°). Nilai NASA tetap dipakai dan bisa diganti di PlanetData.

## 3B. Komet Halley (1P/Halley, ditambahkan 2026-12-04)

**Data orbit** (JPL Small-Body Database, elemen oskulasi): a = 17,9286 SA, e = 0,96794, i = 162,19°, Ω = 59,10°, ω = 112,24°
→ perihelion q = 0,575 SA (di dalam orbit Venus), aphelion Q = 35,28 SA (di luar Neptunus). i > 90° → **retrograde**
(beredar berlawanan arah planet). Periode = rata-rata antara perihelion nyata **9 Feb 1986** dan **28 Jul 2061**
(27.563,5 hari = 75,47 tahun) agar kedua tanggal itu tepat; posisi di luar 1986–2061 = pendekatan dua-benda
(gangguan Jupiter/Saturnus diabaikan, periode nyata berubah 74–79 tahun).

**Skala jarak — mode `RadialMapped`.** Rumus jarak biasa (pada sumbu semi-mayor) akan menaruh perihelion Halley
terlalu dekat ke Matahari. Karena itu posisi dihitung pada elips ASLI (SA), lalu jarak ke Matahari di setiap titik
dipetakan dengan rumus skala yang sama dengan planet → perihelion (72 unit) jatuh di antara Merkurius dan Venus, aphelion
(1.081 unit) di antara Neptunus dan aphelion Pluto, persis seperti kenyataan. Arah (bujur/lintang) tetap asli.
Supaya lintasan tidak "patah" di batas linear (orbit Mars), dipakai versi halus rumus jarak:
kurva Hermite kubik di rentang 0,75–1,5 × batas (nilai & kemiringan menyambung, tetap monoton). Planet tidak terpengaruh.

**Inti**: 16 × 8 × 7,5 km (Giotto 1986), radius tampil dari rumus radius planet (R rata-rata 5,5 km) dengan bentuk lonjong.
Tekstur inti = **ilustrasi prosedural** (albedo asli 0,04 — sangat gelap — dicerahkan agar tampak).

**Koma dan ekor** (komponen `CometTail`, jarak ASLI r ke Matahari):

| r (SA) | Yang terjadi (nyata) | Di Orbitarium |
|---|---|---|
| > 6 | inti beku, tanpa aktivitas | hanya inti |
| 6 → 2 | es CO/CO₂ lalu es air mulai menyublim → koma | koma tumbuh (0 → penuh) |
| 3 → 1,2 | gas & debu cukup banyak → ekor | ekor tumbuh (0 → penuh) |
| 0,575 (perihelion) | aktivitas maksimum | ekor ion ±0,25 SA, ekor debu ±0,13 SA |

Panjang ekor ∝ (q/r)^0,5. Panjang nyata (SA) diubah ke unit dengan rumus jarak: ujung ekor (radial) jatuh di D(r + L).
Ekor ion = arah anti-Matahari, miring ±0,08 rad ke belakang (aberasi: v_komet/v_angin surya); ekor debu = anti-Matahari
+ lengkung tertinggal dari arah gerak. Saat komet menjauhi Matahari, kedua ekor berada **di depan** komet.
**Bantuan tampilan** (bukan fisika): panjang minimum 120 px & lebar minimum 4 px (layar 1080p) saat aktif penuh,
agar ekor tetap terlihat dari tampilan jauh — arahnya tidak berubah.

Angka uji: perihelion model 27 Jul 2061 23.59 UTC; 3 Des 2026 r = 35,13 SA (tanpa koma/ekor); 27 Jun 2061 r = 0,864 SA
(ekor ion 25,7 unit, debu 13,4 unit); perihelion: ekor ion 31,5 unit.

## 4. Waktu dan rotasi
- Waktu simulasi disimpan sebagai "hari sejak J2000" dan dimulai dari tanggal hari ini, sehingga posisi planet saat aplikasi dibuka sesuai langit sebenarnya.
- Kecepatan bawaan 10 hari/detik (bisa diatur 0,1–365 hari/detik).
- Revolusi selalu memakai rasio asli.
- **Rotasi sumbu**: pada 10 hari/detik, Bumi seharusnya berputar 10 kali per detik. Gerakan secepat itu tidak bisa diikuti mata dan malah tampak diam atau berkedip (efek stroboskop). Karena itu, jika kecepatan putar asli melebihi 0,25 putaran/detik, tampilannya dikompres dengan pangkat 0,25. Fungsi ini monoton naik, jadi **urutan planet tercepat ke terlambat tetap benar** (Jupiter > Saturnus > Neptunus > Uranus > Bumi > Mars > Merkurius > Venus). Dalam kode, kondisi ini ditandai `PlanetBody.SpinCompressed`.

## 5. Alasan pedagogis (ringkas untuk dosen)
1. **Keterlihatan**: anak SD harus bisa melihat dan membedakan setiap planet. Skala asli membuat planet tidak terlihat.
2. **Tidak menimbulkan miskonsepsi kedekatan**: planet dalam memakai jarak proporsional asli sehingga tidak tampak berdesakan; setiap planet punya "jalur" yang terpisah jelas.
3. **Konsep yang dipertahankan adalah konsep kurikulum**: urutan planet, ukuran relatif (besar–kecil), planet dalam vs planet luar, bentuk orbit yang elips, revolusi, rotasi, dan kemiringan sumbu.
4. **Kejujuran ilmiah**: bagian yang dikompres didokumentasikan di sini. Atas permintaan pengguna, label "tidak sesuai skala" tidak ditampilkan di UI anak-anak; guru menjelaskannya secara lisan.
5. **Dapat diverifikasi**: semua angka bisa ditelusuri ke sumber (NASA, JPL, IAU) dan diganti dengan data jurnal tanpa mengubah kode.

## 6. Sumber
Lihat `CREDITS.md`. Ringkasnya: NASA Planetary Fact Sheet; JPL *Approximate Positions of the Planets* (Standish), Tabel 1; IAU WGCCRE 2015 (Archinal dkk., 2018); NASA Ring Fact Sheets (Jupiter, Uranus, Neptunus); Voyager 2 (busur Adams); Hubble 2005 (cincin μ dan ν Uranus).
